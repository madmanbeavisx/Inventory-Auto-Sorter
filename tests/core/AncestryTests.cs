using InventoryAutoSorter.Core.Sorting;

namespace InventoryAutoSorter.Core.Tests;

public class AncestryTests
{
    static string[] Above(string item, params (string Item, string Parent)[] tree) =>
        Ancestry.Of(item, i => tree.FirstOrDefault(t => t.Item == i).Parent, i => i).Take(20).ToArray();

    [Fact] public void Lists_what_the_item_lies_in_nearest_first() =>
        Assert.Equal(["ammo", "thicc", "stash"], Above("bt", ("bt", "ammo"), ("ammo", "thicc"), ("thicc", "stash")));
    /// <summary>The game gives its topmost items themselves as parent. Following that froze the game.</summary>
    [Fact] public void Ends_at_an_item_that_is_its_own_parent() =>
        Assert.Equal(["stash"], Above("bt", ("bt", "stash"), ("stash", "stash")));
    [Fact] public void The_topmost_item_has_nothing_above_it() => Assert.Empty(Above("stash", ("stash", "stash")));
    [Fact] public void Ends_when_items_contain_each_other() => Assert.Equal(["b"], Above("a", ("a", "b"), ("b", "a")));
}
