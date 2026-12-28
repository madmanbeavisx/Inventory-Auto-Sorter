namespace InventoryAutoSorter.Core.Filters;

/// <summary>Matches the calibers people write ("5.45x39", ".45 ACP") to the game's own names.</summary>
public static class Calibers
{
    /// <summary>Caliber as written in filters, with the game's name for it.</summary>
    public static readonly IReadOnlyList<(string Label, string GameName)> Known =
    [
        ("9x18", "Caliber9x18PM"), ("7.62x25", "Caliber762x25TT"), ("9x19", "Caliber9x19PARA"), ("9x21", "Caliber9x21"),
        (".45 ACP", "Caliber1143x23ACP"), (".357", "Caliber9x33R"), (".50 AE", "Caliber127x33"),
        ("4.6x30", "Caliber46x30"), ("5.7x28", "Caliber57x28"), ("5.45x39", "Caliber545x39"),
        ("5.56x45", "Caliber556x45NATO"), ("5.8x42", "Caliber58x42"), ("6.8x51", "Caliber68x51"),
        ("7.62x39", "Caliber762x39"), (".300 BLK", "Caliber762x35"), ("9x39", "Caliber9x39"),
        (".366", "Caliber366TKM"), ("12.7x55", "Caliber127x55"), ("7.62x51", "Caliber762x51"),
        (".308 ME", "Caliber784x49"), ("7.62x54R", "Caliber762x54R"), (".338", "Caliber86x70"),
        ("9.3x64", "Caliber93x64"), (".50 BMG", "Caliber127x99"), ("12.7x108", "Caliber127x108"),
        ("12/70", "Caliber12g"), ("20/70", "Caliber20g"), ("23x75", "Caliber23x75"),
        ("40x46", "Caliber40x46"), ("40mm VOG", "Caliber40mmRU"), ("26x75", "Caliber26x75"),
    ];

    static readonly Dictionary<string, string> ByLabel = Known.ToDictionary(k => Simplify(k.Label), k => Simplify(k.GameName));

    public static bool Same(string typed, string gameName)
    {
        string game = Simplify(gameName), wanted = Simplify(typed);
        if (game.Length == 0 || wanted.Length == 0) return false;
        if (ByLabel.TryGetValue(wanted, out string known)) return known == game;
        // "7.62x54" is enough for 762x54R, but "7.62x5" must not match 762x51.
        return game.StartsWith(wanted) && (game.Length == wanted.Length || char.IsLetter(game[wanted.Length]));
    }

    static string Simplify(string caliber)
    {
        string s = new((caliber ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        return s.StartsWith("caliber") ? s["caliber".Length..] : s;
    }
}
