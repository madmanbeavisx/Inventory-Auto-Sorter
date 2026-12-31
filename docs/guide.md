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
| Your secure container | No, can be switched on |
| Backpacks and rigs in your stash, and bags inside bags | Yes, can be switched off |
| Inside a case without a sorting tag | Only if a tagged container lies in it |
| Inside a locked container | No |

### Backpacks and rigs

Without a sorting tag, a backpack or rig is unpacked: everything in it that a container collects goes there. The rest stays in the bag, and the message says how many items that were. Their names are in the log.

**To keep a bag packed:** if you are wearing it, right-click it and choose Pin. If it lies in your stash, lock it. To keep only a few items in a bag, pin those.

**You can tag backpacks and rigs like a case.** With a sorting tag, a bag collects what its filter says, also while you wear it. A rig tagged for ammo and meds is filled at every sort, and items that don't match are taken out. The Tag button isn't there during a raid.

If you play with Fika, bag tags are not sent to other players, so they don't need this mod.

### What stays on you

After a raid you can keep part of what you carry. There are several ways, and you can combine them:

- **Pin a single item.** Right-click it in your rig, pockets, backpack or secure container, or in a case inside those, and choose **Pin**. Only that item stays; everything around it is still sorted. It stays until you unpin it, also after later raids.
- **Pin what you wear.** Right-click any gear you are wearing, such as your helmet, armor, weapon, rig or backpack, and choose **Pin**. Pinning a rig, backpack or secure container also keeps everything in it. Other worn gear is never sorted, pinned or not; there the pin is only a mark. A pin has no effect while the gear lies in your stash, and counts again when you put it back on.
- **Leave kinds of items on you.** Press F12 and choose them under "Leave on me": meds, ammo, magazines, grenades, food and drink, keys, money, or everything that was not found in raid. You can add a filter of your own. This covers your rig, pockets and secure container. Your backpack is still emptied, unless you switch on "Also leave these in my backpack".
- **Switch off a place** under "Sort items from" in the F12 menu.

Your secure container is not sorted unless you switch it on.

If your own filter has a mistake, you get a message and everything in those places stays on you until you fix it.

The game itself only has pins for the stash. Pins on items you carry are remembered by this mod on your PC, in `BepInEx/config/InventoryAutoSorter/pinned.json`. A pin belongs to that one item, so a new medkit of the same kind is not pinned. For that, use "Leave on me".

### What happens inside tagged containers

- **An item that doesn't match the filter is taken out.** It goes to another container that collects it. If there is none, or it's full, the item goes to the loose space in your stash.
- **An item that matches moves only to a better container.** If your ammo case collects all ammo and you tag a second case for 5.45x39 only, the next sort moves the 5.45 rounds to the second case.

So check a container before you tag it: whatever doesn't fit the filter will come out. To keep a single item in there, pin it. To keep everything, lock the container.

Items are taken out first, which makes room for the ones that belong there. If your stash is full too, the item stays where it is.

A container whose filter has a mistake keeps all its items. The same goes for quest, hideout and wishlist filters when the game hasn't loaded that information yet.

### Cases inside a bigger case

You can keep tagged cases, such as an ammo case, a plate case and a meds case, inside a bigger one, such as a THICC item case. They are filled wherever they are, also several layers deep.

| The bigger case | What happens |
|---|---|
| Has no tag | Its loose items go to the tagged containers that collect them. Everything else stays in it. |
| Has a sorting tag | The cases inside it are filled first. It takes what matches its own filter and doesn't fit in them. |
| Is locked | Nothing moves in it or in the cases inside it. |

If you want the bigger case to be filled first, give it a fill order, such as `#:1`.

The bigger case itself stays where it is, and so do the tagged cases inside it. A case in which nothing is tagged stays closed.

### What always stays

These always stay where they are:

- pinned and locked items
- quest items
- containers with a sorting tag
- bags and cases that hold a tagged or locked container
- loose items that no container collects

### When several containers want the same item

1. Containers with a fill order go first, lowest number first (`#:1`, `#:2`).
2. Then the container with the narrowest filter. A name beats a caliber, and a small category beats a large one. A case inside another one always goes before the case around it.
3. If that one is full or can't hold the item, the next one is tried.

Large items are placed before small ones.

### Keeping the same items together

If you have several containers with the same filter, such as three junk boxes for barter items, copies of one item can end up spread over all of them. To prevent that, press F12 and switch on **Keep the same items together** under "Sorting rules".

- Each item gets one container: the one that already holds the most of it, if all copies can fit there.
- Other items move to one of the other containers to make room. If the containers are full, some one-cell items go to the loose space in your stash for a moment, so keep a few cells free there.
- If all copies don't fit in one container, they go into as few as possible.
- Pinned items stay, and the other copies come to them. Locked containers and fill order work as usual.
- Containers are treated as equal when they have the same filter and the same fill order. Items with a limit, such as `max:1`, are not gathered.

The first sort can move many items, and there is no undo. The mod doesn't rearrange the inside of a container, so in nearly full ones some copies can stay apart because the free cells have the wrong shape. Sorting again, or using the game's own sort button on the container first, can help.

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
| `max:1` | At most this many of the same item, see [Limits](#limits) |
| `#:1` | Fill order of the container |

### Limits

`max:1` keeps one of each item in the container, `max:2` keeps two of each, and so on. In the filter builder it's **At most**, on the **More** tab.

- Extra ones that are already inside are taken out. They go to another container that collects them, or to the loose space in your stash.
- Pinned items stay first of all, then items found in raid. An item that is already inside is not swapped for a better one.
- A stack counts as one item. Weapons of the same model count as the same item, whatever parts they have.
- The limit belongs to its rule. `@o Meds|max:3; @o Barter|max:1;` keeps three of each medical item and one of each barter item. If an item passes several rules, the highest limit counts.
- A limit in a preset works too. A limit written next to the preset, as in `p:Meds|max:2`, replaces it.

**One of each in a Streamer item case:** use `@o all|max:1|#:1;`. The case itself only allows its own collectibles, so `all` is enough. `#:1` fills it before your barter containers; without it, those take the items first.

### Category names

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
| One of each collectible in a Streamer item case | `@o all\|max:1\|#:1;` |
| Two of every key | `@o Keys\|max:2;` |
| A junk box for the rest | `@o all;` |

## Pin and lock

In your stash, these use the game's own pin and lock. For items you carry, see [What stays on you](#what-stays-on-you). You can set them with the buttons beside the tag window, or type them in the tag:

| Tag | Effect |
|---|---|
| `@sl` | **Pinned.** The item stays where it is. A pinned container still collects and gives up items. |
| `@ml` | **Locked.** The item stays where it is. If it is a container, nothing goes in or out, including the containers inside it. |

A container that you lock from the game's own menu is left alone too. If you locked it with `@ml`, unlock it by removing `@ml` from the tag.

## Settings

Press **F12** in the game and open Inventory Auto Sorter.

| Setting | Default | What it does |
|---|---|---|
| **Actions** | | |
| Open filter builder | | Closes this menu and opens the filter builder. Your stash must be open. |
| Reset these settings to default | | Resets everything in this table. Your tags and presets stay. |
| **Keys** | | |
| Sort now | Not set | Does the same as the green button |
| Open filter builder | F8 | Does the same as the blue button |
| **Leave on me** | | |
| Meds, Ammo, Magazines, Grenades, Food and drink, Keys, Money | Off | These stay in your rig, pockets and secure container |
| Not found in raid | Off | Only loot is sorted; what you brought stays |
| Items matching my own filter | Empty | The same text as in a tag, without `@o`, such as `p:Meds; n:salewa` |
| Also leave these in my backpack | Off | Your backpack follows the choices above too |
| **Sort items from** | | |
| My backpack | On | The backpack you are wearing |
| My rig | On | The rig you are wearing |
| My pockets | On | |
| My secure container | Off | |
| Backpacks and rigs in my stash | On | Includes bags inside bags |
| **Sorting rules** | | |
| Keep the same items together | Off | See [Keeping the same items together](#keeping-the-same-items-together) |

To change a key, click it and press the new key or a combination, such as Ctrl + F8. The keys work while your stash is open.

Your own presets are in `BepInEx/config/InventoryAutoSorter/presets.json`. Back that file up if you reinstall.

## Troubleshooting

**"… did not fit"**
The containers that collect the item were full or had no free space in its shape.

**"… not moved: a container already has enough of them"**
The filter has a limit such as `max:1`, and no other container collects the item.

**"… left in bags: no open container collects them"**
None of your tagged containers matches these items, or the ones that do are locked. `BepInEx/LogOutput.log` lists the items. Tag a container for them.

**My rig is not unloaded**
Versions before 0.4.0 had this switched off, and your settings file keeps that. Press F12 and switch on "My rig".

**An item doesn't move**
Check that the container can hold it: a medicine case refuses food, whatever its tag says. Check that it isn't pinned or locked, and that it isn't inside a container without a tag. Then open the filter builder and see whether the item is in the list of matches.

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
