using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using InventoryAutoSorter.Core.Sorting;

namespace InventoryAutoSorter.Game;

/// <summary>Helpers for objects that live in the game's native runtime.</summary>
internal static class NativeObjects
{
    /// <summary>
    /// True when the object really is a <typeparamref name="T"/>. Needed in patches: the game's compiler
    /// merges methods with identical code, so a patch can also see other types' calls.
    /// </summary>
    public static bool IsReally<T>(this Il2CppObjectBase o) where T : Il2CppObjectBase =>
        o != null && o.Pointer != System.IntPtr.Zero && IL2CPP.il2cpp_class_is_assignable_from(
            Il2CppClassPointerStore<T>.NativeClassPtr, IL2CPP.il2cpp_object_get_class(o.Pointer));

    /// <summary>A backpack or a rig.</summary>
    public static bool IsBag(this Item item) => item.IsReally<Backpack>() || item.IsReally<Vest>();

    /// <summary>True for everything the player wears or carries, at any depth.</summary>
    public static bool IsCarried(this Item item) => item.Above().TakeWhile(i => !i.IsReally<Stash>()).Any(i => i.IsReally<InventoryEquipment>());

    /// <summary>Everything the item lies in, nearest first.</summary>
    public static IEnumerable<Item> Above(this Item item) => Ancestry.Of(item, ParentOf, i => i.Id);

    /// <summary>True for gear in one of the player's equipment slots, such as a helmet, a weapon or a rig.</summary>
    public static bool IsWorn(this Item item) => ParentOf(item).IsReally<InventoryEquipment>();

    /// <summary>Gear the player wears, or an item lying in something they carry. Parts of a weapon or armor are neither.</summary>
    public static bool CanBePinnedOnPlayer(this Item item) => item?.CurrentAddress != null
        && (item.IsWorn() || (item.CurrentAddress.TryCast<GridItemAddress>() != null && item.IsCarried()));

    /// <summary>Null for the topmost item, which the game gives as its own parent.</summary>
    static Item ParentOf(Item item) => item.CurrentAddress is { } address && !address.IsReally<OwnerItself>() ? address.Container?.ParentItem : null;

    public static TagComponent Tag(this Item item)
    {
        var components = item.Components;
        if (components == null) return null;
        for (int i = 0; i < components.Count; i++)
            if (components[i].TryCast<TagComponent>() is { } tag) return tag;
        return null;
    }

    /// <summary>The size of all grids together.</summary>
    public static int GridCells(this CompoundItem container) => container.Grids.Sum(g => g.GridWidth * g.GridHeight);

    /// <summary>
    /// Whether the container is made for this kind of item. A medicine case refuses food, for example.
    /// Says nothing about free space.
    /// </summary>
    public static bool Allows(this CompoundItem container, Item item) =>
        container.Grids.Any(g => ItemFilterExtension.CheckItemFilter(g.Filters, item));

    /// <summary>Items lying directly in the container's grids, in reading order.</summary>
    public static IEnumerable<Item> DirectItems(this CompoundItem container)
    {
        if (container?.Grids == null) yield break;
        foreach (var grid in container.Grids)
        {
            var placed = new List<(Item Item, int X, int Y)>();
            var items = grid.ItemCollection.ItemsList;
            for (int i = 0; i < items.Count; i++)
            {
                var at = grid.ItemCollection.GetLocation(items[i]);
                placed.Add((items[i], at.x, at.y));
            }
            foreach (var p in placed.OrderBy(p => p.Y).ThenBy(p => p.X)) yield return p.Item;
        }
    }
}
