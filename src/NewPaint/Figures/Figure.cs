using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace NewPaint.Figures;

/// <summary>Stroke dash pattern, mirrors the four styles of the original WPF version.</summary>
public enum LineStyle
{
    Solid,
    Dash,
    Dot,
    DashDot,
}

/// <summary>
/// Base class for everything that can be drawn on the canvas.
/// Figures are plain data in world (document) coordinates; the view transform
/// (pan/zoom) is applied by the canvas at render time.
/// </summary>
public abstract class Figure
{
    public const int DefaultZIndex = 1;

    protected static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public List<Point> Points { get; } = new();

    public Color StrokeColor { get; set; } = Colors.Black;

    public double Thickness { get; set; } = 1.0;

    public LineStyle LineStyle { get; set; } = LineStyle.Solid;

    public int ZIndex { get; set; } = DefaultZIndex;

    /// <summary>Short XML/UI name of the figure kind.</summary>
    public abstract string Kind { get; }

    /// <summary>Axis-aligned bounding box of the control points.</summary>
    public Rect Bounds
    {
        get
        {
            if (Points.Count == 0)
                return default;

            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            foreach (var p in Points)
            {
                minX = Math.Min(minX, p.X);
                minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X);
                maxY = Math.Max(maxY, p.Y);
            }
            return new Rect(new Point(minX, minY), new Point(maxX, maxY));
        }
    }

    public abstract void Draw(DrawingContext context);

    public abstract string ToSvg();

    /// <summary>
    /// True when every control point lies inside <paramref name="area"/>
    /// (same rule the original selection tool used).
    /// </summary>
    public bool IsInside(Rect area) => Points.Count > 0 && Points.All(area.Contains);

    public void Translate(Vector delta)
    {
        for (int i = 0; i < Points.Count; i++)
            Points[i] += delta;
    }

    /// <summary>Deep copy, including the point list.</summary>
    public Figure Clone()
    {
        var copy = CreateEmpty();
        copy.CopyFrom(this);
        return copy;
    }

    protected abstract Figure CreateEmpty();

    protected virtual void CopyFrom(Figure source)
    {
        Points.Clear();
        Points.AddRange(source.Points);
        StrokeColor = source.StrokeColor;
        Thickness = source.Thickness;
        LineStyle = source.LineStyle;
        ZIndex = source.ZIndex;
    }

    protected IPen CreatePen() =>
        new ImmutablePen(new ImmutableSolidColorBrush(StrokeColor), Thickness, ToDashStyle(LineStyle),
            PenLineCap.Round, PenLineJoin.Round);

    private static ImmutableDashStyle? ToDashStyle(LineStyle style) => style switch
    {
        LineStyle.Dash => new ImmutableDashStyle(new double[] { 2, 2 }, 0),
        LineStyle.Dot => new ImmutableDashStyle(new double[] { 0, 2 }, 0),
        LineStyle.DashDot => new ImmutableDashStyle(new double[] { 2, 2, 0, 2 }, 0),
        _ => null,
    };

    protected string SvgStroke()
    {
        var dash = LineStyle switch
        {
            LineStyle.Dash => $";stroke-dasharray:{F(2 * Thickness)} {F(2 * Thickness)}",
            LineStyle.Dot => $";stroke-dasharray:0 {F(2 * Thickness)};stroke-linecap:round",
            LineStyle.DashDot => $";stroke-dasharray:{F(2 * Thickness)} {F(2 * Thickness)} 0 {F(2 * Thickness)};stroke-linecap:round",
            _ => string.Empty,
        };
        return $"stroke:{SvgColor(StrokeColor)};stroke-opacity:{F(StrokeColor.A / 255.0)};stroke-width:{F(Thickness)}{dash}";
    }

    protected static string SvgColor(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}";

    protected static string F(double value) => value.ToString("0.###", Invariant);
}
