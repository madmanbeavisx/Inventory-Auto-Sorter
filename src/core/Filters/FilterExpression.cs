namespace InventoryAutoSorter.Core.Filters;

/// <summary>
/// The text form of a filter. Rules are separated by <c>;</c> and an item needs to pass one of them.
/// Inside a rule, terms are separated by <c>|</c>: terms of one kind are alternatives, and every kind
/// that is used must pass. A limit says how many of the same item a container keeps.
/// </summary>
public sealed record FilterExpression(IReadOnlyList<IReadOnlyList<Term>> Rules)
{
    public static readonly FilterExpression Empty = new([]);

    public bool IsEmpty => Rules.Count == 0;

    /// <summary>Containers with an order are filled first, lowest number first.</summary>
    public int? Order => Rules.SelectMany(r => r).Where(t => t.Kind == TermKind.Order)
        .Select(t => (int?)t.Number).Min();

    public static FilterExpression Parse(string text) => new((text ?? "")
        .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(rule => (IReadOnlyList<Term>)rule
            .Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Term.Parse).ToList())
        .Where(rule => rule.Count > 0).ToList());

    public override string ToString() => string.Join("; ", Rules.Select(r => string.Join("|", r)));
}
