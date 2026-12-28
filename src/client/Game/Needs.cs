using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT.Hideout;
using EFT.Quests;
using EFT.UI;
using InventoryAutoSorter.Core.Filters;
using SPTushonka.Reflection.Il2Cpp;

namespace InventoryAutoSorter.Game;

/// <summary>Item templates the player still needs, each with whether only found-in-raid ones count.</summary>
internal sealed class Needs
{
    readonly Dictionary<string, bool> _raidOnly = [];

    public bool Includes(string templateId, bool foundInRaid) =>
        _raidOnly.TryGetValue(templateId, out bool raidOnly) && (foundInRaid || !raidOnly);

    void Add(string templateId, bool raidOnly) =>
        _raidOnly[templateId] = raidOnly && (!_raidOnly.TryGetValue(templateId, out bool known) || known);

    /// <summary>Items for the unfinished steps of started quests, or null when the game has no quests loaded.</summary>
    public static Needs OfQuests(ItemUiContext context)
    {
        var needs = new Needs();
        var book = context.QuestController?.Quests;
        if (book == null) return null;
        foreach (var quest in Il2CppConversions.ToManagedList(book.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Quest>>()))
        {
            if (quest.QuestStatus != EQuestStatus.Started || quest.Conditions == null) continue;
            if (!quest.Conditions.TryGetValue(EQuestStatus.AvailableForFinish, out var steps)) continue;
            foreach (var step in Il2CppConversions.ToManagedList(steps.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Condition>>()))
            {
                var item = step.TryCast<ConditionItem>();
                var targets = item?.target ?? step.TryCast<ConditionLeaveItemAtLocation>()?.target ?? step.TryCast<ConditionPlaceBeacon>()?.target;
                if (targets == null || quest.IsConditionDone(step)) continue;
                foreach (string id in targets) needs.Add(id, item?.onlyFoundInRaid ?? false);
            }
        }
        return needs;
    }

    /// <summary>Items for the next level of each hideout area, or null when the game has no hideout loaded.</summary>
    public static Needs OfHideout()
    {
        var needs = new Needs();
        if (!Singleton<HideoutRepresentation>.Instantiated) return null;
        var areas = Singleton<HideoutRepresentation>.Instance.AreaDatas;
        if (areas == null || areas.Count == 0) return null;
        foreach (var area in areas)
        {
            var requirements = area.NextStage?.Requirements?.Data;
            if (requirements == null || area.Status == EAreaStatus.NoFutureUpgrades) continue;
            foreach (var requirement in requirements)
                if (requirement.TryCast<ItemRequirement>() is { } item) needs.Add(item.TemplateId, item.IsSpawnedInSession);
        }
        return needs;
    }
}
