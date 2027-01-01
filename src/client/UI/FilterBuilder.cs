using System;
using System.Collections.Generic;
using System.Linq;
using InventoryAutoSorter.Core.Categories;
using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;
using InventoryAutoSorter.Game;
using UnityEngine;

namespace InventoryAutoSorter.UI;

/// <summary>
/// The window for making filters by clicking. Every choice goes from off to wanted to excluded, and
/// the right side lists the player's own items that match so far.
/// </summary>
internal sealed class FilterBuilder
{
    const float W = 1240, H = 780, Row = 28, Pad = 14;
    static readonly string[] Tabs = ["Categories", "Ammo", "Names", "More"];

    readonly InputShield _shield = new();
    readonly HashSet<string> _expanded = [];
    IReadOnlyList<ItemFacts> _items;
    CategoryCatalog _categories;
    FilterCompiler _compiler;
    Action<string> _useOnContainer;
    FilterDraft _draft;
    int _tab;
    string _name = "", _search = "", _newName = "", _min = "", _max = "", _most = "", _message = "";
    Vector2 _presetScroll, _pageScroll, _matchScroll;

    string _previewed;
    IReadOnlyList<string> _errors = [];
    List<string> _matches = [];
    int _matchCount;

    public bool IsOpen { get; private set; }

    public void Open(InventoryScan scan, string filter, Action<string> useOnContainer)
    {
        _items = scan.Sortable.Select(i => i.Facts).ToList();
        _categories = scan.Facts.Categories;
        _compiler = scan.Facts.CompilerFor(Plugin.Presets);
        _useOnContainer = useOnContainer;
        var used = FilterExpression.Parse(filter).Rules is [[{ Kind: TermKind.Preset, Negated: false } only]]
            ? Plugin.Presets.Find(only.Value) : null;
        Edit(used ?? new Preset("", filter ?? ""));
        IsOpen = true;
        _shield.Show(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _shield.Show(false);
        GUIUtility.keyboardControl = 0;
    }

    void Edit(Preset preset)
    {
        _name = preset.Name;
        _draft = new FilterDraft(preset.Filter, _categories.Canonical);
        (_message, _previewed) = ("", null);
        GUIUtility.keyboardControl = 0;
        ReadLimits();
    }

    void ReadLimits()
    {
        _min = Limit(TermKind.MinValue);
        _max = Limit(TermKind.MaxValue);
        _most = Limit(TermKind.Limit);
        string Limit(TermKind kind) => _draft.Current.Terms.FirstOrDefault(t => t.Kind == kind)?.Value ?? "";
    }

    public void Draw()
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            Event.current.Use();
            Close();
            return;
        }
        Theme.Begin();
        var area = new Rect((Theme.Width - W) / 2, (Theme.Height - H) / 2, W, H);
        Theme.Frame(area);
        GUI.Label(new Rect(area.x + Pad, area.y + 8, 400, 30), "Filter builder", Theme.Title);
        if (Theme.Button(new Rect(area.xMax - 96, area.y + 10, 82, Row), "Close")) Close();

        float top = area.y + 50, height = H - 64;
        DrawPresets(new Rect(area.x + Pad, top, 240, height));
        DrawEditor(new Rect(area.x + Pad + 254, top, 600, height));
        DrawPreview(new Rect(area.x + Pad + 868, top, W - 868 - 2 * Pad, height));
        Theme.End();
    }

    // Left: presets

    void DrawPresets(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 24), "Presets (* = yours)", Theme.Dim);
        var presets = Plugin.Presets.All;
        var view = new Rect(r.x, r.y + 28, r.width, r.height - 28 - 4 * (Row + 6));
        _presetScroll = GUI.BeginScrollView(view, _presetScroll, new Rect(0, 0, r.width - 18, presets.Count * (Row + 2)));
        for (int i = 0; i < presets.Count; i++)
        {
            var preset = presets[i];
            bool open = preset.Name.Equals(_name, StringComparison.OrdinalIgnoreCase);
            string label = Plugin.Presets.IsOwn(preset.Name) ? "* " + preset.Name : preset.Name;
            if (Theme.Button(new Rect(0, i * (Row + 2), r.width - 20, Row), label, open ? Theme.Selected : null)) Edit(preset);
        }
        GUI.EndScrollView();

        float y = view.yMax + 6;
        if (Theme.Button(new Rect(r.x, y, r.width, Row), "New filter")) Edit(new Preset("", ""));
        y += Row + 6;
        if (Theme.Button(new Rect(r.x, y, r.width, Row), "Copy to share")) Copy();
        y += Row + 6;
        if (Theme.Button(new Rect(r.x, y, r.width, Row), "Paste shared filter")) Paste();
        y += Row + 6;
        GUI.enabled = Plugin.Presets.IsOwn(_name);
        if (Theme.Button(new Rect(r.x, y, r.width, Row), "Delete")) Delete();
        GUI.enabled = true;
    }

    void Copy()
    {
        if (_draft.ToString().Length == 0) { _message = "Choose at least one filter first."; return; }
        GUIUtility.systemCopyBuffer = PresetText.Export(new Preset(_name.Trim().Length > 0 ? _name.Trim() : "Shared filter", _draft.ToString()));
        _message = "Copied. Others can use \"Paste shared filter\".";
    }

    void Paste()
    {
        var preset = PresetText.Import(GUIUtility.systemCopyBuffer);
        if (preset == null) { _message = "The clipboard does not hold a shared filter."; return; }
        Edit(preset);
        _message = "Pasted. Press Save preset to keep it.";
    }

    void Delete()
    {
        string name = _name;
        string problem = Plugin.Presets.Delete(name);
        if (problem == null) Edit(Plugin.Presets.Find(name) ?? new Preset("", ""));
        _message = problem ?? $"Deleted your \"{name}\".";
    }

    // Middle: the filter

    void DrawEditor(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, 60, Row), "Name", Theme.Dim);
        _name = Theme.TextBox(new Rect(r.x + 60, r.y, r.width - 200, Row), _name, "Name this preset");
        if (Theme.Button(new Rect(r.xMax - 130, r.y, 130, Row), "Save preset", Theme.Selected)) Save();

        DrawRules(new Rect(r.x, r.y + Row + 8, r.width, Row));

        float y = r.y + 2 * (Row + 8), tab = r.width / Tabs.Length;
        for (int i = 0; i < Tabs.Length; i++)
            if (Theme.Button(new Rect(r.x + i * tab, y, tab - 3, Row), Tabs[i], _tab == i ? Theme.Selected : null))
                (_tab, _pageScroll) = (i, Vector2.zero);

        y += Row + 10;
        var page = new Rect(r.x, y, r.width, r.yMax - y - 26);
        switch (_tab)
        {
            case 0: DrawCategories(page); break;
            case 1: DrawCalibers(page); break;
            case 2: DrawNames(page); break;
            default: DrawMore(page); break;
        }
        GUI.Label(new Rect(r.x, r.yMax - 22, r.width, 22), "Click once for wanted (+), twice for excluded (-), three times to clear.", Theme.Dim);
    }

    void Save()
    {
        string problem = Plugin.Presets.Save(new Preset(_name, _draft.ToString()));
        _message = problem ?? $"Saved \"{_name.Trim()}\". Containers that use it follow the change.";
        _previewed = null;
    }

    /// <summary>Rules are alternatives: an item needs to pass only one.</summary>
    void DrawRules(Rect r)
    {
        float x = r.x;
        for (int i = 0; i < _draft.RuleCount; i++, x += 88)
            if (Theme.Button(new Rect(x, r.y, 84, Row), $"{(i == 0 ? "" : "or ")}Rule {i + 1}", i == _draft.Index ? Theme.Selected : null))
            {
                _draft.Select(i);
                ReadLimits();
            }
        if (_draft.RuleCount < 4 && Theme.Button(new Rect(x, r.y, 84, Row), "+ or..."))
        {
            _draft.AddRule();
            ReadLimits();
        }
        if (_draft.RuleCount > 1 && Theme.Button(new Rect(r.xMax - 110, r.y, 110, Row), "Remove rule"))
        {
            _draft.RemoveCurrent();
            ReadLimits();
        }
    }

    void DrawCategories(Rect r)
    {
        _search = Theme.TextBox(new Rect(r.x, r.y, r.width, Row), _search, "Search categories");
        var rows = new List<(Category Category, int Depth)>();
        if (_search.Trim().Length > 0)
            rows.AddRange(_categories.All.Where(c => _categories.DisplayName(c.Id).Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => _categories.DisplayName(c.Id)).Select(c => (c, 0)));
        else AddRows(rows, _categories.Roots, 0);

        var view = new Rect(r.x, r.y + Row + 6, r.width, r.height - Row - 6);
        _pageScroll = GUI.BeginScrollView(view, _pageScroll, new Rect(0, 0, r.width - 18, rows.Count * (Row + 2)));
        for (int i = 0; i < rows.Count; i++)
        {
            var (category, depth) = rows[i];
            float x = depth * 24, y = i * (Row + 2);
            if (_search.Trim().Length == 0 && _categories.ChildrenOf(category.Id).Any())
            {
                bool open = _expanded.Contains(category.Id);
                if (Theme.Button(new Rect(x, y, Row, Row), open ? "v" : ">"))
                {
                    if (open) _expanded.Remove(category.Id); else _expanded.Add(category.Id);
                }
            }
            string term = _categories.TermFor(category.Id);
            if (Theme.ChoiceButton(new Rect(x + Row + 4, y, r.width - x - Row - 26, Row), LabelOf(category, term),
                    _draft.Current.StateOf(TermKind.Category, term)))
                _draft.Current.Cycle(TermKind.Category, term);
        }
        GUI.EndScrollView();
    }

    /// <summary>In search results a shared name such as "Factory" needs its parent to be told apart.</summary>
    string LabelOf(Category category, string term) => _search.Trim().Length > 0 && term.Contains(CategoryCatalog.PathSeparator)
        ? $"{_categories.DisplayName(category.Parent)} / {_categories.DisplayName(category.Id)}" : _categories.DisplayName(category.Id);

    void AddRows(List<(Category, int)> rows, IEnumerable<Category> categories, int depth)
    {
        foreach (var c in categories.OrderBy(c => _categories.DisplayName(c.Id)))
        {
            rows.Add((c, depth));
            if (_expanded.Contains(c.Id)) AddRows(rows, _categories.ChildrenOf(c.Id), depth + 1);
        }
    }

    void DrawCalibers(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 24), "Matches loose rounds and ammo packs, not weapons or magazines.", Theme.Dim);
        const int columns = 4;
        float w = r.width / columns;
        for (int i = 0; i < Calibers.Known.Count; i++)
        {
            string label = Calibers.Known[i].Label;
            var at = new Rect(r.x + i % columns * w, r.y + 32 + i / columns * (Row + 6), w - 6, Row);
            if (Theme.ChoiceButton(at, label, _draft.Current.StateOf(TermKind.Caliber, label))) _draft.Current.Cycle(TermKind.Caliber, label);
        }
    }

    void DrawNames(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 24), "Match items by any part of their name.", Theme.Dim);
        _newName = Theme.TextBox(new Rect(r.x, r.y + 30, r.width - 110, Row), _newName, "For example: bolts");
        GUI.enabled = _newName.Trim().Length > 0;
        if (Theme.Button(new Rect(r.xMax - 100, r.y + 30, 100, Row), "Add"))
        {
            if (_draft.Current.StateOf(TermKind.Name, _newName.Trim()) == Choice.Off) _draft.Current.Cycle(TermKind.Name, _newName);
            _newName = "";
        }
        GUI.enabled = true;

        float y = r.y + 72;
        foreach (var term in _draft.Current.Terms.Where(t => t.Kind == TermKind.Name).ToList())
        {
            if (y + Row > r.yMax) break;
            if (Theme.ChoiceButton(new Rect(r.x, y, r.width - 110, Row), term.Value, _draft.Current.StateOf(TermKind.Name, term.Value)))
                _draft.Current.Cycle(TermKind.Name, term.Value);
            if (Theme.Button(new Rect(r.xMax - 100, y, 100, Row), "Remove")) _draft.Current.Remove(term);
            y += Row + 6;
        }
    }

    void DrawMore(Rect r)
    {
        float y = r.y;
        Toggle("Found in raid", TermKind.FoundInRaid, "");
        Toggle("Needed for a quest you have started", TermKind.Need, Term.Quest);
        Toggle("Needed for the next hideout upgrades", TermKind.Need, Term.Hideout);
        Toggle("On your wishlist", TermKind.Need, Term.Wishlist);

        y += 12;
        GUI.Label(new Rect(r.x, y, r.width, 24), "Value per slot in roubles (handbook price, not flea market)", Theme.Dim);
        y += 30;
        _min = Amount(new Rect(r.x, y, 200, Row), "More than", _min, TermKind.MinValue);
        _max = Amount(new Rect(r.x + 300, y, 200, Row), "Less than", _max, TermKind.MaxValue);

        y += Row + 16;
        GUI.Label(new Rect(r.x, y, r.width, 24), "How many of the same item a container keeps (1 = one of each)", Theme.Dim);
        y += 30;
        _most = Amount(new Rect(r.x, y, 200, Row), "At most", _most, TermKind.Limit, "No limit");

        y += Row + 16;
        GUI.Label(new Rect(r.x, y, r.width, 24), "Start from another preset", Theme.Dim);
        y += 30;
        const int columns = 3;
        float w = r.width / columns;
        var presets = Plugin.Presets.All.Where(p => !p.Name.Equals(_name.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        int rows = (presets.Count + columns - 1) / columns;
        _pageScroll = GUI.BeginScrollView(new Rect(r.x, y, r.width, r.yMax - y), _pageScroll, new Rect(0, 0, r.width - 18, rows * (Row + 4)));
        for (int i = 0; i < presets.Count; i++)
        {
            string name = presets[i].Name;
            if (Theme.ChoiceButton(new Rect(i % columns * (w - 7), i / columns * (Row + 4), w - 12, Row), name, _draft.Current.StateOf(TermKind.Preset, name)))
                _draft.Current.Cycle(TermKind.Preset, name);
        }
        GUI.EndScrollView();

        void Toggle(string text, TermKind kind, string value)
        {
            if (Theme.ChoiceButton(new Rect(r.x, y, r.width, Row), text, _draft.Current.StateOf(kind, value))) _draft.Current.Cycle(kind, value);
            y += Row + 6;
        }
    }

    string Amount(Rect r, string label, string text, TermKind kind, string hint = "20000 or 20k")
    {
        GUI.Label(new Rect(r.x, r.y, 84, r.height), label, Theme.Label);
        string typed = Theme.TextBox(new Rect(r.x + 84, r.y, r.width - 40, r.height), text, hint);
        if (typed != text) _message = _draft.Current.SetText(kind, typed) ? "" : $"\"{typed}\" is not an amount that can be used here.";
        return typed;
    }

    // Right: what it does

    void DrawPreview(Rect r)
    {
        Refresh();
        GUI.Label(new Rect(r.x, r.y, r.width, 24), "Filter", Theme.Dim);
        Theme.Fill(new Rect(r.x, r.y + 26, r.width, 84), Theme.Inset);
        GUI.Label(new Rect(r.x + 6, r.y + 30, r.width - 12, 76), _draft.ToString().Length > 0 ? _draft.ToString() : "Nothing chosen yet.", Theme.Wrapped);

        GUI.Label(new Rect(r.x, r.y + 118, r.width, 60), _errors.Count > 0 ? string.Join("\n", _errors) : _message,
            _errors.Count > 0 ? Theme.Error : Theme.Wrapped);

        GUI.Label(new Rect(r.x, r.y + 184, r.width, 24), $"Matches {_matchCount} of your {_items.Count} items", Theme.Label);
        float bottom = _useOnContainer == null ? 0 : Row + 10;
        var view = new Rect(r.x, r.y + 212, r.width, r.height - 212 - bottom);
        Theme.Fill(view, Theme.Inset);
        _matchScroll = GUI.BeginScrollView(view, _matchScroll, new Rect(0, 0, r.width - 18, _matches.Count * 24));
        int first = Mathf.Max(0, (int)(_matchScroll.y / 24)), last = Mathf.Min(_matches.Count, first + (int)(view.height / 24) + 2);
        for (int i = first; i < last; i++) GUI.Label(new Rect(6, i * 24, r.width - 26, 24), _matches[i], Theme.Label);
        GUI.EndScrollView();

        if (_useOnContainer == null) return;
        GUI.enabled = _draft.ToString().Length > 0 && _errors.Count == 0;
        if (Theme.Button(new Rect(r.x, r.yMax - Row, r.width, Row), "Use on this container", Theme.Wanted)) Use();
        GUI.enabled = true;
    }

    /// <summary>A saved preset is used by name, so that later changes to it reach the container.</summary>
    void Use()
    {
        string filter = _draft.ToString();
        var saved = Plugin.Presets.Find(_name);
        _useOnContainer(saved != null && saved.Filter == filter ? new Term(TermKind.Preset, saved.Name).ToString() : filter);
        Close();
    }

    void Refresh()
    {
        string filter = _draft.ToString();
        if (filter == _previewed) return;
        _previewed = filter;
        var compiled = _compiler.Compile(FilterExpression.Parse(filter));
        _errors = compiled.Errors;
        var hits = _items.Where(i => compiled.Match(i).IsMatch).ToList();
        _matchCount = hits.Count;
        _matches = hits.GroupBy(i => i.Name).OrderBy(g => g.Key)
            .Select(g => g.Count() == 1 ? g.Key : $"{g.Key} (x{g.Count()}{LimitOf(g.First())})").ToList();
        _matchScroll = Vector2.zero;

        string LimitOf(ItemFacts item) => compiled.Match(item).Limit is { } most ? $", keeps {most}" : "";
    }
}
