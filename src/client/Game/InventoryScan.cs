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
/// Bags are unpacked. Items inside other containers without a sorting tag are left alone.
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

        FindTargets(inventory.Stash.DirectItems(), compiler, false);
        CompoundItem backpack = Worn(inventory, EquipmentSlot.Backpack), rig = Worn(inventory, EquipmentSlot.TacticalVest);
        FindTargets(new[] { backpack, rig }.Where(b => b != null), compiler, false);

        Collect(inventory.Stash, null);
        foreach (var (id, container) in Containers) Collect(container, id);
        if (settings.FromStashBags.Value)
        {
            UnpackBagsIn(inventory.Stash);
            foreach (var target in Targets.Where(t => !t.Locked)) UnpackBagsIn(Containers[target.Id]);
        }
        if (settings.FromBackpack.Value) UnpackWorn(backpack);
        if (settings.FromPockets.Value) UnpackWorn(Worn(inventory, EquipmentSlot.Pockets));
        if (settings.FromRig.Value) UnpackWorn(rig);
    }

    static CompoundItem Worn(Inventory inventory, EquipmentSlot slot) =>
        inventory.Equipment?.GetSlot(slot)?.ContainedItem?.TryCast<CompoundItem>();

    void UnpackWorn(CompoundItem worn)
    {
        // With a sorting tag it is a container like any other.
        if (worn == null || IsLocked(worn) || Containers.ContainsKey(worn.Id)) return;
        Collect(worn, null, true);
        UnpackBagsIn(worn);
    }

    void UnpackBagsIn(CompoundItem place)
    {
        foreach (var bag in BagSearch.Within<Item>(place, i => i.TryCast<CompoundItem>().DirectItems(), IsOpenBag))
            Collect(bag.Cast<CompoundItem>(), null, true);
    }

    /// <summary>A bag with a sorting tag is a container like any other, so it is not unpacked here.</summary>
    bool IsOpenBag(Item item) => item.IsBag() && !IsLocked(item) && !Containers.ContainsKey(item.Id);

    /// <summary>A lock on a container also covers the containers inside it.</summary>
    void FindTargets(IEnumerable<Item> items, FilterCompiler compiler, bool parentLocked)
    {
        foreach (var item in items)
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
            FindTargets(container.DirectItems(), compiler, locked);
        }
    }

    static bool IsLocked(Item item) =>
        item.PinLockState == EItemPinLockState.Locked || ContainerTag.Parse(item.Tag()?.Name).MoveLocked;

    void Collect(CompoundItem source, string containerId, bool isBag = false)
    {
        foreach (var item in source.DirectItems())
        {
            Items[item.Id] = item;
            Sortable.Add(new SortItem(item.Id, Facts.Describe(item), containerId, MustStay(item), GameFacts.Cells(item), isBag));
        }
    }

    bool MustStay(Item item) => item.PinLockState != EItemPinLockState.Free || item.QuestItem
        || ContainerTag.Parse(item.Tag()?.Name).SortLocked || HoldsTarget(item);

    /// <summary>A bag that holds a sorting or locked container stays, or the container would move along with it.</summary>
    bool HoldsTarget(Item item) => item.TryCast<CompoundItem>() is { } container
        && container.DirectItems().Any(i => Containers.ContainsKey(i.Id) || (IsLocked(i) && i.TryCast<CompoundItem>() is { Grids.Length: > 0 }) || HoldsTarget(i));
}
