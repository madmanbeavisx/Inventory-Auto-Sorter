using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

/// <summary>Sorting containers inside other containers, such as an ammo case in a THICC case.</summary>
public class NestedTests
{
    static SortItem Round(string inside = null) => new("bt", Item("bt", "Rounds", "Caliber545x39"), inside, false, 1);
    static SortTarget Box(string id, string filter, string outer = null, int? order = null, bool locked = false) =>
        new(id, Compile(filter), order, locked, outer);
    static string Text(IEnumerable<PlannedMove> plan) => string.Join(" ", plan.Select(m => $"{m.ItemId}->{string.Join(",", m.TargetIds)}"));

    [Fact] public void The_inner_case_is_filled_before_the_case_around_it() =>
        Assert.Equal("bt->ammo,thicc", Text(SortPlanner.Plan([Round()], [Box("thicc", "Ammo"), Box("ammo", "Ammo", "thicc")])));
    [Fact] public void Items_are_not_pulled_out_of_the_inner_case() =>
        Assert.Empty(SortPlanner.Plan([Round("ammo")], [Box("thicc", "Ammo"), Box("ammo", "Ammo", "thicc")]));
    [Fact] public void The_inner_case_wins_even_when_the_outer_filter_is_narrower() =>
        Assert.Equal("bt->ammo", Text(SortPlanner.Plan([Round("thicc")], [Box("thicc", "cal:5.45x39"), Box("ammo", "Ammo", "thicc")])));
    [Fact] public void The_innermost_of_several_layers_comes_first() =>
        Assert.Equal("bt->c,b,a", Text(SortPlanner.Plan([Round()], [Box("a", "Ammo"), Box("b", "Ammo", "a"), Box("c", "Ammo", "b")])));
    [Fact] public void A_fill_order_on_the_outer_case_still_goes_first() =>
        Assert.Equal("bt->thicc,ammo", Text(SortPlanner.Plan([Round()], [Box("thicc", "Ammo", order: 1), Box("ammo", "Ammo", "thicc")])));
    [Fact] public void A_locked_inner_case_is_skipped() =>
        Assert.Equal("bt->thicc", Text(SortPlanner.Plan([Round()], [Box("thicc", "Ammo"), Box("ammo", "Ammo", "thicc", locked: true)])));
    [Fact] public void Cases_that_are_not_nested_keep_their_order() =>
        Assert.Equal("bt->x,y,thicc", Text(SortPlanner.Plan([Round()], [Box("x", "Ammo"), Box("thicc", "Ammo"), Box("y", "Ammo", "thicc")])));

    sealed record Node(string Name, params Node[] Inside);
    static string[] Opened(Node root, params string[] targets) =>
        BagSearch.Within(root, n => n.Inside, n => !targets.Contains(n.Name) && BagSearch.Holds(n, i => i.Inside, i => targets.Contains(i.Name)))
            .Select(n => n.Name).ToArray();

    [Fact] public void A_case_around_a_sorting_case_is_opened_at_any_depth() =>
        Assert.Equal(["thicc", "junk"], Opened(new("stash", new Node("thicc", new Node("junk", new Node("ammo")))), "ammo"));
    [Fact] public void A_case_without_sorting_cases_stays_closed() =>
        Assert.Empty(Opened(new("stash", new Node("thicc", new Node("junk")), new Node("ammo")), "ammo"));
}
