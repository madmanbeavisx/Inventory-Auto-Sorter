using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using InventoryAutoSorter.Game;
using SPTushonka.Reflection.Patching;

namespace InventoryAutoSorter.Patches;

/// <summary>Adds the mod's buttons next to the stash's own sort button.</summary>
internal sealed class SortPanelShownPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridSortPanel), nameof(GridSortPanel.Show));

    [PatchPostfix]
    private static void Postfix(GridSortPanel __instance, InventoryController controller, CompoundItem item) =>
        Plugin.Guarded("Adding the sort buttons", () =>
        {
            if (!__instance.IsReally<GridSortPanel>() || controller == null || item == null) return;
            if (controller.Inventory?.Stash?.Pointer == item.Pointer) Plugin.Host.StashShown(__instance, controller);
        });
}
