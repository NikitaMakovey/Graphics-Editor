namespace NewPaint.Model;

/// <summary>
/// Snapshot-based undo/redo stack. The caller records the state *before* a change;
/// undo/redo exchange the current state with the stored one.
/// </summary>
public sealed class UndoRedoHistory<T>
{
    private readonly LinkedList<T> _undo = new();
    private readonly Stack<T> _redo = new();

    public UndoRedoHistory(int capacity = 100)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
    }

    public int Capacity { get; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public int UndoCount => _undo.Count;

    public int RedoCount => _redo.Count;

    /// <summary>Remember <paramref name="stateBeforeChange"/>; any redo branch is discarded.</summary>
    public void Record(T stateBeforeChange)
    {
        _undo.AddLast(stateBeforeChange);
        if (_undo.Count > Capacity)
            _undo.RemoveFirst();
        _redo.Clear();
    }

    public bool TryUndo(T current, out T previous)
    {
        if (_undo.Last is null)
        {
            previous = default!;
            return false;
        }
        previous = _undo.Last.Value;
        _undo.RemoveLast();
        _redo.Push(current);
        return true;
    }

    public bool TryRedo(T current, out T next)
    {
        if (!_redo.TryPop(out next!))
            return false;
        _undo.AddLast(current);
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
