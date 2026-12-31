using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;
using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

/// <summary>"max:1" in a filter: how many of the same item a container keeps.</summary>
public class LimitTests
{
    static SortItem Of(string name, string id, string inside = null, bool locked = false, bool fir = false, string category = "Barter items", int cells = 1) =>
        new(id, Item(name, category, fir: fir), inside, locked, cells);
    static SortTarget Box(string id, string filter, int? order = null, Func<string, bool> accepts = null, params Preset[] presets) =>
        new(id, Compile(filter, presets), order, Accepts: accepts);
    static int? LimitOf(string filter, ItemFacts item, params Preset[] presets) => Compile(filter, presets).Match(item).Limit;

    /// <summary>Plans and carries out a sort. The boxes hold what they are given unless they are named in <paramref name="full"/>.</summary>
    static (string Log, SortProgress Result) Sort(SortItem[] items, SortTarget[] boxes, params string[] full)
    {
        var progress = new SortProgress(SortPlanner.Plan(items, boxes), new ItemLimits(items, boxes));
        var log = new List<string>();
        while (progress.Current is { } step)
        {
            bool fits = !full.Contains(step.TargetId ?? "stash");
            if (fits) log.Add($"{step.ItemId}->{step.TargetId ?? "stash"}");
            Assert.True(log.Count < 50_000, "never finishes");
            progress.Report(fits ? MoveOutcome.Arrived : MoveOutcome.NoRoom);
        }
        return (string.Join(" ", log), progress);
    }

    // The filter

    [Fact] public void A_limit_does_not_change_what_matches()
    {
        Assert.Equal(1, LimitOf("Barter items|max:1", Item("cup", "Barter items")));
        Assert.False(Matches("Barter items|max:1", Item("salewa", "Medkits")));
    }
    [Fact] public void Without_a_limit_there_is_none() => Assert.Null(LimitOf("all", Item("cup", "Barter items")));
    [Theory] [InlineData("max:0")] [InlineData("max:-1")] [InlineData("max:one")] [InlineData("max:")] [InlineData("!max:1")] [InlineData("max:1.5")]
    public void A_wrong_limit_is_reported(string text) => Assert.NotEmpty(Compile("all|" + text).Errors);
    [Fact] public void A_limit_survives_a_round_trip() => Assert.Equal("all|max:3|#:1", FilterExpression.Parse("all|MAX: 3|#:1").ToString());
    [Fact] public void A_limit_in_a_preset_counts() =>
        Assert.Equal(1, LimitOf("p:Streamer", Item("cup", "Barter items"), new Preset("Streamer", "all|max:1")));
    [Fact] public void A_limit_next_to_a_preset_replaces_the_one_in_it() =>
        Assert.Equal(3, LimitOf("p:Streamer|max:3", Item("cup", "Barter items"), new Preset("Streamer", "all|max:1")));
    [Fact] public void Each_rule_has_its_own_limit()
    {
        const string filter = "Medkits|max:3; Barter items|max:1";
        Assert.Equal((3, 1), (LimitOf(filter, Item("salewa", "Medkits")), LimitOf(filter, Item("cup", "Barter items"))));
    }
    [Fact] public void The_most_generous_matching_rule_counts()
    {
        Assert.Equal(5, LimitOf("Barter items|max:5; n:cup|max:1", Item("cup", "Barter items")));
        Assert.Null(LimitOf("all|max:1; n:cup", Item("cup", "Barter items")));
    }
    [Fact] public void The_builder_can_set_and_clear_a_limit()
    {
        var draft = new FilterDraft("Barter items");
        Assert.True(draft.Current.SetText(TermKind.Limit, "1"));
        Assert.Equal("Barter items|max:1", draft.ToString());
        Assert.False(draft.Current.SetText(TermKind.Limit, "x"));
        draft.Current.SetText(TermKind.Limit, "");
        Assert.Equal("Barter items", draft.ToString());
    }

    // Sorting

    [Fact] public void Only_one_of_each_item_goes_in()
    {
        var (log, p) = Sort([Of("cup", "c1"), Of("cup", "c2"), Of("hat", "h1")], [Box("x", "all|max:1")]);
        Assert.Equal("c1->x h1->x", log);
        Assert.Equal((2, 0, 0, 1), (p.Moved, p.TakenOut, p.DidNotFit, p.OverLimit));
    }
    [Fact] public void What_is_over_the_limit_goes_to_the_next_container() =>
        Assert.Equal("c1->x c2->y c3->y", Sort([Of("cup", "c1"), Of("cup", "c2"), Of("cup", "c3")], [Box("y", "all"), Box("x", "all|max:1")]).Log);
    [Fact] public void Items_already_inside_count() =>
        Assert.Equal("", Sort([Of("cup", "c1", "x"), Of("cup", "c2")], [Box("x", "all|max:1")]).Log);
    [Fact] public void Items_over_the_limit_are_taken_out()
    {
        var (log, p) = Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x"), Of("cup", "c3", "x")], [Box("x", "all|max:1")]);
        Assert.Equal("c2->stash c3->stash", log);
        Assert.Equal((0, 2, 0, 0), (p.Moved, p.TakenOut, p.DidNotFit, p.OverLimit));
    }
    [Fact] public void Taken_out_items_go_to_another_container_even_a_less_fitting_one() =>
        Assert.Equal("c2->rest", Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x")], [Box("x", "Barter items|max:1"), Box("rest", "all")]).Log);
    [Fact] public void A_pinned_item_is_the_one_that_stays() =>
        Assert.Equal("c1->stash", Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x", locked: true)], [Box("x", "all|max:1")]).Log);
    [Fact] public void More_pinned_items_than_the_limit_all_stay() =>
        Assert.Equal("", Sort([Of("cup", "c1", "x", locked: true), Of("cup", "c2", "x", locked: true)], [Box("x", "all|max:1")]).Log);
    [Fact] public void A_found_in_raid_item_is_kept_before_others() =>
        Assert.Equal("c1->stash", Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x", fir: true)], [Box("x", "all|max:1")]).Log);
    [Fact] public void A_found_in_raid_item_goes_in_before_others() =>
        Assert.Equal("c2->x", Sort([Of("cup", "c1"), Of("cup", "c2", fir: true)], [Box("x", "all|max:1")]).Log);
    [Fact] public void An_item_that_leaves_makes_room_for_the_same_item() =>
        Assert.Equal("c1->stash c2->x", Sort([Of("cup", "c1", "x"), Of("cup", "c2", fir: true)], [Box("x", "fir|max:1")]).Log);
    [Fact] public void The_limit_is_not_used_up_by_an_item_that_did_not_fit()
    {
        var (log, p) = Sort([Of("cup", "c1"), Of("cup", "c2")], [Box("x", "all|max:1")], "x");
        Assert.Equal("", log);
        Assert.Equal((2, 0), (p.DidNotFit, p.OverLimit));
    }
    [Fact] public void When_the_stash_is_full_items_over_the_limit_stay_inside() =>
        Assert.Equal(1, Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x")], [Box("x", "all|max:1")], "stash").Result.DidNotFit);
    [Fact] public void Sorting_twice_changes_nothing_more()
    {
        SortTarget[] boxes = [Box("y", "all"), Box("x", "all|max:1")];
        Assert.Equal("", Sort([Of("cup", "c1", "x"), Of("cup", "c2", "y"), Of("cup", "c3", "y")], boxes).Log);
    }
    [Fact] public void A_container_with_a_wrong_limit_keeps_everything() =>
        Assert.Equal("", Sort([Of("cup", "c1", "x"), Of("cup", "c2", "x")], [Box("x", "all|max:none")]).Log);
    [Fact] public void Many_items_over_the_limit_are_no_problem() =>
        Assert.Equal(19_999, Sort([.. Enumerable.Range(0, 20_000).Select(i => Of("cup", "c" + i))], [Box("x", "all|max:1")]).Result.OverLimit);

    // What the container itself allows

    [Fact] public void Items_the_container_does_not_allow_are_not_tried()
    {
        var (log, p) = Sort([Of("cup", "c1"), Of("gpu", "g1")], [Box("x", "all|max:1", accepts: id => id == "c1")]);
        Assert.Equal("c1->x", log);
        Assert.Equal((0, 0), (p.DidNotFit, p.OverLimit));
    }
    [Fact] public void A_collection_box_gets_its_one_before_the_general_box() =>
        Assert.Equal("c1->x c2->barter g1->barter", Sort([Of("cup", "c1"), Of("cup", "c2"), Of("gpu", "g1")],
            [Box("barter", "Barter items"), Box("x", "all|max:1|#:1", order: 1, accepts: id => id[0] == 'c')]).Log);
    [Fact] public void An_item_in_a_bag_that_no_container_allows_is_unclaimed() =>
        Assert.Single(SortPlanner.Unclaimed([Of("gpu", "g1") with { InBag = true }], [Box("x", "all", accepts: _ => false)]));
}
