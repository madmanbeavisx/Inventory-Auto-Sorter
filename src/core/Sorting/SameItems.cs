namespace InventoryAutoSorter.Core.Sorting;

/// <summary>The containers that collect an item, best first.</summary>
/// <param name="Tied">The first containers in the ranking that are equally good, when there are several.</param>
/// <param name="Before">The containers that are better than those.</param>
sealed record Ranking(IReadOnlyList<string> All, IReadOnlyList<string> Before, IReadOnlyList<string> Tied)
{
    public static readonly Ranking None = new([], [], []);
}

/// <summary>
/// Chooses one container for all copies of an item when several containers are equally good, so that they
/// lie together. Counts cells only: whether the shapes fit is up to the game.
/// </summary>
sealed class SameItems
{
    sealed class Kind(string key, IReadOnlyList<string> boxes, IReadOnlyList<SortItem> copies, IReadOnlyList<SortItem> pinned)
    {
        public string Key => key;
        public IReadOnlyList<string> Boxes => boxes;
        public IReadOnlyList<SortItem> Copies => copies;
        public int Cells { get; } = copies.Sum(c => c.Cells);
        public int Largest { get; } = copies.Max(c => c.Cells);
        public int PinnedIn(string box) => pinned.Where(p => p.ContainerId == box).Sum(p => p.Cells);
        public int LiesIn(string box) => copies.Where(c => c.ContainerId == box).Sum(c => c.Cells);

        readonly List<string> _places = copies.Concat(pinned).Select(c => boxes.Contains(c.ContainerId) ? c.ContainerId : null).Distinct().ToList();
        public bool IsNew => _places is [null];
        public string OnlyBox => _places is [{ } box] ? box : null;
    }

    readonly Dictionary<string, string> _boxOf = [];
    /// <summary>Cells for items that can still be placed freely, and cells that are empty right now.</summary>
    readonly Dictionary<string, int> _free, _empty;

    /// <returns>The chosen container per item id. Items without a choice to make are left out.</returns>
    public static IReadOnlyDictionary<string, string> Assign(IReadOnlyList<SortItem> items, IReadOnlyList<SortTarget> targets,
        IReadOnlyDictionary<string, Ranking> rankings, Func<SortItem, bool> isLeaving) => new SameItems(items, targets, rankings, isLeaving)._boxOf;

    SameItems(IReadOnlyList<SortItem> items, IReadOnlyList<SortTarget> targets, IReadOnlyDictionary<string, Ranking> rankings, Func<SortItem, bool> isLeaving)
    {
        var byId = targets.ToDictionary(t => t.Id);
        _free = targets.ToDictionary(t => t.Id, t => t.Cells ?? int.MaxValue / 2);
        _empty = new(_free);
        var pinned = items.Where(i => !rankings.ContainsKey(i.Id) && i.ContainerId != null).ToLookup(i => i.Facts.TemplateId);
        var taking = items.Where(TakesPart).ToList();
        var free = taking.Select(i => i.Id).ToHashSet();
        foreach (var item in items.Where(i => i.ContainerId != null && byId.ContainsKey(i.ContainerId)))
        {
            _empty[item.ContainerId] -= item.Cells;
            if (!free.Contains(item.Id) && !isLeaving(item)) _free[item.ContainerId] -= item.Cells;
        }

        var kinds = taking.GroupBy(i => $"{i.Facts.TemplateId} {string.Join(" ", rankings[i.Id].Tied)}")
            .Select(g => new Kind(g.Key, rankings[g.First().Id].Tied, [.. g], [.. pinned[g.First().Facts.TemplateId]]))
            .OrderBy(k => k.Key, StringComparer.Ordinal).ToList();

        foreach (var kind in kinds.Where(k => !k.IsNew && k.OnlyBox == null).OrderByDescending(k => k.Cells)) Gather(kind);
        // Small items are the ones that make room, because they fit more easily elsewhere.
        foreach (var kind in kinds.Where(k => k.OnlyBox != null).OrderByDescending(k => k.Largest).ThenByDescending(k => k.Cells)) Keep(kind);
        foreach (var kind in kinds.Where(k => k.IsNew).OrderByDescending(k => k.Cells))
            if (kind.Boxes.FirstOrDefault(b => _free[b] >= kind.Cells) is { } box) Put(kind.Copies, box);

        // A limit already says how to spread the copies.
        bool TakesPart(SortItem item) => rankings.TryGetValue(item.Id, out var ranking) && ranking.Tied.Count > 1
            && !ranking.Before.Contains(item.ContainerId) && ranking.Tied.All(b => byId[b].Filter.Match(item.Facts).Limit == null);
    }

    void Gather(Kind kind)
    {
        var box = kind.Boxes.Where(b => _free[b] >= kind.Cells).OrderByDescending(kind.PinnedIn)
            .ThenByDescending(kind.LiesIn).ThenByDescending(b => _empty[b]).FirstOrDefault();
        if (box != null) Put(kind.Copies, box); else Spread(kind);
    }

    /// <summary>Too many for one container: fills as few as possible.</summary>
    void Spread(Kind kind)
    {
        var left = kind.Copies.ToList();
        foreach (string box in kind.Boxes.OrderByDescending(b => _free[b]).ThenByDescending(kind.LiesIn).ToList())
        {
            foreach (var copy in left.OrderByDescending(c => c.ContainerId == box).ToList())
            {
                if (copy.Cells > _free[box]) continue;
                Put([copy], box);
                left.Remove(copy);
            }
        }
        foreach (var copy in left.Where(c => kind.Boxes.Contains(c.ContainerId))) Put([copy], copy.ContainerId);
    }

    void Keep(Kind kind)
    {
        bool stays = _free[kind.OnlyBox] >= kind.Cells;
        Put(kind.Copies, stays ? kind.OnlyBox
            : kind.Boxes.Where(b => _free[b] >= kind.Cells).OrderByDescending(b => _empty[b]).FirstOrDefault() ?? kind.OnlyBox);
    }

    void Put(IReadOnlyList<SortItem> copies, string box)
    {
        foreach (var copy in copies)
        {
            _boxOf[copy.Id] = box;
            _free[box] -= copy.Cells;
        }
    }
}
