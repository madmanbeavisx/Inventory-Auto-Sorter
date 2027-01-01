# Changelog

## 0.6.1 (2027-01-01)

**Fixed**
- Ammo categories with a "×" in their name, such as 9×19mm, work in tags. The sign got lost when the tag was saved, so sorting said "There is no category called "919mm"". Tags saved that way work again without changes. You can type them with a plain x: `@o 9x19mm;`

## 0.6.0 (2026-12-31)

**New**
- **Limit how many of the same item a container keeps.** Add `max:1` to a tag for one of each, or set "At most" in the filter builder under More. Extra ones are taken out, and go to another container that collects them or to your stash. For a Streamer item case: `@o all|max:1|#:1;`
- **Keep the same items together** (F12, off by default): when several containers have the same filter, such as three junk boxes for barter items, all copies of an item go into one of them if they fit. Other items change containers to make room.

**Changed**
- Items that a container can't hold at all, such as food in a medicine case, are no longer tried and no longer counted as "did not fit".
- The result says how many items were not moved because a container already has enough of them.

Your saved settings, tags and presets are kept.

## 0.5.0 (2026-12-30)

**New**
- **Pin items on your character.** Right-click an item in your rig, pockets, backpack or secure container and choose Pin. It stays there when you sort.
- **Pin the gear you wear.** A pinned rig, backpack or secure container keeps everything in it.
- **Leave on me** (F12): keep meds, ammo, magazines, grenades, food and drink, keys, money, or everything not found in raid on you after a raid. You can also use a filter of your own.
- **Secure container:** can be sorted too. Off by default.
- **Easier F12 menu:** clearer names, a button that opens the filter builder and one that resets the settings. Keys can be combinations, such as Ctrl + F8.

**Changed**
- Loose items in an untagged case now move to tagged containers if a tagged case lies inside it. Lock the case if you want it left alone.
- Tagged cases inside a bigger case are filled before the bigger one, unless the bigger one has a fill order.

**Fixed**
- A bigger case with a tag no longer takes items out of the tagged cases inside it.
- Choosing a new key in the F12 menu no longer sets off the old one.

**Correction to 0.4.0:** its notes said you can lock a bag you wear or pin items in it. The game only allows that in the stash. With 0.5.0 you can pin them.

Your saved settings, tags and presets are kept.

## 0.4.0 (2026-12-29)

**New**
- Backpacks and rigs are unpacked when you sort: the ones you wear, the ones in your stash, and bags inside bags.
- Backpacks and rigs can be tagged, and collect items while you wear them too.
- The result says how many items stayed in bags because no container collects them.
- New setting "Unpack bags in stash", on by default.

**Changed**
- "Unload rig" is on for new installs.

**Fixed**
- Tags longer than 16 characters can be typed by hand. Before, only presets could insert them.

## 0.3.0 (2026-12-28)

**New**
- Items that don't match their container's filter are taken out, into another container or the loose space in your stash.
- A mistake in a filter shows a message that names the container. Sorting goes on, and that container keeps its items.

**Changed**
- Locked containers are left alone: nothing goes in or out.

**Fixed**
- "Did not fit" no longer counts items that are already in a suitable container.
- Tags longer than 16 characters can be saved.

## 0.2.0

- First version for SPT 5.0. Versions before 0.3.0 were not published.
