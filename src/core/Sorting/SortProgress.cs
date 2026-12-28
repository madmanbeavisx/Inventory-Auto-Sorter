namespace InventoryAutoSorter.Core.Sorting;

public enum MoveOutcome { NoRoom, Partly, Arrived }

/// <summary>One move to try now. No target means the loose space of the stash.</summary>
public readonly record struct MoveStep(string ItemId, string TargetId);

/// <summary>
/// Goes through a plan step by step and decides what to try next. An item that has to leave its container
/// goes to the loose stash when nothing else has room, and gets a second chance once all others have moved.
/// </summary>
public sealed class SortProgress
{
    const int MaxStackSplits = 50;

    sealed record Attempt(PlannedMove Move, bool IsSecond = false, bool TakenOut = false, bool Partly = false);

    readonly Queue<Attempt> _waiting;
    Attempt _attempt;
    int _place, _splits;

    public SortProgress(IReadOnlyList<PlannedMove> plan)
    {
        _waiting = new Queue<Attempt>(plan.Select(m => new Attempt(m)));
        StartNext();
    }

    /// <summary>What to try now, or null when everything is done.</summary>
    public MoveStep? Current => _attempt == null ? null
        : new MoveStep(_attempt.Move.ItemId, _place < _attempt.Move.TargetIds.Count ? _attempt.Move.TargetIds[_place] : null);

    /// <summary>Items that reached a container that collects them.</summary>
    public int Moved { get; private set; }
    /// <summary>Items that left a container they do not belong in and now lie loose in the stash.</summary>
    public int TakenOut { get; private set; }
    public int DidNotFit { get; private set; }

    /// <summary>Says how the current step went.</summary>
    public void Report(MoveOutcome outcome)
    {
        bool intoStash = Current?.TargetId == null;
        switch (outcome)
        {
            case MoveOutcome.Arrived when intoStash:
                _attempt = _attempt with { TakenOut = true };
                EndAttempt();
                return;
            case MoveOutcome.Arrived:
                Moved++;
                StartNext();
                return;
            case MoveOutcome.Partly:
                _attempt = _attempt with { Partly = true };
                if (++_splits < MaxStackSplits) return;
                break;
        }
        (_place, _splits) = (_place + 1, 0);
        if (_place >= Places(_attempt)) EndAttempt();
    }

    static int Places(Attempt a) => a.Move.TargetIds.Count + (a.Move.Eject && !a.TakenOut ? 1 : 0);

    void EndAttempt()
    {
        var second = _attempt with { IsSecond = true };
        if (_attempt.Move.Eject && !_attempt.IsSecond && Places(second) > 0) _waiting.Enqueue(second);
        else if (_attempt.TakenOut) TakenOut++;
        else if (_attempt.Partly) Moved++;
        else if (!_attempt.Move.Settled) DidNotFit++;
        StartNext();
    }

    void StartNext()
    {
        (_place, _splits) = (0, 0);
        _attempt = _waiting.TryDequeue(out var next) ? next : null;
    }
}
