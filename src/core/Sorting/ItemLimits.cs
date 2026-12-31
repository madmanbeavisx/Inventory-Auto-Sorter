namespace InventoryAutoSorter.Core.Sorting;

/// <summary>
/// Keeps count of how many of each item lie in the containers, for filters such as <c>max:1</c>.
/// A stack counts as one item.
/// </summary>
public sealed class ItemLimits
{
    readonly Dictionary<string, SortItem> _items;
    readonly Dictionary<string, SortTarget> _targets;
    readonly Dictionary<string, string> _placeOf = [];
    readonly Dictionary<(string Target, string Template), int> _counts = [];

    public ItemLimits(IEnumerable<SortItem> items, IEnumerable<SortTarget> targets)
    {
        _targets = targets.ToDictionary(t => t.Id);
        _items = items.DistinctBy(i => i.Id).ToDictionary(i => i.Id);
        foreach (var item in _items.Values) Moved(item.Id, item.ContainerId);
    }

    public bool HasRoom(string itemId, string targetId)
    {
        var facts = _items[itemId].Facts;
        return _targets[targetId].Filter.Match(facts).Limit is not { } limit
            || _counts.GetValueOrDefault((targetId, facts.TemplateId)) < limit;
    }

    /// <param name="targetId">Null when the item now lies outside the containers.</param>
    public void Moved(string itemId, string targetId)
    {
        string template = _items[itemId].Facts.TemplateId;
        if (_placeOf.Remove(itemId, out string from)) _counts[(from, template)]--;
        if (targetId == null) return;
        _placeOf[itemId] = targetId;
        _counts[(targetId, template)] = _counts.GetValueOrDefault((targetId, template)) + 1;
    }

    /// <summary>
    /// The items that are too many where they are. Items that cannot move stay first of all, then those found in raid.
    /// </summary>
    public static HashSet<string> Surplus(IEnumerable<SortItem> items, IReadOnlyDictionary<string, SortTarget> targets) => items
        .Where(i => i.ContainerId != null && targets.ContainsKey(i.ContainerId))
        .Select(i => (Item: i, Stays: i.Locked || targets.ContainsKey(i.Id), Match: targets[i.ContainerId].Filter.Match(i.Facts)))
        .Where(x => x.Stays || x.Match.IsMatch)
        .GroupBy(x => (x.Item.ContainerId, x.Item.Facts.TemplateId))
        .SelectMany(same => same.OrderByDescending(x => x.Stays).ThenByDescending(x => x.Item.Facts.FoundInRaid)
            .Where((x, index) => !x.Stays && index >= x.Match.Limit))
        .Select(x => x.Item.Id).ToHashSet();
}
