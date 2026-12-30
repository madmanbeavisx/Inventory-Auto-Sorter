namespace InventoryAutoSorter.Core.Sorting;

/// <summary>Walks from an item up through everything it lies in, nearest first.</summary>
public static class Ancestry
{
    /// <summary>Always ends: the game gives its topmost items, such as the stash, themselves as parent.</summary>
    public static IEnumerable<T> Of<T>(T item, Func<T, T> parentOf, Func<T, string> idOf) where T : class
    {
        var seen = new HashSet<string> { idOf(item) };
        for (var parent = parentOf(item); parent != null && seen.Add(idOf(parent)); parent = parentOf(parent)) yield return parent;
    }
}
