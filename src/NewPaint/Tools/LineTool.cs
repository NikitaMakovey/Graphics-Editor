using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

public sealed class LineTool(Editor editor) : TwoPointTool<Line>(editor)
{
    protected override Figure CreateFigure(Point worldStart, bool secondaryButton) => new Line(worldStart, worldStart);
}
