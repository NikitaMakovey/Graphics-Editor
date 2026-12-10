using Avalonia;
using Avalonia.Media;

namespace NewPaint.Figures;

public class Line : Figure
{
    public Line()
    {
    }

    public Line(Point start, Point end)
    {
        Points.Add(start);
        Points.Add(end);
    }

    public override string Kind => "Line";

    public Point Start
    {
        get => Points[0];
        set => Points[0] = value;
    }

    public Point End
    {
        get => Points[1];
        set => Points[1] = value;
    }

    public double Length => Point.Distance(Start, End);

    public override void Draw(DrawingContext context) => context.DrawLine(CreatePen(), Start, End);

    public override string ToSvg() =>
        $"<line x1=\"{F(Start.X)}\" y1=\"{F(Start.Y)}\" x2=\"{F(End.X)}\" y2=\"{F(End.Y)}\" style=\"{SvgStroke()}\" />";

    protected override Figure CreateEmpty() => new Line();
}
