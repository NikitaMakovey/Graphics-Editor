using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

public sealed class EllipseTool(Editor editor) : ShapeTool<Ellipse>(editor)
{
    protected override Ellipse Create(Point start, Point end) => new(start, end);
}
