using System.Globalization;

namespace InventoryAutoSorter.Core.Filters;

public enum TermKind { All, Category, Caliber, Name, Preset, FoundInRaid, Need, MinValue, MaxValue, Order, Limit, Invalid }

/// <summary>One part of a rule, such as <c>Medication</c>, <c>!n:GPU</c> or <c>value&gt;20000</c>.</summary>
public sealed record Term(TermKind Kind, string Value = "", bool Negated = false)
{
    public const string Quest = "quest", Hideout = "hideout", Wishlist = "wishlist";

    /// <summary>The number in a value, order or limit term.</summary>
    public double Number => double.Parse(Value, CultureInfo.InvariantCulture);

    public static Term Parse(string text)
    {
        string body = text.Trim();
        if (body.StartsWith("--")) body = body[2..];
        bool negated = body.StartsWith('!');
        if (negated) body = body[1..].Trim();

        switch (body.ToLowerInvariant())
        {
            case "all" or "default" when !negated: return new Term(TermKind.All);
            case "fir": return new Term(TermKind.FoundInRaid, "", negated);
            case "not-fir": return new Term(TermKind.FoundInRaid, "", !negated);
            case Quest or Hideout or Wishlist: return new Term(TermKind.Need, body.ToLowerInvariant(), negated);
        }

        if (After(body, "n:", out string value))
        {
            if (value.StartsWith('!')) (value, negated) = (value[1..].Trim(), true);
            return WithText(TermKind.Name, value, negated, text);
        }
        if (After(body, "cal:", out value)) return WithText(TermKind.Caliber, value, negated, text);
        if (After(body, "p:", out value)) return WithText(TermKind.Preset, value, negated, text);
        if (After(body, "#:", out value))
            return int.TryParse(value, out int order) && !negated ? new Term(TermKind.Order, order.ToString()) : Bad(text);
        if (After(body, "max:", out value))
            return int.TryParse(value, out int most) && most > 0 && !negated ? new Term(TermKind.Limit, most.ToString()) : Bad(text);
        if (After(body, "value", out value))
        {
            var kind = value.StartsWith('>') ? TermKind.MinValue : value.StartsWith('<') ? TermKind.MaxValue : TermKind.Invalid;
            if (kind != TermKind.Invalid)
                return TryAmount(value[1..], out string amount) ? new Term(kind, amount, negated) : Bad(text);
        }
        return WithText(TermKind.Category, body, negated, text);
    }

    public override string ToString() => (Negated ? "!" : "") + Kind switch
    {
        TermKind.All => "all",
        TermKind.Caliber => "cal:" + Value,
        TermKind.Name => "n:" + Value,
        TermKind.Preset => "p:" + Value,
        TermKind.FoundInRaid => "fir",
        TermKind.MinValue => "value>" + Value,
        TermKind.MaxValue => "value<" + Value,
        TermKind.Order => "#:" + Value,
        TermKind.Limit => "max:" + Value,
        _ => Value,
    };

    static Term WithText(TermKind kind, string value, bool negated, string text) =>
        value.Length == 0 ? Bad(text) : new Term(kind, value, negated);

    static Term Bad(string text) => new(TermKind.Invalid, text.Trim());

    static bool After(string text, string prefix, out string rest)
    {
        bool found = text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        rest = found ? text[prefix.Length..].Trim() : "";
        return found;
    }

    static bool TryAmount(string text, out string amount)
    {
        text = text.Trim();
        double factor = text.EndsWith("k", StringComparison.OrdinalIgnoreCase) ? 1_000
            : text.EndsWith("m", StringComparison.OrdinalIgnoreCase) ? 1_000_000 : 1;
        if (factor > 1) text = text[..^1];
        bool ok = double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double n);
        amount = (n * factor).ToString("0", CultureInfo.InvariantCulture);
        return ok;
    }
}
