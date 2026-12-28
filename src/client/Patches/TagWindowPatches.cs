using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using InventoryAutoSorter.Game;
using SPTushonka.Reflection.Patching;

namespace InventoryAutoSorter.Patches;

/// <summary>Makes room for a filter in the game's tag window, and shows the preset list beside it.</summary>
internal sealed class TagWindowShownPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(EditTagWindow), nameof(EditTagWindow.Show),
        [typeof(TagComponent)]);

    // Before the window fills its text box, which would cut off a tag that is over the limit.
    [PatchPrefix]
    private static void Prefix(EditTagWindow __instance) => Plugin.Guarded("Preparing the tag window", () =>
    {
        if (__instance.IsReally<EditTagWindow>()) __instance._tagInput.characterLimit = TagLimit.Current;
    });

    [PatchPostfix]
    private static void Postfix(EditTagWindow __instance, TagComponent tagComponent) => Plugin.Guarded("Opening the preset list", () =>
    {
        if (__instance.IsReally<EditTagWindow>()) Plugin.Host.TagWindowShown(__instance, tagComponent.Item);
    });
}

/// <summary>Turns @sl and @ml in a saved tag into the game's own pin and lock.</summary>
internal sealed class TagWindowSavedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(EditTagWindow), nameof(EditTagWindow.Save));

    [PatchPrefix]
    private static void Prefix(EditTagWindow __instance) => Plugin.Guarded("Reading the saved tag", () =>
    {
        if (!__instance.IsReally<EditTagWindow>() || __instance._tag == null) return;
        string text = __instance._tagInput.text ?? "";
        // The game would only write this to its log and close the window.
        if (text.Length > TagLimit.Current) Plugin.Host.TagTooLong(text.Length);
        else Plugin.Host.TagSaved(__instance._tag.Item, __instance._tag.Name, text);
    });
}
