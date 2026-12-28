using System.Text.Encodings.Web;
using System.Text.Json;

namespace InventoryAutoSorter.Core.Presets;

/// <summary>Keeps the player's own presets between sessions.</summary>
public interface IPresetStore
{
    IReadOnlyList<Preset> Load();
    void Save(IReadOnlyList<Preset> presets);
}

/// <summary>Presets in a JSON file: <c>{ "name": "filter" }</c>.</summary>
public sealed class JsonPresetStore(string path) : IPresetStore
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public IReadOnlyList<Preset> Load()
    {
        if (!File.Exists(path)) return [];
        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? [];
            return map.Select(p => new Preset(p.Key, p.Value)).ToList();
        }
        catch (JsonException e)
        {
            // Saving would overwrite the file, so keep the damaged one for the player to repair.
            string copy = $"{path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(path, copy, true);
            throw new InvalidDataException($"The preset file could not be read and was copied to {copy}: {e.Message}", e);
        }
    }

    public void Save(IReadOnlyList<Preset> presets)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(presets.ToDictionary(p => p.Name, p => p.Filter), Options));
        File.Move(temp, path, true);
    }
}
