using EFT.InventoryLogic;
using EFT.UI;
using InventoryAutoSorter.Core.Filters;
using UnityEngine;

namespace InventoryAutoSorter.UI;

/// <summary>A list of presets beside the game's tag window. A click writes the tag; the player still saves it.</summary>
internal sealed class TagHelper
{
    const float W = 300, Row = 28;

    EditTagWindow _window;
    bool _isContainer;
    Vector2 _scroll;

    public bool IsOpen => _window != null && _window.gameObject.activeInHierarchy && _window._tag != null;

    public void Attach(EditTagWindow window, Item item)
    {
        _window = window;
        _isContainer = item.TryCast<CompoundItem>() is { Grids.Length: > 0 };
    }

    string Text
    {
        get => _window._tagInput.text ?? "";
        set => _window._tagInput.text = value;
    }

    public void Draw(bool stashOpen)
    {
        Theme.Begin();
        float height = _isContainer ? 640 : 120;
        var area = new Rect(24, (Theme.Height - height) / 2, W, height);
        Theme.Frame(area);
        float x = area.x + 12, y = area.y + 10, w = W - 24;

        GUI.Label(new Rect(x, y, w, 26), "Sorting", Theme.Title);
        y += 34;
        if (_isContainer) y = DrawPresets(x, y, w, stashOpen);
        DrawLocks(x, y, w);
        Theme.End();
    }

    float DrawPresets(float x, float y, float w, bool stashOpen)
    {
        GUI.Label(new Rect(x, y, w, 22), "This container collects:", Theme.Dim);
        y += 26;
        string current = ContainerTag.Parse(Text).Filter.ToString();
        var presets = Plugin.Presets.All;
        var view = new Rect(x, y, w, 400);
        _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0, 0, w - 18, presets.Count * (Row + 2)));
        for (int i = 0; i < presets.Count; i++)
        {
            string use = new Term(TermKind.Preset, presets[i].Name).ToString();
            bool chosen = current.Equals(use, System.StringComparison.OrdinalIgnoreCase);
            if (Theme.Button(new Rect(0, i * (Row + 2), w - 20, Row), presets[i].Name, chosen ? Theme.Wanted : null))
                Text = ContainerTag.SetFilter(Text, chosen ? "" : use);
        }
        GUI.EndScrollView();
        y += 408;

        // The builder previews the stash, so it needs the stash to be open.
        GUI.enabled = stashOpen;
        if (Theme.Button(new Rect(x, y, w, Row), "Build a filter..."))
            Plugin.Host.OpenBuilder(current, filter => Text = ContainerTag.SetFilter(Text, filter));
        GUI.enabled = true;
        if (Theme.Button(new Rect(x, y + Row + 4, w, Row), "Remove filter")) Text = ContainerTag.SetFilter(Text, "");
        return y + 2 * Row + 14;
    }

    void DrawLocks(float x, float y, float w)
    {
        var tag = ContainerTag.Parse(Text);
        if (Theme.Button(new Rect(x, y, w / 2 - 3, Row), "Pin (@sl)", tag.SortLocked && !tag.MoveLocked ? Theme.Wanted : null))
            Text = SetLock("@sl", tag.SortLocked && !tag.MoveLocked);
        if (Theme.Button(new Rect(x + w / 2 + 3, y, w / 2 - 3, Row), "Lock (@ml)", tag.MoveLocked ? Theme.Wanted : null))
            Text = SetLock("@ml", tag.MoveLocked);
    }

    string SetLock(string word, bool isOn) => ContainerTag.SetLock(Text, isOn ? "" : word);
}
