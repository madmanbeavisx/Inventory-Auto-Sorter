namespace InventoryAutoSorter.Core.Sorting;

public enum MoveOutcome { NoRoom, Partly, Arrived }

/// <summary>One move to try now. No target means the loose space of the stash.</summary>
public readonly record struct MoveStep(string ItemId, string TargetId);

/// <summary>
/// Goes through a plan step by step and decides what to try next. An item that has to leave its container
/// goes to the loose stash when nothing else has room, and gets a second chance once all others have moved.
/// Items that should lie together wait until their container has room. When full containers wait for each
/// other, one-cell items go to the loose stash for a moment.
/// </summary>
/// <remarks>Limits are checked here and not in the plan, because they depend on which moves worked.</remarks>
public sealed class SortProgress
{
    const int MaxStackSplits = 50;
    /// <summary>Only the smallest items step aside. They fit any gap later, while a larger one could end up lying loose.</summary>
    const int MostCellsAside = 1;
    const string LooseStash = null;

    enum Stage { First, SecondChance, Waiting, StepAside, Last }

    /// <param name="Seen">How many items had left the wanted container when it was last tried.</param>
    sealed record Attempt(PlannedMove Move, Stage Stage = Stage.First, bool TakenOut = false, bool Partly = false,
        bool NoRoom = false, bool OverLimit = false, int Seen = 0, bool CannotStepAside = false)
    {
        public bool MustLeave => Move.Eject && !TakenOut;
    }

    readonly Queue<Attempt> _queue;
    readonly List<Attempt> _waiting = [];
    readonly Dictionary<string, int> _departures = [];
    readonly ItemLimits _limits;
    Attempt _attempt;
    IReadOnlyList<string> _places = [];
    int _place, _splits, _slot;

    public SortProgress(IReadOnlyList<PlannedMove> plan, ItemLimits limits = null)
    {
        _limits = limits;
        _queue = new Queue<Attempt>(plan.Select(m => new Attempt(m)));
        StartNext();
        SkipFullPlaces();
    }

    /// <summary>What to try now, or null when everything is done.</summary>
    public MoveStep? Current => _attempt == null ? null : new MoveStep(_attempt.Move.ItemId, _places[_place]);

    /// <summary>Items that reached a container that collects them.</summary>
    public int Moved { get; private set; }
    /// <summary>Items that left a container they do not belong in and now lie loose in the stash.</summary>
    public int TakenOut { get; private set; }
    public int DidNotFit { get; private set; }
    /// <summary>Items that stayed where they are because the containers have enough of them.</summary>
    public int OverLimit { get; private set; }

    /// <summary>Says how the current step went.</summary>
    public void Report(MoveOutcome outcome)
    {
        if (_attempt == null) return;
        switch (outcome)
        {
            case MoveOutcome.Arrived:
                Arrive(_places[_place]);
                break;
            case MoveOutcome.Partly:
                _attempt = _attempt with { Partly = true };
                if (++_splits < MaxStackSplits) return;
                NextPlace();
                break;
            default:
                _attempt = _attempt with { NoRoom = true };
                NextPlace();
                break;
        }
        SkipFullPlaces();
    }

    void NextPlace() => (_place, _splits) = (_place + 1, 0);

    void Arrive(string place)
    {
        var move = _attempt.Move;
        _limits?.Moved(move.ItemId, place);
        if (!_attempt.TakenOut && move.HomeId != null) _departures[move.HomeId] = Departures(move.HomeId) + 1;
        if (place == LooseStash)
        {
            _attempt = _attempt with { TakenOut = true };
            EndAttempt();
            return;
        }
        // An item that stepped aside and came back has not moved.
        if (place != move.HomeId) Moved++;
        StartNext();
    }

    /// <summary>Passes over containers that have enough of the item, and ends attempts with nothing left to try.</summary>
    void SkipFullPlaces()
    {
        while (_attempt != null)
        {
            // Part of a stack already went in here, so the rest may follow.
            while (_splits == 0 && _place < _places.Count && _places[_place] is { } target
                && _limits?.HasRoom(_attempt.Move.ItemId, target) == false)
            {
                _attempt = _attempt with { OverLimit = true };
                _place++;
            }
            if (_place < _places.Count) return;
            EndAttempt();
        }
    }

    static IReadOnlyList<string> PlacesOf(Attempt a) => a.Stage switch
    {
        Stage.Waiting => [a.Move.WaitFor],
        Stage.StepAside => [LooseStash],
        Stage.First when a.Move.WaitFor != null => WithExit(a, a.Move.TargetIds.TakeWhile(t => t != a.Move.WaitFor).Append(a.Move.WaitFor)),
        // Back to where it came from is better than lying loose.
        Stage.Last when a.TakenOut => [.. a.Move.TargetIds, .. a.Move.Others ?? []],
        _ => WithExit(a, a.Move.TargetIds),
    };

    static IReadOnlyList<string> WithExit(Attempt a, IEnumerable<string> places) => a.MustLeave ? [.. places, LooseStash] : [.. places];

    void EndAttempt()
    {
        var a = _attempt;
        if (a.Move.WaitFor != null && a.Stage != Stage.Last)
        {
            if (a.Stage == Stage.StepAside && !a.TakenOut) a = a with { CannotStepAside = true };
            // Stepping aside says nothing about the wanted container, so what was seen of it stays as it was.
            if (a.Stage != Stage.StepAside) a = a with { Seen = Departures(a.Move.WaitFor) };
            if (a.Stage == Stage.First) _waiting.Add(a); else _waiting.Insert(_slot, a);
        }
        else if (a.Stage == Stage.First && a.Move.Eject && (!a.TakenOut || a.Move.TargetIds.Count > 0)) _queue.Enqueue(a with { Stage = Stage.SecondChance });
        else Count(a);
        StartNext();
    }

    void Count(Attempt a)
    {
        if (a.TakenOut) TakenOut++;
        else if (a.Partly) Moved++;
        else if (a.Move.Settled) { }
        else if (a.OverLimit && !a.NoRoom) OverLimit++;
        else DidNotFit++;
    }

    void StartNext()
    {
        (_place, _splits) = (0, 0);
        _attempt = _queue.TryDequeue(out var next) ? next : NextWaiting();
        _places = _attempt == null ? [] : PlacesOf(_attempt);
    }

    Attempt NextWaiting()
    {
        if (_waiting.Count == 0) return null;
        if (Take(a => Departures(a.Move.WaitFor) > a.Seen) is { } hopeful) return hopeful with { Stage = Stage.Waiting };

        var wanted = _waiting.Select(a => a.Move.WaitFor).ToHashSet();
        if (Take(a => !a.TakenOut && !a.CannotStepAside && a.Move.Cells <= MostCellsAside && a.Move.HomeId != null && wanted.Contains(a.Move.HomeId)) is { } blocker)
            return blocker with { Stage = Stage.StepAside };

        foreach (var a in _waiting) _queue.Enqueue(a with { Stage = Stage.Last });
        _waiting.Clear();
        return _queue.Dequeue();
    }

    Attempt Take(Predicate<Attempt> match)
    {
        int at = _waiting.FindIndex(match);
        if (at < 0) return null;
        var found = _waiting[at];
        _waiting.RemoveAt(at);
        _slot = at;
        return found;
    }

    int Departures(string container) => _departures.GetValueOrDefault(container);
}
