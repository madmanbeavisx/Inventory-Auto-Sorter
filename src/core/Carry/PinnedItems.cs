using System.Text.Json;

namespace InventoryAutoSorter.Core.Carry;

/// <summary>
/// Items the player pinned while carrying them, by item id. The game only has pins for the stash, so
/// these are kept in a file of the mod and never reach the profile or other players.
/// </summary>
public sealed class PinnedItems
{
    readonly string _path;
    readonly int _most;
    readonly List<string> _order = [];
    readonly HashSet<string> _ids = [];

    /// <param name="most">Ids of items that were lost or sold stay in the list, so the oldest are dropped at this number.</param>
    public PinnedItems(string path, int most = 2000)
    {
        (_path, _most) = (path, most);
        if (!File.Exists(path)) return;
        try
        {
            foreach (string id in JsonSerializer.Deserialize<List<string>>(File.ReadAllText(path)) ?? [])
                if (id != null && _ids.Add(id)) _order.Add(id);
        }
        catch (JsonException e)
        {
            string copy = $"{path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(path, copy, true);
            LoadError = $"The list of pinned items could not be read and was copied to {copy}: {e.Message}";
        }
    }

    public string LoadError { get; }

    public bool Contains(string id) => _ids.Contains(id);

    public void Set(string id, bool pinned)
    {
        if (pinned ? !_ids.Add(id) : !_ids.Remove(id)) return;
        if (pinned) _order.Add(id); else _order.Remove(id);
        while (_order.Count > _most)
        {
            _ids.Remove(_order[0]);
            _order.RemoveAt(0);
        }
        Save();
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path));
        string temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_order));
        File.Move(temp, _path, true);
    }
}
