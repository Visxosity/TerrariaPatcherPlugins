using System;
using System.Linq;
using PluginLoader;
using Terraria;

namespace MrBlueSLPlugins
{
    public class Bind : MarshalByRefObject, IPluginChatCommand
    {
        public bool OnChatCommand(string command, string[] args)
        {
            // Add "listallbinds" to the list of recognized commands
            if (command != "bind" && command != "unbind" && command != "listbinds" && command != "listallbinds") return false;
            
            if ((command == "bind" && (args.Length <= 1 || args[0] == "help")) ||
                (command == "unbind" && (args.Length <= 0 || args[0] == "help")) ||
                (command == "listbinds" && args.Length > 0 && args[0] == "help") ||
                (command == "listallbinds" && args.Length > 0 && args[0] == "help"))
            {
                Main.NewText("Usage:");
                Main.NewText("  /bind modifiers,hotkey command");
                Main.NewText("  /unbind modifiers,hotkey");
                Main.NewText("  /listbinds (shows command-based binds)");
                Main.NewText("  /listallbinds (shows all registered binds)");
                Main.NewText("Example:");
                Main.NewText("  /bind Control,T /time dusk");
                return true;
            }
            
            if (command == "bind")
                BindHotkey(args[0], string.Join(" ", args.Skip(1)));
            else if (command == "unbind")
                UnbindHotkey(args[0]);
            else if (command == "listbinds")
            {
                Main.NewText("Command-Based Hotkeys:", 255, 255, 0);
                foreach (var hotkey in Loader.GetHotkeys().Where(hotkey => !string.IsNullOrEmpty(hotkey.Tag)))
                    Main.NewText(hotkey.ToString());
            }
            // --- New Command Logic ---
            else if (command == "listallbinds")
            {
                Main.NewText("All Registered Hotkeys:", 255, 255, 0); // Yellow title
                foreach (var hotkey in Loader.GetHotkeys())
                {
                    // Check if the hotkey has a command tag.
                    if (!string.IsNullOrEmpty(hotkey.Tag))
                    {
                        // If it does, print it normally.
                        Main.NewText(hotkey.ToString(), 200, 200, 200);
                    }
                    else
                    {
                        // If not, it's a code-based hotkey. Build a string for it manually.
                        string hotkeyString = "";
                        if (hotkey.Control) hotkeyString += "Control,";
                        if (hotkey.Shift) hotkeyString += "Shift,";
                        if (hotkey.Alt) hotkeyString += "Alt,";
                        hotkeyString += hotkey.Key;
                        
                        Main.NewText(hotkeyString + " (from plugin code)", 180, 180, 220); // A different color for clarity
                    }
                }
            }
            return true;
        }

        private void BindHotkey(string hotkey, string cmd)
        {
            var key = Loader.ParseHotkey(hotkey);

            if (string.IsNullOrEmpty(cmd) || !cmd.StartsWith("/") || key == null)
                Main.NewText("Invalid hotkey binding");
            else
            {
                IniAPI.WriteIni("HotkeyBinds", hotkey, cmd);
                Loader.RegisterHotkey(cmd, key);
                Main.NewText(hotkey + " set to " + cmd);
            }
        }

        private void UnbindHotkey(string hotkey)
        {
            var key = Loader.ParseHotkey(hotkey);

            if (key == null)
                Main.NewText("Invalid hotkey binding");
            else
            {
                IniAPI.WriteIni("HotkeyBinds", hotkey, null);
                Loader.UnregisterHotkey(key);
                Main.NewText("Unbound " + hotkey);
            }
        }
    }
}