using System;
using EFT.UI.DragAndDrop;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace InventoryAutoSorter.UI;

/// <summary>Two copies of the stash's sort button: green sorts into containers, blue opens the filter builder.</summary>
internal sealed class StashButtons
{
    const string OrganizeName = "InventoryAutoSorter.Organize", BuilderName = "InventoryAutoSorter.Builder";
    const float Gap = 4f;

    RectTransform _organize, _builder;

    public void AddTo(GridSortPanel panel, Action organize, Action openBuilder)
    {
        var original = panel._button;
        if (original == null) return;
        _organize = Copy(original, OrganizeName, 1, new Color(0.45f, 1f, 0.5f), organize);
        _builder = Copy(original, BuilderName, 2, new Color(0.45f, 0.75f, 1f), openBuilder);
    }

    static RectTransform Copy(Button original, string name, int place, Color tint, Action onClick)
    {
        var parent = original.transform.parent;
        var existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<RectTransform>();

        var copy = UnityEngine.Object.Instantiate(original.gameObject, parent, false);
        copy.name = name;
        // The sort button may sit on the panel itself; its copy must not act as a second sort panel.
        if (copy.GetComponent<GridSortPanel>() is { } extra && extra != null) UnityEngine.Object.DestroyImmediate(extra);

        var button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)onClick);
        foreach (var image in copy.GetComponentsInChildren<Image>(true)) image.color *= tint;

        var rect = copy.GetComponent<RectTransform>();
        var from = original.GetComponent<RectTransform>();
        if (parent.GetComponent<LayoutGroup>() != null) copy.transform.SetSiblingIndex(original.transform.GetSiblingIndex() + place);
        else rect.anchoredPosition = from.anchoredPosition - new Vector2((from.rect.width + Gap) * place, 0);
        return rect;
    }

    public void DrawTooltip()
    {
        string text = Hovered(_organize) ? "Organize: move items into tagged containers"
            : Hovered(_builder) ? "Filter builder" : null;
        if (text == null) return;
        Theme.Begin();
        var mouse = Event.current.mousePosition;
        var size = new Vector2(Theme.Label.CalcSize(new GUIContent(text)).x + 16, 26);
        var box = new Rect(Mathf.Min(mouse.x + 14, Theme.Width - size.x), mouse.y + 18, size.x, size.y);
        Theme.Fill(box, Theme.Panel);
        GUI.Label(new Rect(box.x + 8, box.y, box.width, box.height), text, Theme.Label);
        Theme.End();
    }

    static bool Hovered(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return false;
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, camera);
    }
}
