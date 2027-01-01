using InventoryAutoSorter.Core.Filters;

namespace InventoryAutoSorter.Core.Presets;

public enum Choice { Off, Wanted, Excluded }

/// <summary>One rule while it is edited in the filter builder.</summary>
public sealed class RuleDraft(IEnumerable<Term> terms)
{
    readonly List<Term> _terms = [.. terms];

    public IReadOnlyList<Term> Terms => _terms;

    public Choice StateOf(TermKind kind, string value = "") =>
        _terms.Find(t => Same(t, kind, value)) is not { } t ? Choice.Off : t.Negated ? Choice.Excluded : Choice.Wanted;

    /// <summary>Off, wanted, excluded, and off again.</summary>
    public void Cycle(TermKind kind, string value = "")
    {
        value = Clean(value);
        int at = _terms.FindIndex(t => Same(t, kind, value));
        if (at < 0) _terms.Add(new Term(kind, value));
        else if (!_terms[at].Negated) _terms[at] = _terms[at] with { Negated = true };
        else _terms.RemoveAt(at);
    }

    public void Remove(Term term) => _terms.Remove(term);

    /// <summary>Sets a term that occurs once, such as a limit. Returns false while the text is not usable.</summary>
    public bool SetText(TermKind kind, string text)
    {
        text = Clean(text);
        if (text.Length == 0)
        {
            _terms.RemoveAll(t => t.Kind == kind);
            return true;
        }
        var term = Term.Parse(new Term(kind, text).ToString());
        if (term.Kind != kind) return false;
        int at = _terms.FindIndex(t => t.Kind == kind);
        if (at < 0) _terms.Add(term); else _terms[at] = term;
        return true;
    }

    static bool Same(Term t, TermKind kind, string value) => t.Kind == kind && t.Value.Equals(value, StringComparison.OrdinalIgnoreCase);

    static string Clean(string text) => new string((text ?? "").Where(c => c is not ('|' or ';' or '@')).ToArray()).Trim().TrimStart('!').Trim();
}

/// <summary>A filter while it is edited in the filter builder.</summary>
public sealed class FilterDraft
{
    readonly List<RuleDraft> _rules;

    /// <param name="categoryName">Gives the usual spelling of a category, so that the builder shows it as chosen.</param>
    public FilterDraft(string text, Func<string, string> categoryName = null)
    {
        _rules = FilterExpression.Parse(text).Rules.Select(r => new RuleDraft(r.Select(Respell).Distinct())).ToList();
        if (_rules.Count == 0) _rules.Add(new RuleDraft([]));

        Term Respell(Term t) => t.Kind == TermKind.Category && categoryName != null ? t with { Value = categoryName(t.Value) } : t;
    }

    public int RuleCount => _rules.Count;
    public int Index { get; private set; }
    public RuleDraft Current => _rules[Index];

    public void Select(int index) => Index = Math.Clamp(index, 0, _rules.Count - 1);

    public void AddRule()
    {
        _rules.Add(new RuleDraft([]));
        Index = _rules.Count - 1;
    }

    public void RemoveCurrent()
    {
        _rules.RemoveAt(Index);
        if (_rules.Count == 0) _rules.Add(new RuleDraft([]));
        Select(Index);
    }

    public override string ToString() =>
        string.Join("; ", _rules.Where(r => r.Terms.Count > 0).Select(r => string.Join("|", r.Terms)));
}
