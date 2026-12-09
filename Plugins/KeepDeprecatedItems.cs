using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace VisxositysPluginSuite
{
    [PluginDescription("Prevents Terraria from deleting ItemID.Sets.Deprecated items from player and world saves.\n" +
                       "Also adds /deprecated list and /deprecated <id|name> to inspect or spawn them.")]
    public class KeepDeprecatedItems : PluginBase, IPluginInitialize, IPluginChatCommand
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return false; }
        }

        private const string CacheKey = "VisxositysPluginSuite.KeepDeprecatedItems.OriginalIds";

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private int[] originalDeprecatedIds;

        public KeepDeprecatedItems()
        {
            EnabledChanged += ApplyDeprecatedFlags;
        }

        public void OnInitialize()
        {
            ApplyDeprecatedFlags();
        }

        private void CacheOriginalDeprecatedIds()
        {
            if (originalDeprecatedIds != null)
                return;

            int[] cached = AppDomain.CurrentDomain.GetData(CacheKey) as int[];
            if (cached != null)
            {
                originalDeprecatedIds = cached;
                return;
            }

            if (ItemID.Sets.Deprecated == null)
                return;

            List<int> found = new List<int>();
            for (int i = 0; i < ItemID.Sets.Deprecated.Length; i++)
            {
                if (ItemID.Sets.Deprecated[i])
                    found.Add(i);
            }

            originalDeprecatedIds = found.ToArray();
            AppDomain.CurrentDomain.SetData(CacheKey, originalDeprecatedIds);
        }

        private void ApplyDeprecatedFlags()
        {
            CacheOriginalDeprecatedIds();
            if (originalDeprecatedIds == null || ItemID.Sets.Deprecated == null)
                return;

            bool flagValue = !Enabled;
            for (int i = 0; i < originalDeprecatedIds.Length; i++)
            {
                int id = originalDeprecatedIds[i];
                if (id >= 0 && id < ItemID.Sets.Deprecated.Length)
                    ItemID.Sets.Deprecated[id] = flagValue;
            }

            RefreshCreativeCatalog();
        }

        private void RefreshCreativeCatalog()
        {
            if (!Enabled || originalDeprecatedIds == null)
                return;

            if (ContentSamples.ItemsByType == null || ContentSamples.ItemsByType.Count == 0)
                return;

            try
            {
                Dictionary<int, int> sacrificeMap =
                    (CreativeItemSacrificesCatalog.Instance != null)
                        ? CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId
                        : null;

                for (int i = 0; i < originalDeprecatedIds.Length; i++)
                {
                    int id = originalDeprecatedIds[i];

                    Item sample;
                    if (!ContentSamples.ItemsByType.TryGetValue(id, out sample) || sample == null || sample.type <= 0)
                    {
                        sample = new Item();
                        sample.SetDefaults(id);
                        if (sample.type <= 0)
                            continue;
                        ContentSamples.ItemsByType[id] = sample;
                    }

                    if (ContentSamples.ItemCreativeSortingId != null &&
                        !ContentSamples.CreativeHelper.ShouldRemoveFromList(sample))
                    {
                        ContentSamples.ItemCreativeSortingId[id] =
                            new ContentSamples.CreativeHelper.ItemGroupAndOrderInGroup(sample);
                    }

                    if (sacrificeMap != null && !sacrificeMap.ContainsKey(id))
                        sacrificeMap[id] = 1;
                }
            }
            catch
            {
                // Never let creative catalog registration break plugin load or UI.
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            string normalized = command.ToLower();
            if (normalized != "deprecated" && normalized != "depitems")
                return false;

            ApplyDeprecatedFlags();

            if (args == null || args.Length == 0)
            {
                AnnounceInfo("Usage: /deprecated list  |  /deprecated <id or name>");
                return true;
            }

            string query = string.Join(" ", args).Trim();
            if (query.Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                ListDeprecatedItems();
                return true;
            }

            if (!Enabled)
            {
                AnnounceWarning("KeepDeprecatedItems is currently disabled; enable it before spawning deprecated items.");
                return true;
            }

            if (Main.gameMenu || Main.player == null || Main.myPlayer < 0 || Main.myPlayer >= Main.player.Length)
                return true;

            Player player = Main.player[Main.myPlayer];
            if (player == null || !player.active)
                return true;

            int matchedId;
            if (!TryResolveDeprecatedId(query, out matchedId))
            {
                AnnounceWarning("No deprecated item matched \"" + query + "\". Try /deprecated list.");
                return true;
            }

            SpawnItemForPlayer(player, matchedId);
            return true;
        }

        private void ListDeprecatedItems()
        {
            if (originalDeprecatedIds == null || originalDeprecatedIds.Length == 0)
            {
                AnnounceWarning("No ItemID.Sets.Deprecated entries found.");
                return;
            }

            AnnounceInfo("Deprecated items (" + originalDeprecatedIds.Length + "):");
            List<string> chunk = new List<string>();
            for (int i = 0; i < originalDeprecatedIds.Length; i++)
            {
                int id = originalDeprecatedIds[i];
                chunk.Add(id + " (" + GetBestName(id) + ")");
                if (chunk.Count >= 5 || i == originalDeprecatedIds.Length - 1)
                {
                    AnnounceInfo("  " + string.Join(", ", chunk.ToArray()));
                    chunk.Clear();
                }
            }
        }

        private bool TryResolveDeprecatedId(string query, out int matchedId)
        {
            matchedId = 0;
            if (originalDeprecatedIds == null || originalDeprecatedIds.Length == 0)
                return false;

            int parsedId;
            if (int.TryParse(query, out parsedId))
            {
                for (int i = 0; i < originalDeprecatedIds.Length; i++)
                {
                    if (originalDeprecatedIds[i] == parsedId)
                    {
                        matchedId = parsedId;
                        return true;
                    }
                }
                return false;
            }

            string lower = query.ToLowerInvariant();
            int partialMatch = 0;

            for (int i = 0; i < originalDeprecatedIds.Length; i++)
            {
                int id = originalDeprecatedIds[i];
                string internalName = GetInternalName(id);
                string displayName = GetDisplayName(id);

                if (internalName.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                    displayName.Equals(query, StringComparison.OrdinalIgnoreCase))
                {
                    matchedId = id;
                    return true;
                }

                if (partialMatch == 0 &&
                    (internalName.ToLowerInvariant().Contains(lower) ||
                     displayName.ToLowerInvariant().Contains(lower)))
                {
                    partialMatch = id;
                }
            }

            if (partialMatch > 0)
            {
                matchedId = partialMatch;
                return true;
            }

            return false;
        }

        private static void SpawnItemForPlayer(Player player, int itemId)
        {
            Item item = new Item();
            item.SetDefaults(itemId);
            if (item.type <= 0)
            {
                AnnounceWarning("Item " + itemId + " has no valid SetDefaults entry.");
                return;
            }

            item.stack = 1;
            Item leftover = player.GetItem(item, GetItemSettings.PickupItemFromWorld);
            if (leftover != null && leftover.stack > 0)
            {
                Item.NewItem(
                    new EntitySource_Parent(player),
                    player.Center,
                    itemId,
                    leftover.stack);
            }

            AnnounceInfo("Spawned " + GetBestName(itemId) + " (ID " + itemId + ").");
        }

        private static string GetInternalName(int id)
        {
            string name = ItemID.Search.ContainsId(id) ? ItemID.Search.GetName(id) : null;
            return string.IsNullOrEmpty(name) ? ("Item" + id) : name;
        }

        private static string GetDisplayName(int id)
        {
            string name = Lang.GetItemNameValue(id);
            return name ?? string.Empty;
        }

        private static string GetBestName(int id)
        {
            string display = GetDisplayName(id);
            string internalName = GetInternalName(id);
            if (!string.IsNullOrEmpty(display) && !display.Equals(internalName, StringComparison.OrdinalIgnoreCase))
                return display + " / " + internalName;
            return internalName;
        }

        private static void AnnounceInfo(string message)
        {
            if (Main.netMode == 2)
                return;
            Main.NewText("[KeepDeprecatedItems] " + message, BabyBlue.R, BabyBlue.G, BabyBlue.B);
        }

        private static void AnnounceWarning(string message)
        {
            if (Main.netMode == 2)
                return;
            Main.NewText("[KeepDeprecatedItems] " + message, DeepRed.R, DeepRed.G, DeepRed.B);
        }
    }
}
