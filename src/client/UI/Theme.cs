using InventoryAutoSorter.Core.Presets;
using UnityEngine;

namespace InventoryAutoSorter.UI;

/// <summary>Colors, styles and small controls for the mod's windows. Sizes are for a screen 1080 high.</summary>
internal static class Theme
{
    public const float Height = 1080f;
    public static readonly Color Panel = new(0.07f, 0.08f, 0.08f, 0.98f), Inset = new(0.12f, 0.13f, 0.13f, 1f),
        Line = new(0.32f, 0.33f, 0.32f, 1f), Control = new(0.2f, 0.21f, 0.21f, 1f), Hover = new(0.29f, 0.3f, 0.3f, 1f),
        Wanted = new(0.2f, 0.45f, 0.24f, 1f), Excluded = new(0.52f, 0.2f, 0.18f, 1f), Selected = new(0.24f, 0.36f, 0.46f, 1f);

    static Matrix4x4 _before;

    public static GUIStyle Label { get; private set; }
    public static GUIStyle Title { get; private set; }
    public static GUIStyle Dim { get; private set; }
    public static GUIStyle Error { get; private set; }
    public static GUIStyle Wrapped { get; private set; }
    static GUIStyle Centered { get; set; }
    static GUIStyle Input { get; set; }

    public static float Width => Screen.width * Height / Screen.height;

    public static void Begin()
    {
        if (Label == null) MakeStyles();
        _before = GUI.matrix;
        float scale = Screen.height / Height;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
    }

    public static void End() => GUI.matrix = _before;

    static void MakeStyles()
    {
        var text = new Color(0.86f, 0.86f, 0.82f);
        Label = Style(15, text, TextAnchor.MiddleLeft);
        Title = Style(20, Color.white, TextAnchor.MiddleLeft);
        Dim = Style(14, new Color(0.62f, 0.62f, 0.58f), TextAnchor.MiddleLeft);
        Error = Style(14, new Color(1f, 0.5f, 0.42f), TextAnchor.UpperLeft);
        Error.wordWrap = true;
        Wrapped = Style(14, text, TextAnchor.UpperLeft);
        Wrapped.wordWrap = true;
        Centered = Style(15, text, TextAnchor.MiddleCenter);
        Input = Style(15, Color.white, TextAnchor.MiddleLeft);
        Input.padding = new RectOffset(6, 6, 0, 0);
        Input.clipping = TextClipping.Clip;
    }

    static GUIStyle Style(int size, Color color, TextAnchor anchor)
    {
        var style = new GUIStyle { fontSize = size, alignment = anchor, font = GUI.skin.font, richText = false, clipping = TextClipping.Clip };
        style.normal.textColor = color;
        return style;
    }

    public static void Fill(Rect rect, Color color) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

    public static void Frame(Rect rect)
    {
        Fill(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Line);
        Fill(rect, Panel);
    }

    public static bool Button(Rect rect, string text, Color? color = null)
    {
        bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
        Fill(rect, color ?? (hover ? Hover : Control));
        if (hover && color != null) Fill(rect, new Color(1f, 1f, 1f, 0.07f));
        return GUI.Button(rect, text, Centered);
    }

    public static string TextBox(Rect rect, string text, string hint = "")
    {
        Fill(rect, Inset);
        text = GUI.TextField(rect, text ?? "", 200, Input);
        if (text.Length == 0) GUI.Label(new Rect(rect.x + 6, rect.y, rect.width - 6, rect.height), hint, Dim);
        return text;
    }

    /// <summary>A button that shows off, wanted (green, +) or excluded (red, -). True when clicked.</summary>
    public static bool ChoiceButton(Rect rect, string text, Choice choice) => Button(rect, choice switch
    {
        Choice.Wanted => "+ " + text,
        Choice.Excluded => "- " + text,
        _ => text,
    }, choice switch { Choice.Wanted => Wanted, Choice.Excluded => Excluded, _ => null });
}
