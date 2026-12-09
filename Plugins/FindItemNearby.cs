using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    [PluginDescription("Searches nearby or world chests for items via /find and /locate (wrap query in quotes for partial/fuzzy search). " +
                       "Adjust SearchRadius and MaxResults within plugin settings.")]
    public class FindItemNearby : PluginBase, IPluginChatCommand
    {
        private struct SearchMatch
        {
            public string Name;
            public int Stack;
            public int Slot;
            public float Dx;
            public float Dy;
            public float DistanceSq;
            public int ChestTileX;
            public int ChestTileY;
        }

        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        [SettingRange(1, 500)]
        [SettingDescription("Tile radius around the player searched by /find.\n" +
                            "Default is 25 tiles in each direction.")]
        private static readonly Setting<int> SearchRadius = 25;

        [SettingRange(1, 100)]
        [SettingDescription("Maximum number of matching item stacks printed to chat per search.\n" +
                            "Closest matches are always shown first.")]
        private static readonly Setting<int> MaxResults = 25;

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private static void AnnounceResult(string message)
        {
            Main.NewText(message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceWarning(string message)
        {
            Main.NewText(message, DeepRed.R, DeepRed.G, DeepRed.B);
        }

        public bool OnChatCommand(string command, string[] args)
        {
            string normalizedCommand = command.ToLower();
            bool localSearch = normalizedCommand == "find";
            bool worldSearch = normalizedCommand == "locate";
            if (!localSearch && !worldSearch) return false;

            string rawInput = args.Length > 0 ? string.Join(" ", args).Trim() : string.Empty;
            if (rawInput.Length == 0)
            {
                AnnounceWarning("Usage: /" + normalizedCommand + " <item name> or \"" + "<partial>" + "\"");
                return true;
            }

            bool deepSearch = rawInput.Length >= 2 && rawInput[0] == '"' && rawInput[rawInput.Length - 1] == '"';
            string query = deepSearch
                ? rawInput.Substring(1, rawInput.Length - 2).Trim().ToLower()
                : NormalizeExact(rawInput);

            string normalizedDeepQuery = deepSearch ? NormalizeFuzzy(query) : string.Empty;
            if (query.Length == 0 || (deepSearch && normalizedDeepQuery.Length == 0))
            {
                AnnounceWarning("Usage: /" + normalizedCommand + " <item name> or \"" + "<partial>" + "\"");
                return true;
            }

            List<string> searchTokens = deepSearch ? BuildSearchTokens(query) : null;
            int radius = Math.Max(1, Math.Min(500, SearchRadius.Value));
            int maxResults = Math.Max(1, Math.Min(100, MaxResults.Value));

            if (Main.gameMenu || Main.chest == null || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return true;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active)
                return true;

            float playerTileX = player.Center.X / 16f;
            float playerTileY = player.Center.Y / 16f;
            List<SearchMatch> matches = new List<SearchMatch>();

            for (int i = 0; i < Main.maxChests && i < Main.chest.Length; i++)
            {
                Chest chest = Main.chest[i];
                if (chest == null || chest.item == null) continue;

                int chestTileX = chest.x;
                int chestTileY = chest.y + 1;
                float dx = chestTileX - playerTileX;
                float dy = chestTileY - playerTileY;

                if (localSearch && (Math.Abs(dx) > radius || Math.Abs(dy) > radius))
                    continue;

                float distSq = (dx * dx) + (dy * dy);
                int itemCount = Math.Min(chest.maxItems, chest.item.Length);

                for (int j = 0; j < itemCount; j++)
                {
                    Item item = chest.item[j];
                    if (item == null || item.stack <= 0 || string.IsNullOrEmpty(item.Name)) continue;

                    string affixName = item.AffixName();
                    string displayName = string.IsNullOrEmpty(affixName) ? item.Name : affixName;

                    if (!IsMatch(item.Name, displayName, query, normalizedDeepQuery, searchTokens, deepSearch))
                        continue;

                    matches.Add(new SearchMatch
                    {
                        Name = displayName,
                        Stack = item.stack,
                        Slot = j + 1,
                        Dx = dx,
                        Dy = dy,
                        DistanceSq = distSq,
                        ChestTileX = chestTileX,
                        ChestTileY = chestTileY
                    });
                }
            }

            if (matches.Count == 0)
            {
                AnnounceWarning("No matching items found in chests.");
                return true;
            }

            matches.Sort(CompareMatchesByDistance);

            int shown = Math.Min(maxResults, matches.Count);
            for (int i = 0; i < shown; i++)
            {
                SearchMatch match = matches[i];
                string location = localSearch
                    ? FormatLocalLocation(match.Dx, match.Dy, match.Slot)
                    : FormatWorldLocation(match.ChestTileX, match.ChestTileY, match.Slot);
                AnnounceResult(string.Format("Found {0} x{1} {2}", match.Name, match.Stack, location));
            }

            if (matches.Count > shown)
            {
                AnnounceWarning(string.Format("Showing closest {0} of {1} matches (adjust MaxResults in settings).", shown, matches.Count));
            }

            return true;
        }

        private static int CompareMatchesByDistance(SearchMatch a, SearchMatch b)
        {
            int distCompare = a.DistanceSq.CompareTo(b.DistanceSq);
            if (distCompare != 0) return distCompare;
            return a.Slot.CompareTo(b.Slot);
        }

        private static bool IsMatch(string baseName, string affixName, string query, string normalizedDeepQuery, List<string> searchTokens, bool deepSearch)
        {
            if (!deepSearch)
                return NormalizeExact(baseName) == query;

            string lowerName = affixName.ToLower();
            if (lowerName.Contains(query))
                return true;

            string normalizedName = NormalizeFuzzy(lowerName);
            if (normalizedName.Contains(normalizedDeepQuery))
                return true;

            if (searchTokens != null && searchTokens.Count > 1)
            {
                for (int i = 0; i < searchTokens.Count; i++)
                {
                    if (!normalizedName.Contains(searchTokens[i]))
                        return false;
                }
                return true;
            }

            return false;
        }

        private static string NormalizeExact(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Trim().ToLower().Replace("'", "");
        }

        private static List<string> BuildSearchTokens(string query)
        {
            string[] parts = query.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> tokens = new List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                string token = NormalizeFuzzy(parts[i]);
                if (token.Length > 0)
                    tokens.Add(token);
            }
            return tokens;
        }

        private static string NormalizeFuzzy(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetterOrDigit(c))
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        private static string FormatLocalLocation(float dx, float dy, int slot)
        {
            int xTiles = (int)Math.Floor(Math.Abs(dx));
            int yTiles = (int)Math.Floor(Math.Abs(dy));
            string xDir = dx > 0 ? "right" : "left";
            string yDir = dy > 0 ? "below" : "above";
            return string.Format("({0} tiles {1}, {2} tiles {3}, slot {4})", xTiles, xDir, yTiles, yDir, slot);
        }

        private static string FormatWorldLocation(int chestTileX, int chestTileY, int slot)
        {
            int worldCenterX = Main.maxTilesX / 2;
            int feetEastWest = (chestTileX - worldCenterX) * 2;
            string ewDir = feetEastWest > 0 ? "east" : "west";
            int depthFeet = (int)((chestTileY - Main.worldSurface) * 2);
            string depthDir = depthFeet > 0 ? "below" : "above";
            return string.Format("({0} feet {1}, {2} feet {3}, slot {4})", Math.Abs(feetEastWest), ewDir, Math.Abs(depthFeet), depthDir, slot);
        }
    }
}
