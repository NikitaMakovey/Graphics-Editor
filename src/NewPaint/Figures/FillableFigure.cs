using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace NewPaint.Figures;

/// <summary>A closed two-point shape (rectangle, rounded rectangle, ellipse) that can be filled.</summary>
public abstract class FillableFigure : Figure
{
    protected FillableFigure()
    {
    }

    protected FillableFigure(Point start, Point end)
    {
        Points.Add(start);
        Points.Add(end);
    }

    public bool IsFilled { get; set; }

    public Color FillColor { get; set; } = Colors.White;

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

    protected IBrush? CreateFill() => IsFilled ? new ImmutableSolidColorBrush(FillColor) : null;

    protected string SvgStyle() =>
        (IsFilled ? $"fill:{SvgColor(FillColor)};fill-opacity:{F(FillColor.A / 255.0)};" : "fill:none;") + SvgStroke();

    protected override void CopyFrom(Figure source)
    {
        base.CopyFrom(source);
        if (source is FillableFigure f)
        {
            IsFilled = f.IsFilled;
            FillColor = f.FillColor;
        }
    }
}
