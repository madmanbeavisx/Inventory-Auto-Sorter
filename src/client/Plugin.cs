using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using InventoryAutoSorter.Config;
using InventoryAutoSorter.Core.Presets;
using InventoryAutoSorter.Game;
using InventoryAutoSorter.Patches;
using InventoryAutoSorter.UI;

namespace InventoryAutoSorter;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("com.sptushonka.core")]
[BepInDependency(BagTags.FikaGuid, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.inventoryautosorter.client";
    public const string Name = "Inventory Auto Sorter";
    public const string Version = "0.4.0";

    internal static new ManualLogSource Log { get; private set; }
    internal static SorterSettings Settings { get; private set; }
    internal static PresetLibrary Presets { get; private set; }
    internal static SorterHost Host { get; private set; }

    public override void Load()
    {
        Log = base.Log;
        Settings = new SorterSettings(Config);
        Presets = new PresetLibrary(new JsonPresetStore(Path.Combine(Path.GetDirectoryName(Config.ConfigFilePath), "InventoryAutoSorter", "presets.json")));
        if (Presets.LoadError != null) Log.LogError(Presets.LoadError);

        ClassInjector.RegisterTypeInIl2Cpp<SorterHost>();
        Host = AddComponent<SorterHost>();

        Guarded("Raising the tag limit", TagLimit.Raise);
        Guarded("Making backpacks and rigs taggable", BagTags.Enable);
        new SortPanelShownPatch().Enable();
        new TagWindowShownPatch().Enable();
        new TagWindowSavedPatch().Enable();
        Log.LogInfo($"{Name} {Version} loaded with {Presets.All.Count} presets.");
    }

    /// <summary>Runs code that was called by the game. An error is logged, never passed on to the game.</summary>
    internal static void Guarded(string what, Action action)
    {
        try { action(); }
        catch (Exception e) { Log.LogError($"{what} failed: {e}"); }
    }
}
