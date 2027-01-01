# Inventory Auto Sorter

![Inventory Auto Sorter: loose loot moves into cases tagged Meds, Ammo, and Food and drink](docs/images/title.png)

Client mod for SPT 5.0 (BepInEx 6 plugin). You decide what each container collects, with ready-made presets, an in-game filter builder or `@` tags. One button then moves everything to its place.

## Install

Close the game and extract the zip into the SPT folder, the one with `EscapeFromTarkov.exe`. Nothing is needed on the server.

## Use

1. Right-click a container in the stash and choose Tag.
2. Pick a preset from the list on the left, or click "Build a filter...", and save the tag.
3. Press the green button next to the stash's sort button.

The blue button or F8 opens the filter builder. The [guide](docs/guide.md) explains what moves, all presets and filters, sharing, pin and lock, and settings.

## How it works

- `SortPlanner` decides where items belong. Locked containers are neither a source nor a destination. Items leave a container that does not want them, or for a better one.
- `SortProgress` decides what to try next: other containers, then the loose stash, then a second chance at the end.
- `OrganizeRun` carries out each step with the game's own quick move, one move at a time.
- The game refuses tags over 16 characters in `TagComponent.Set`. `TagLimit` switches that check off in memory at startup, only if the code looks exactly as expected. Otherwise the limit stays and the mod says so in the log.

## Layout

- `src/core/` - filters, presets and sort planning, without game code. Tests: `dotnet test tests/core`
- `src/client/` - the plugin. Build: `dotnet build src/client -c Release` (`-p:SptPath=...`, default `H:\SPT5`)
  - `Game/` reads the inventory and carries out moves, `Patches/` hooks, `UI/` buttons, preset list and filter builder
- `src/core/Data/categories.json` - English handbook category names of SPT 5.0, so that shared filters work in every language
- `docs/guide.md` - player guide
- `release/Inventory-Auto-Sorter-<version>.zip` - extract into the folder with `EscapeFromTarkov.exe`

## Changes

The [changelog](CHANGELOG.md) has the short version for players. Notes on each version:

- **0.6.1** - ammo categories with a "×" in their name, such as 9×19mm, work in tags, including tags that had already lost the sign. Not yet confirmed in the game.
- **0.6.0** - `max:1` in a tag, or "At most" in the filter builder, limits how many of the same item a container keeps. Items that a container cannot hold at all are no longer tried. New switch "Keep the same items together" gathers copies of an item from containers with the same filter into one. Playtested in the game before release.
- **0.5.0** - the F12 menu is easier to use: clearer names in a sensible order, a button that opens the filter builder and one that resets the settings. Keys can be combinations, such as Ctrl + F8, and choosing a new key in the menu no longer sets off the old one. Saved settings are kept. New: pin items you carry and any gear you wear from the right-click menu (a pinned rig, backpack or secure container keeps its contents); choose kinds of items to leave on you after a raid; sort the secure container too (off by default). Tagged cases inside a bigger case work properly: loose items in the bigger case go to them, and a bigger case with a tag of its own no longer takes items from the cases inside it. Before this version, items on the player could not be pinned, because the game only has pins for the stash. Playtested in the game (SPT 5.0.1) on 2026-12-30: 1814 items, 50 tagged containers, no errors.
- **0.4.0** - backpacks and rigs are unpacked: the ones you wear, the ones in your stash, and bags inside bags. "Unload rig" is now on for new installs. Backpacks and rigs can be tagged, and collect items while worn too. The result says how many items stayed in bags because no container collects them. Tags over 16 characters can also be typed by hand; before, only a preset could insert them, because the game sets the limit of the text box each time the tag window opens. Playtested in the game (SPT 5.0.1) without problems. Typing long tags by hand has not been confirmed in the game yet.
- **0.3.0** - items that don't match their container's filter are taken out, into another container or the loose stash. A mistake in a filter shows an alert that names the container; sorting goes on, and that container keeps its items. "Did not fit" no longer counts items that are already in a suitable container. Used in the game on 2026-12-28: 1068 items, 35 tagged containers, no errors. The typo alert has not been seen in the game yet.
- **0.2.2** - locked containers are left alone: nothing goes in or out. Not released on its own.
- **0.2.1** - tags over 16 characters can be saved. Confirmed in the game (SPT 5.0.0) on 2026-12-28.
- **0.2.0** - first version for SPT 5.0.

The tag style follows SPT-InventoryOrganizingFeatures; no code was taken from it.

## License

[MIT](LICENSE.md)
