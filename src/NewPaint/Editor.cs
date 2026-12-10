using Avalonia;
using Avalonia.Media;
using NewPaint.Figures;
using NewPaint.Model;

namespace NewPaint;

/// <summary>Property values edited in the side panel for the current selection.</summary>
public sealed record FigureProperties(
    double Thickness,
    LineStyle LineStyle,
    int ZIndex,
    bool IsFilled,
    double RadiusX,
    double RadiusY);

/// <summary>
/// Editor state shared by the tools and the UI. Replaces the static <c>GlobalVars</c>
/// class of the original WPF version.
/// </summary>
public sealed class Editor
{
    private readonly List<Figure> _selection = new();
    private readonly List<Figure> _clipboard = new();

    public Editor()
    {
        Document.Changed += (_, _) => OnChanged();
        Viewport.Changed += (_, _) => OnChanged();
    }

    public Document Document { get; } = new();

    public Viewport Viewport { get; } = new();

    /// <summary>Outline colour ("Current color" in the UI).</summary>
    public Color PrimaryColor { get; set; } = Colors.Black;

    /// <summary>Fill colour used for right-button shapes ("Second color" in the UI).</summary>
    public Color SecondaryColor { get; set; } = Colors.White;

    /// <summary>Size of the canvas control in screen pixels.</summary>
    public Size ViewSize { get; set; }

    /// <summary>Dashed rubber-band rectangle (screen coordinates) shown by the selection and zoom tools.</summary>
    public Rect? RubberBand { get; private set; }

    public IReadOnlyList<Figure> Selection => _selection;

    public bool HasClipboard => _clipboard.Count > 0;

    /// <summary>Anything visible changed: redraw.</summary>
    public event EventHandler? Changed;

    public event EventHandler? SelectionChanged;

    public void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public void SetRubberBand(Rect? rect)
    {
        RubberBand = rect;
        OnChanged();
    }

    // ---- selection -------------------------------------------------------

    public void Select(IEnumerable<Figure> figures)
    {
        _selection.Clear();
        _selection.AddRange(figures);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        OnChanged();
    }

    public void ClearSelection()
    {
        if (_selection.Count == 0)
            return;
        Select([]);
    }

    /// <summary>Select every figure whose control points all lie inside <paramref name="worldArea"/>.</summary>
    public void SelectInside(Rect worldArea) => Select(Document.Figures.Where(f => f.IsInside(worldArea)));

    // ---- edit commands ----------------------------------------------------

    /// <summary>"Clear" button: delete the selection, or everything when nothing is selected.</summary>
    public void DeleteSelectionOrClear()
    {
        if (_selection.Count > 0)
            Document.RemoveAll(_selection);
        else
            Document.Clear();
        ClearSelection();
    }

    public void Undo()
    {
        if (Document.Undo())
            ClearSelection();
    }

    public void Redo()
    {
        if (Document.Redo())
            ClearSelection();
    }

    public void Copy()
    {
        if (_selection.Count == 0)
            return;
        _clipboard.Clear();
        _clipboard.AddRange(_selection.Select(f => f.Clone()));
    }

    public void Cut()
    {
        if (_selection.Count == 0)
            return;
        Copy();
        Document.RemoveAll(_selection);
        ClearSelection();
    }

    /// <summary>Paste the clipboard so that the centroid of its points lands on <paramref name="worldTarget"/>.</summary>
    public void Paste(Point worldTarget)
    {
        if (_clipboard.Count == 0)
            return;

        var points = _clipboard.SelectMany(f => f.Points).ToList();
        var centroid = new Point(points.Average(p => p.X), points.Average(p => p.Y));
        var delta = worldTarget - centroid;

        var pasted = _clipboard.Select(f =>
        {
            var copy = f.Clone();
            copy.Translate(delta);
            return copy;
        }).ToList();

        Document.AddRange(pasted);
        Select(pasted);
    }

    /// <summary>Set the outline colour of the selected figures.</summary>
    public void ApplyStrokeColor(Color color)
    {
        if (_selection.Count == 0)
            return;
        Document.Checkpoint();
        foreach (var f in _selection)
            f.StrokeColor = color;
        Document.OnChanged();
    }

    /// <summary>"Change fill color": set the fill of selected closed shapes to the second colour.</summary>
    public void ApplyFillColor(Color color)
    {
        var shapes = _selection.OfType<FillableFigure>().ToList();
        if (shapes.Count == 0)
            return;
        Document.Checkpoint();
        foreach (var f in shapes)
            f.FillColor = color;
        Document.OnChanged();
    }

    public void ApplyProperties(FigureProperties props)
    {
        if (_selection.Count == 0)
            return;

        Document.Checkpoint();
        foreach (var f in _selection)
        {
            f.Thickness = props.Thickness;
            f.LineStyle = props.LineStyle;
            f.ZIndex = props.ZIndex;
            if (f is FillableFigure fillable)
                fillable.IsFilled = props.IsFilled;
            if (f is RoundRectangle rr)
            {
                rr.RadiusX = props.RadiusX;
                rr.RadiusY = props.RadiusY;
            }
        }
        Document.OnChanged();
    }

    public void NewDrawing()
    {
        Document.Replace([]);
        Viewport.Reset();
        ClearSelection();
    }

    public void Load(IEnumerable<Figure> figures)
    {
        Document.Replace(figures);
        ClearSelection();
    }
}
