using System;
using BepInEx.Configuration;

namespace InventoryAutoSorter.Config;

/// <summary>
/// How a setting looks in the F12 menu. The menu finds this class by its name and copies its public
/// fields; it ignores properties. Names here must match the menu's own.
/// </summary>
internal sealed class ConfigurationManagerAttributes
{
    public string Category;
    public string DispName;
    public int? Order;
    public bool? HideSettingName;
    public bool? HideDefaultButton;
    public Action<ConfigEntryBase> CustomDrawer;
}
