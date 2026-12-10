using Avalonia;
using NewPaint.Figures;

namespace NewPaint.Tools;

public sealed class PencilTool(Editor editor) : FigureTool(editor)
{
    protected override Figure CreateFigure(Point worldStart, bool secondaryButton)
    {
        var pencil = new Pencil();
        pencil.Points.Add(worldStart);
        return pencil;
    }

    protected override void UpdateFigure(Figure figure, Point worldPos)
    {
        if (figure.Points[^1] != worldPos)
            figure.Points.Add(worldPos);
    }
}
