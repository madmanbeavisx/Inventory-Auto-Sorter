namespace InventoryAutoSorter.Core.Sorting;

/// <summary>Finds the bags to unpack, including bags inside bags.</summary>
public static class BagSearch
{
    /// <param name="opens">Whether an item is a bag that may be unpacked. Nothing inside a closed one is looked at.</param>
    public static IEnumerable<T> Within<T>(T root, Func<T, IEnumerable<T>> inside, Func<T, bool> opens)
    {
        foreach (var bag in inside(root).Where(opens))
        {
            yield return bag;
            foreach (var inner in Within(bag, inside, opens)) yield return inner;
        }
    }
}
