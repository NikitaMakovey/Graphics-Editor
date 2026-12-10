using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

public sealed class RoundRectangleTool(Editor editor) : ShapeTool<RoundRectangle>(editor)
{
    protected override RoundRectangle Create(Point start, Point end) => new(start, end);
}
