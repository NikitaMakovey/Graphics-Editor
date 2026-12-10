using Avalonia;
using Avalonia.Media;

namespace NewPaint.Figures;

public class Rectangle : FillableFigure
{
    public Rectangle()
    {
    }

    public Rectangle(Point start, Point end) : base(start, end)
    {
    }

    public override string Kind => "Rectangle";

    public override void Draw(DrawingContext context) =>
        context.DrawRectangle(CreateFill(), CreatePen(), Bounds);

    public override string ToSvg()
    {
        var b = Bounds;
        return $"<rect x=\"{F(b.X)}\" y=\"{F(b.Y)}\" width=\"{F(b.Width)}\" height=\"{F(b.Height)}\" style=\"{SvgStyle()}\" />";
    }

    protected override Figure CreateEmpty() => new Rectangle();
}
