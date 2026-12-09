using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;

namespace VisxositysPluginSuite
{
    [PluginDescription("Ports Calamity's Mining armor set bonus with Hardmode Upgraded Mining perks, Spelunker glow, " +
                       "mining speed/reach bonuses, and VeinMiner-compatible vein-size bonus ore.")]
    public class MiningSetBonus : PluginBase, IPluginInitialize, IPluginPlayerUpdateArmorSets, IPluginPlayerPickTile, IPluginUpdate
    {
        private class PendingOreVein
        {
            public int X;
            public int Y;
            public ushort TileType;
            public int DropItem;
            public int DropStack;
            public List<Point> ConnectedTiles;
            public int LastClearedCount;
            public int StableTicks;
            public int AgeTicks;
        }

        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingRange(1, 20)]
        [SettingDescription("1-in-N chance for bonus ore when mining with the Mining set (default 4 = 25%).")]
        private static readonly Setting<int> BonusOreChance = 4;

        [SettingRange(0, 1200)]
        [SettingDescription("Minimum cooldown in ticks (60 = 1s) after bonus ore drops (default 180 = 3s).")]
        private static readonly Setting<int> CooldownMin = 180;

        [SettingRange(0, 1200)]
        [SettingDescription("Maximum cooldown in ticks (60 = 1s) after bonus ore drops (default 360 = 6s).")]
        private static readonly Setting<int> CooldownMax = 360;

        [SettingDescription("Hardmode Upgraded Mining set gets improved bonus ore odds and half cooldown.")]
        private static readonly Setting<bool> UpgradedSetPerk = true;

        [SettingDescription("Grants the Spelunker ore-glow effect while wearing the Prospector's armor set.")]
        private static readonly Setting<bool> GrantSpelunker = true;

        [SettingRange(0, 50)]
        [SettingDescription("Extra mining speed (%) granted while wearing the Prospector's armor set.")]
        private static readonly Setting<int> BonusPickSpeedPercent = 15;

        [SettingRange(0, 10)]
        [SettingDescription("Extra block reach (in tiles) granted while wearing the Prospector's armor set.")]
        private static readonly Setting<int> BonusBlockReach = 2;

        [SettingRange(0, 50)]
        [SettingDescription("Grants 1 extra bonus ore per N connected vein tiles cleared on a break (0 = off).\n" +
                            "Works automatically alongside VeinMiner without modifying it.")]
        private static readonly Setting<int> VeinBonusBlocksPerOre = 10;

        [SettingDescription("When true, the random bonus ore roll and vein-size bonus share one cooldown.\n" +
                            "When false, they each use separate independent cooldowns.")]
        private static readonly Setting<bool> SharedCooldown = true;

        [SettingDescription("Places bonus ore directly into your inventory instead of spawning a world item.\n" +
                            "Avoids sending SyncItem packets on strict anti-cheat servers.")]
        private static readonly Setting<bool> AntiCheatMode = false;

        private const int MaxVeinScanTiles = 120;
        private const int MaxVeinTrackTicks = 35;

        private readonly List<PendingOreVein> pendingVeins = new List<PendingOreVein>();
        private readonly Dictionary<ArmorSetBonus, string> originalDescriptions = new Dictionary<ArmorSetBonus, string>();
        private readonly Dictionary<ArmorSetBonus, bool> isUpgradedBonusEntry = new Dictionary<ArmorSetBonus, bool>();
        private bool miningSetActive;
        private bool upgradedSetActive;
        private int cooldown;
        private int veinCooldown;

        public MiningSetBonus()
        {
            BonusOreChance.Changed += UpdateSetBonusTooltips;
            UpgradedSetPerk.Changed += UpdateSetBonusTooltips;
            GrantSpelunker.Changed += UpdateSetBonusTooltips;
            BonusPickSpeedPercent.Changed += UpdateSetBonusTooltips;
            BonusBlockReach.Changed += UpdateSetBonusTooltips;
            VeinBonusBlocksPerOre.Changed += UpdateSetBonusTooltips;
            EnabledSetting.Changed += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            if (!Enabled)
            {
                miningSetActive = false;
                upgradedSetActive = false;
                cooldown = 0;
                veinCooldown = 0;
                pendingVeins.Clear();
            }

            UpdateSetBonusTooltips();
        }

        public void OnInitialize()
        {
            UpdateSetBonusTooltips();
        }

        private void CacheAndUpdateTooltipsIfNeeded()
        {
            if (originalDescriptions.Count > 0 || ArmorSetBonuses.All == null)
                return;

            for (int i = 0; i < ArmorSetBonuses.All.Count; i++)
            {
                ArmorSetBonus bonus = ArmorSetBonuses.All[i];
                if (bonus == null || bonus.Description == null)
                    continue;

                bool hasMiningHead =
                    bonus.Head == ItemID.MiningHelmet ||
                    bonus.Head == ItemID.UltrabrightHelmet ||
                    bonus.Head == ItemID.UpgradedMiningHead;
                bool hasMiningBody =
                    bonus.Body == ItemID.MiningShirt ||
                    bonus.Body == ItemID.UpgradedMiningBody;
                bool hasMiningLegs =
                    bonus.Legs == ItemID.MiningPants ||
                    bonus.Legs == ItemID.UpgradedMiningLegs;

                if (!hasMiningHead || !hasMiningBody || !hasMiningLegs)
                    continue;

                bool isUpgradedSet =
                    bonus.Head == ItemID.UpgradedMiningHead ||
                    bonus.Body == ItemID.UpgradedMiningBody ||
                    bonus.Legs == ItemID.UpgradedMiningLegs;

                if (!originalDescriptions.ContainsKey(bonus))
                {
                    if (isUpgradedSet)
                        bonus.Description = CloneLocalizedText(bonus.Description);

                    string cacheKey = "VisxositysPluginSuite.MiningSetBonus.Orig:" +
                        (!string.IsNullOrEmpty(bonus.Description.Key)
                            ? bonus.Description.Key
                            : (bonus.Head + ":" + bonus.Body + ":" + bonus.Legs));

                    string origText = AppDomain.CurrentDomain.GetData(cacheKey) as string;
                    if (origText == null)
                    {
                        origText = bonus.Description.Value;
                        AppDomain.CurrentDomain.SetData(cacheKey, origText);
                    }

                    originalDescriptions[bonus] = origText;
                    isUpgradedBonusEntry[bonus] = isUpgradedSet;
                }
            }
        }

        private static LocalizedText CloneLocalizedText(LocalizedText source)
        {
            LocalizedText clone = (LocalizedText)Activator.CreateInstance(
                typeof(LocalizedText),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { source.Key, source.Value },
                null);
            return clone;
        }

        private void UpdateSetBonusTooltips()
        {
            CacheAndUpdateTooltipsIfNeeded();
            if (originalDescriptions.Count == 0)
                return;

            int baseDenom = Math.Max(1, BonusOreChance.Value);
            int speedPct = Math.Max(0, Math.Min(50, BonusPickSpeedPercent.Value));
            int reach = Math.Max(0, Math.Min(10, BonusBlockReach.Value));
            int veinStep = Math.Max(0, VeinBonusBlocksPerOre.Value);

            foreach (KeyValuePair<ArmorSetBonus, string> pair in originalDescriptions)
            {
                if (!Enabled)
                {
                    pair.Key.Description.SetValue(pair.Value);
                    continue;
                }

                bool isProspector = isUpgradedBonusEntry[pair.Key];
                bool upgraded = UpgradedSetPerk.Value && isProspector;
                int denom = upgraded ? Math.Max(1, baseDenom - 1) : baseDenom;
                int percent = Math.Max(1, (int)Math.Round(100.0 / denom));

                string extra = "\n" + percent + "% chance to drop bonus ore when mining";
                if (upgraded)
                    extra += " (half cooldown)";

                if (veinStep > 0)
                    extra += "\n+1 bonus ore per " + veinStep + " vein tiles cleared";

                if (isProspector)
                {
                    if (GrantSpelunker.Value)
                        extra += "\nHighlights nearby ore and treasure";

                    if (speedPct > 0 || reach > 0)
                    {
                        List<string> parts = new List<string>();
                        if (speedPct > 0) parts.Add("+" + speedPct + "% mining speed");
                        if (reach > 0) parts.Add("+" + reach + " block reach");
                        extra += "\n" + string.Join(", ", parts.ToArray());
                    }
                }

                pair.Key.Description.SetValue(pair.Value + extra);
            }
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer)
                return;

            if (originalDescriptions.Count == 0)
                UpdateSetBonusTooltips();

            bool hasMiningHead =
                player.head == ArmorIDs.Head.MiningHelmet ||
                player.head == ArmorIDs.Head.UltraBrightHelmet ||
                player.head == ArmorIDs.Head.UpgradedMiningHead;
            bool hasMiningBody =
                player.body == ArmorIDs.Body.MiningShirt ||
                player.body == ArmorIDs.Body.UpgradedMiningBody;
            bool hasMiningLegs =
                player.legs == ArmorIDs.Legs.MiningPants ||
                player.legs == ArmorIDs.Legs.UpgradedMiningLegs;

            bool anyMiningSet = hasMiningHead && hasMiningBody && hasMiningLegs;
            bool upgradedSet =
                player.head == ArmorIDs.Head.UpgradedMiningHead &&
                player.body == ArmorIDs.Body.UpgradedMiningBody &&
                player.legs == ArmorIDs.Legs.UpgradedMiningLegs;

            bool alive = player.active && !player.dead;
            upgradedSetActive = upgradedSet && alive;
            miningSetActive = anyMiningSet && alive;

            if (!upgradedSetActive)
                return;

            if (GrantSpelunker.Value)
                player.findTreasure = true;

            int speedPct = Math.Max(0, Math.Min(50, BonusPickSpeedPercent.Value));
            if (speedPct > 0)
                player.pickSpeed = Math.Max(0.1f, player.pickSpeed - (speedPct / 100f));

            int reach = Math.Max(0, Math.Min(10, BonusBlockReach.Value));
            if (reach > 0)
                player.blockRange += reach;
        }

        public void OnPlayerPickTile(Player player, int x, int y, int pickPower)
        {
            if (player.whoAmI != Main.myPlayer || !miningSetActive)
                return;

            if (SharedCooldown.Value)
            {
                if (cooldown > 0)
                    return;
            }
            else if (cooldown > 0 && (VeinBonusBlocksPerOre.Value <= 0 || veinCooldown > 0))
            {
                return;
            }

            if (!WorldGen.InWorld(x, y, 1))
                return;

            Tile tile = Main.tile[x, y];
            if (tile == null || !tile.active() || !TileID.Sets.Ore[tile.type])
                return;

            for (int i = 0; i < pendingVeins.Count; i++)
            {
                if (pendingVeins[i].X == x && pendingVeins[i].Y == y)
                    return;
            }

            int dropItem;
            int dropStack;
            int secondaryItem;
            int secondaryStack;
            bool noPrefix;
            WorldGen.KillTile_GetItemDrops(x, y, tile, out dropItem, out dropStack, out secondaryItem, out secondaryStack, out noPrefix, false);

            if (dropItem <= 0)
                return;

            List<Point> connected = VeinBonusBlocksPerOre.Value > 0
                ? ScanConnectedOre(x, y, tile.type)
                : new List<Point> { new Point(x, y) };

            pendingVeins.Add(new PendingOreVein
            {
                X = x,
                Y = y,
                TileType = tile.type,
                DropItem = dropItem,
                DropStack = Math.Max(1, dropStack),
                ConnectedTiles = connected,
                LastClearedCount = 0,
                StableTicks = 0,
                AgeTicks = 0
            });
        }

        private static List<Point> ScanConnectedOre(int startX, int startY, ushort tileType)
        {
            List<Point> result = new List<Point>();
            Queue<Point> queue = new Queue<Point>();
            HashSet<int> visited = new HashSet<int>();

            queue.Enqueue(new Point(startX, startY));
            visited.Add(startY * Main.maxTilesX + startX);

            while (queue.Count > 0 && result.Count < MaxVeinScanTiles)
            {
                Point p = queue.Dequeue();
                result.Add(p);

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;

                        int nx = p.X + dx;
                        int ny = p.Y + dy;
                        if (!WorldGen.InWorld(nx, ny, 1)) continue;

                        int key = ny * Main.maxTilesX + nx;
                        if (!visited.Add(key)) continue;

                        Tile neighbor = Main.tile[nx, ny];
                        if (neighbor != null && neighbor.active() && neighbor.type == tileType)
                            queue.Enqueue(new Point(nx, ny));
                    }
                }
            }

            return result;
        }

        public void OnUpdate()
        {
            if (cooldown > 0)
                cooldown--;
            if (veinCooldown > 0)
                veinCooldown--;

            if (Main.gameMenu || !miningSetActive)
            {
                pendingVeins.Clear();
                return;
            }

            if (pendingVeins.Count == 0)
                return;

            bool useUpgradedPerk = UpgradedSetPerk.Value && upgradedSetActive;
            int baseDenom = Math.Max(1, BonusOreChance.Value);
            int denom = useUpgradedPerk ? Math.Max(1, baseDenom - 1) : baseDenom;
            int minCd = Math.Max(0, CooldownMin.Value);
            int maxCd = Math.Max(minCd, CooldownMax.Value);
            if (useUpgradedPerk)
            {
                minCd /= 2;
                maxCd /= 2;
            }

            int veinStep = Math.Max(0, VeinBonusBlocksPerOre.Value);

            for (int i = pendingVeins.Count - 1; i >= 0; i--)
            {
                PendingOreVein entry = pendingVeins[i];
                if (!WorldGen.InWorld(entry.X, entry.Y, 1))
                {
                    pendingVeins.RemoveAt(i);
                    continue;
                }

                Tile origin = Main.tile[entry.X, entry.Y];
                bool originBroken = origin == null || !origin.active() || origin.type != entry.TileType;
                if (!originBroken)
                {
                    // Swing only damaged the block without breaking it.
                    pendingVeins.RemoveAt(i);
                    continue;
                }

                entry.AgeTicks++;
                int clearedNow = CountClearedTiles(entry);

                if (clearedNow > entry.LastClearedCount)
                {
                    entry.LastClearedCount = clearedNow;
                    entry.StableTicks = 0;
                }
                else
                {
                    entry.StableTicks++;
                }

                // Wait until VeinMiner finishes clearing (or a short cap) before awarding bonus ore.
                bool veinFinished = veinStep == 0 || entry.StableTicks >= 2 || entry.AgeTicks >= MaxVeinTrackTicks;
                if (!veinFinished)
                    continue;

                if (SharedCooldown.Value)
                {
                    if (cooldown <= 0)
                    {
                        int totalBonus = 0;
                        if (Main.rand.Next(denom) == 0)
                            totalBonus += entry.DropStack;

                        if (veinStep > 0 && clearedNow >= veinStep)
                            totalBonus += (clearedNow / veinStep) * entry.DropStack;

                        if (totalBonus > 0 && GrantBonusOre(entry, totalBonus))
                            cooldown = Main.rand.Next(minCd, maxCd + 1);
                    }
                }
                else
                {
                    int randomBonus = 0;
                    if (cooldown <= 0 && Main.rand.Next(denom) == 0)
                        randomBonus = entry.DropStack;

                    int veinBonus = 0;
                    if (veinCooldown <= 0 && veinStep > 0 && clearedNow >= veinStep)
                        veinBonus = (clearedNow / veinStep) * entry.DropStack;

                    int totalBonus = randomBonus + veinBonus;
                    if (totalBonus > 0 && GrantBonusOre(entry, totalBonus))
                    {
                        if (randomBonus > 0)
                            cooldown = Main.rand.Next(minCd, maxCd + 1);
                        if (veinBonus > 0)
                            veinCooldown = Main.rand.Next(minCd, maxCd + 1);
                    }
                }

                pendingVeins.RemoveAt(i);
            }
        }

        private static int CountClearedTiles(PendingOreVein entry)
        {
            int cleared = 0;
            for (int i = 0; i < entry.ConnectedTiles.Count; i++)
            {
                Point p = entry.ConnectedTiles[i];
                Tile t = Main.tile[p.X, p.Y];
                if (t == null || !t.active() || t.type != entry.TileType)
                    cleared++;
            }
            return cleared;
        }

        private static bool GrantBonusOre(PendingOreVein entry, int stackAmount)
        {
            if (!AntiCheatMode.Value)
            {
                Item.NewItem(
                    new EntitySource_TileBreak(entry.X, entry.Y),
                    new Vector2(entry.X * 16 + 8, entry.Y * 16 + 8),
                    entry.DropItem,
                    stackAmount);
                return true;
            }

            if (Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return false;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active || player.dead || player.preventAllItemPickups)
                return false;

            Item bonusItem = new Item();
            bonusItem.SetDefaults(entry.DropItem);
            bonusItem.stack = stackAmount;

            Item leftover = player.GetItem(bonusItem, GetItemSettings.PickupItemFromWorld);
            return leftover == null || leftover.stack < stackAmount;
        }
    }
}
