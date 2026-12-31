using InventoryAutoSorter.Core.Filters;

namespace InventoryAutoSorter.Core.Sorting;

/// <param name="ContainerId">The sorting container the item is in now, or null.</param>
/// <param name="Locked">The item must stay where it is.</param>
/// <param name="Cells">Grid cells the item takes up.</param>
/// <param name="InBag">The item is in a backpack, a rig or the pockets.</param>
public sealed record SortItem(string Id, ItemFacts Facts, string ContainerId, bool Locked, int Cells, bool InBag = false);

/// <summary>A container that collects items.</summary>
/// <param name="Locked">Nothing goes in or out.</param>
/// <param name="OuterId">The nearest sorting container around this one, or null.</param>
/// <param name="Accepts">Whether the container itself allows the item with this id, whatever its tag says. Null allows all.</param>
/// <param name="Cells">The size of its grids together, or null when unknown.</param>
public sealed record SortTarget(string Id, CompiledFilter Filter, int? Order, bool Locked = false, string OuterId = null,
    Func<string, bool> Accepts = null, int? Cells = null);

/// <summary>An item to move, with the containers to try, best first.</summary>
/// <param name="Eject">The item does not belong in its container and leaves it even when no other one has room.</param>
/// <param name="Settled">The item's container accepts it too, so staying there is fine.</param>
/// <param name="HomeId">The sorting container the item is in now, or null.</param>
/// <param name="WaitFor">The target where the same items lie together. It is worth waiting for until it has room.</param>
/// <param name="Cells">Grid cells the item takes up.</param>
/// <param name="Others">More containers that accept the item, for when it had to step aside.</param>
public sealed record PlannedMove(string ItemId, IReadOnlyList<string> TargetIds, bool Eject = false, bool Settled = false,
    string HomeId = null, string WaitFor = null, IReadOnlyList<string> Others = null, int Cells = 1);

/// <summary>Decides where items belong. Whether they fit is up to the game when the plan is carried out.</summary>
public static class SortPlanner
{
    /// <param name="together">Whether equally good containers are used so that the same items lie together.</param>
    public static IReadOnlyList<PlannedMove> Plan(IEnumerable<SortItem> items, IReadOnlyList<SortTarget> targets, bool together = false)
    {
        var byId = targets.ToDictionary(t => t.Id);
        var open = targets.Where(t => !t.Locked).ToList();
        var all = items.ToList();
        var surplus = ItemLimits.Surplus(all, byId);
        var movable = all.Where(i => !i.Locked && !byId.ContainsKey(i.Id) && (HomeOf(i) is not { } home || MayTakeFrom(home))).ToList();
        var rankings = movable.DistinctBy(i => i.Id).ToDictionary(i => i.Id, i => RankingFor(i, open));
        var chosen = together ? SameItems.Assign(all, targets, rankings, i => rankings.ContainsKey(i.Id) && !Belongs(i)) : new Dictionary<string, string>();
        return movable.Select(i => (Item: i, Move: MoveFor(i, rankings[i.Id], Belongs(i), chosen.GetValueOrDefault(i.Id))))
            .Where(x => x.Move.Eject || x.Move.TargetIds.Count > 0)
            // Items that must leave go first: that makes room for the ones that belong there.
            .OrderByDescending(x => x.Move.Eject).ThenByDescending(x => x.Item.Cells)
            // Where a limit lets in only some of the same item, those found in raid are worth more.
            .ThenByDescending(x => x.Item.Facts.FoundInRaid)
            .Select(x => x.Move).ToList();

        SortTarget HomeOf(SortItem item) => byId.GetValueOrDefault(item.ContainerId ?? "");
        bool Belongs(SortItem item) => HomeOf(item) is { } home && !surplus.Contains(item.Id) && home.Filter.Match(item.Facts).IsMatch;
    }

    /// <summary>Items that stay in a bag because no open container collects them.</summary>
    public static IReadOnlyList<SortItem> Unclaimed(IEnumerable<SortItem> items, IReadOnlyList<SortTarget> targets) =>
        items.Where(i => i.InBag && !i.Locked && targets.All(t => t.Id != i.Id && (t.Locked || !Collects(t, i)))).ToList();

    /// <summary>A filter with a mistake matches too little, which must not empty the container.</summary>
    static bool MayTakeFrom(SortTarget container) => !container.Locked && container.Filter.Errors.Count == 0;

    static bool Collects(SortTarget target, SortItem item) =>
        target.Filter.Match(item.Facts).IsMatch && (target.Accepts == null || target.Accepts(item.Id));

    /// <param name="belongs">The item may stay in its container.</param>
    /// <param name="chosen">The container where the same items lie together, or null.</param>
    static PlannedMove MoveFor(SortItem item, Ranking ranking, bool belongs, string chosen)
    {
        string home = item.ContainerId;
        bool leaves = home != null && !belongs;
        IEnumerable<string> places = ranking.All, others = [];
        if (chosen != null)
        {
            var rest = ranking.All.Except(ranking.Before).Where(id => id != chosen).ToList();
            bool isEqual = belongs && ranking.Tied.Contains(home);
            places = [.. ranking.Before, .. chosen == home ? Array.Empty<string>() : [chosen], .. isEqual ? [] : rest];
            others = isEqual ? rest : rest.SkipWhile(id => belongs && id != home);
        }
        return new PlannedMove(item.Id, belongs ? [.. places.TakeWhile(id => id != home)] : [.. places.Where(id => id != home)],
            leaves, belongs, home, chosen == home ? null : chosen, [.. others], item.Cells);
    }

    static Ranking RankingFor(SortItem item, IReadOnlyList<SortTarget> targets)
    {
        var ranked = targets.Where(t => Collects(t, item)).Select(t => (Target: t, t.Filter.Match(item.Facts).Specificity))
            .OrderBy(t => t.Target.Order ?? int.MaxValue).ThenByDescending(t => t.Specificity).ToList();
        if (ranked.Count == 0) return Ranking.None;
        List<string> all = [.. InnerFirst(ranked.Select(t => t.Target).ToList(), targets).Select(t => t.Id)];
        // A case around another one that also collects the item comes after it, so it is not equally good.
        var outer = ranked.Select(t => t.Target.OuterId).ToHashSet();
        var tied = ranked.Where(t => !outer.Contains(t.Target.Id)).GroupBy(t => (t.Target.Order, t.Specificity))
            .FirstOrDefault(g => g.Count() > 1)?.Select(t => t.Target.Id).ToList() ?? [];
        return new Ranking(all, [.. all.TakeWhile(id => tied.Count > 0 && !tied.Contains(id))], tied);
    }

    /// <summary>
    /// Puts containers before the one they lie in. Otherwise a case that accepts the same items would keep
    /// them, and even take them out of the case inside it. Only a fill order goes before that.
    /// </summary>
    static List<SortTarget> InnerFirst(List<SortTarget> ranked, IReadOnlyList<SortTarget> all)
    {
        if (ranked.All(t => t.OuterId == null)) return ranked;
        var outerOf = all.ToDictionary(t => t.Id, t => t.OuterId);
        var result = new List<SortTarget>();
        foreach (var target in ranked) Add(target);
        return result;

        void Add(SortTarget target)
        {
            if (result.Contains(target)) return;
            foreach (var inner in ranked.Where(t => t.Order == target.Order && LiesIn(t, target.Id))) Add(inner);
            result.Add(target);
        }

        bool LiesIn(SortTarget inner, string outerId)
        {
            for (string id = inner.OuterId; id != null; id = outerOf.GetValueOrDefault(id))
                if (id == outerId) return true;
            return false;
        }
    }
}
