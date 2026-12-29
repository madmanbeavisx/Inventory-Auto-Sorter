using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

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

    public static TagComponent Tag(this Item item)
    {
        var components = item.Components;
        if (components == null) return null;
        for (int i = 0; i < components.Count; i++)
            if (components[i].TryCast<TagComponent>() is { } tag) return tag;
        return null;
    }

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
