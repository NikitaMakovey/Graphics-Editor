using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

/// <summary>
/// Common behaviour for tools that create a figure by dragging. While the figure is being
/// drawn it sits on top of everything (max Z-index); on release it gets the default Z-index,
/// exactly like the original implementation.
/// </summary>
public abstract class FigureTool : Tool
{
    protected FigureTool(Editor editor) : base(editor)
    {
    }

    protected Figure? Current { get; private set; }

    protected override void OnPress(Point screen, bool secondaryButton)
    {
        Editor.ClearSelection();
        var figure = CreateFigure(ToWorld(screen), secondaryButton);
        figure.StrokeColor = Editor.PrimaryColor;
        figure.ZIndex = int.MaxValue;
        Current = figure;
        Editor.Document.Add(figure);
    }

    protected override void OnDrag(Point screen)
    {
        if (Current is null)
            return;
        UpdateFigure(Current, ToWorld(screen));
        Editor.Document.OnChanged();
    }

    protected override void OnRelease()
    {
        if (Current is null)
            return;
        Current.ZIndex = Figure.DefaultZIndex;
        Current = null;
        Editor.Document.OnChanged();
    }

    protected abstract Figure CreateFigure(Point worldStart, bool secondaryButton);

    protected abstract void UpdateFigure(Figure figure, Point worldPos);
}

/// <summary>Tool for figures defined by two corner points.</summary>
public abstract class TwoPointTool<TFigure> : FigureTool where TFigure : Figure
{
    protected TwoPointTool(Editor editor) : base(editor)
    {
    }

    protected override void UpdateFigure(Figure figure, Point worldPos) => figure.Points[1] = worldPos;
}

/// <summary>
/// Closed shapes: left button draws an outline, right button draws a shape filled
/// with the second colour.
/// </summary>
public abstract class ShapeTool<TFigure> : TwoPointTool<TFigure> where TFigure : FillableFigure
{
    protected ShapeTool(Editor editor) : base(editor)
    {
    }

    protected override Figure CreateFigure(Point worldStart, bool secondaryButton)
    {
        var shape = Create(worldStart, worldStart);
        shape.IsFilled = secondaryButton;
        shape.FillColor = Editor.SecondaryColor;
        return shape;
    }

    protected abstract TFigure Create(Point start, Point end);
}
