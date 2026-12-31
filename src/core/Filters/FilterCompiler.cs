using InventoryAutoSorter.Core.Categories;
using InventoryAutoSorter.Core.Presets;

namespace InventoryAutoSorter.Core.Filters;

/// <summary>Whether an item passed, and how closely the filter describes it.</summary>
/// <param name="Limit">How many of this item a container keeps, or null for any number.</param>
public readonly record struct FilterMatch(bool IsMatch, int Specificity, int? Limit = null)
{
    public static readonly FilterMatch No = new(false, 0);

    /// <summary>The limit when several alternatives match: any of them may let the item in.</summary>
    internal static int? MostGenerous(IEnumerable<FilterMatch> matches) =>
        matches.Select(m => m.Limit ?? int.MaxValue).DefaultIfEmpty(int.MaxValue).Max() is var most && most < int.MaxValue ? most : null;
}

/// <summary>A filter that is ready to test items.</summary>
public sealed class CompiledFilter
{
    readonly IReadOnlyList<Func<ItemFacts, FilterMatch>> _rules;

    internal CompiledFilter(IReadOnlyList<Func<ItemFacts, FilterMatch>> rules, IReadOnlyList<string> errors) =>
        (_rules, Errors) = (rules, errors);

    /// <summary>Problems to show the player. A rule with a problem matches nothing.</summary>
    public IReadOnlyList<string> Errors { get; }

    public FilterMatch Match(ItemFacts item)
    {
        var hits = _rules.Select(r => r(item)).Where(m => m.IsMatch).ToList();
        return hits.Count == 0 ? FilterMatch.No : new FilterMatch(true, hits.Max(m => m.Specificity), FilterMatch.MostGenerous(hits));
    }
}

/// <summary>
/// Turns filter text into tests. Each kind of term has its own test (Strategy); a rule combines them.
/// </summary>
/// <param name="notLoaded">Needs (quest, hideout, wishlist) that the game cannot tell yet.</param>
public sealed class FilterCompiler(CategoryCatalog categories, Func<string, Preset> findPreset, IReadOnlySet<string> notLoaded = null)
{
    delegate FilterMatch Test(ItemFacts item);

    public CompiledFilter Compile(FilterExpression expression) => Compile(expression, []);

    CompiledFilter Compile(FilterExpression expression, IReadOnlyList<string> openPresets)
    {
        var errors = new List<string>();
        var rules = expression.Rules.Select(r => CompileRule(r, errors, openPresets)).Where(r => r != null).ToList();
        return new CompiledFilter(rules, errors.Distinct().ToList());
    }

    /// <summary>Null when a term is wrong: guessing could move items the player did not choose.</summary>
    Func<ItemFacts, FilterMatch> CompileRule(IReadOnlyList<Term> terms, List<string> errors, IReadOnlyList<string> openPresets)
    {
        int before = errors.Count;
        var tests = terms.Where(t => t.Kind is not (TermKind.All or TermKind.Order or TermKind.Limit))
            .Select(t => (Term: t, Test: CompileTerm(t, errors, openPresets))).ToList();
        if (errors.Count > before) return null;

        var excluded = tests.Where(t => t.Term.Negated).Select(t => t.Test).ToList();
        var required = tests.Where(t => !t.Term.Negated).GroupBy(t => t.Term.Kind).Select(g => g.Select(t => t.Test).ToList()).ToList();

        int? ownLimit = terms.Where(t => t.Kind == TermKind.Limit).Select(t => (int?)t.Number).Min();

        return item =>
        {
            if (excluded.Any(test => test(item).IsMatch)) return FilterMatch.No;
            int specificity = (excluded.Count > 0 ? 1 : 0) + (ownLimit != null ? 5 : 0);
            int? presetLimit = null;
            foreach (var alternatives in required)
            {
                var hits = alternatives.Select(test => test(item)).Where(m => m.IsMatch).ToList();
                if (hits.Count == 0) return FilterMatch.No;
                specificity += hits.Max(m => m.Specificity);
                if (FilterMatch.MostGenerous(hits) is { } limit) presetLimit = Math.Min(limit, presetLimit ?? limit);
            }
            return new FilterMatch(true, specificity, ownLimit ?? presetLimit);
        };
    }

    Test CompileTerm(Term term, List<string> errors, IReadOnlyList<string> openPresets)
    {
        switch (term.Kind)
        {
            case TermKind.Category:
                var ids = categories.Resolve(term.Value);
                if (ids.Count == 0) errors.Add($"There is no category called \"{term.Value}\".");
                return item =>
                {
                    var hits = ids.Where(item.CategoryIds.Contains).ToList();
                    return hits.Count == 0 ? FilterMatch.No : new FilterMatch(true, 20 + 10 * hits.Max(categories.Depth));
                };
            case TermKind.Caliber: return When(i => Calibers.Same(term.Value, i.Caliber), 60);
            case TermKind.Name: return When(i => Contains(i.Name, term.Value) || Contains(i.ShortName, term.Value), 100);
            case TermKind.FoundInRaid: return When(i => i.FoundInRaid, 5);
            case TermKind.MinValue: return When(i => i.ValuePerSlot > term.Number, 5);
            case TermKind.MaxValue: return When(i => i.ValuePerSlot < term.Number, 5);
            case TermKind.Need:
                if (notLoaded?.Contains(term.Value) == true) errors.Add($"The game has not loaded what \"{term.Value}\" needs yet.");
                return When(term.Value switch
                {
                    Term.Quest => i => i.NeededForQuest,
                    Term.Hideout => i => i.NeededForHideout,
                    _ => i => i.Wishlisted,
                }, 50);
            case TermKind.Preset: return CompilePreset(term.Value, errors, openPresets);
            default:
                errors.Add($"\"{term.Value}\" is not a filter.");
                return _ => FilterMatch.No;
        }
    }

    Test CompilePreset(string name, List<string> errors, IReadOnlyList<string> openPresets)
    {
        var preset = findPreset(name);
        if (preset == null) errors.Add($"There is no preset called \"{name}\".");
        else if (openPresets.Contains(name, StringComparer.OrdinalIgnoreCase)) errors.Add($"Preset \"{name}\" refers to itself.");
        else
        {
            var inner = Compile(FilterExpression.Parse(preset.Filter), [.. openPresets, name]);
            errors.AddRange(inner.Errors);
            return inner.Match;
        }
        return _ => FilterMatch.No;
    }

    static Test When(Func<ItemFacts, bool> condition, int specificity) =>
        item => condition(item) ? new FilterMatch(true, specificity) : FilterMatch.No;

    static bool Contains(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);
}
