using System.Reflection;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using InventoryAutoSorter.Game;
using SPTushonka.Reflection.Patching;

namespace InventoryAutoSorter.Patches;

/// <summary>
/// Lets backpacks and rigs have a tag. The game only gives one to cases, but shows, saves and loads it
/// for any item that has the tag component.
/// </summary>
internal static class BagTags
{
    public const string FikaGuid = "com.fika.core";

    public static void Enable()
    {
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaGuid))
        {
            if (FikaSendsItemPatch.Target == null)
            {
                // Players without this mod could not read a bag with a tag.
                Plugin.Log.LogWarning("This Fika version sends items differently, so backpacks and rigs can't be tagged.");
                return;
            }
            new FikaSendsItemPatch().Enable();
        }
        new BagCreatedPatch().Enable();
        new BagMenuPatch().Enable();
    }
}

/// <summary>
/// Adds the tag component while the item is being made, before its saved tag is read. This is the base
/// constructor on purpose: the game's compiler merged the backpack's own one into its caller.
/// </summary>
internal sealed class BagCreatedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Constructor(typeof(SearchableItem), [typeof(string), typeof(SearchableItemTemplate)]);

    [PatchPostfix]
    private static void Postfix(SearchableItem __instance) => Plugin.Guarded("Making a bag taggable", () =>
    {
        if (__instance.IsBag() && __instance.Tag() == null)
            __instance.Components.Add(new TagComponent(__instance).Cast<IItemComponent>());
    });
}

/// <summary>Shows the game's own tag buttons in the right-click menu of bags, by the same rules as for cases.</summary>
internal sealed class BagMenuPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsActive));

    [PatchPostfix]
    private static void Postfix(ItemContextInteractionsSwitcher __instance, EItemInfoButton button, ref bool __result)
    {
        if (__result || button is not (EItemInfoButton.Tag or EItemInfoButton.ResetTag)) return;
        bool show = false;
        Plugin.Guarded("Adding the tag button", () =>
        {
            var item = __instance._item;
            if (!item.IsBag() || !__instance.Examined || __instance.Gameplay || item.Tag() is not { } tag) return;
            show = button == EItemInfoButton.Tag || !string.IsNullOrEmpty(tag.Name);
        });
        __result = show;
    }
}

/// <summary>Leaves the tag out when Fika sends a bag to other players: without this mod they could not read it.</summary>
internal sealed class FikaSendsItemPatch : ModulePatch
{
    public static MethodInfo Target =>
        AccessTools.Method(AccessTools.TypeByName("Fika.Core.Networking.EFTSerializationExtensions"), "PutEFTItemDescriptor");

    protected override MethodBase GetTargetMethod() => Target;

    [PatchPrefix]
    private static void Prefix(ItemDescriptor __1) => Plugin.Guarded("Preparing a bag for other players", () =>
    {
        var components = __1?.Components;
        if (components == null) return;
        for (int i = components.Count - 1; i >= 0; i--)
            if (components[i].TryCast<TagComponentDescriptor>() != null && IsBag(__1)) components.RemoveAt(i);
    });

    static bool IsBag(ItemDescriptor sent) =>
        Singleton<ItemFactory>.Instance.ItemTemplates.TryGetValue(sent.TemplateId, out var template)
        && (template.TryCast<BackpackTemplate>() != null || template.TryCast<VestTemplate>() != null);
}
