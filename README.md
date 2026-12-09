# TerrariaPatcherPlugins

My own QoL plugins for **TerrariaPatcher** (targeting Terraria `1.4.6.2` / `PluginLoader.XNA.dll`).

## Installation

Copy the `.cs` files from `Plugins/` into your Terraria plugins folder (for example `Terraria/Plugins/`or `Terraria/Plugins/VisxositysPluginSuite`).

---

## Plugins

### `AdjustableSummons.cs`
Adds configurable bonus minion and sentry slots (`0`-`100`, default `0`) and reports active summon usage.
- **Settings:** `ExtraMinions`, `ExtraTurrets`, `IncreaseMinionsKey`, `DecreaseMinionsKey`, `IncreaseTurretsKey`, `DecreaseTurretsKey` (all hotkeys default to `None`; hold `Control` for ±5, `Shift` for ±10).
- **Commands:** `/minionplus [n]`, `/minionminus [n]`, `/sentryplus [n]`, `/sentryminus [n]`, `/minioncount` (`/mc`, `/minionc`, `/mcount`).

### `BejeweledStaffRecipe.cs`
Makes the unobtainable **Bejeweled Staff** (`6171`) craftable, save-safe, and duplicable in Journey Mode. *(Requires restart to unload cleanly once registered.)*
- **Recipe:** All 7 gem staves (`Amethyst`, `Topaz`, `Sapphire`, `Emerald`, `Ruby`, `Diamond`, `Amber`) at a **Mythril** or **Orichalcum Anvil**.
- **Extras:** Clears `ItemID.Sets.Deprecated` for `BejeweledStaff` and registers it in `ContentSamples` / Journey Mode duplication.

### `DeathReturn.cs`
Gives Wormhole Potions a death-return use in singleplayer (and optionally multiplayer without breaking teammate map-click wormhole).
- **Usage:** Drink a Wormhole Potion, press `ReturnHotkey` (default `None`), or run `/deathback` (`/death`).
- **Settings:** `HotkeyRequiresPotion` (default `true`; checks inventory and open Void Bag, while the chat command never consumes a potion), `SingleplayerOnly` (default `false`), `ReturnHotkey`.

### `DropRateMultiplier.cs`
Multiplies NPC loot drops by running `NPCLoot()` multiple times (`1`-`100`, default `1`). *(Singleplayer only, since `NPCLoot()` runs on the server in multiplayer.)*
- **Settings:** `Factor`, `IncreaseKey` (default `P`), `DecreaseKey` (default `O`).

### `FindItemNearby.cs`
Searches nearby or world chests for items and prints closest-first coordinates and slot numbers. *(In multiplayer, Terraria only syncs chest contents after you open a chest.)*
- **Commands:** `/find <item>` (within `SearchRadius`), `/locate <item>` (all loaded chests). Wrap the query in quotes (`"..."`) for partial, multi-word, or prefix (`"warding"`) matching.
- **Settings:** `SearchRadius` (`1`-`500`, default `25` tiles), `MaxResults` (`1`-`100`, default `25`).

### `ItemMagnet.cs`
Provides toggleable passive Treasure Magnet, fast Calamity-style map-wide item pulling, and instant item teleportation.
- **Settings:** `PassiveMagnet` (default `false`), `MapWidePassive` (default `false`), `MagnetKey` (default `None`).
- **Command:** `/suckitems`: teleports all available dropped items in the world to you.

### `KeepDeprecatedItems.cs`
Prevents Terraria from deleting `ItemID.Sets.Deprecated` items from player and world saves, and registers valid entries for Journey Mode research/duplication. *(In multiplayer, vanilla servers still enforce `Deprecated` on dropped or chested items.)*
- **Commands:** `/deprecated list` (or `/depitems list`), `/deprecated <id or name>`.

### `MiningSetBonus.cs`
Ports Calamity's Mining armor set bonus for both the Classic Mining set and the Hardmode Prospector's set, with dynamic set-bonus tooltips.
- **Classic & Mixed Mining Sets:** Configurable 1-in-`BonusOreChance` (default `4` = 25%) bonus ore on ore breaks with `CooldownMin`-`CooldownMax` (`180`-`360` ticks), plus VeinMiner-compatible vein-size bonus (`VeinBonusBlocksPerOre`, default `10`).
- **Prospector's Set (full 3-piece):** Optional `UpgradedSetPerk` (better odds + half cooldown), `GrantSpelunker` (default `true`), `BonusPickSpeedPercent` (`0`-`50`, default `15`), and `BonusBlockReach` (`0`-`10`, default `2`).
- **Other Settings:** `SharedCooldown` (default `true`; toggle for independent random vs. vein-size cooldowns), `AntiCheatMode` (default `false`; inserts bonus ore directly into inventory).

### `MinionSentryCount.cs`
Standalone version of the active minion/sentry counter command (already included in `AdjustableSummons.cs`).
- **Command:** `/minioncount` (`/mc`, `/minionc`, `/mcount`).

> **Note:** `MinionSentryCount.cs` is a standalone version of the `/minioncount` command that is already built into `AdjustableSummons.cs`, so you don't need both installed at the same time.

### `PotionOfReturn.cs`
Triggers a Potion of Return teleport to your spawn point while leaving behind a functional return portal, with customizable particle effects.
- **Usage:** `ReturnHotkey` (default `None`) or `/return` (`/por`), `/return back`, `/return clear`.
- **Settings:** `HotkeyRequiresPotion` (default `true`; checks inventory and open Void Bag, while `/return` never consumes a potion), `ParticleType` (searchable `DustID` picker, default `JesterSparkleBlue`), `UseCustomColor` (default `true`), `ParticleColor` presets (`Cyan` default, `Random`, `Custom`, etc.), and `CustomRed`/`CustomGreen`/`CustomBlue` (`0`-`255`).

### `Teleport.cs`
Teleports to your cursor, fullscreen-map right-clicks (Pylon-safe, hold `LeftControl` to skip), and explored world locations, with selectable teleport styles.
- **Settings:** `TeleportKey` (default `F`), `TeleportStyle` (`PlayerTeleportStyle` enum, default `QueenSlimeHook`), `PylonStyle` (`PylonVariant` enum, default `SurfacePurity` when `TeleportStyle` is `TeleportationPylon`).
- **Commands:** `/teleport dungeon` (Old Man spawn), `/teleport spawn`, `/teleport bed`, `/teleport plantera`, `/teleport strangeplant`, `/teleport temple` (nearest explored `LihzahrdAltar`, falling back to `LihzahrdBrick`).
