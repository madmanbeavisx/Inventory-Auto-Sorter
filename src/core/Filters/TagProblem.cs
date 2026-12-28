namespace InventoryAutoSorter.Core.Filters;

/// <summary>A mistake in the tag of a container.</summary>
public sealed record TagProblem(string Container, string Tag, string Error)
{
    const int MostAlerts = 3;

    /// <summary>Short messages for the player. They only inform; sorting goes on.</summary>
    public static IReadOnlyList<string> Alerts(IReadOnlyList<TagProblem> problems)
    {
        var all = problems.Select(p => p.ToString()).Distinct().ToList();
        if (all.Count <= MostAlerts) return all;
        int more = all.Count - MostAlerts;
        return [.. all.Take(MostAlerts), more == 1 ? "1 more tag has a mistake. The log lists them all."
            : $"{more} more tags have a mistake. The log lists them all."];
    }

    public override string ToString()
    {
        string label = ContainerTag.SetLock(ContainerTag.SetFilter(Tag, ""), "").Trim();
        return $"{Container}{(label.Length > 0 ? $" ({label})" : "")}: {Error}";
    }
}
