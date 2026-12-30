using System;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace InventoryAutoSorter.UI;

/// <summary>The mod's part of the F12 menu: draws its buttons, and tells whether the menu is open.</summary>
internal sealed class SettingsMenu
{
    const string MenuGuid = "com.bepis.bepinex.configurationmanager";

    object _menu;
    PropertyInfo _open;
    bool _searched;

    /// <summary>False when the menu is missing or works differently.</summary>
    public bool IsOpen => Find() && (bool)_open.GetValue(_menu);

    public void Close()
    {
        if (IsOpen) _open.SetValue(_menu, false);
    }

    /// <summary>The menu calls this for the row with the buttons.</summary>
    public static void DrawButtons(ConfigEntryBase _)
    {
        bool enabled = GUI.enabled, ready = Plugin.Host != null && Plugin.Host.StashOpen;
        GUILayout.BeginVertical();
        GUI.enabled = enabled && ready;
        if (GUILayout.Button(ready ? "Open filter builder" : "Open filter builder (open your stash first)")) Plugin.Host.OpenBuilderFromMenu();
        GUI.enabled = enabled;
        if (GUILayout.Button("Reset these settings to default")) Plugin.Guarded("Resetting the settings", Plugin.Settings.Reset);
        GUILayout.EndVertical();
    }

    bool Find()
    {
        if (_searched) return _open != null;
        _searched = true;
        Plugin.Guarded("Finding the F12 menu", () =>
        {
            if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(MenuGuid, out var info)) return;
            _menu = info.Instance;
            var open = _menu?.GetType().GetProperty("DisplayingWindow");
            if (open?.PropertyType == typeof(bool) && open.CanRead && open.CanWrite) _open = open;
        });
        return _open != null;
    }
}
