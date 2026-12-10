using Avalonia;

namespace NewPaint.Tools;

/// <summary>Drag a rectangle to select every figure lying completely inside it.</summary>
public sealed class SelectionTool(Editor editor) : RubberBandTool(editor)
{
    protected override void Apply(Rect screenRect) =>
        Editor.SelectInside(new Rect(ToWorld(screenRect.TopLeft), ToWorld(screenRect.BottomRight)));
}
