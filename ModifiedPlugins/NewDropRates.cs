using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace BlahPlugins
{
    [PluginDescription("Multiplies NPC drop rates or boosts rare drop chances. Adjust Factor and Rare mode " +
                       "via plugin settings or hotkeys.")]
    public class DropRates : PluginBase, IPluginNPCLoot
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingRange(1, 100)]
        [SettingDescription("Multiplier applied to NPC drops (1 to 100).")]
        private static readonly Setting<int> Factor = 1;

        [SettingDescription("When true, boosts specific rare drops instead of duplicating all NPC loot.")]
        private static readonly Setting<bool> Rare = false;

        private static readonly HotkeySetting IncreaseKey = new Hotkey
        {
            Key = Keys.P,
            Action = IncreaseFactor
        };

        private static readonly HotkeySetting DecreaseKey = new Hotkey
        {
            Key = Keys.O,
            Action = DecreaseFactor
        };

        private static readonly HotkeySetting RareToggleKey = new Hotkey
        {
            Key = Keys.RightControl,
            Action = ToggleRareMode
        };

        private bool recursionFlag = false;

        public DropRates() : base(toggleKey: Keys.None)
        {
        }

        private static void IncreaseFactor()
        {
            if (Factor.Value < 100)
            {
                Factor.Value++;
                Color yellow = new Color(255, 235, 150);
                Main.NewText("Drop Rates multiplied by " + Factor.Value, yellow.R, yellow.G, yellow.B);
            }
        }

        private static void DecreaseFactor()
        {
            if (Factor.Value > 1)
            {
                Factor.Value--;
                Color yellow = new Color(255, 235, 150);
                Main.NewText("Drop Rates multiplied by " + Factor.Value, yellow.R, yellow.G, yellow.B);
            }
        }

        private static void ToggleRareMode()
        {
            Rare.Value = !Rare.Value;
            Color yellow = new Color(255, 235, 150);
            Main.NewText("Rare Drops Only " + (Rare.Value ? "On" : "Off"), yellow.R, yellow.G, yellow.B);
        }

        private static void SpawnLoot(NPC npc, int itemId, int prefix)
        {
            Item.NewItem(npc.GetItemSource_Loot(), (int)npc.position.X, (int)npc.position.Y, npc.width, npc.height, itemId, 1, false, prefix);
        }

        public bool OnNPCLoot(NPC npc)
        {
            int factor = Math.Min(100, Math.Max(1, Factor.Value));

            if (!Rare.Value)
            {
                if (recursionFlag) return false; // flag is set, avoid recursion

                recursionFlag = true;
                for (int i = 0; i < factor; i++)
                    npc.NPCLoot();
                recursionFlag = false;

                return true;
            }
            else
            {
                if (factor > 1)
                {
                    int hundred = Math.Max(1, 100 / factor);
                    int oneFifty = Math.Max(1, 150 / factor);
                    int oneSeventyFive = Math.Max(1, 175 / factor);
                    int twoHundred = Math.Max(1, 200 / factor);
                    int twoFifty = Math.Max(1, 250 / factor);
                    int threeHundred = Math.Max(1, 300 / factor);
                    int fourHundred = Math.Max(1, 400 / factor);
                    int fiveHundred = Math.Max(1, 500 / factor);
                    int thousand = Math.Max(1, 1000 / factor);
                    int twoThousand = Math.Max(1, 2000 / factor);
                    int twentyFiveHundred = Math.Max(1, 2500 / factor);
                    int fourThousand = Math.Max(1, 4000 / factor);
                    int eightThousand = Math.Max(1, 8000 / factor);

                    if (Main.hardMode && npc.value > 0)
                    {
                        if (Main.rand.Next(twentyFiveHundred) == 0 && Main.player[(int)Player.FindClosest(npc.position, npc.width, npc.height)].ZoneJungle)
                        {
                            SpawnLoot(npc, ItemID.JungleKey, 0);
                        }
                        if (Main.rand.Next(twentyFiveHundred) == 0 && Main.player[(int)Player.FindClosest(npc.position, npc.width, npc.height)].ZoneCorrupt)
                        {
                            SpawnLoot(npc, ItemID.CorruptionKey, 0);
                        }
                        if (Main.rand.Next(twentyFiveHundred) == 0 && Main.player[(int)Player.FindClosest(npc.position, npc.width, npc.height)].ZoneCrimson)
                        {
                            SpawnLoot(npc, ItemID.CrimsonKey, 0);
                        }
                        if (Main.rand.Next(twentyFiveHundred) == 0 && Main.player[(int)Player.FindClosest(npc.position, npc.width, npc.height)].ZoneHallow)
                        {
                            SpawnLoot(npc, ItemID.HallowedKey, 0);
                        }
                        if (Main.rand.Next(twentyFiveHundred) == 0 && Main.player[(int)Player.FindClosest(npc.position, npc.width, npc.height)].ZoneSnow)
                        {
                            SpawnLoot(npc, ItemID.FrozenKey, 0);
                        }
                    }
                    if (npc.type >= 212 && npc.type <= 215)
                    {
                        if (Main.rand.Next(eightThousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.CoinGun, -1);
                        }
                        if (Main.rand.Next(fourThousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.LuckyCoin, -1);
                        }
                        if (Main.rand.Next(twoThousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.DiscountCard, -1);
                        }
                        if (Main.rand.Next(twoThousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.PirateStaff, -1);
                        }
                        if (Main.rand.Next(thousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.GoldRing, -1);
                        }
                    }
                    if (npc.type == 216)
                    {
                        if (Main.rand.Next(twoThousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.CoinGun, -1);
                        }
                        if (Main.rand.Next(thousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.LuckyCoin, -1);
                        }
                        if (Main.rand.Next(fiveHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.DiscountCard, -1);
                        }
                        if (Main.rand.Next(fiveHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.PirateStaff, -1);
                        }
                        if (Main.rand.Next(twoFifty) == 0)
                        {
                            SpawnLoot(npc, ItemID.GoldRing, -1);
                        }
                    }
                    if (npc.type == 110 && Main.rand.Next(twoHundred) == 0)
                    {
                        SpawnLoot(npc, ItemID.Marrow, -1);
                    }
                    if (npc.type == 154 && Main.rand.Next(hundred) == 0)
                    {
                        SpawnLoot(npc, ItemID.FrozenTurtleShell, -1);
                    }
                    if (npc.type == 198 || npc.type == 199 || npc.type == 226)
                    {
                        if (Main.rand.Next(thousand) == 0)
                        {
                            SpawnLoot(npc, ItemID.LizardEgg, 0);
                        }
                    }
                    if (npc.type == 120 && Main.rand.Next(fiveHundred) == 0)
                    {
                        SpawnLoot(npc, ItemID.RodofDiscord, 0);
                    }
                    if (npc.type == 49 && Main.rand.Next(twoFifty) == 0)
                    {
                        SpawnLoot(npc, ItemID.ChainKnife, -1);
                    }
                    if (npc.type == 185 && Main.rand.Next(oneFifty) == 0)
                    {
                        SpawnLoot(npc, ItemID.SnowballLauncher, 0);
                    }
                    if (npc.type >= 269 && npc.type <= 280)
                    {
                        if (Main.rand.Next(fourHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.WispinaBottle, 0);
                        }
                        else if (Main.rand.Next(threeHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.MagnetSphere, -1);
                        }
                        else if (Main.rand.Next(twoHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.Keybrand, -1);
                        }
                    }
                    if (Main.bloodMoon && Main.hardMode && Main.rand.Next(thousand) == 0 && npc.value > 0f)
                    {
                        SpawnLoot(npc, ItemID.KOCannon, -1);
                    }
                    if (npc.type == 21 || npc.type == 201 || npc.type == 202 || npc.type == 203 || npc.type == 322 || npc.type == 323 || npc.type == 324 || (npc.type >= 449 && npc.type <= 452))
                    {
                        if (Main.rand.Next(fiveHundred) == 0)
                        {
                            SpawnLoot(npc, ItemID.Skull, 0);
                        }
                    }
                    else if (npc.type == 6)
                    {
                        if (Main.rand.Next(oneSeventyFive) == 0)
                        {
                            int num34 = Main.rand.Next(3);
                            if (num34 == 0)
                            {
                                SpawnLoot(npc, ItemID.AncientShadowHelmet, 0);
                            }
                            else if (num34 == 1)
                            {
                                SpawnLoot(npc, ItemID.AncientShadowScalemail, 0);
                            }
                            else
                            {
                                SpawnLoot(npc, ItemID.AncientShadowGreaves, 0);
                            }
                        }
                    }
                }
                return false;
            }
        }
    }
}