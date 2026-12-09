using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    [PluginDescription("Displays your active minion and sentry counts in chat via /minioncount (or /mc, /minionc, /mcount).")]
    public class MinionSentryCount : PluginBase, IPluginChatCommand
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        private static readonly Color BabyBlue = new Color(137, 207, 240);

        public bool OnChatCommand(string command, string[] args)
        {
            string normalizedCommand = command.ToLower();
            if (normalizedCommand != "minioncount" && normalizedCommand != "mc" && normalizedCommand != "minionc" && normalizedCommand != "mcount")
                return false;

            AnnounceSummonCounts();
            return true;
        }

        private static void AnnounceSummonCounts()
        {
            if (Main.gameMenu || Main.player == null || Main.projectile == null)
                return;

            if (Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active)
                return;

            int minionCount = player.numMinions;
            int sentryCount = 0;
            int projLimit = Main.maxProjectiles < Main.projectile.Length ? Main.maxProjectiles : Main.projectile.Length;

            for (int i = 0; i < projLimit; i++)
            {
                Projectile proj = Main.projectile[i];
                if (proj == null || !proj.active || proj.owner != player.whoAmI)
                    continue;

                if (proj.sentry) sentryCount++;
            }

            Main.NewText(
                string.Format("Minions: {0} of {1} | Sentries: {2} of {3}",
                    minionCount, player.maxMinions, sentryCount, player.maxTurrets),
                BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }
    }
}
