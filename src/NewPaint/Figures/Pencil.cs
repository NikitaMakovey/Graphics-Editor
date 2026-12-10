using Avalonia;
using Avalonia.Media;

namespace NewPaint.Figures;

/// <summary>Free-hand polyline.</summary>
public class Pencil : Figure
{
    public override string Kind => "Pencil";

    public override void Draw(DrawingContext context)
    {
        if (Points.Count == 0)
            return;

        var pen = CreatePen();
        if (Points.Count == 1)
        {
            // A single click still leaves a visible dot.
            context.DrawLine(pen, Points[0], Points[0] + new Vector(0.01, 0));
            return;
        }

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(Points[0], isFilled: false);
            for (int i = 1; i < Points.Count; i++)
                ctx.LineTo(Points[i]);
            ctx.EndFigure(isClosed: false);
        }
        context.DrawGeometry(null, pen, geometry);
    }

    public override string ToSvg()
    {
        var points = string.Join(" ", Points.Select(p => $"{F(p.X)},{F(p.Y)}"));
        return $"<polyline points=\"{points}\" style=\"fill:none;{SvgStroke()}\" />";
    }

    protected override Figure CreateEmpty() => new Pencil();
}
