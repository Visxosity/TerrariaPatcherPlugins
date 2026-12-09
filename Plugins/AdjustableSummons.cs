using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    [PluginDescription("Adds bonus minion and sentry slots and reports active summon counts. Adjust ExtraMinions and ExtraTurrets " +
                       "via settings, hotkeys, or chat (/minionplus, /minionminus, /sentryplus, /sentryminus, /minioncount).")]
    public class AdjustableSummons : PluginBase, IPluginPlayerUpdateArmorSets, IPluginChatCommand, IPluginUpdate
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingRange(0, 100)]
        [SettingDescription("The number of extra minion slots added to the player.\n" +
                            "Adjust from 0 to 100 in settings, with hotkeys, or via /minionplus and /minionminus.")]
        private static readonly Setting<int> ExtraMinions = 0;

        [SettingRange(0, 100)]
        [SettingDescription("The number of extra sentry slots added to the player.\n" +
                            "Adjust from 0 to 100 in settings, with hotkeys, or via /sentryplus and /sentryminus.")]
        private static readonly Setting<int> ExtraTurrets = 0;

        [SettingDescription("Increases ExtraMinions by 1 (hold Control for +5, Shift for +10).")]
        private static readonly HotkeySetting IncreaseMinionsKey = new Hotkey { Key = Keys.None, Action = IncreaseMinions };

        [SettingDescription("Decreases ExtraMinions by 1 (hold Control for -5, Shift for -10).")]
        private static readonly HotkeySetting DecreaseMinionsKey = new Hotkey { Key = Keys.None, Action = DecreaseMinions };

        [SettingDescription("Increases ExtraTurrets by 1 (hold Control for +5, Shift for +10).")]
        private static readonly HotkeySetting IncreaseTurretsKey = new Hotkey { Key = Keys.None, Action = IncreaseTurrets };

        [SettingDescription("Decreases ExtraTurrets by 1 (hold Control for -5, Shift for -10).")]
        private static readonly HotkeySetting DecreaseTurretsKey = new Hotkey { Key = Keys.None, Action = DecreaseTurrets };

        public AdjustableSummons() : base(toggleKey: Keys.None)
        {
        }

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private static void AnnounceChange(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceLimit(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }

        private static void IncreaseMinions()
        {
            AdjustSetting(ExtraMinions, "Extra Minions", true, 1, 100);
        }

        private static void DecreaseMinions()
        {
            AdjustSetting(ExtraMinions, "Extra Minions", false, 1, 100);
        }

        private static void IncreaseTurrets()
        {
            AdjustSetting(ExtraTurrets, "Extra Sentries", true, 1, 100);
        }

        private static void DecreaseTurrets()
        {
            AdjustSetting(ExtraTurrets, "Extra Sentries", false, 1, 100);
        }

        public void OnUpdate()
        {
            if (Main.gameMenu || Main.instance == null || !Main.instance.IsActive || Main.drawingPlayerChat || Main.editSign || Main.editChest) return;

            CheckModifiedHotkey(IncreaseMinionsKey, ExtraMinions, "Extra Minions", true);
            CheckModifiedHotkey(DecreaseMinionsKey, ExtraMinions, "Extra Minions", false);
            CheckModifiedHotkey(IncreaseTurretsKey, ExtraTurrets, "Extra Sentries", true);
            CheckModifiedHotkey(DecreaseTurretsKey, ExtraTurrets, "Extra Sentries", false);
        }

        private static void CheckModifiedHotkey(HotkeySetting setting, Setting<int> target, string label, bool increase)
        {
            Hotkey hk = setting.Value;
            if (hk == null || hk.Key == Keys.None) return;
            if (!Main.keyState.IsKeyDown(hk.Key) || Main.oldKeyState.IsKeyDown(hk.Key)) return;

            bool ctrl = Main.keyState.IsKeyDown(Keys.LeftControl) || Main.keyState.IsKeyDown(Keys.RightControl);
            bool shift = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
            bool alt = Main.keyState.IsKeyDown(Keys.LeftAlt) || Main.keyState.IsKeyDown(Keys.RightAlt);

            // Let PluginLoader handle the base binding when no extra modifier is held.
            if (alt != hk.Alt || (ctrl == hk.Control && shift == hk.Shift)) return;

            if (shift && !hk.Shift)
            {
                AdjustSetting(target, label, increase, 10, 100);
            }
            else if (ctrl && !hk.Control)
            {
                AdjustSetting(target, label, increase, 5, 100);
            }
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            player.maxMinions += Math.Max(0, Math.Min(100, ExtraMinions.Value));
            player.maxTurrets += Math.Max(0, Math.Min(100, ExtraTurrets.Value));
        }

        public bool OnChatCommand(string command, string[] args)
        {
            string normalizedCommand = command.ToLower();
            if (normalizedCommand == "minioncount" || normalizedCommand == "mc" || normalizedCommand == "minionc" || normalizedCommand == "mcount")
            {
                AnnounceSummonCounts();
                return true;
            }

            if (HandleAdjust(ExtraMinions, "Extra Minions", "minionplus", "minionminus", normalizedCommand, args, 100))
                return true;

            if (HandleAdjust(ExtraTurrets, "Extra Sentries", "sentryplus", "sentryminus", normalizedCommand, args, 100))
                return true;

            return false;
        }

        private static void AnnounceSummonCounts()
        {
            if (Main.gameMenu || Main.player == null || Main.projectile == null) return;
            if (Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length) return;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active) return;

            int minionCount = player.numMinions;
            int sentryCount = 0;
            int projLimit = Main.maxProjectiles < Main.projectile.Length ? Main.maxProjectiles : Main.projectile.Length;

            for (int i = 0; i < projLimit; i++)
            {
                Projectile proj = Main.projectile[i];
                if (proj == null || !proj.active || proj.owner != player.whoAmI) continue;

                if (proj.sentry) sentryCount++;
            }

            AnnounceChange(string.Format(
                "Minions: {0} of {1} | Sentries: {2} of {3}",
                minionCount, player.maxMinions, sentryCount, player.maxTurrets));
        }

        private static bool HandleAdjust(Setting<int> setting, string label, string plusCmd, string minusCmd, string command, string[] args, int max)
        {
            bool isPlus = command == plusCmd;
            bool isMinus = command == minusCmd;
            if (!isPlus && !isMinus)
                return false;

            int amount = 1;
            if (args != null && args.Length > 0)
            {
                int parsed;
                if (!int.TryParse(args[0], out parsed) || parsed <= 0)
                {
                    AnnounceLimit("Amount must be a positive whole number.");
                    return true;
                }
                amount = parsed;
            }

            AdjustSetting(setting, label, isPlus, amount, max);
            return true;
        }

        private static void AdjustSetting(Setting<int> setting, string label, bool increase, int amount, int max)
        {
            if (increase)
            {
                if (setting.Value < max)
                {
                    setting.Value = Math.Min(max, setting.Value + amount);
                    AnnounceChange(label + " increased to " + setting.Value);
                }
                else
                {
                    AnnounceLimit(label + " is already at maximum [" + max + "]");
                }
            }
            else
            {
                if (setting.Value > 0)
                {
                    setting.Value = Math.Max(0, setting.Value - amount);
                    AnnounceChange(label + " decreased to " + setting.Value);
                }
                else
                {
                    AnnounceLimit(label + " is already at minimum [0]");
                }
            }
        }
    }
}
