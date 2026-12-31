using System;
using System.Collections.Generic;
using System.Diagnostics;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using InventoryAutoSorter.Core.Sorting;
using SPTushonka.Reflection.Il2Cpp;

namespace InventoryAutoSorter.Game;

/// <summary>
/// Carries out a sort plan with the game's own quick-move, one move at a time, so that stacking,
/// container rules and saving on the server work as if the player had moved the items.
/// </summary>
internal sealed class OrganizeRun(InventoryController controller, InventoryScan scan, IReadOnlyList<PlannedMove> plan)
{
    static readonly TimeSpan FrameBudget = TimeSpan.FromMilliseconds(8);

    readonly SortProgress _progress = new(plan, new ItemLimits(scan.Sortable, scan.Targets));
    Il2CppSystem.Threading.Tasks.Task<IResult> _pending;

    public int Moved => _progress.Moved;
    public int TakenOut => _progress.TakenOut;
    public int DidNotFit => _progress.DidNotFit;
    public int OverLimit => _progress.OverLimit;
    public string Error { get; private set; }
    public bool Finished => Error != null || (_pending == null && _progress.Current == null);

    /// <summary>Continues for a small part of the frame.</summary>
    public void Step()
    {
        var clock = Stopwatch.StartNew();
        while (!Finished && clock.Elapsed < FrameBudget)
        {
            var step = _progress.Current.Value;
            var item = scan.Items[step.ItemId];
            var place = step.TargetId == null ? scan.Stash : scan.Containers[step.TargetId];
            if (_pending == null)
            {
                Start(item, place, step.TargetId == null);
                continue;
            }
            if (!_pending.IsCompleted) return;
            bool ok = !_pending.IsFaulted && !_pending.IsCanceled && _pending.Result is { Failed: false };
            _pending = null;
            if (ok) _progress.Report(HasArrived(item, place) ? MoveOutcome.Arrived : MoveOutcome.Partly);
            else Error = "The server refused a move.";
        }
    }

    void Start(Item item, CompoundItem place, bool isStash)
    {
        // The player can still use or sell things while the sort runs.
        if (item.CurrentAddress == null || (!isStash && place.CurrentAddress == null))
        {
            _progress.Report(MoveOutcome.NoRoom);
            return;
        }
        var found = ItemManipulator.QuickFindAppropriatePlace(item, controller,
            Il2CppConversions.AsIl2CppEnumerable(place), ItemManipulator.EMoveItemOrder.Apply, true);
        if (found.Failed || !controller.CanExecute(found.Value.Cast<IOperationResult>()))
        {
            _progress.Report(MoveOutcome.NoRoom);
            return;
        }
        _pending = controller.TryRunNetworkTransaction(new OperationResult(found.Value.Cast<IOperationResult>()), null);
        if (_pending == null) Error = "The game did not carry out a move.";
    }

    /// <summary>False when only part of a stack was used to top up another; the rest is tried again.</summary>
    static bool HasArrived(Item item, CompoundItem place) => item.StackObjectsCount == 0 || item.CurrentAddress == null
        || item.CurrentAddress.Container?.ParentItem?.Id == place.Id;
}
