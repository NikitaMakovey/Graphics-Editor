using Avalonia;
using Avalonia.Media;

namespace NewPaint.Figures;

/// <summary>Ellipse inscribed in the rectangle spanned by its two control points.</summary>
public class Ellipse : FillableFigure
{
    public Ellipse()
    {
    }

    public Ellipse(Point start, Point end) : base(start, end)
    {
    }

    public override string Kind => "Ellipse";

    public Point Center => Bounds.Center;

    public double RadiusX => Bounds.Width / 2;

    public double RadiusY => Bounds.Height / 2;

    public override void Draw(DrawingContext context) =>
        context.DrawEllipse(CreateFill(), CreatePen(), Center, RadiusX, RadiusY);

    public override string ToSvg() =>
        $"<ellipse cx=\"{F(Center.X)}\" cy=\"{F(Center.Y)}\" rx=\"{F(RadiusX)}\" ry=\"{F(RadiusY)}\" style=\"{SvgStyle()}\" />";

    protected override Figure CreateEmpty() => new Ellipse();
}
