using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace VisxositysPluginSuite
{
    [PluginDescription("Triggers a Potion of Return teleport to your spawn point via hotkey or /return (/por), " +
                       "leaving behind a functional return portal at your departure location.")]
    public class PotionOfReturn : PluginBase, IPluginChatCommand
    {
        public enum ReturnParticleColor
        {
            Cyan,
            White,
            BabyBlue,
            Gold,
            Lime,
            Magenta,
            Purple,
            Orange,
            Red,
            Random,
            Custom
        }

        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingDescription("Teleports you to your spawn point and opens a return portal at your departure location.")]
        private static readonly HotkeySetting ReturnHotkey = new Hotkey
        {
            Key = Keys.None,
            Action = OnHotkeyPressed
        };

        [SettingDescription("When true, ReturnHotkey requires and consumes 1 Potion of Return (and cannot be used without one).\n" +
                            "/return never consumes a potion.")]
        private static readonly Setting<bool> HotkeyRequiresPotion = true;

        [SettingIds(typeof(DustID))]
        [SettingDescription("Particle/dust effect spawned when teleporting home (JesterSparkleBlue matches vanilla).")]
        private static readonly Setting<int> ParticleType = DustID.JesterSparkleBlue;

        [SettingDescription("Applies ParticleColor tinting to the spawned particles.\n" +
                            "Turn off to let the selected ParticleType use its natural untinted color.")]
        private static readonly Setting<bool> UseCustomColor = true;

        [SettingDescription("Particle color preset used when teleporting home (Cyan matches vanilla).")]
        private static readonly Setting<ReturnParticleColor> ParticleColor = ReturnParticleColor.Cyan;

        [SettingRange(0, 255)]
        [SettingDescription("Custom Red channel (0-255) used when ParticleColor is set to Custom.")]
        private static readonly Setting<int> CustomRed = 0;

        [SettingRange(0, 255)]
        [SettingDescription("Custom Green channel (0-255) used when ParticleColor is set to Custom.")]
        private static readonly Setting<int> CustomGreen = 255;

        [SettingRange(0, 255)]
        [SettingDescription("Custom Blue channel (0-255) used when ParticleColor is set to Custom.")]
        private static readonly Setting<int> CustomBlue = 255;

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

        private static Player GetLocalPlayer()
        {
            if (Main.gameMenu || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return null;

            return Main.player[Main.myPlayer];
        }

        private static Player GetUsablePlayer()
        {
            Player player = GetLocalPlayer();
            if (player == null || !player.active || player.dead || player.CCed)
                return null;

            return player;
        }

        private static void OnHotkeyPressed()
        {
            TriggerPotionOfReturn(HotkeyRequiresPotion.Value);
        }

        private static void TriggerPotionOfReturn(bool requireAndConsumePotion)
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            if (requireAndConsumePotion && !ConsumePotionOfReturn(player))
            {
                AnnounceWarning("You need a Potion of Return to use this hotkey.");
                return;
            }

            SoundEngine.PlaySound(SoundID.Item6, player.position);
            SpawnReturnDust(player, player.velocity.X * 0.2f, player.velocity.Y * 0.2f);
            player.DoPotionOfReturnTeleportationAndSetTheComebackPoint();
            player.velocity = Vector2.Zero;
            SpawnReturnDust(player, 0f, 0f);
        }

        private static bool ConsumePotionOfReturn(Player player)
        {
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
                if (item != null && item.type == ItemID.PotionOfReturn && item.stack > 0)
                {
                    item.stack--;
                    if (item.stack <= 0)
                        item.TurnToAir();
                    return true;
                }
            }

            return false;
        }

        private static void SpawnReturnDust(Player player, float speedX, float speedY)
        {
            int dustType = Math.Max(0, ParticleType.Value);
            bool tintEnabled = UseCustomColor.Value;
            bool randomEach = tintEnabled && ParticleColor.Value == ReturnParticleColor.Random;
            Color fixedColor = tintEnabled ? ResolveParticleColor() : default(Color);

            for (int i = 0; i < 70; i++)
            {
                Color dustColor = randomEach
                    ? new Color(Main.rand.Next(64, 256), Main.rand.Next(64, 256), Main.rand.Next(64, 256))
                    : fixedColor;
                int d = Dust.NewDust(player.position, player.width, player.height, dustType, speedX, speedY, 150, dustColor, 1.2f);
                Main.dust[d].velocity *= 0.5f;
            }
        }

        private static Color ResolveParticleColor()
        {
            switch (ParticleColor.Value)
            {
                case ReturnParticleColor.White: return Color.White;
                case ReturnParticleColor.BabyBlue: return BabyBlue;
                case ReturnParticleColor.Gold: return Color.Gold;
                case ReturnParticleColor.Lime: return Color.Lime;
                case ReturnParticleColor.Magenta: return Color.Magenta;
                case ReturnParticleColor.Purple: return Color.MediumPurple;
                case ReturnParticleColor.Orange: return Color.Orange;
                case ReturnParticleColor.Red: return Color.Crimson;
                case ReturnParticleColor.Custom:
                    int r = Math.Max(0, Math.Min(255, CustomRed.Value));
                    int g = Math.Max(0, Math.Min(255, CustomGreen.Value));
                    int b = Math.Max(0, Math.Min(255, CustomBlue.Value));
                    return new Color(r, g, b);
                case ReturnParticleColor.Cyan:
                default:
                    return Color.Cyan;
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            string normalized = command.ToLower();
            if (normalized != "return" && normalized != "por")
                return false;

            string option = (args != null && args.Length > 0) ? args[0].ToLower() : "";

            switch (option)
            {
                case "":
                case "home":
                    TriggerPotionOfReturn(false);
                    return true;

                case "back":
                    ReturnToPortal();
                    return true;

                case "clear":
                    ClearPortal();
                    return true;

                default:
                    AnnounceInfo("Usage:");
                    AnnounceInfo("  /return        - Teleport home and open a return portal");
                    AnnounceInfo("  /return back   - Return through your active portal");
                    AnnounceInfo("  /return clear  - Remove your active return portal");
                    return true;
            }
        }

        private static void ReturnToPortal()
        {
            Player player = GetUsablePlayer();
            if (player == null)
                return;

            if (!player.PotionOfReturnOriginalUsePosition.HasValue)
            {
                AnnounceWarning("No active Potion of Return portal found.");
                return;
            }

            player.DoPotionOfReturnReturnToOriginalUsePosition();
            player.velocity = Vector2.Zero;
        }

        private static void ClearPortal()
        {
            Player player = GetLocalPlayer();
            if (player == null)
                return;

            player.PotionOfReturnOriginalUsePosition = null;
            player.PotionOfReturnHomePosition = null;
            AnnounceInfo("Cleared active return portal.");
        }
    }
}
