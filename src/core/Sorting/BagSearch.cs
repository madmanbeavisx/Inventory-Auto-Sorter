namespace InventoryAutoSorter.Core.Sorting;

/// <summary>Finds the bags and cases to unpack, including those inside each other.</summary>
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

    /// <summary>Whether something wanted lies in the place, at any depth.</summary>
    public static bool Holds<T>(T place, Func<T, IEnumerable<T>> inside, Func<T, bool> wanted) =>
        inside(place).Any(i => wanted(i) || Holds(i, inside, wanted));
}
