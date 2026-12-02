using System;
using PluginLoader;
using Terraria;

namespace VisxositysPluginSuite
{
    public class FindItemNearby : MarshalByRefObject, IPluginChatCommand
    {
        public bool OnChatCommand(string command, string[] args)
        {
            // Normalize the command to lowercase once for case-insensitive checking.
            string normalizedCommand = command.ToLower();

            // Check if the command is one we should handle.
            if ((normalizedCommand == "find" || normalizedCommand == "finddeep" || normalizedCommand == "locate" || normalizedCommand == "locatedeep") && args.Length > 0)
            {
                string search = string.Join(" ", args).ToLower();
                int found = 0;
                Player player = Main.player[Main.myPlayer];

                // Determine the search parameters based on the normalized command.
                bool deepSearch = normalizedCommand.Contains("deep");
                bool localSearch = normalizedCommand.StartsWith("find");

                for (int i = 0; i < Main.maxChests; i++)
                {
                    Chest chest = Main.chest[i];
                    if (chest == null) continue;

                    int chestTileX = chest.x;
                    int chestTileY = chest.y + 1;

                    // If it's a local search, check the distance and skip if it's too far.
                    if (localSearch)
                    {
                        float dx = chestTileX - (player.Center.X / 16f);
                        float dy = chestTileY - (player.Center.Y / 16f);
                        if (Math.Abs(dx) > 25 || Math.Abs(dy) > 25)
                            continue;
                    }

                    for (int j = 0; j < Chest.maxItems; j++)
                    {
                        Item item = chest.item[j];
                        if (item != null && item.stack > 0)
                        {
                            string itemName = item.Name.ToLower();
                            bool match = deepSearch ? itemName.Contains(search) : itemName == search;

                            if (match)
                            {
                                string locationString;
                                // Build the location string based on whether it was a local or global search.
                                if (localSearch)
                                {
                                    float dx = chestTileX - (player.Center.X / 16f);
                                    float dy = chestTileY - (player.Center.Y / 16f);
                                    int xTiles = (int)Math.Floor(Math.Abs(dx));
                                    int yTiles = (int)Math.Floor(Math.Abs(dy));
                                    string xDir = dx > 0 ? "right" : "left";
                                    string yDir = dy > 0 ? "below" : "above";
                                    locationString = string.Format("({0} tiles {1}, {2} tiles {3}, slot {4})", xTiles, xDir, yTiles, yDir, j + 1);
                                }
                                else
                                {
                                    int worldCenterX = Main.maxTilesX / 2;
                                    int feetEastWest = (chestTileX - worldCenterX) * 2;
                                    string ewDir = feetEastWest > 0 ? "east" : "west";
                                    int depthFeet = (int)((chestTileY - Main.worldSurface) * 2);
                                    string depthDir = depthFeet > 0 ? "below" : "above";
                                    locationString = string.Format("({0} feet {1}, {2} feet {3}, slot {4})", Math.Abs(feetEastWest), ewDir, Math.Abs(depthFeet), depthDir, j + 1);
                                }
                                
                                // Print the final formatted message.
                                Main.NewText(string.Format("Found {0} x{1} {2}", item.Name, item.stack, locationString), 255, 255, 0);
                                found++;
                            }
                        }
                    }
                }

                if (found == 0)
                    Main.NewText("No matching items found in chests.", 255, 100, 100);

                return true; // We handled the command.
            }
            return false; // This was not our command.
        }
    }
}