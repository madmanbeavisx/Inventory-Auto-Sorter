using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using InventoryAutoSorter.Config;
using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;
using InventoryAutoSorter.Core.Sorting;

namespace InventoryAutoSorter.Game;

/// <summary>
/// What is in the stash right now: the containers that collect items, and the items that may move.
/// Items inside containers without a sorting tag are left alone.
/// </summary>
internal sealed class InventoryScan
{
    public Dictionary<string, Item> Items { get; } = [];
    public Dictionary<string, CompoundItem> Containers { get; } = [];
    public List<SortItem> Sortable { get; } = [];
    public List<SortTarget> Targets { get; } = [];
    /// <summary>Mistakes in tags. They do not stop the sort.</summary>
    public List<TagProblem> TagProblems { get; } = [];
    public GameFacts Facts { get; }
    public CompoundItem Stash { get; }

    public InventoryScan(InventoryController controller, SorterSettings settings, PresetLibrary presets)
    {
        Facts = new GameFacts(ItemUiContext.Instance);
        var compiler = Facts.CompilerFor(presets);
        var inventory = controller.Inventory;
        Stash = inventory.Stash;

        FindTargets(inventory.Stash, compiler, false);

        Collect(inventory.Stash, null);
        foreach (var (id, container) in Containers) Collect(container, id);
        if (settings.FromBackpack.Value) Collect(Worn(inventory, EquipmentSlot.Backpack), null);
        if (settings.FromPockets.Value) Collect(Worn(inventory, EquipmentSlot.Pockets), null);
        if (settings.FromRig.Value) Collect(Worn(inventory, EquipmentSlot.TacticalVest), null);
    }

    static CompoundItem Worn(Inventory inventory, EquipmentSlot slot) =>
        inventory.Equipment?.GetSlot(slot)?.ContainedItem?.TryCast<CompoundItem>();

    /// <summary>A lock on a container also covers the containers inside it.</summary>
    void FindTargets(CompoundItem parent, FilterCompiler compiler, bool parentLocked)
    {
        foreach (var item in parent.DirectItems())
        {
            if (item.TryCast<CompoundItem>() is not { Grids.Length: > 0 } container) continue;
            var tag = ContainerTag.Parse(container.Tag()?.Name);
            bool locked = parentLocked || IsLocked(container);
            if (tag.IsOrganizer)
            {
                var filter = compiler.Compile(tag.Filter);
                string name = LocalizationExtensions.LocalizedName(container) ?? "";
                TagProblems.AddRange(filter.Errors.Select(e => new TagProblem(name, container.Tag().Name, e)));
                Targets.Add(new SortTarget(container.Id, filter, tag.Filter.Order, locked));
                Containers[container.Id] = container;
            }
            FindTargets(container, compiler, locked);
        }
    }

    static bool IsLocked(Item item) =>
        item.PinLockState == EItemPinLockState.Locked || ContainerTag.Parse(item.Tag()?.Name).MoveLocked;

    void Collect(CompoundItem source, string containerId)
    {
        // Tagged containers carry their lock in the plan; this is for the bag, pockets and rig being worn.
        if (source == null || (containerId == null && IsLocked(source))) return;
        foreach (var item in source.DirectItems())
        {
            Items[item.Id] = item;
            Sortable.Add(new SortItem(item.Id, Facts.Describe(item), containerId, MustStay(item), GameFacts.Cells(item)));
        }
    }

    bool MustStay(Item item) => item.PinLockState != EItemPinLockState.Free || item.QuestItem
        || ContainerTag.Parse(item.Tag()?.Name).SortLocked || HoldsTarget(item);

    /// <summary>A bag that holds a sorting or locked container stays, or the container would move along with it.</summary>
    bool HoldsTarget(Item item) => item.TryCast<CompoundItem>() is { } container
        && container.DirectItems().Any(i => Containers.ContainsKey(i.Id) || (IsLocked(i) && i.TryCast<CompoundItem>() is { Grids.Length: > 0 }) || HoldsTarget(i));
}
