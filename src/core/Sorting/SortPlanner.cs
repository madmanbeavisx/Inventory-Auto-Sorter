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
public sealed record SortTarget(string Id, CompiledFilter Filter, int? Order, bool Locked = false, string OuterId = null);

/// <summary>An item to move, with the containers to try, best first.</summary>
/// <param name="Eject">The item does not belong in its container and leaves it even when no other one has room.</param>
/// <param name="Settled">The item's container accepts it too, so staying there is fine.</param>
public sealed record PlannedMove(string ItemId, IReadOnlyList<string> TargetIds, bool Eject = false, bool Settled = false);

/// <summary>Decides where items belong. Whether they fit is up to the game when the plan is carried out.</summary>
public static class SortPlanner
{
    public static IReadOnlyList<PlannedMove> Plan(IEnumerable<SortItem> items, IReadOnlyList<SortTarget> targets)
    {
        var byId = targets.ToDictionary(t => t.Id);
        var open = targets.Where(t => !t.Locked).ToList();
        return items.Where(i => !i.Locked && !byId.ContainsKey(i.Id))
            .Select(i => (Item: i, Home: byId.GetValueOrDefault(i.ContainerId ?? "")))
            .Where(x => x.Home == null || MayTakeFrom(x.Home))
            .Select(x => (x.Item, Move: MoveFor(x.Item, x.Home, open)))
            .Where(x => x.Move.Eject || x.Move.TargetIds.Count > 0)
            // Items that must leave go first: that makes room for the ones that belong there.
            .OrderByDescending(x => x.Move.Eject).ThenByDescending(x => x.Item.Cells)
            .Select(x => x.Move).ToList();
    }

    /// <summary>Items that stay in a bag because no open container collects them.</summary>
    public static IReadOnlyList<SortItem> Unclaimed(IEnumerable<SortItem> items, IReadOnlyList<SortTarget> targets) =>
        items.Where(i => i.InBag && !i.Locked && targets.All(t => t.Id != i.Id && (t.Locked || !t.Filter.Match(i.Facts).IsMatch))).ToList();

    /// <summary>A filter with a mistake matches too little, which must not empty the container.</summary>
    static bool MayTakeFrom(SortTarget container) => !container.Locked && container.Filter.Errors.Count == 0;

    static PlannedMove MoveFor(SortItem item, SortTarget home, IReadOnlyList<SortTarget> open)
    {
        bool belongs = home != null && home.Filter.Match(item.Facts).IsMatch;
        return new PlannedMove(item.Id, BetterPlaces(item, open), Eject: home != null && !belongs, Settled: belongs);
    }

    static List<string> BetterPlaces(SortItem item, IReadOnlyList<SortTarget> targets) => InnerFirst(targets
        .Select(t => (Target: t, Match: t.Filter.Match(item.Facts)))
        .Where(t => t.Match.IsMatch)
        .OrderBy(t => t.Target.Order ?? int.MaxValue).ThenByDescending(t => t.Match.Specificity)
        .Select(t => t.Target).ToList(), targets)
        .Select(t => t.Id).TakeWhile(id => id != item.ContainerId).ToList();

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
