using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using InventoryAutoSorter.Core.Carry;
using UnityEngine;

namespace InventoryAutoSorter.Config;

/// <summary>
/// Settings shown in the in-game configuration manager (F12). The section and key are what the
/// settings file uses, so they never change; the menu shows the category and label instead.
/// </summary>
internal sealed class SorterSettings
{
    // The menu lists categories by alphabet, so the buttons come first.
    const string Actions = "Actions", Keys = "Keys", Leave = "Leave on me", Sources = "Sort items from", Rules = "Sorting rules";

    readonly ConfigFile _cfg;
    readonly Dictionary<CarriedKind, ConfigEntry<bool>> _kinds = [];
    int _order;

    public ConfigEntry<KeyboardShortcut> OrganizeKey { get; }
    public ConfigEntry<KeyboardShortcut> BuilderKey { get; }
    public ConfigEntry<bool> FromBackpack { get; }
    public ConfigEntry<bool> FromRig { get; }
    public ConfigEntry<bool> FromPockets { get; }
    public ConfigEntry<bool> FromSecure { get; }
    public ConfigEntry<bool> FromStashBags { get; }
    public ConfigEntry<bool> KeepTogether { get; }
    public ConfigEntry<bool> LeaveInBackpack { get; }
    public ConfigEntry<string> LeaveFilter { get; }

    /// <summary>What the player wants to keep on them, as filters.</summary>
    public IEnumerable<string> LeaveFilters => _kinds.Where(k => k.Value.Value).Select(k => k.Key.Filter).Append(LeaveFilter.Value);

    public SorterSettings(ConfigFile cfg, Action<ConfigEntryBase> drawButtons)
    {
        _cfg = cfg;
        cfg.Bind("Menu", "Buttons", "", new ConfigDescription("Not a setting. Holds the place of the buttons in the F12 menu.", null,
            new ConfigurationManagerAttributes { Category = Actions, HideSettingName = true, HideDefaultButton = true, CustomDrawer = drawButtons }));

        OrganizeKey = Bind("Keys", "Organize", new KeyboardShortcut(KeyCode.None), Keys, "Sort now",
            "Does the same as the green button. Can be a combination, such as Ctrl + F8. Works while your stash is open.");
        BuilderKey = Bind("Keys", "Filter builder", new KeyboardShortcut(KeyCode.F8), Keys, "Open filter builder",
            "Does the same as the blue button. Can be a combination, such as Ctrl + F8. Works while your stash is open.");

        FromBackpack = Bind("Sorting", "Unload backpack", true, Sources, "My backpack",
            "The backpack you are wearing. Pin the backpack to keep all of it, or pin single items in it.");
        FromRig = Bind("Sorting", "Unload rig", true, Sources, "My rig",
            "The rig you are wearing. Pin the rig to keep all of it, or pin single items in it.");
        FromPockets = Bind("Sorting", "Unload pockets", true, Sources, "My pockets",
            "Pin items you want to keep in your pockets.");
        FromSecure = Bind("Sorting", "Unload secure container", false, Sources, "My secure container",
            "Pin items you want to keep in it.");
        FromStashBags = Bind("Sorting", "Unpack bags in stash", true, Sources, "Backpacks and rigs in my stash",
            "Includes bags inside bags. Lock a bag to keep it packed.");

        KeepTogether = Bind("Sorting", "Keep same items together", false, Rules, "Keep the same items together",
            "When several containers have the same filter, all copies of an item go into one of them if they fit. Other items may change containers to make room.");

        foreach (var kind in CarriedKind.All)
            _kinds[kind] = Bind("Leave on me", kind.Key, false, Leave, kind.Key, kind.Help + " Stays in your rig, pockets and secure container.");
        LeaveFilter = Bind("Leave on me", "Own filter", "", Leave, "Items matching my own filter",
            "The same text as in a tag, without @o. For example: p:Meds; Keys; n:salewa");
        LeaveInBackpack = Bind("Leave on me", "Backpack too", false, Leave, "Also leave these in my backpack",
            "Off: your backpack is emptied, whatever is chosen above. Pinned items always stay.");
    }

    public void Reset()
    {
        foreach (var entry in _cfg.Values) entry.BoxedValue = entry.DefaultValue;
    }

    /// <summary>Settings are listed in the order in which they are bound; the menu puts the highest number first.</summary>
    ConfigEntry<T> Bind<T>(string section, string key, T standard, string category, string label, string help) =>
        _cfg.Bind(section, key, standard, new ConfigDescription(help, null,
            new ConfigurationManagerAttributes { Category = category, DispName = label, Order = --_order }));
}
