using InventoryAutoSorter.Core.Sorting;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

/// <summary>Keeping items together in boxes where the shape of the free space matters, as in the game.</summary>
public class ShapeTests
{
    /// <summary>A grid that puts items in the first free spot, turned if needed.</summary>
    sealed class Grid(int width, int height)
    {
        readonly string[,] _cells = new string[width, height];
        public bool Add(string id, int w, int h) => TryAdd(id, w, h) || (w != h && TryAdd(id, h, w));
        public void Remove(string id)
        {
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) if (_cells[x, y] == id) _cells[x, y] = null;
        }
        bool TryAdd(string id, int w, int h)
        {
            for (int y = 0; y + h <= height; y++)
                for (int x = 0; x + w <= width; x++)
                {
                    if (!IsFree(x, y, w, h)) continue;
                    for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) _cells[x + i, y + j] = id;
                    return true;
                }
            return false;
        }
        bool IsFree(int x, int y, int w, int h)
        {
            for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) if (_cells[x + i, y + j] != null) return false;
            return true;
        }
    }

    static readonly (int W, int H)[] Shapes = [(1, 1), (1, 2), (1, 1), (2, 2), (1, 1), (1, 3), (2, 1), (1, 1), (2, 3)];

    static (int Before, int After, int Loose, int ChangedAgain, int Steps) Run(int seed, double leastFill, int stashRows)
    {
        var random = new Random(seed);
        var stash = new Grid(10, stashRows);
        var grids = new Dictionary<string, Grid>();
        var targets = new List<SortTarget>();
        var items = new List<SortItem>();
        var shape = new Dictionary<string, (int W, int H)>();
        for (int b = 0; b < random.Next(2, 6); b++)
        {
            string box = "b" + b;
            grids[box] = new Grid(8, 8);
            targets.Add(new SortTarget(box, Compile("Barter items"), null, Cells: 64));
            int cells = (int)(64 * (leastFill + (1 - leastFill) * random.NextDouble()));
            for (int misses = 0; misses < 10 && cells > 0;)
            {
                int kind = random.Next(30);
                var (w, h) = Shapes[kind % Shapes.Length];
                string id = $"k{kind}#{items.Count}";
                if (!grids[box].Add(id, w, h)) { misses++; continue; }
                shape[id] = (w, h);
                cells -= w * h;
                items.Add(new SortItem(id, Item("k" + kind, "Barter items"), box, false, w * h));
            }
        }
        int before = Places(), steps = 0;
        Sort();
        var (after, loose, first) = (Places(), items.Count(i => i.ContainerId == null), steps);
        return (before, after, loose, Sort(), first);

        int Places() => items.Select(i => (i.Facts.Name, i.ContainerId)).Distinct().Count();
        // The number of items that end up in another box.
        int Sort()
        {
            var progress = new SortProgress(SortPlanner.Plan(items, targets, true), new ItemLimits(items, targets));
            var start = items.ToDictionary(i => i.Id, i => i.ContainerId);
            while (progress.Current is { } step)
            {
                Assert.True(++steps < 500_000, "never finishes");
                int at = items.FindIndex(i => i.Id == step.ItemId);
                var (w, h) = shape[step.ItemId];
                bool fits = (step.TargetId == null ? stash : grids[step.TargetId]).Add(step.ItemId + "!", w, h);
                if (fits)
                {
                    (step.TargetId == null ? stash : grids[step.TargetId]).Remove(step.ItemId + "!");
                    (items[at].ContainerId == null ? stash : grids[items[at].ContainerId]).Remove(step.ItemId);
                    Assert.True((step.TargetId == null ? stash : grids[step.TargetId]).Add(step.ItemId, w, h));
                    items[at] = items[at] with { ContainerId = step.TargetId };
                }
                progress.Report(fits ? MoveOutcome.Arrived : MoveOutcome.NoRoom);
            }
            return items.Count(i => start[i.Id] != i.ContainerId);
        }
    }

    [Theory] [InlineData(0.5, 20)] [InlineData(0.8, 20)] [InlineData(0.95, 20)] [InlineData(0.95, 2)] [InlineData(0.95, 0)]
    public void Boxes_get_tidier_and_nothing_is_left_loose(double leastFill, int stashRows)
    {
        var runs = Enumerable.Range(0, 60).Select(seed => Run(seed, leastFill, stashRows)).ToList();
        Assert.All(runs, r => Assert.Equal(0, r.Loose));
        Assert.All(runs, r => Assert.True(r.After <= r.Before));
        Assert.True(runs.Sum(r => r.After) < runs.Sum(r => r.Before) * (stashRows == 0 ? 0.95 : 0.8), $"{runs.Sum(r => r.Before)} -> {runs.Sum(r => r.After)}");
    }
    [Fact] public void With_some_free_space_a_second_sort_changes_little() =>
        Assert.True(Enumerable.Range(0, 60).Sum(seed => Run(seed, 0.5, 20).ChangedAgain) < 60);
}
