using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public class PlannerTests
{
    static SortItem Loose(string id, string category, string caliber = "", string inside = null, bool locked = false, int cells = 1) =>
        new(id, Item(id, category, caliber), inside, locked, cells);
    static SortTarget Box(string id, string filter, int? order = null, bool locked = false) => new(id, Compile(filter), order, locked);
    static string Text(IEnumerable<PlannedMove> plan) => string.Join(" ", plan.Select(m => $"{m.ItemId}->{string.Join(",", m.TargetIds)}"));

    [Fact] public void Item_goes_to_the_container_that_accepts_it() =>
        Assert.Equal("salewa->meds", Text(SortPlanner.Plan([Loose("salewa", "Medkits")], [Box("food", "Food"), Box("meds", "Medication")])));
    [Fact] public void Item_nobody_wants_stays() =>
        Assert.Empty(SortPlanner.Plan([Loose("gpu", "Electronics")], [Box("food", "Food")]));
    [Fact] public void Narrower_filter_is_tried_first_and_the_other_is_the_fallback() =>
        Assert.Equal("bt->545,ammo", Text(SortPlanner.Plan([Loose("bt", "Rounds", "Caliber545x39")], [Box("ammo", "Ammo"), Box("545", "cal:5.45x39")])));
    [Fact] public void Order_beats_a_narrower_filter() =>
        Assert.Equal("bt->ammo,545", Text(SortPlanner.Plan([Loose("bt", "Rounds", "Caliber545x39")], [Box("545", "cal:5.45x39"), Box("ammo", "Ammo", 1)])));
    [Fact] public void Equal_containers_are_filled_in_stash_order() =>
        Assert.Equal("a->x,y", Text(SortPlanner.Plan([Loose("a", "Food")], [Box("x", "Food"), Box("y", "Food")])));
    [Fact] public void Item_already_in_the_best_place_stays() =>
        Assert.Empty(SortPlanner.Plan([Loose("a", "Food", inside: "x")], [Box("x", "Food"), Box("y", "Food")]));
    [Fact] public void Item_in_the_fallback_only_moves_to_something_better() =>
        Assert.Equal("bt->545", Text(SortPlanner.Plan([Loose("bt", "Rounds", "Caliber545x39", inside: "ammo")],
            [Box("ammo", "Ammo"), Box("545", "cal:5.45x39"), Box("all", "all")])));
    [Fact] public void Locked_item_stays() =>
        Assert.Empty(SortPlanner.Plan([Loose("a", "Food", locked: true)], [Box("x", "Food")]));
    [Fact] public void Nothing_goes_into_a_locked_container() =>
        Assert.Equal("a->y", Text(SortPlanner.Plan([Loose("a", "Food")], [Box("x", "Food", locked: true), Box("y", "Food")])));
    [Fact] public void Nothing_is_taken_out_of_a_locked_container() =>
        Assert.Empty(SortPlanner.Plan([Loose("a", "Food", inside: "x")], [Box("x", "all", locked: true), Box("y", "Food")]));
    [Fact] public void Locked_container_is_not_moved_itself() =>
        Assert.Empty(SortPlanner.Plan([Loose("x", "Storage containers")], [Box("x", "Food", locked: true), Box("y", "all")]));
    [Fact] public void Sorting_containers_are_never_moved() =>
        Assert.Empty(SortPlanner.Plan([Loose("x", "Storage containers")], [Box("x", "all"), Box("y", "all")]));
    [Fact] public void Large_items_are_placed_before_small_ones() =>
        Assert.Equal("big->x small->x", Text(SortPlanner.Plan([Loose("small", "Food"), Loose("big", "Food", cells: 4)], [Box("x", "Food")])));
}
