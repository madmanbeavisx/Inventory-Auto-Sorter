using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using InventoryAutoSorter.Config;
using InventoryAutoSorter.Core.Carry;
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
    readonly LeaveRules _leave;
    readonly CompoundItem _backpack;

    public InventoryScan(InventoryController controller, SorterSettings settings, PresetLibrary presets)
    {
        Facts = new GameFacts(ItemUiContext.Instance);
        var compiler = Facts.CompilerFor(presets);
        var inventory = controller.Inventory;
        Stash = inventory.Stash;

        _leave = new LeaveRules(compiler, settings.LeaveFilters, settings.LeaveInBackpack.Value);
        TagProblems.AddRange(_leave.Errors.Select(e => new TagProblem("Leave on me, in the F12 menu", "", e)));

        FindTargets(inventory.Stash.DirectItems(), compiler, false);
        _backpack = Worn(inventory, EquipmentSlot.Backpack);
        var rig = Worn(inventory, EquipmentSlot.TacticalVest);
        FindTargets(new[] { _backpack, rig }.Where(b => b != null), compiler, false);

        Collect(inventory.Stash, null);
        foreach (var (id, container) in Containers) Collect(container, id);
        bool bags = settings.FromStashBags.Value;
        UnpackInside(inventory.Stash, bags);
        foreach (var target in Targets.Where(t => !t.Locked)) UnpackInside(Containers[target.Id], bags);
        if (settings.FromBackpack.Value) UnpackWorn(_backpack);
        if (settings.FromPockets.Value) UnpackWorn(Worn(inventory, EquipmentSlot.Pockets));
        if (settings.FromRig.Value) UnpackWorn(rig);
        if (settings.FromSecure.Value) UnpackWorn(Worn(inventory, EquipmentSlot.SecuredContainer));
    }

    static CompoundItem Worn(Inventory inventory, EquipmentSlot slot) =>
        inventory.Equipment?.GetSlot(slot)?.ContainedItem?.TryCast<CompoundItem>();

    void UnpackWorn(CompoundItem worn)
    {
        // With a sorting tag it is a container like any other.
        if (worn == null || IsLocked(worn) || Containers.ContainsKey(worn.Id)) return;
        Collect(worn, null, true);
        UnpackInside(worn, true);
    }

    void UnpackInside(CompoundItem place, bool bags)
    {
        foreach (var opened in BagSearch.Within<Item>(place, Inside, i => IsOpen(i, bags)))
            Collect(opened.Cast<CompoundItem>(), null, opened.IsBag());
    }

    static IEnumerable<Item> Inside(Item item) => item.TryCast<CompoundItem>().DirectItems();

    /// <summary>
    /// Bags are unpacked, and so is a case around sorting containers: its loose items belong in those.
    /// With a sorting tag it is a container like any other, so it is not unpacked here.
    /// </summary>
    bool IsOpen(Item item, bool bags) => !Containers.ContainsKey(item.Id) && !IsLocked(item)
        && (item.IsBag() ? bags : BagSearch.Holds(item, Inside, i => Containers.ContainsKey(i.Id)));

    /// <summary>A lock on a container also covers the containers inside it.</summary>
    void FindTargets(IEnumerable<Item> items, FilterCompiler compiler, bool parentLocked, string outerId = null)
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
                Targets.Add(new SortTarget(container.Id, filter, tag.Filter.Order, locked, outerId, id => container.Allows(Items[id]), container.GridCells()));
                Containers[container.Id] = container;
            }
            FindTargets(container.DirectItems(), compiler, locked, tag.IsOrganizer ? container.Id : outerId);
        }
    }

    /// <summary>A pinned container that the player wears, or a pinned bag they carry, is closed: it stays packed.</summary>
    static bool IsLocked(Item item) => ((item.IsBag() || item.IsWorn()) && IsPinnedOnPlayer(item))
        || item.PinLockState == EItemPinLockState.Locked || ContainerTag.Parse(item.Tag()?.Name).MoveLocked;

    static bool IsPinnedOnPlayer(Item item) => Plugin.Pins.Contains(item.Id) && item.CanBePinnedOnPlayer();

    void Collect(CompoundItem source, string containerId, bool isBag = false)
    {
        bool carried = source.IsReally<InventoryEquipment>() || source.IsCarried(), inBackpack = carried && IsInBackpack(source);
        foreach (var item in source.DirectItems())
        {
            Items[item.Id] = item;
            var facts = Facts.Describe(item);
            bool stays = MustStay(item) || (carried && _leave.Leaves(facts, inBackpack));
            Sortable.Add(new SortItem(item.Id, facts, containerId, stays, GameFacts.Cells(item), isBag));
        }
    }

    bool MustStay(Item item) => item.PinLockState != EItemPinLockState.Free || IsPinnedOnPlayer(item) || item.QuestItem
        || ContainerTag.Parse(item.Tag()?.Name).SortLocked || HoldsTarget(item);

    bool IsInBackpack(Item place) => _backpack != null && place.Above().Prepend(place).Any(i => i.Id == _backpack.Id);

    /// <summary>A bag that holds a sorting or locked container stays, or the container would move along with it. The same goes for a pinned item.</summary>
    bool HoldsTarget(Item item) => item.TryCast<CompoundItem>() is { } container
        && container.DirectItems().Any(i => Containers.ContainsKey(i.Id) || IsPinnedOnPlayer(i) || (IsLocked(i) && i.TryCast<CompoundItem>() is { Grids.Length: > 0 }) || HoldsTarget(i));
}
