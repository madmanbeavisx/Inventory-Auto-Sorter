using System.Text.Json;

namespace InventoryAutoSorter.Core.Categories;

/// <summary>A handbook category. An empty name means "keep the name already known".</summary>
public sealed record Category(string Id, string Parent, string Name);

/// <summary>
/// The game's handbook categories, looked up by the names people type. English names and the short
/// names below work in every game language, so filters can be shared between players.
/// </summary>
public sealed class CategoryCatalog
{
    /// <summary>Separates a parent from a child where a name is used twice: "Mechanical keys>Factory".</summary>
    public const char PathSeparator = '>';

    /// <summary>Stands in ammo names such as "9×19mm". The game drops it from a tag when the tag is saved.</summary>
    const char Times = '×';

    static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Medical"] = "Medication", ["Medicine"] = "Medication", ["Meds"] = "Medication",
        ["Stimulants"] = "Injectors", ["Stims"] = "Injectors", ["Ammunition"] = "Ammo",
        ["Barter"] = "Barter items", ["Grenades"] = "Throwables", ["Helmets"] = "Headgear",
        ["Rigs"] = "Tactical rigs", ["Masks"] = "Facecovers", ["Scopes"] = "Sights",
        ["Mods"] = "Weapon parts & mods", ["Attachments"] = "Weapon parts & mods", ["Guns"] = "Weapons",
        ["Mags"] = "Magazines", ["Plates"] = "Armor plates", ["Keycards"] = "Electronic keys",
        ["Containers"] = "Storage containers", ["Cases"] = "Storage containers",
    };

    readonly Dictionary<string, Category> _byId;
    readonly Dictionary<string, string> _localNames;
    readonly ILookup<string, Category> _children;
    readonly Dictionary<string, string> _terms = [];

    CategoryCatalog(Dictionary<string, Category> byId, Dictionary<string, string> localNames)
    {
        _byId = byId;
        _localNames = localNames;
        _children = byId.Values.ToLookup(c => c.Parent ?? "");
    }

    /// <summary>The categories of the base game with their English names.</summary>
    public static CategoryCatalog English()
    {
        using var stream = typeof(CategoryCatalog).Assembly.GetManifestResourceStream("categories.json");
        var list = JsonSerializer.Deserialize<List<Category>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return new CategoryCatalog(list.ToDictionary(c => c.Id), []);
    }

    /// <summary>Adds the running game's categories: translated names, and categories that mods added.</summary>
    public CategoryCatalog With(IEnumerable<Category> live)
    {
        var byId = new Dictionary<string, Category>(_byId);
        var local = new Dictionary<string, string>(_localNames);
        foreach (var c in live)
        {
            if (!byId.ContainsKey(c.Id))
            {
                if (!string.IsNullOrWhiteSpace(c.Name)) byId[c.Id] = c;
            }
            else if (!string.IsNullOrWhiteSpace(c.Name)) local[c.Id] = c.Name;
        }
        return new CategoryCatalog(byId, local);
    }

    public IEnumerable<Category> All => _byId.Values;
    public IEnumerable<Category> Roots => _byId.Values.Where(c => !_byId.ContainsKey(c.Parent ?? ""));
    public IEnumerable<Category> ChildrenOf(string id) => _children[id];
    public string DisplayName(string id) => _localNames.TryGetValue(id, out var n) ? n : _byId[id].Name;

    /// <summary>The category and everything above it.</summary>
    public IReadOnlySet<string> WithParents(string id)
    {
        var path = new HashSet<string>();
        while (!string.IsNullOrEmpty(id) && path.Add(id)) id = _byId.TryGetValue(id, out var c) ? c.Parent : null;
        return path;
    }

    public int Depth(string id) => WithParents(id).Count - 1;

    /// <summary>
    /// The ids meant by a typed name; empty when nothing fits. The closest reading wins: id, path,
    /// full name, short name from the list above, then part of a name.
    /// </summary>
    public IReadOnlyList<string> Resolve(string term)
    {
        term = term?.Trim() ?? "";
        if (term.Length == 0) return [];
        if (_byId.ContainsKey(term)) return [term];

        var path = term.Split(PathSeparator, StringSplitOptions.TrimEntries);
        if (path.Length > 1) return Find(c => HasPath(c, path));

        var exact = Find(c => Named(c, term));
        if (exact.Count > 0) return exact;
        if (Aliases.TryGetValue(term, out var full)) return Find(c => Named(c, full));
        return term.Length < 3 ? [] : Find(c => Typed(c.Name).Contains(Typed(term), StringComparison.OrdinalIgnoreCase)
            || Typed(DisplayName(c.Id)).Contains(Typed(term), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The shortest text that means exactly this category.</summary>
    public string TermFor(string id) => _terms.TryGetValue(id, out string term) ? term : _terms[id] = FindTerm(id);

    /// <summary>The usual spelling of a term that means one category. Any other term stays as it is.</summary>
    public string Canonical(string term) => Resolve(term) is [var only] ? TermFor(only) : term;

    string FindTerm(string id)
    {
        var c = _byId[id];
        string term = Typed(c.Name);
        for (var up = c; !(Resolve(term) is [var only] && only == id);)
        {
            if (!_byId.TryGetValue(up.Parent ?? "", out up)) return id;
            term = Typed(up.Name) + PathSeparator + term;
        }
        return term;
    }

    bool Named(Category c, string name) => IsSpelled(c.Name, name) || IsSpelled(DisplayName(c.Id), name);

    /// <summary>"9×19mm" is also found as "9x19mm", and as "919mm" in tags that lost the sign.</summary>
    static bool IsSpelled(string name, string typed) => Typed(name).Equals(Typed(typed), StringComparison.OrdinalIgnoreCase)
        || (name.Contains(Times) && name.Replace(Times.ToString(), "").Equals(typed, StringComparison.OrdinalIgnoreCase));

    static string Typed(string name) => name.Replace(Times, 'x');

    bool HasPath(Category c, string[] path)
    {
        for (int i = path.Length - 1; i >= 0; i--)
        {
            if (c == null || !Named(c, path[i])) return false;
            c = _byId.GetValueOrDefault(c.Parent ?? "");
        }
        return true;
    }

    List<string> Find(Func<Category, bool> match) => _byId.Values.Where(match).Select(c => c.Id).ToList();
}
