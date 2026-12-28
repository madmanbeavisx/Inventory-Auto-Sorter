using InventoryAutoSorter.Core.Sorting;

namespace InventoryAutoSorter.Core.Tests;

public class SortProgressTests
{
    /// <summary>Runs a plan. <paramref name="answer"/> says what happens per "item->container"; the loose stash is "stash".</summary>
    static (string Log, SortProgress Result) Run(Func<string, int, MoveOutcome> answer, params PlannedMove[] plan)
    {
        var progress = new SortProgress(plan);
        var log = new List<string>();
        while (progress.Current is { } step)
        {
            string text = $"{step.ItemId}->{step.TargetId ?? "stash"}";
            log.Add(text);
            Assert.True(log.Count < 500, "never finishes");
            progress.Report(answer(text, log.Count(l => l == text)));
        }
        return (string.Join(" ", log), progress);
    }
    static PlannedMove Eject(string id, params string[] targets) => new(id, targets, Eject: true);
    static PlannedMove Move(string id, params string[] targets) => new(id, targets);
    static void Counts(SortProgress p, int moved, int takenOut, int didNotFit) =>
        Assert.Equal((moved, takenOut, didNotFit), (p.Moved, p.TakenOut, p.DidNotFit));

    [Fact] public void Next_container_is_tried_when_one_is_full()
    {
        var (log, p) = Run((s, _) => s == "a->y" ? MoveOutcome.Arrived : MoveOutcome.NoRoom, Move("a", "x", "y"));
        Assert.Equal("a->x a->y", log); Counts(p, 1, 0, 0);
    }
    [Fact] public void Item_that_fits_nowhere_is_counted()
    {
        var (_, p) = Run((_, _) => MoveOutcome.NoRoom, Move("a", "x"));
        Counts(p, 0, 0, 1);
    }
    [Fact] public void Item_already_in_a_suitable_container_is_not_a_failure()
    {
        var (_, p) = Run((_, _) => MoveOutcome.NoRoom, new PlannedMove("a", ["x"], Settled: true));
        Counts(p, 0, 0, 0);
    }
    [Fact] public void Unwanted_item_goes_to_the_loose_stash()
    {
        var (log, p) = Run((_, _) => MoveOutcome.Arrived, Eject("a"));
        Assert.Equal("a->stash", log); Counts(p, 0, 1, 0);
    }
    [Fact] public void Two_full_containers_can_swap_items()
    {
        // x and y are full until the other's item has left.
        bool aOut = false, bOut = false;
        var (log, p) = Run((s, _) =>
        {
            if (s == "a->stash") { aOut = true; return MoveOutcome.Arrived; }
            if (s == "b->x" && aOut) { bOut = true; return MoveOutcome.Arrived; }
            return s == "a->y" && bOut ? MoveOutcome.Arrived : MoveOutcome.NoRoom;
        }, Eject("a", "y"), Eject("b", "x"));
        Assert.Equal("a->y a->stash b->x a->y", log); Counts(p, 2, 0, 0);
    }
    [Fact] public void Item_taken_out_without_a_place_stays_loose()
    {
        var (log, p) = Run((s, _) => s == "a->stash" ? MoveOutcome.Arrived : MoveOutcome.NoRoom, Eject("a", "y"));
        Assert.Equal("a->y a->stash a->y", log); Counts(p, 0, 1, 0);
    }
    [Fact] public void Full_stash_is_tried_once_more_at_the_end()
    {
        var (log, p) = Run((s, n) => s == "b->x" || (s == "a->stash" && n == 2) ? MoveOutcome.Arrived : MoveOutcome.NoRoom, Eject("a"), Move("b", "x"));
        Assert.Equal("a->stash b->x a->stash", log); Counts(p, 1, 1, 0);
    }
    [Fact] public void Rest_of_a_split_stack_is_tried_again()
    {
        var (log, p) = Run((s, n) => n < 3 ? MoveOutcome.Partly : MoveOutcome.Arrived, Move("a", "x"));
        Assert.Equal("a->x a->x a->x", log); Counts(p, 1, 0, 0);
    }
    [Fact] public void Endless_splitting_stops()
    {
        var (_, p) = Run((_, _) => MoveOutcome.Partly, Move("a", "x"));
        Counts(p, 1, 0, 0);
    }
}
