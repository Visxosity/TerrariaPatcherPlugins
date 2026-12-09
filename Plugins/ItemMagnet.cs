using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace VisxositysPluginSuite
{
    [PluginDescription("Passively pulls dropped items using Treasure Magnet (optionally map-wide with Calamity-style pull), " +
                       "and can instantly teleport all world items to you via hotkey or /suckitems.")]
    public class ItemMagnet : PluginBase, IPluginChatCommand, IPluginPlayerUpdateArmorSets, IPluginPlayerUpdate
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingDescription("Grants the Treasure Magnet effect when you do not have a Treasure Magnet equipped.")]
        private static readonly Setting<bool> PassiveMagnet = false;

        [SettingDescription("Extends equipped or passive Treasure Magnet range across the entire map.\n" +
                            "Turn off to use vanilla Treasure Magnet range.")]
        private static readonly Setting<bool> MapWidePassive = false;

        [SettingDescription("Instantly teleports all available dropped items in the world to your position.")]
        private static readonly HotkeySetting MagnetKey = new Hotkey { Key = Keys.None };

        private const float MaxPullSpeed = 90f;
        private const float PullAcceleration = 9f;
        private const float AntiOvershootRange = 180f;
        private const float SnapPullRange = 18f;

        private bool magnetActiveThisTick;

        public ItemMagnet()
        {
            MagnetKey.Value.Action = TeleportItems;
        }

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private static void AnnounceInfo(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceWarning(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer)
                return;

            if (!player.active || player.dead)
            {
                magnetActiveThisTick = false;
                return;
            }

            bool hasEquippedMagnet = player.treasureMagnet;
            if (PassiveMagnet.Value && !hasEquippedMagnet)
                player.treasureMagnet = true;

            magnetActiveThisTick = hasEquippedMagnet || PassiveMagnet.Value;
        }

        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer || !player.active || player.dead)
                return;

            if (MapWidePassive.Value && magnetActiveThisTick && !player.preventAllItemPickups)
                PullWorldItems(player);
        }

        private void PullWorldItems(Player player)
        {
            if (Main.gameMenu || Main.item == null)
                return;

            int itemLimit = Main.maxItems < Main.item.Length ? Main.maxItems : Main.item.Length;

            for (int i = 0; i < itemLimit; i++)
            {
                WorldItem item = Main.item[i];
                if (item == null || !item.active || item.type <= 0 || item.stack <= 0 || item.grabDelayTime != 0 || item.shimmerTime > 0f)
                    continue;

                if (item.playerIndexTheItemIsReservedFor != Main.myPlayer && item.playerIndexTheItemIsReservedFor != 255)
                    continue;

                if (!player.ItemSpace(item).CanTakeItem)
                    continue;

                item.beingGrabbed = true;

                float dist = Vector2.Distance(player.Center, item.Center);
                if (dist <= SnapPullRange)
                {
                    item.velocity = (player.Center - item.Center) + player.velocity;
                    continue;
                }

                float maxSpeed = dist < AntiOvershootRange
                    ? MathHelper.Max(12f, dist * 0.5f)
                    : MaxPullSpeed;

                item.velocity.X = PullAxis(item.velocity.X, player.Center.X, item.Center.X, player.velocity.X, maxSpeed, PullAcceleration);
                item.velocity.Y = PullAxis(item.velocity.Y, player.Center.Y, item.Center.Y, 0f, maxSpeed, PullAcceleration);

                if (dist < AntiOvershootRange && item.velocity.Length() > maxSpeed)
                {
                    item.velocity.Normalize();
                    item.velocity *= maxSpeed;
                }
            }
        }

        private static float PullAxis(float currentVel, float playerCoord, float itemCoord, float playerVelOffset, float maxSpeed, float acc)
        {
            if (playerCoord > itemCoord)
            {
                if (currentVel < maxSpeed + playerVelOffset)
                    currentVel += acc;
                if (currentVel < 0f)
                    currentVel += acc * 0.75f;
            }
            else
            {
                if (currentVel > -maxSpeed + playerVelOffset)
                    currentVel -= acc;
                if (currentVel > 0f)
                    currentVel -= acc * 0.75f;
            }

            return currentVel;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command.ToLower() == "suckitems")
            {
                TeleportItems();
                return true;
            }

            return false;
        }

        private void TeleportItems()
        {
            if (Main.gameMenu || Main.item == null || Main.player == null)
                return;

            if (Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active || player.dead)
                return;

            if (player.preventAllItemPickups)
            {
                AnnounceWarning("Item pickups are blocked (Encumbering Stone active).");
                return;
            }

            int itemsTeleported = 0;

            for (int i = 0; i < Main.maxItems && i < Main.item.Length; i++)
            {
                WorldItem item = Main.item[i];
                if (item == null || !item.active || item.type <= 0 || item.stack <= 0 || item.shimmerTime > 0f)
                    continue;

                if (item.playerIndexTheItemIsReservedFor != Main.myPlayer && item.playerIndexTheItemIsReservedFor != 255)
                    continue;

                if (!player.ItemSpace(item).CanTakeItem)
                    continue;

                item.position = player.Center - new Vector2(item.width * 0.5f, item.height * 0.5f);
                item.velocity = Vector2.Zero;

                if (Main.netMode == 1)
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i, 0f, 0f, 0f, 0, 0, 0);

                itemsTeleported++;
            }

            if (itemsTeleported > 0)
                AnnounceInfo(string.Format("Teleported {0} item(s) to you.", itemsTeleported));
            else
                AnnounceWarning("No items found to teleport.");
        }
    }
}
