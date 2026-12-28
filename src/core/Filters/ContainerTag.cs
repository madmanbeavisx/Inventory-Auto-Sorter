using System.Text.RegularExpressions;

namespace InventoryAutoSorter.Core.Filters;

/// <summary>What an item's tag asks for: <c>@o filter;</c> to collect items, <c>@sl</c> and <c>@ml</c> to stay put.</summary>
public sealed partial record ContainerTag(FilterExpression Filter, bool SortLocked, bool MoveLocked)
{
    public bool IsOrganizer => !Filter.IsEmpty;

    public static ContainerTag Parse(string text)
    {
        text ??= "";
        var rules = OrganizeTag().Matches(text).Select(m => m.Groups[1].Value.Trim()).Select(f => f.Length == 0 ? "all" : f);
        bool moveLocked = HasWord(text, "@ml");
        return new ContainerTag(FilterExpression.Parse(string.Join(";", rules)), moveLocked || HasWord(text, "@sl"), moveLocked);
    }

    /// <summary>The tag with its filter replaced, or removed when <paramref name="filter"/> is empty.</summary>
    public static string SetFilter(string tag, string filter)
    {
        var words = OrganizeTag().Replace(tag ?? "", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rules = FilterExpression.Parse(filter).Rules.Select(r => $"@o {string.Join("|", r)};");
        return string.Join(" ", words.Concat(rules));
    }

    /// <summary>The tag with its lock replaced by <c>@sl</c> or <c>@ml</c>, or removed when <paramref name="word"/> is empty.</summary>
    public static string SetLock(string tag, string word)
    {
        string filter = Parse(tag).Filter.ToString();
        string rest = Lock().Replace(SetFilter(tag, ""), " ");
        return SetFilter($"{rest} {word}", filter);
    }

    static bool HasWord(string text, string word) => Regex.IsMatch(text, $@"(?<!\S){word}(?=\s|;|$)", RegexOptions.IgnoreCase);

    [GeneratedRegex(@"(?<!\S)@(sl|ml)(?=\s|;|$)", RegexOptions.IgnoreCase)]
    private static partial Regex Lock();

    [GeneratedRegex(@"(?<!\S)@o(?=\s|;|$)([^;@]*);?", RegexOptions.IgnoreCase)]
    private static partial Regex OrganizeTag();
}
