using InventoryAutoSorter.Core.Sorting;
using Xunit;

namespace InventoryAutoSorter.Core.Tests;

public class BagTests
{
    sealed record Node(string Name, bool Opens = true, params Node[] Inside);

    static string[] BagsIn(Node root) => BagSearch.Within(root, n => n.Inside, n => n.Opens).Select(n => n.Name).ToArray();

    [Fact]
    public void Finds_bags_lying_in_the_stash() =>
        Assert.Equal(["backpack", "rig"], BagsIn(new Node("stash", true, new Node("backpack"), new Node("rig"))));

    [Fact]
    public void Finds_a_bag_inside_a_bag() =>
        Assert.Equal(["outer", "inner"], BagsIn(new Node("stash", true, new Node("outer", true, new Node("inner")))));

    [Fact]
    public void Leaves_a_closed_bag_alone_with_everything_in_it() =>
        Assert.Empty(BagsIn(new Node("stash", true, new Node("locked", false, new Node("inner")))));

    static SortItem Item(string id, string category, string container = null, bool locked = false, bool bag = true) =>
        new(id, TestItems.Item(id, category), container, locked, 1, bag);

    static readonly SortTarget Meds = new("meds", TestItems.Compile("Medication"), null);

    [Fact]
    public void Names_items_in_bags_that_nothing_collects() =>
        Assert.Equal(["can"], SortPlanner.Unclaimed([Item("can", "Food"), Item("pills", "Medication")], [Meds]).Select(i => i.Id));

    [Fact]
    public void A_locked_container_does_not_collect() =>
        Assert.Equal(["pills"], SortPlanner.Unclaimed([Item("pills", "Medication")], [Meds with { Locked = true }]).Select(i => i.Id));

    [Fact]
    public void Says_nothing_about_items_that_must_stay_or_lie_loose() =>
        Assert.Empty(SortPlanner.Unclaimed([Item("pinned", "Food", locked: true), Item("loose", "Food", bag: false)], [Meds]));

    [Fact]
    public void Says_nothing_about_a_sorting_container_in_a_bag() =>
        Assert.Empty(SortPlanner.Unclaimed([Item("meds", "Food")], [Meds]));
}
