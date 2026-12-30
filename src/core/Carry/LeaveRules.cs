using InventoryAutoSorter.Core.Filters;

namespace InventoryAutoSorter.Core.Carry;

/// <summary>A kind of item the player can choose to keep on them.</summary>
public sealed record CarriedKind(string Key, string Filter, string Help)
{
    public static readonly IReadOnlyList<CarriedKind> All =
    [
        new("Meds", "Medication|Injectors", "Medicine and stims."),
        new("Ammo", "Ammo", "Loose rounds and ammo packs."),
        new("Magazines", "Magazines", "Magazines, loaded or empty."),
        new("Grenades", "Throwables", "Grenades and other throwables."),
        new("Food and drink", "Provisions", "Food and drink."),
        new("Keys", "Keys", "Keys and keycards."),
        new("Money", "Money", "Money."),
        new("Not found in raid", "not-fir", "Anything without the found in raid mark, such as what you brought with you. Only loot is sorted."),
    ];
}

/// <summary>Decides which items the player keeps on them when everything else is sorted.</summary>
/// <param name="backpackToo">The rules also cover the worn backpack. Normally that is emptied.</param>
public sealed class LeaveRules(FilterCompiler compiler, IEnumerable<string> filters, bool backpackToo)
{
    readonly IReadOnlyList<CompiledFilter> _filters = filters.Where(f => !string.IsNullOrWhiteSpace(f))
        .Select(f => compiler.Compile(FilterExpression.Parse(f))).ToList();

    public IReadOnlyList<string> Errors => _filters.SelectMany(f => f.Errors).Distinct().ToList();

    /// <summary>With a mistake in a filter everything stays: better than sorting away what was meant to be kept.</summary>
    public bool Leaves(ItemFacts item, bool inBackpack) =>
        (!inBackpack || backpackToo) && _filters.Any(f => f.Errors.Count > 0 || f.Match(item).IsMatch);
}
