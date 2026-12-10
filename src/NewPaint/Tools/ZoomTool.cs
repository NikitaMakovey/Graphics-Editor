using Avalonia;

namespace NewPaint.Tools;

/// <summary>Drag a rectangle to zoom it to fill the canvas.</summary>
public sealed class ZoomTool(Editor editor) : RubberBandTool(editor)
{
    /// <summary>Rectangles smaller than this (in pixels) are treated as a click and ignored.</summary>
    private const double MinSize = 4;

    protected override void Apply(Rect screenRect)
    {
        if (screenRect.Width < MinSize || screenRect.Height < MinSize)
            return;
        var world = new Rect(ToWorld(screenRect.TopLeft), ToWorld(screenRect.BottomRight));
        Editor.Viewport.ZoomToArea(world, Editor.ViewSize);
    }
}
