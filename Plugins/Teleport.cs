using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Map;

namespace VisxositysPluginSuite
{
    [PluginDescription("Teleports you to your cursor with a hotkey, or to anywhere you right-click on the fullscreen map.\n" +
                       "/teleport supports dungeon, spawn, bed, plantera, strangeplant, and temple.")]
    public class Teleport : PluginBase, IPluginInitialize, IPluginUpdate, IPluginChatCommand
    {
        public enum PlayerTeleportStyle
        {
            TeleporterTile = 0,
            RodOfDiscord = 1,
            TeleportationPotion = 2,
            RecallPotion = 3,
            Portal = 4,
            MagicConch = 5,
            DemonConch = 7,
            TeleportationPylon = 9,
            QueenSlimeHook = 10,
            ShellphoneSpawn = 11,
            MysticFrog = 13,
            NoEffect = 14
        }

        public enum PylonVariant
        {
            SurfacePurity = 0,
            Jungle = 1,
            Hallow = 2,
            Underground = 3,
            Beach = 4,
            Desert = 5,
            Snow = 6,
            GlowingMushroom = 7,
            Victory = 8,
            Underworld = 9,
            Shimmer = 10
        }

        private enum MapSearchTarget
        {
            None,
            PlanteraBulb,
            StrangePlant,
            Temple
        }

        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingDescription("Teleports you to your cursor position when pressed.")]
        private static readonly HotkeySetting TeleportKey = new Hotkey { Key = Keys.F, Action = TeleportToCursor };

        [SettingDescription("Visual and sound effect used when teleporting.")]
        private static readonly Setting<PlayerTeleportStyle> TeleportStyle = PlayerTeleportStyle.QueenSlimeHook;

        [SettingDescription("Pylon particle variant used when TeleportStyle is set to Teleportation Pylon.")]
        private static readonly Setting<PylonVariant> PylonStyle = PylonVariant.SurfacePurity;

        private const int CellsPerFrame = 400000;

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private int planteraBulbLookup;
        private int[] strangePlantLookups;
        private int lihzahrdAltarLookup;
        private int lihzahrdBrickLookup;

        private MapSearchTarget activeSearch;
        private int searchColumnX;
        private bool foundPrimary;
        private Point primaryTile;
        private float primaryDistSq;
        private bool foundFallback;
        private Point fallbackTile;
        private float fallbackDistSq;

        private bool prevMouseRight;
        private bool prevMapFullscreen;
        private bool mapDragActive;

        public void OnInitialize()
        {
            EnsureMapLookups();
        }

        public void OnUpdate()
        {
            StepMapSearch();
            HandleMapClickTeleport();
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command.ToLower() != "teleport")
                return false;

            string option = (args != null && args.Length > 0) ? args[0].ToLower() : "";
            if (args == null || args.Length != 1 || option == "help")
            {
                AnnounceUsage();
                return true;
            }

            switch (option)
            {
                case "dungeon":
                    TeleportToDungeon();
                    return true;
                case "spawn":
                    TeleportToWorldSpawn();
                    return true;
                case "bed":
                    TeleportToBed();
                    return true;
                case "plantera":
                    StartMapSearch(MapSearchTarget.PlanteraBulb);
                    return true;
                case "strangeplant":
                    StartMapSearch(MapSearchTarget.StrangePlant);
                    return true;
                case "temple":
                    StartMapSearch(MapSearchTarget.Temple);
                    return true;
                default:
                    AnnounceUsage();
                    return true;
            }
        }

        private void HandleMapClickTeleport()
        {
            bool mouseRightDown = Main.mouseRight;
            bool freshRightClick = mouseRightDown && !prevMouseRight;
            prevMouseRight = mouseRightDown;

            bool mapWasOpen = prevMapFullscreen;
            prevMapFullscreen = !Main.gameMenu && Main.mapFullscreen;

            // Ignore clicks on the frame a pylon or button opens the fullscreen map.
            if (Main.gameMenu || !Main.mapFullscreen || !mapWasOpen)
            {
                mapDragActive = false;
                return;
            }

            if (!mouseRightDown || Main.keyState.IsKeyDown(Keys.LeftControl))
            {
                mapDragActive = false;
                return;
            }

            if (freshRightClick)
                mapDragActive = true;

            if (!mapDragActive)
                return;

            Player player = GetUsablePlayer();
            if (player == null)
                return;

            Vector2 cursorOffset = new Vector2(
                PlayerInput.MouseX - (PlayerInput.RealScreenWidth / 2f),
                PlayerInput.MouseY - (PlayerInput.RealScreenHeight / 2f));

            Vector2 mapTilePos = Main.mapFullscreenPos + (cursorOffset / Main.mapFullscreenScale);
            Vector2 targetPos = mapTilePos * 16f;
            targetPos.Y -= player.height;

            TeleportToWorldPosition(player, targetPos);
        }

        private void EnsureMapLookups()
        {
            if (planteraBulbLookup > 0)
                return;

            planteraBulbLookup = MapHelper.TileToLookup(TileID.PlanteraBulb, 0);
            strangePlantLookups = new int[]
            {
                MapHelper.TileToLookup(TileID.DyePlants, 8),
                MapHelper.TileToLookup(TileID.DyePlants, 9),
                MapHelper.TileToLookup(TileID.DyePlants, 10),
                MapHelper.TileToLookup(TileID.DyePlants, 11)
            };
            lihzahrdAltarLookup = MapHelper.TileToLookup(TileID.LihzahrdAltar, 0);
            lihzahrdBrickLookup = MapHelper.TileToLookup(TileID.LihzahrdBrick, 0);
        }

        private void StartMapSearch(MapSearchTarget target)
        {
            if (GetUsablePlayer() == null)
                return;

            EnsureMapLookups();
            if (planteraBulbLookup <= 0)
            {
                AnnounceWarning("Map tile lookups are not ready yet.");
                return;
            }

            activeSearch = target;
            searchColumnX = 0;
            foundPrimary = false;
            primaryDistSq = float.MaxValue;
            foundFallback = false;
            fallbackDistSq = float.MaxValue;
            AnnounceInfo("Searching the map...");
        }

        private void StepMapSearch()
        {
            if (activeSearch == MapSearchTarget.None)
                return;

            Player player = GetUsablePlayer();
            if (player == null || Main.Map == null)
            {
                activeSearch = MapSearchTarget.None;
                return;
            }

            int width = Main.Map.MaxWidth;
            int height = Main.Map.MaxHeight;
            int columnsPerStep = Math.Max(1, CellsPerFrame / Math.Max(1, height));
            int limitX = Math.Min(width, searchColumnX + columnsPerStep);
            float playerTileX = player.Center.X / 16f;
            float playerTileY = player.Center.Y / 16f;

            for (; searchColumnX < limitX; searchColumnX++)
            {
                for (int y = 0; y < height; y++)
                {
                    MapTile mapTile = Main.Map[searchColumnX, y];
                    if (mapTile.Light == 0 || mapTile.Type == 0)
                        continue;

                    bool isPrimary = IsPrimaryMatch(mapTile.Type);
                    bool isFallback = !isPrimary && activeSearch == MapSearchTarget.Temple && mapTile.Type == lihzahrdBrickLookup;
                    if (!isPrimary && !isFallback)
                        continue;

                    float dx = searchColumnX - playerTileX;
                    float dy = y - playerTileY;
                    float distSq = (dx * dx) + (dy * dy);

                    if (isPrimary)
                    {
                        if (!foundPrimary || distSq < primaryDistSq)
                        {
                            foundPrimary = true;
                            primaryDistSq = distSq;
                            primaryTile = new Point(searchColumnX, y);
                        }
                    }
                    else if (!foundFallback || distSq < fallbackDistSq)
                    {
                        foundFallback = true;
                        fallbackDistSq = distSq;
                        fallbackTile = new Point(searchColumnX, y);
                    }
                }
            }

            if (searchColumnX < width)
                return;

            if (foundPrimary)
                TeleportToTile(player, primaryTile.X, primaryTile.Y);
            else if (foundFallback)
                TeleportToTile(player, fallbackTile.X, fallbackTile.Y);
            else
                AnnounceWarning("Nothing found on the explored map.");

            activeSearch = MapSearchTarget.None;
        }

        private bool IsPrimaryMatch(int mapTileType)
        {
            switch (activeSearch)
            {
                case MapSearchTarget.PlanteraBulb:
                    return mapTileType == planteraBulbLookup;

                case MapSearchTarget.Temple:
                    return mapTileType == lihzahrdAltarLookup;

                case MapSearchTarget.StrangePlant:
                    if (strangePlantLookups == null)
                        return false;
                    for (int i = 0; i < strangePlantLookups.Length; i++)
                    {
                        if (mapTileType == strangePlantLookups[i])
                            return true;
                    }
                    return false;

                default:
                    return false;
            }
        }

        private static void TeleportToCursor()
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            Vector2 cursorWorldPos = new Vector2(Main.mouseX + Main.screenPosition.X, Main.mouseY + Main.screenPosition.Y);
            TeleportToWorldPosition(player, cursorWorldPos);
        }

        private static void TeleportToDungeon()
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            if (Main.dungeonX <= 0 || Main.dungeonY <= 0)
            {
                AnnounceWarning("Dungeon location is not available.");
                return;
            }

            TeleportToTile(player, Main.dungeonX, Main.dungeonY);
        }

        private static void TeleportToWorldSpawn()
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            TeleportToTile(player, Main.spawnTileX, Main.spawnTileY);
        }

        private static void TeleportToBed()
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            if (player.SpawnX < 0 || player.SpawnY < 0)
            {
                AnnounceWarning("No bed spawn set in this world.");
                return;
            }

            TeleportToTile(player, player.SpawnX, player.SpawnY);
        }

        private static void TeleportToTile(Player player, int tileX, int tileY)
        {
            TeleportToWorldPosition(player, new Vector2(tileX * 16f, (tileY * 16f) - player.height));
        }

        private static void TeleportToWorldPosition(Player player, Vector2 rawPosition)
        {
            Vector2 targetPos = ClampToWorld(rawPosition, player);
            int style = (int)TeleportStyle.Value;
            int extraInfo = (TeleportStyle.Value == PlayerTeleportStyle.TeleportationPylon)
                ? (int)PylonStyle.Value
                : 0;

            player.Teleport(targetPos, style, extraInfo);
            player.velocity = Vector2.Zero;

            if (Main.netMode == 1)
                NetMessage.SendData(65, -1, -1, null, 0, player.whoAmI, targetPos.X, targetPos.Y, style, extraInfo, 0);
        }

        private static Player GetUsablePlayer()
        {
            if (Main.gameMenu || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return null;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active || player.dead)
                return null;

            return player;
        }

        private static Vector2 ClampToWorld(Vector2 position, Player player)
        {
            float maxX = Math.Max(0f, (Main.maxTilesX * 16f) - player.width);
            float maxY = Math.Max(0f, (Main.maxTilesY * 16f) - player.height);
            position.X = MathHelper.Clamp(position.X, 0f, maxX);
            position.Y = MathHelper.Clamp(position.Y, 0f, maxY);
            return position;
        }

        private static void AnnounceUsage()
        {
            AnnounceInfo("Usage:");
            AnnounceInfo("  /teleport dungeon       - Dungeon entrance (Old Man spawn)");
            AnnounceInfo("  /teleport spawn         - World spawn");
            AnnounceInfo("  /teleport bed           - Your set bed spawn");
            AnnounceInfo("  /teleport plantera      - Nearest explored Plantera Bulb");
            AnnounceInfo("  /teleport strangeplant  - Nearest explored Strange Plant");
            AnnounceInfo("  /teleport temple        - Nearest explored Lihzahrd Altar (or Temple brick)");
        }

        private static void AnnounceInfo(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceWarning(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }
    }
}
