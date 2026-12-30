using System.Reflection;
using Comfort.Common;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using InventoryAutoSorter.Game;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;

namespace InventoryAutoSorter.Patches;

/// <summary>
/// The game only offers its pin in the stash. These patches offer the same button for items the player
/// carries, and keep that pin in the mod's own list.
/// </summary>
internal static class CarriedPins
{
    public static void Enable()
    {
        new PinMenuPatch().Enable();
        new PinUsablePatch().Enable();
        new PinClickedPatch().Enable();
        new PinMarkerPatch().Enable();
    }
}

internal sealed class PinMenuPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsActive));

    [PatchPostfix]
    private static void Postfix(ItemContextInteractionsSwitcher __instance, EItemInfoButton button, ref bool __result)
    {
        if (__result || button is not (EItemInfoButton.SetPin or EItemInfoButton.SetUnPin)) return;
        bool show = false;
        Plugin.Guarded("Adding the pin button", () =>
        {
            var item = __instance._item;
            if (__instance.Gameplay || !item.CanBePinnedOnPlayer()) return;
            show = Plugin.Pins.Contains(item.Id) == (button == EItemInfoButton.SetUnPin);
        });
        __result = show;
    }
}

/// <summary>Keeps the button from being greyed out by the game's own rule about places.</summary>
internal sealed class PinUsablePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsInteractive));

    [PatchPostfix]
    private static void Postfix(ItemContextInteractionsSwitcher __instance, EItemInfoButton button, ref IResult __result)
    {
        if (button is not (EItemInfoButton.SetPin or EItemInfoButton.SetUnPin)) return;
        IResult usable = null;
        Plugin.Guarded("Enabling the pin button", () =>
        {
            if (!__instance.Gameplay && __instance._item.CanBePinnedOnPlayer()) usable = SuccessfulResult.New;
        });
        if (usable != null) __result = usable;
    }
}

internal sealed class PinClickedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BaseInventoryItemContextInteractions), nameof(BaseInventoryItemContextInteractions.ExecuteInteractionInternal));

    /// <summary>False when the click was handled here: the game would refuse the pin.</summary>
    [PatchPrefix]
    private static bool Prefix(BaseInventoryItemContextInteractions __instance, EItemInfoButton interaction)
    {
        if (interaction is not (EItemInfoButton.SetPin or EItemInfoButton.SetUnPin)) return true;
        bool handled = false;
        Plugin.Guarded("Pinning an item you carry", () =>
        {
            if (!__instance.IsReally<BaseInventoryItemContextInteractions>()) return;
            var item = __instance.Item;
            // A pin the game itself set is the game's to remove.
            if (item.PinLockState != EItemPinLockState.Free || !item.CanBePinnedOnPlayer()) return;
            handled = true;
            Plugin.Pins.Set(item.Id, interaction == EItemInfoButton.SetPin);
            item.RaiseRefreshEvent(false, false);
        });
        return !handled;
    }
}

/// <summary>
/// Shows the game's own pin background on items that are pinned while carried or worn. Views without
/// that background get a small corner mark instead.
/// </summary>
internal sealed class PinMarkerPatch : ModulePatch
{
    const string MarkName = "InventoryAutoSorterPin";

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridItemView), nameof(GridItemView.UpdateInfo));

    [PatchPostfix]
    private static void Postfix(GridItemView __instance) => Plugin.Guarded("Marking a pinned item", () =>
    {
        if (!__instance.IsReally<GridItemView>()) return;
        var item = __instance.Item;
        bool pinned = item != null && Plugin.Pins.Contains(item.Id) && item.CanBePinnedOnPlayer();
        var background = __instance._pinBackground;
        if (background != null)
        {
            if (pinned) background.SetActive(true);
            return;
        }
        // The game reuses views for other items, so the mark is also switched off here.
        var mark = __instance.transform.Find(MarkName);
        if (mark != null) mark.gameObject.SetActive(pinned);
        else if (pinned) AddMark(__instance.transform);
    });

    static void AddMark(Transform view)
    {
        var mark = new GameObject(MarkName);
        mark.transform.SetParent(view, false);
        var image = mark.AddComponent<Image>();
        image.color = new Color(0.95f, 0.75f, 0.2f, 0.9f);
        image.raycastTarget = false;
        var corner = image.rectTransform;
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(0f, 1f);
        corner.anchoredPosition = new Vector2(3f, -3f);
        corner.sizeDelta = new Vector2(8f, 8f);
    }
}
