using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;
using Terraria.UI;

namespace VisxositysPluginSuite
{
    [PluginDescription("Gives Wormhole Potions a use in singleplayer (and optionally multiplayer): drink a Wormhole Potion, " +
                       "use /deathback, or press ReturnHotkey to teleport back to your last death location.")]
    public class DeathReturn : PluginBase, IPluginItemSetDefaults, IPluginPlayerUpdate, IPluginChatCommand
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingDescription("When true, ReturnHotkey requires and consumes 1 Wormhole Potion (and cannot be used without one).\n" +
                            "Drinking a Wormhole Potion always consumes it; /deathback never consumes a potion.")]
        private static readonly Setting<bool> HotkeyRequiresPotion = true;

        [SettingDescription("Restricts death-point teleporting to singleplayer.\n" +
                            "When false, drinking a Wormhole Potion also works in multiplayer without affecting map-click teammate wormhole.")]
        private static readonly Setting<bool> SingleplayerOnly = false;

        [SettingDescription("Optional hotkey to teleport to your last death location.")]
        private static readonly HotkeySetting ReturnHotkey = new Hotkey { Key = Keys.None };

        private const string TooltipCacheKey = "VisxositysPluginSuite.DeathReturn.OrigTooltip";

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private ItemTooltip cachedTooltip;
        private string originalTooltipText;
        private bool wasUsingItem;

        public DeathReturn()
        {
            ReturnHotkey.Value.Action = OnHotkeyPressed;
            EnabledSetting.Changed += RefreshTooltip;
        }

        private static void AnnounceInfo(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceWarning(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }

        public void OnItemSetDefaults(Item item)
        {
            if (item == null || item.type != ItemID.WormholePotion)
                return;

            item.useStyle = ItemUseStyleID.DrinkLiquid;
            item.useTime = 17;
            item.useAnimation = 17;
            item.UseSound = SoundID.Item3;
            item.consumable = false;

            if (item.ToolTip != null && item.ToolTip._text != null)
            {
                if (originalTooltipText == null)
                {
                    string cached = AppDomain.CurrentDomain.GetData(TooltipCacheKey) as string;
                    if (cached == null)
                    {
                        cached = item.ToolTip._text.Value;
                        AppDomain.CurrentDomain.SetData(TooltipCacheKey, cached);
                    }

                    originalTooltipText = cached;
                    cachedTooltip = item.ToolTip;
                }

                ApplyTooltip();
            }
        }

        private void RefreshTooltip()
        {
            ApplyTooltip();
        }

        private void ApplyTooltip()
        {
            if (cachedTooltip == null || cachedTooltip._text == null || originalTooltipText == null)
                return;

            string text = Enabled
                ? originalTooltipText + "\nDrink to teleport to your last death location"
                : originalTooltipText;

            cachedTooltip._text.SetValue(text);
            cachedTooltip._validatorKey = 0;
        }

        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer)
                return;

            bool isUsing = player.controlUseItem;
            bool freshPress = isUsing && !wasUsingItem;
            wasUsingItem = isUsing;

            if (!freshPress || !player.active || player.dead || player.CCed || player.itemAnimation > 0 || player.itemTime > 0 || player.mouseInterface || Main.mapFullscreen)
                return;

            Item held = player.HeldItem;
            if (held == null || held.stack <= 0 || held.type != ItemID.WormholePotion)
                return;

            int anim = Math.Max(1, held.useAnimation);
            int time = Math.Max(1, held.useTime);
            if (TryReturnToDeath(player, held, true))
            {
                player.itemAnimation = anim;
                player.itemTime = time;
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            string normalized = command.ToLower();
            if (normalized != "deathback" && normalized != "death")
                return false;

            if (Main.gameMenu || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return true;

            Player player = Main.player[Main.myPlayer];
            if (player != null && player.active && !player.dead)
                TryReturnToDeath(player, null, false);

            return true;
        }

        private static void OnHotkeyPressed()
        {
            if (Main.gameMenu || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return;

            Player player = Main.player[Main.myPlayer];
            if (player != null && player.active && !player.dead)
                TryReturnToDeath(player, null, HotkeyRequiresPotion.Value);
        }

        private static bool TryReturnToDeath(Player player, Item heldPotion, bool requireAndConsumePotion)
        {
            if (SingleplayerOnly.Value && Main.netMode != 0)
            {
                AnnounceWarning("Death return is set to singleplayer only.");
                return false;
            }

            if (!player.showLastDeath || player.lastDeathPostion == Vector2.Zero)
            {
                AnnounceWarning("No death location recorded yet.");
                return false;
            }

            if (requireAndConsumePotion && !ConsumeWormholePotion(player, heldPotion))
            {
                AnnounceWarning("You need a Wormhole Potion to return to your death location.");
                return false;
            }

            Vector2 targetPos = player.lastDeathPostion - new Vector2(player.width * 0.5f, player.height);
            float maxX = Math.Max(0f, (Main.maxTilesX * 16f) - player.width);
            float maxY = Math.Max(0f, (Main.maxTilesY * 16f) - player.height);
            targetPos.X = MathHelper.Clamp(targetPos.X, 0f, maxX);
            targetPos.Y = MathHelper.Clamp(targetPos.Y, 0f, maxY);

            player.Teleport(targetPos, 1, 0);
            player.velocity = Vector2.Zero;

            if (Main.netMode == 1)
                NetMessage.SendData(65, -1, -1, null, 0, player.whoAmI, targetPos.X, targetPos.Y, 1, 0, 0);

            AnnounceInfo("Teleported to your last death location.");
            return true;
        }

        private static bool ConsumeWormholePotion(Player player, Item preferredItem)
        {
            if (preferredItem != null && preferredItem.type == ItemID.WormholePotion && preferredItem.stack > 0)
            {
                preferredItem.stack--;
                if (preferredItem.stack <= 0)
                    preferredItem.TurnToAir();
                return true;
            }

            if (TryConsumeFromSlots(player.inventory))
                return true;

            if (player.IsVoidVaultEnabled && player.bank4 != null && TryConsumeFromSlots(player.bank4.item))
                return true;

            return false;
        }

        private static bool TryConsumeFromSlots(Item[] slots)
        {
            if (slots == null)
                return false;

            for (int i = 0; i < slots.Length; i++)
            {
                Item item = slots[i];
                if (item != null && item.type == ItemID.WormholePotion && item.stack > 0)
                {
                    item.stack--;
                    if (item.stack <= 0)
                        item.TurnToAir();
                    return true;
                }
            }

            return false;
        }
    }
}
