using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    [PluginDescription("Multiplies NPC drop rates. Adjust Factor within plugin settings or with hotkeys.")]
    public class DropRateMultiplier : PluginBase, IPluginNPCLoot
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingRange(1, 100)]
        [SettingDescription("The multiplier applied to NPC drops. 1 is normal, 2 is double, etc.\n" +
                            "Terraria's dropped item limit is 400 so do be mindful when setting this value.")]
        private static readonly Setting<int> Factor = 1;

        private static readonly HotkeySetting IncreaseKey = new Hotkey { Key = Keys.P, Action = IncreaseFactor };

        private static readonly HotkeySetting DecreaseKey = new Hotkey { Key = Keys.O, Action = DecreaseFactor };

        private bool recursionFlag = false;

        public DropRateMultiplier() : base(toggleKey: Keys.None)
        {
        }

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private static void AnnounceFactor(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceLimit(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }

        private static void IncreaseFactor()
        {
            if (Main.gameMenu) return;
            if (Factor.Value < 100)
            {
                Factor.Value++;
                AnnounceFactor("Drop Rate multiplier increased to " + Factor.Value);
            }
            else
            {
                AnnounceLimit("Drop Rate multiplier is already at maximum [100]");
            }
        }

        private static void DecreaseFactor()
        {
            if (Main.gameMenu) return;
            if (Factor.Value > 1)
            {
                Factor.Value--;
                AnnounceFactor("Drop Rate multiplier decreased to " + Factor.Value);
            }
            else
            {
                AnnounceLimit("Drop Rate multiplier is already at minimum [1]");
            }
        }

        public bool OnNPCLoot(NPC npc)
        {
            int factor = Math.Min(100, Math.Max(1, Factor.Value));
            if (factor <= 1 || recursionFlag) return false;

            recursionFlag = true;
            try
            {
                for (int i = 0; i < factor; i++)
                    npc.NPCLoot();
            }
            finally
            {
                recursionFlag = false;
            }

            return true;
        }
    }
}
