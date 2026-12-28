using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public class EjectTests
{
    static SortItem In(string container, string id, string category, bool locked = false, int cells = 1) =>
        new(id, Item(id, category), container, locked, cells);
    static SortTarget Box(string id, string filter, bool locked = false) => new(id, Compile(filter), null, locked);
    static string Text(IEnumerable<PlannedMove> plan) =>
        string.Join(" ", plan.Select(m => $"{m.ItemId}->{string.Join(",", m.TargetIds)}{(m.Eject ? "^" : "")}"));

    [Fact] public void Item_that_does_not_match_is_ejected() =>
        Assert.Equal("gpu->^", Text(SortPlanner.Plan([In("x", "gpu", "Electronics")], [Box("x", "Food")])));
    [Fact] public void Ejected_item_goes_to_a_container_that_wants_it() =>
        Assert.Equal("gpu->y^", Text(SortPlanner.Plan([In("x", "gpu", "Electronics")], [Box("x", "Food"), Box("y", "Barter")])));
    [Fact] public void Matching_item_is_not_ejected() =>
        Assert.Empty(SortPlanner.Plan([In("x", "a", "Food")], [Box("x", "Food")]));
    [Fact] public void Loose_item_is_not_ejected() =>
        Assert.Empty(SortPlanner.Plan([In(null, "gpu", "Electronics")], [Box("x", "Food")]));
    [Fact] public void Pinned_item_is_not_ejected() =>
        Assert.Empty(SortPlanner.Plan([In("x", "gpu", "Electronics", locked: true)], [Box("x", "Food")]));
    [Fact] public void Locked_container_keeps_everything() =>
        Assert.Empty(SortPlanner.Plan([In("x", "gpu", "Electronics")], [Box("x", "Food", locked: true), Box("y", "Barter")]));
    [Theory] [InlineData("Fod")] [InlineData("Food; Medz")] [InlineData("p:Gone")]
    public void Container_with_a_mistake_in_its_filter_keeps_everything(string filter) =>
        Assert.Empty(SortPlanner.Plan([In("x", "gpu", "Electronics")], [Box("x", filter), Box("y", "Barter")]));
    [Fact] public void Ejecting_comes_first_so_that_it_makes_room() =>
        Assert.Equal("gpu->^ big->x", Text(SortPlanner.Plan([In(null, "big", "Food", cells: 4), In("x", "gpu", "Electronics")], [Box("x", "Food")])));

    [Fact] public void Need_that_the_game_has_not_loaded_is_an_error()
    {
        var filter = new FilterCompiler(Catalog, _ => null, new HashSet<string> { Term.Hideout }).Compile(FilterExpression.Parse("hideout"));
        Assert.Single(filter.Errors);
        Assert.Empty(SortPlanner.Plan([In("x", "gpu", "Electronics")], [new SortTarget("x", filter, null)]));
    }
}
