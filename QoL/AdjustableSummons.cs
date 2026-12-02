using System;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    public class AdjustableSummons : MarshalByRefObject, IPluginPlayerUpdateArmorSets, IPluginChatCommand
    {
        private int minions, turrets;

        public AdjustableSummons()
        {
            if (!int.TryParse(IniAPI.ReadIni("AdjustableSummons", "ExtraMinions", "0", writeIt: true), out minions)) minions = 0;
            if (!int.TryParse(IniAPI.ReadIni("AdjustableSummons", "ExtraTurrets", "0", writeIt: true), out turrets)) turrets = 0;
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                player.maxMinions += minions;
                player.maxTurrets += turrets;
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (HandleAdjust(ref minions, "minionplus", "minionminus", "ExtraMinions", command, args, 100))
            {
                Main.NewText("Extra Minions: " + minions, 255, 235, 150);
                return true;
            }
            if (HandleAdjust(ref turrets, "sentryplus", "sentryminus", "ExtraTurrets", command, args, 100))
            {
                Main.NewText("Extra Sentries: " + turrets, 255, 235, 150);
                return true;
            }
            return false;
        }

        private bool HandleAdjust(ref int value, string plusCmd, string minusCmd, string iniKey, string command, string[] args, int max)
        {
            int amount = 1;
            if (args.Length > 0 && int.TryParse(args[0], out int parsed))
                amount = parsed;

            if (command == plusCmd)
            {
                value = Math.Min(value + amount, max);
                IniAPI.WriteIni("AdjustableSummons", iniKey, value.ToString());
                return true;
            }
            if (command == minusCmd)
            {
                value = Math.Max(value - amount, 0);
                IniAPI.WriteIni("AdjustableSummons", iniKey, value.ToString());
                return true;
            }
            return false;
        }
    }
}