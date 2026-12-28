using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public class TagProblemTests
{
    static TagProblem Problem(string container, string tag = "@o Fod;", string error = "There is no category called \"Fod\".") => new(container, tag, error);

    [Fact] public void Alert_names_the_container() =>
        Assert.Equal(["Item case: There is no category called \"Fod\"."], TagProblem.Alerts([Problem("Item case")]));
    [Fact] public void Alert_includes_the_players_own_label() =>
        Assert.StartsWith("Item case (Snacks): ", TagProblem.Alerts([Problem("Item case", "Snacks @sl @o Fod;")]).Single());
    [Fact] public void Same_problem_in_equal_containers_is_shown_once() =>
        Assert.Single(TagProblem.Alerts([Problem("Item case"), Problem("Item case")]));
    [Fact] public void Many_problems_are_summed_up() =>
        Assert.Equal(["1: x", "2: x", "3: x", "2 more tags have a mistake. The log lists them all."],
            TagProblem.Alerts([.. Enumerable.Range(1, 5).Select(i => Problem($"{i}", error: "x"))]));

    [Fact] public void Other_containers_are_still_sorted_when_one_has_a_typo()
    {
        var plan = SortPlanner.Plan(
            [new("a", Item("a", "Food"), null, false, 1), new("gpu", Item("gpu", "Electronics"), "good", false, 1)],
            [new("typo", Compile("Fod"), null), new("good", Compile("Food"), null)]);
        Assert.Equal(["gpu", "a"], plan.Select(m => m.ItemId));
    }
}
