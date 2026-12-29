using BepInEx.Configuration;
using UnityEngine;

namespace InventoryAutoSorter.Config;

/// <summary>Settings shown in the in-game configuration manager (F12).</summary>
internal sealed class SorterSettings(ConfigFile cfg)
{
    public ConfigEntry<bool> FromBackpack { get; } = cfg.Bind("Sorting", "Unload backpack", true,
        "Also sort the items in the backpack you are wearing.");
    public ConfigEntry<bool> FromPockets { get; } = cfg.Bind("Sorting", "Unload pockets", true,
        "Also sort the items in your pockets.");
    public ConfigEntry<bool> FromRig { get; } = cfg.Bind("Sorting", "Unload rig", true,
        "Also sort the items in the rig you are wearing. Pin items you want to keep in it.");
    public ConfigEntry<bool> FromStashBags { get; } = cfg.Bind("Sorting", "Unpack bags in stash", true,
        "Also sort the items in backpacks and rigs that lie in your stash. Lock a bag to keep it packed.");
    public ConfigEntry<KeyCode> OrganizeKey { get; } = cfg.Bind("Keys", "Organize", KeyCode.None,
        "Optional key that does the same as the green button. Works while the stash is open.");
    public ConfigEntry<KeyCode> BuilderKey { get; } = cfg.Bind("Keys", "Filter builder", KeyCode.F8,
        "Opens the filter builder. Works while the stash is open.");
}
