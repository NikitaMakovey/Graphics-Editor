using Avalonia;
using Avalonia.Media;

namespace NewPaint.Figures;

public class RoundRectangle : FillableFigure
{
    public const double DefaultRadius = 30;

    public RoundRectangle()
    {
    }

    public RoundRectangle(Point start, Point end) : base(start, end)
    {
    }

    public override string Kind => "RoundRectangle";

    public double RadiusX { get; set; } = DefaultRadius;

    public double RadiusY { get; set; } = DefaultRadius;

    public override void Draw(DrawingContext context) =>
        context.DrawRectangle(CreateFill(), CreatePen(), Bounds, RadiusX, RadiusY);

    public override string ToSvg()
    {
        var b = Bounds;
        return $"<rect x=\"{F(b.X)}\" y=\"{F(b.Y)}\" width=\"{F(b.Width)}\" height=\"{F(b.Height)}\" rx=\"{F(RadiusX)}\" ry=\"{F(RadiusY)}\" style=\"{SvgStyle()}\" />";
    }

    protected override Figure CreateEmpty() => new RoundRectangle();

    protected override void CopyFrom(Figure source)
    {
        base.CopyFrom(source);
        if (source is RoundRectangle r)
        {
            RadiusX = r.RadiusX;
            RadiusY = r.RadiusY;
        }
    }
}
