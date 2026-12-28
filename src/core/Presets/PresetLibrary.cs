using InventoryAutoSorter.Core.Filters;

namespace InventoryAutoSorter.Core.Presets;

/// <summary>Built-in presets plus the player's own. A player's preset replaces a built-in one of the same name.</summary>
public sealed class PresetLibrary
{
    readonly IPresetStore _store;
    readonly List<Preset> _own = [];

    public PresetLibrary(IPresetStore store)
    {
        _store = store;
        try { _own.AddRange(store.Load()); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { LoadError = e.Message; }
    }

    /// <summary>Why the player's presets could not be read, or null.</summary>
    public string LoadError { get; }

    public IReadOnlyList<Preset> All =>
        [.. _own.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase), .. BuiltInPresets.All.Where(b => !IsOwn(b.Name))];

    public bool IsOwn(string name) => _own.Any(p => Same(p.Name, name));

    public Preset Find(string name) => _own.Find(p => Same(p.Name, name)) ?? BuiltInPresets.All.FirstOrDefault(p => Same(p.Name, name));

    /// <summary>Saves the preset. Returns what is wrong with it, or null when it was saved.</summary>
    public string Save(Preset preset)
    {
        string name = preset.Name?.Trim() ?? "";
        if (name.Length == 0) return "Give the preset a name.";
        if (name.IndexOfAny(['|', ';', '@', '=', '!']) >= 0) return "A preset name cannot contain | ; @ = or !";
        if (FilterExpression.Parse(preset.Filter).IsEmpty) return "Choose at least one filter first.";

        var updated = _own.Where(p => !Same(p.Name, name)).Append(new Preset(name, preset.Filter)).ToList();
        return Write(updated);
    }

    /// <summary>Removes the player's preset; a built-in one it replaced comes back.</summary>
    public string Delete(string name) => Write(_own.Where(p => !Same(p.Name, name)).ToList());

    string Write(List<Preset> updated)
    {
        try { _store.Save(updated); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return $"The presets could not be saved: {e.Message}"; }
        _own.Clear();
        _own.AddRange(updated);
        return null;
    }

    static bool Same(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>One line of text for sharing a preset: <c>name = filter</c>.</summary>
public static class PresetText
{
    public static string Export(Preset preset) => $"{preset.Name} = {preset.Filter}";

    /// <summary>The preset in the text, or null when it is something else.</summary>
    public static Preset Import(string text)
    {
        int at = text?.IndexOf('=') ?? -1;
        if (at < 0) return null;
        string name = text[..at].Trim(), filter = text[(at + 1)..].Trim();
        return name.Length == 0 || filter.Length == 0 ? null : new Preset(name, filter);
    }
}
