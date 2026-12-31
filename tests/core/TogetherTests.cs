using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

/// <summary>"Keep the same items together": several containers that rank equally for an item.</summary>
public class TogetherTests
{
    /// <summary>Boxes that really fill up. Counts cells only, not shapes.</summary>
    sealed class World
    {
        public readonly List<SortItem> Items = [];
        public readonly List<SortTarget> Boxes = [];
        public int StashCells = 1000, Steps;
        public SortProgress Result;
        public readonly List<string> Log = [];

        public World Box(string id, int cells, string filter = "Barter items", int? order = null, bool locked = false, string outer = null)
        {
            Boxes.Add(new SortTarget(id, Compile(filter), order, locked, outer, Cells: cells));
            return this;
        }
        /// <summary>Adds items such as "wrench*3 cup" to a box, or loose when <paramref name="box"/> is null.</summary>
        public World Put(string box, string names, int cells = 1, bool locked = false, string category = "Barter items")
        {
            foreach (string part in names.Split(' '))
            {
                var bits = part.Split('*');
                for (int i = 0; i < (bits.Length > 1 ? int.Parse(bits[1]) : 1); i++)
                    Items.Add(new SortItem($"{bits[0]}#{Items.Count}", Item(bits[0], category), box, locked, cells));
            }
            return this;
        }
        public int Used(string box) => Items.Where(i => i.ContainerId == box).Sum(i => i.Cells);
        public World Sort(bool together = true)
        {
            Log.Clear();
            Result = new SortProgress(SortPlanner.Plan(Items, Boxes, together), new ItemLimits(Items, Boxes));
            for (Steps = 0; Result.Current is { } step; Steps++)
            {
                Assert.True(Steps < 200_000, "never finishes");
                int at = Items.FindIndex(i => i.Id == step.ItemId);
                int room = (step.TargetId == null ? StashCells : Boxes.Single(b => b.Id == step.TargetId).Cells.Value) - Used(step.TargetId);
                bool fits = Items[at].Cells <= room;
                if (fits)
                {
                    Assert.NotEqual(step.TargetId, Items[at].ContainerId);
                    Items[at] = Items[at] with { ContainerId = step.TargetId };
                    Log.Add($"{step.ItemId}->{step.TargetId ?? "stash"}");
                }
                Result.Report(fits ? MoveOutcome.Arrived : MoveOutcome.NoRoom);
            }
            return this;
        }
        /// <summary>Where the copies of an item are, such as "a:3 b:1".</summary>
        public string Where(string name) => string.Join(" ", Items.Where(i => i.Facts.Name == name)
            .GroupBy(i => i.ContainerId ?? "stash").OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
        public int Loose => Items.Count(i => i.ContainerId == null);
    }

    [Fact] public void Scattered_items_are_gathered_where_most_of_them_are()
    {
        var w = new World().Box("a", 20).Box("b", 20).Box("c", 20).Put("a", "wrench").Put("b", "wrench*3").Put("c", "wrench*2").Sort();
        Assert.Equal("b:6", w.Where("wrench"));
        Assert.Equal((3, 0, 0), (w.Result.Moved, w.Result.TakenOut, w.Result.DidNotFit));
    }
    [Fact] public void When_switched_off_they_stay_scattered() =>
        Assert.Equal("a:1 b:3", new World().Box("a", 1).Box("b", 20).Put("a", "wrench").Put("b", "wrench*3").Sort(false).Where("wrench"));
    [Fact] public void Other_items_make_room()
    {
        var w = new World().Box("a", 6).Box("b", 10).Put("a", "wrench*3 cup hat pan").Put("b", "wrench*2").Sort();
        Assert.Equal(("a:5", 0), (w.Where("wrench"), w.Loose));
    }
    [Fact] public void Two_full_boxes_swap_through_the_stash()
    {
        var w = new World().Box("a", 4).Box("b", 4).Put("a", "wrench*3 cup").Put("b", "cup*3 wrench").Sort();
        Assert.Equal(("a:4", "b:4", 0), (w.Where("wrench"), w.Where("cup"), w.Loose));
        Assert.Equal(0, w.Result.TakenOut);
    }
    [Fact] public void Without_room_in_the_stash_full_boxes_stay_as_they_are()
    {
        var w = new World { StashCells = 0 }.Box("a", 4).Box("b", 4).Put("a", "wrench*3 cup").Put("b", "cup*3 wrench").Sort();
        Assert.Equal(("a:3 b:1", 0), (w.Where("wrench"), w.Log.Count));
        Assert.Equal((0, 0, 0), (w.Result.Moved, w.Result.TakenOut, w.Result.DidNotFit));
    }
    [Fact] public void Too_many_for_one_box_use_as_few_boxes_as_possible() =>
        Assert.Equal("a:6 b:2", new World().Box("a", 6).Box("b", 6).Box("c", 6)
            .Put("a", "wrench*3").Put("b", "wrench*3").Put("c", "wrench*2").Sort().Where("wrench"));
    [Fact] public void A_loose_copy_joins_the_others() =>
        Assert.Equal("b:3", new World().Box("a", 9).Box("b", 9).Put("b", "wrench*2").Put(null, "wrench").Sort().Where("wrench"));
    [Fact] public void A_loose_copy_joins_the_others_even_in_a_full_box()
    {
        var w = new World().Box("a", 9).Box("b", 3).Put("b", "wrench*2 cup").Put(null, "wrench").Sort();
        Assert.Equal(("b:3", "a:1"), (w.Where("wrench"), w.Where("cup")));
    }
    [Fact] public void New_loose_items_do_not_push_others_out()
    {
        var w = new World().Box("a", 3).Box("b", 9).Put("a", "cup hat pan").Put(null, "wrench*2").Sort();
        Assert.Equal(("b:2", 2), (w.Where("wrench"), w.Log.Count));
    }
    [Fact] public void Pinned_items_stay_and_the_others_come_to_them() =>
        Assert.Equal("a:4", new World().Box("a", 9).Box("b", 9).Put("a", "wrench", locked: true).Put("b", "wrench*3").Sort().Where("wrench"));
    [Fact] public void A_locked_box_is_left_alone() =>
        Assert.Equal("a:3 b:3", new World().Box("a", 9, locked: true).Box("b", 9).Box("c", 9)
            .Put("a", "wrench*3").Put("b", "wrench*2").Put("c", "wrench").Sort().Where("wrench"));
    [Fact] public void A_limited_box_gets_its_one_and_the_rest_stay_together() =>
        Assert.Equal("a:4 s:1", new World().Box("s", 9, "all|max:1|#:1", order: 1).Box("a", 9).Box("b", 9)
            .Put("a", "wrench*3").Put("b", "wrench*2").Sort().Where("wrench"));
    [Fact] public void Equal_boxes_with_a_limit_are_not_gathered() =>
        Assert.Equal("a:1 b:1", new World().Box("a", 9, "all|max:1").Box("b", 9, "all|max:1").Put("a", "wrench").Put("b", "wrench").Sort().Where("wrench"));
    [Fact] public void A_better_box_still_goes_first() =>
        Assert.Equal("w:5", new World().Box("a", 9).Box("b", 9).Box("w", 9, "n:wrench").Put("a", "wrench*3").Put("b", "wrench*2").Sort().Where("wrench"));
    [Fact] public void Items_that_do_not_belong_in_their_box_join_the_others() =>
        Assert.Equal("b:3", new World().Box("f", 9, "Food").Box("a", 9).Box("b", 9).Put("f", "wrench").Put("b", "wrench*2").Sort().Where("wrench"));
    [Fact] public void An_item_with_no_room_anywhere_is_reported()
    {
        var w = new World().Box("a", 1).Box("b", 1).Put("a", "wrench").Put("b", "wrench").Put(null, "wrench").Sort();
        Assert.Equal((0, 1), (w.Result.Moved, w.Result.DidNotFit));
    }

    /// <summary>Random stashes: nothing disappears, boxes don't overflow, it gets tidier, and a second sort has nothing to do.</summary>
    [Fact] public void Random_stashes_get_tidier_and_then_stay_as_they_are()
    {
        int before = 0, after = 0, secondMoves = 0, loose = 0, runs = 400;
        for (int seed = 0; seed < runs; seed++)
        {
            var random = new Random(seed);
            var w = new World { StashCells = 60 };
            int boxes = random.Next(2, 6);
            for (int b = 0; b < boxes; b++)
            {
                w.Box("b" + b, 30);
                double fill = 0.6 + 0.4 * random.NextDouble();
                while (true)
                {
                    int kind = random.Next(25), cells = kind % 7 == 0 ? 4 : kind % 3 == 0 ? 2 : 1;
                    if (w.Used("b" + b) + cells > 30 * fill) break;
                    w.Put("b" + b, "k" + kind, cells);
                }
            }
            int count = w.Items.Count, start = Places(w);
            w.Sort();
            Assert.Equal(count, w.Items.Count);
            Assert.All(w.Boxes, b => Assert.True(w.Used(b.Id) <= b.Cells));
            Assert.True(Places(w) <= start, $"seed {seed}: less tidy than before");
            before += start; after += Places(w); loose += w.Loose;
            secondMoves += w.Sort().Log.Count;
        }
        Assert.Equal((0, 0), (loose, secondMoves));
        Assert.True(after < before * 0.6, $"{before} -> {after}");
    }
    static int Places(World w) => w.Items.Select(i => (i.Facts.Name, i.ContainerId)).Distinct().Count();
}
