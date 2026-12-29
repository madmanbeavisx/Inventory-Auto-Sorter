# Inventory Auto Sorter guide

You tag a container with what it should collect. The green button then moves matching items into it.

- [First sort](#first-sort)
- [What moves and what stays](#what-moves-and-what-stays)
- [Presets](#presets)
- [Filter builder](#filter-builder)
- [Writing tags by hand](#writing-tags-by-hand)
- [Examples](#examples)
- [Pin and lock](#pin-and-lock)
- [Settings](#settings)
- [Troubleshooting](#troubleshooting)

## First sort

1. Open your stash, right-click a container and choose **Tag**.
2. Click a preset in the list on the left, such as **Meds**, and save the tag.
3. Press the **green button** next to the stash's sort button.

A message says how many items moved, how many were taken out to your stash and how many did not fit. There is no undo, so try it with one or two containers first.

## What moves and what stays

The mod looks for items in these places:

| Place | Sorted? |
|---|---|
| Loose in your stash | Yes |
| Inside a container with a sorting tag | Yes |
| Your backpack, rig and pockets | Yes, can be switched off |
| Backpacks and rigs in your stash, and bags inside bags | Yes, can be switched off |
| Inside a case without a sorting tag | No |
| Inside a locked container | No |

### Backpacks and rigs

Without a sorting tag, a backpack or rig is unpacked: everything in it that a container collects goes there. The rest stays in the bag, and the message says how many items that were. Their names are in the log.

**To keep a bag packed**, such as a rig that is ready for your next raid, lock it. To keep only a few items in it, pin those.

**You can tag backpacks and rigs like a case.** With a sorting tag, a bag collects what its filter says, also while you wear it. A rig tagged for ammo and meds is filled at every sort, and items that don't match are taken out. The Tag button isn't there during a raid.

If you play with Fika, bag tags are not sent to other players, so they don't need this mod.

### What happens inside tagged containers

- **An item that doesn't match the filter is taken out.** It goes to another container that collects it. If there is none, or it's full, the item goes to the loose space in your stash.
- **An item that matches moves only to a better container.** If your ammo case collects all ammo and you tag a second case for 5.45x39 only, the next sort moves the 5.45 rounds to the second case.

So check a container before you tag it: whatever doesn't fit the filter will come out. To keep a single item in there, pin it. To keep everything, lock the container.

Items are taken out first, which makes room for the ones that belong there. If your stash is full too, the item stays where it is.

A container whose filter has a mistake keeps all its items. The same goes for quest, hideout and wishlist filters when the game hasn't loaded that information yet.

### What always stays

These always stay where they are:

- pinned and locked items
- quest items
- containers with a sorting tag
- bags that hold a tagged or locked container
- loose items that no container collects

### When several containers want the same item

1. Containers with a fill order go first, lowest number first (`#:1`, `#:2`).
2. Then the container with the narrowest filter. A name beats a caliber, and a small category beats a large one.
3. If that one is full or can't hold the item, the next one is tried.

Large items are placed before small ones.

## Presets

| Preset | Collects |
|---|---|
| Meds | All medical items |
| Stims | Injectors |
| Ammo | Rounds and ammo packs |
| Food and drink | All provisions |
| Weapons | Weapons, without grenades |
| Grenades | Throwables |
| Magazines | Magazines |
| Weapon parts | Weapon parts and mods, without magazines |
| Armor | Body armor, armored rigs and armor plates |
| Gear | Gear, without cases and secure containers |
| Keys | Keys and keycards |
| Info items | Info items |
| Barter | All barter items |
| Valuable barter | Barter items worth more than 20,000 ₽ per slot |
| Cheap barter | Barter items worth less than 8,000 ₽ per slot |
| Quest items | Items for quests you have started |
| Hideout items | Items for the next level of each hideout area |
| Wishlist | Items on your wishlist |
| Found in raid | Items with the found in raid mark |
| Money | Money |
| Everything else | Anything that no narrower container takes |

A container remembers the preset's name. If you change a preset, every container that uses it follows.

You can save your own version of a built-in preset under the same name. Delete yours to get the original back.

## Filter builder

Open it with the **blue button** or **F8** while your stash is open, or with **Build a filter...** next to the tag window.

- **Left:** all presets. Yours have a `*`.
- **Middle:** the choices, in four tabs: Categories, Ammo, Names and More. Click once for wanted (`+`), twice for excluded (`-`) and a third time to clear.
- **Right:** the finished filter, any mistakes in it, and which of your own items match.

**Save preset** keeps the filter. **Use on this container** puts it in the tag you were editing; you still save the tag yourself.

### Rules

Within one rule, choices of the same kind are alternatives and different kinds must all match. "Meds, Food, found in raid" means: meds or food, and found in raid.

Use **+ or...** to add another rule. An item only needs to pass one of them.

### Sharing

**Copy to share** puts the filter on the clipboard as one line:

```
Raid snacks = Provisions|value<15000
```

Someone else copies that line and clicks **Paste shared filter**. Category names are always written in English, so shared filters work in every game language. If the filter uses one of your own presets, share that one too.

## Writing tags by hand

You can also type a filter in the tag window. It starts with `@o` and ends with `;`, and `|` separates the parts:

```
@o Medication|Provisions;
```

Other text in the tag, such as a name for the case, is left alone.

| Part | Matches |
|---|---|
| `Medication` | A handbook category and everything below it |
| `Mechanical keys>Factory` | A category whose name is used more than once |
| `cal:5.45x39` | Loose rounds and ammo packs of a caliber, not weapons or magazines |
| `n:bolts` | Items with this in their name |
| `fir`, `not-fir` | Found in raid, or not |
| `quest` | Needed for a quest you have started |
| `hideout` | Needed for the next level of a hideout area |
| `wishlist` | On your wishlist |
| `value>20k`, `value<5000` | Handbook price per slot, not the flea market price |
| `p:Meds` | A preset |
| `all` | Everything |
| `!` before a part | Not this |
| `#:1` | Fill order of the container |

Category names are the ones from the in-game handbook. Common short names work too: Meds, Stims, Barter, Mags, Mods, Guns, Rigs, Helmets, Plates, Scopes, Cases and Keycards.

Several `@o` tags on one container are alternatives. A tag can have up to 500 characters.

## Examples

| I want | Tag |
|---|---|
| A case for 5.45 and 5.56 rounds | `@o cal:5.45x39\|cal:5.56x45;` |
| Meds, but no stims | `@o Meds\|!Stims;` |
| Barter items worth keeping, except graphics cards | `@o Barter\|value>20k\|!n:graphics card;` |
| Only found in raid items for quests | `@o quest\|fir;` |
| Everything I need for quests or the hideout | `@o quest\|hideout;` |
| Bolts and screws from any category | `@o n:bolts\|n:screw;` |
| Food, plus any item on my wishlist | `@o Provisions; @o wishlist;` |
| Fill this ammo case before the others | `@o Ammo\|#:1;` |
| A junk box for the rest | `@o all;` |

## Pin and lock

These use the game's own pin and lock. You can set them with the buttons beside the tag window, or type them in the tag:

| Tag | Effect |
|---|---|
| `@sl` | **Pinned.** The item stays where it is. A pinned container still collects and gives up items. |
| `@ml` | **Locked.** The item stays where it is. If it is a container, nothing goes in or out, including the containers inside it. |

A container that you lock from the game's own menu is left alone too. If you locked it with `@ml`, unlock it by removing `@ml` from the tag.

## Settings

Press **F12** in the game and open Inventory Auto Sorter.

| Setting | Default |
|---|---|
| Unload backpack | On |
| Unload pockets | On |
| Unload rig | On |
| Unpack bags in stash | On |
| Organize key | None |
| Filter builder key | F8 |

Your own presets are in `BepInEx/config/InventoryAutoSorter/presets.json`. Back that file up if you reinstall.

## Troubleshooting

**"… did not fit"**
The containers that collect the item were full, had no free space in its shape, or don't allow that kind of item. A medicine case refuses food, whatever its tag says.

**"… left in bags: no open container collects them"**
None of your tagged containers matches these items, or the ones that do are locked. `BepInEx/LogOutput.log` lists the items. Tag a container for them.

**My rig is not unloaded**
Versions before 0.4.0 had this switched off, and your settings file keeps that. Press F12 and switch on "Unload rig".

**An item doesn't move**
Check that it isn't pinned or locked, and that it isn't inside a container without a tag. Then open the filter builder and see whether the item is in the list of matches.

**"There is no category called …"**
The tag has a typo. The message names the container. Sorting still runs for all your other containers; a rule with a mistake matches nothing, and that container keeps its items until you fix it. Pick the category in the filter builder instead.

**An item was taken out of its container**
It doesn't match the container's filter. Open the filter in the filter builder to see what matches. Quest and hideout containers let go of items you no longer need. Items from other mods that have no handbook category can only be matched by name.

**"The game has not loaded what … needs yet"**
A quest, hideout or wishlist filter could not be checked. Nothing leaves those containers. Try again later in the session.

**A quest item is not recognised**
Only started quests count, and some quests only take found in raid items.

**The tag was not saved because it is too long**
The game only allows 16 characters. The mod switches that limit off when the game starts. If a game update changes that part, the limit is back until the mod is updated. Presets with a name of up to 10 characters still work.

**Reporting a problem**
Include the tag, the item and `BepInEx/LogOutput.log`.
