using NewPaint.Figures;

namespace NewPaint.Model;

/// <summary>The document: an ordered list of figures plus its undo/redo history.</summary>
public sealed class Document
{
    private List<Figure> _figures = new();
    private readonly UndoRedoHistory<List<Figure>> _history = new();

    public IReadOnlyList<Figure> Figures => _figures;

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    /// <summary>Raised after any change to the figure list (including undo/redo/load).</summary>
    public event EventHandler? Changed;

    /// <summary>Figures in paint order: ascending Z-index, ties keep insertion order.</summary>
    public IEnumerable<Figure> InPaintOrder() => _figures.OrderBy(f => f.ZIndex);

    /// <summary>Call before mutating figures so the change can be undone.</summary>
    public void Checkpoint() => _history.Record(Snapshot());

    public void Add(Figure figure)
    {
        Checkpoint();
        _figures.Add(figure);
        OnChanged();
    }

    /// <summary>Adds a figure without recording history (use after an explicit <see cref="Checkpoint"/>).</summary>
    internal void AddWithoutCheckpoint(Figure figure)
    {
        _figures.Add(figure);
        OnChanged();
    }

    public void AddRange(IEnumerable<Figure> figures)
    {
        Checkpoint();
        _figures.AddRange(figures);
        OnChanged();
    }

    public int RemoveAll(IReadOnlyCollection<Figure> figures)
    {
        if (figures.Count == 0)
            return 0;
        Checkpoint();
        var set = new HashSet<Figure>(figures, ReferenceEqualityComparer.Instance);
        var removed = _figures.RemoveAll(set.Contains);
        OnChanged();
        return removed;
    }

    public void Clear()
    {
        if (_figures.Count == 0)
            return;
        Checkpoint();
        _figures.Clear();
        OnChanged();
    }

    /// <summary>Replace the whole document (e.g. after loading a file); history is reset.</summary>
    public void Replace(IEnumerable<Figure> figures)
    {
        _figures = figures.ToList();
        _history.Clear();
        OnChanged();
    }

    public bool Undo()
    {
        if (!_history.TryUndo(_figures, out var previous))
            return false;
        _figures = previous;
        OnChanged();
        return true;
    }

    public bool Redo()
    {
        if (!_history.TryRedo(_figures, out var next))
            return false;
        _figures = next;
        OnChanged();
        return true;
    }

    /// <summary>Notify listeners that figures were edited in place.</summary>
    public void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private List<Figure> Snapshot() => _figures.Select(f => f.Clone()).ToList();
}
