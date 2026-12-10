using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

public sealed class RectangleTool(Editor editor) : ShapeTool<Rectangle>(editor)
{
    protected override Rectangle Create(Point start, Point end) => new(start, end);
}
