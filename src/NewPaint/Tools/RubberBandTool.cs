using Avalonia;

namespace NewPaint.Tools;

/// <summary>Base for tools that drag a dashed rectangle (selection, zoom).</summary>
public abstract class RubberBandTool(Editor editor) : Tool(editor)
{
    private Point _start;
    private Point _end;

    protected Rect ScreenRect => new(
        new Point(Math.Min(_start.X, _end.X), Math.Min(_start.Y, _end.Y)),
        new Point(Math.Max(_start.X, _end.X), Math.Max(_start.Y, _end.Y)));

    protected override void OnPress(Point screen, bool secondaryButton)
    {
        _start = _end = screen;
        Editor.SetRubberBand(ScreenRect);
    }

    protected override void OnDrag(Point screen)
    {
        _end = screen;
        Editor.SetRubberBand(ScreenRect);
    }

    protected override void OnRelease()
    {
        var rect = ScreenRect;
        Editor.SetRubberBand(null);
        Apply(rect);
    }

    protected abstract void Apply(Rect screenRect);
}
