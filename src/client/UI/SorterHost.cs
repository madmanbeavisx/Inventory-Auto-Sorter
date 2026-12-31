using System;
using System.Linq;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Sorting;
using InventoryAutoSorter.Game;
using UnityEngine;

namespace InventoryAutoSorter.UI;

/// <summary>Lives as long as the game: runs a sort over several frames and draws the mod's windows.</summary>
public sealed class SorterHost(IntPtr pointer) : MonoBehaviour(pointer)
{
    const float LockDelay = 0.5f;

    readonly StashButtons _buttons = new();
    readonly TagHelper _tagHelper = new();
    readonly FilterBuilder _builder = new();
    readonly SettingsMenu _menu = new();
    GridSortPanel _panel;
    InventoryController _controller;
    OrganizeRun _run;
    int _unclaimed;
    Item _lockItem;
    EItemPinLockState _lockState;
    float _lockAt;
    bool _builderAsked;

    internal bool StashOpen => _panel != null && _panel.gameObject.activeInHierarchy && _controller != null;

    [HideFromIl2Cpp]
    internal void StashShown(GridSortPanel panel, InventoryController controller)
    {
        (_panel, _controller) = (panel, controller);
        _buttons.AddTo(panel, Organize, () => OpenBuilder());
    }

    [HideFromIl2Cpp]
    internal void TagWindowShown(EditTagWindow window, Item item) => _tagHelper.Attach(window, item);

    /// <summary>The game saves the tag first; the lock follows shortly after as its own change.</summary>
    [HideFromIl2Cpp]
    internal void TagSaved(Item item, string oldText, string newText)
    {
        ContainerTag before = ContainerTag.Parse(oldText), now = ContainerTag.Parse(newText);
        if ((before.SortLocked, before.MoveLocked) == (now.SortLocked, now.MoveLocked)) return;
        _lockState = now.MoveLocked ? EItemPinLockState.Locked : now.SortLocked ? EItemPinLockState.Pinned : EItemPinLockState.Free;
        (_lockItem, _lockAt) = (item, Time.unscaledTime + LockDelay);
    }

    [HideFromIl2Cpp]
    internal void TagTooLong(int length) =>
        Warn($"The tag was not saved: it has {length} characters and the limit is {TagLimit.Current}. Use a preset with a shorter name.");

    [HideFromIl2Cpp]
    internal void OpenBuilder(string filter = null, Action<string> useOnContainer = null)
    {
        if (!StashOpen) return;
        Plugin.Guarded("Opening the filter builder", () => _builder.Open(Scan(), filter, useOnContainer));
    }

    /// <summary>Waits for the next frame, because the F12 menu can't be closed while it is being drawn.</summary>
    [HideFromIl2Cpp]
    internal void OpenBuilderFromMenu() => _builderAsked = true;

    [HideFromIl2Cpp]
    InventoryScan Scan() => new(_controller, Plugin.Settings, Plugin.Presets);

    [HideFromIl2Cpp]
    void Organize()
    {
        if (!StashOpen || _run != null) return;
        Plugin.Guarded("Organizing", () =>
        {
            var scan = Scan();
            foreach (var problem in scan.TagProblems) Plugin.Log.LogWarning($"Mistake in a tag. {problem}");
            foreach (string alert in TagProblem.Alerts(scan.TagProblems)) Warn(alert);
            if (scan.Targets.Count == 0)
            {
                Warn("No container has a sorting tag yet. Right-click a container, choose Tag and pick a preset.");
                return;
            }
            if (scan.Targets.TrueForAll(t => t.Locked))
            {
                Warn("Every container with a sorting tag is locked, so there is nowhere to put items.");
                return;
            }
            _run = new OrganizeRun(_controller, scan, SortPlanner.Plan(scan.Sortable, scan.Targets, Plugin.Settings.KeepTogether.Value));
            Plugin.Log.LogInfo($"Organizing {scan.Sortable.Count} items into {scan.Targets.Count} containers.");
            var unclaimed = SortPlanner.Unclaimed(scan.Sortable, scan.Targets);
            _unclaimed = unclaimed.Count;
            if (_unclaimed > 0) Plugin.Log.LogInfo($"Left in bags, no open container collects them: {string.Join(", ", unclaimed.Select(i => i.Facts.Name))}");
        });
    }

    void Update()
    {
        if (_run != null) ContinueRun();
        if (_lockItem != null && Time.unscaledTime >= _lockAt) ApplyLock();
        if (!StashOpen) { _builder.Close(); _builderAsked = false; return; }
        if (_builderAsked)
        {
            _builderAsked = false;
            _menu.Close();
            OpenBuilder();
            return;
        }
        if (_builder.IsOpen || _tagHelper.IsOpen) return;
        bool organize = Pressed(Plugin.Settings.OrganizeKey.Value), build = Pressed(Plugin.Settings.BuilderKey.Value);
        // In the F12 menu, a key press is the player choosing a new key.
        if ((!organize && !build) || _menu.IsOpen) return;
        if (organize) Organize(); else OpenBuilder();
    }

    void OnGUI()
    {
        if (_builder.IsOpen) Plugin.Guarded("The filter builder", _builder.Draw);
        else if (_tagHelper.IsOpen) Plugin.Guarded("The preset list", () => _tagHelper.Draw(StashOpen));
        else if (StashOpen) _buttons.DrawTooltip();
    }

    [HideFromIl2Cpp]
    void ContinueRun()
    {
        var run = _run;
        try { run.Step(); }
        catch (Exception e)
        {
            _run = null;
            Plugin.Log.LogError($"Organizing stopped after {run.Moved} items: {e}");
            Warn($"Organizing stopped after {run.Moved} items. See the log for details.");
            return;
        }
        if (!run.Finished && StashOpen) return;
        _run = null;
        string result = run.Moved == 1 ? "Moved 1 item." : $"Moved {run.Moved} items.";
        if (run.TakenOut > 0) result += $" {run.TakenOut} taken out to your stash.";
        if (run.DidNotFit > 0) result += $" {run.DidNotFit} did not fit.";
        if (run.OverLimit > 0) result += $" {run.OverLimit} not moved: a container already has enough of them.";
        if (_unclaimed > 0) result += $" {_unclaimed} left in bags: no open container collects them.";
        Plugin.Log.LogInfo($"{result} {run.Error}");
        if (run.Error != null) Warn($"{result} {run.Error}"); else Tell(result);
    }

    [HideFromIl2Cpp]
    void ApplyLock()
    {
        var item = _lockItem;
        _lockItem = null;
        Plugin.Guarded("Locking the item", () =>
        {
            // The game has no pin or lock for items the player carries. The sort reads the tag itself.
            if (item.IsCarried()) return;
            if (item.PinLockState != _lockState) ItemUiContext.Instance.SetPinLockState(item, _lockState);
        });
    }

    [HideFromIl2Cpp]
    static bool Pressed(KeyboardShortcut keys) => keys.IsDown();

    [HideFromIl2Cpp]
    static void Tell(string text) => NotificationManager.DisplayMessageNotification(text, ENotificationDurationType.Default,
        ENotificationIconType.Default, new Il2CppSystem.Nullable<Color>(), true);

    [HideFromIl2Cpp]
    static void Warn(string text) => NotificationManager.DisplayWarningNotification(text, ENotificationDurationType.Long);
}
