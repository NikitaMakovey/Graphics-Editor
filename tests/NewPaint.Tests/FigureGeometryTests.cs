using Avalonia;
using Avalonia.Media;
using NewPaint.Figures;

namespace NewPaint.Tests;

public class FigureGeometryTests
{
    [Fact]
    public void Bounds_are_normalised_regardless_of_drag_direction()
    {
        var rect = new Rectangle(new Point(100, 80), new Point(20, 10));

        Assert.Equal(new Rect(20, 10, 80, 70), rect.Bounds);
    }

    [Fact]
    public void Ellipse_is_inscribed_in_its_bounds()
    {
        var ellipse = new Ellipse(new Point(10, 20), new Point(50, 80));

        Assert.Equal(new Point(30, 50), ellipse.Center);
        Assert.Equal(20, ellipse.RadiusX);
        Assert.Equal(30, ellipse.RadiusY);
    }

    [Fact]
    public void Pencil_bounds_cover_all_points()
    {
        var pencil = new Pencil();
        pencil.Points.AddRange([new Point(5, 5), new Point(-3, 12), new Point(7, -1)]);

        Assert.Equal(new Rect(-3, -1, 10, 13), pencil.Bounds);
    }

    [Fact]
    public void IsInside_requires_every_point_inside_the_area()
    {
        var line = new Line(new Point(10, 10), new Point(50, 50));

        Assert.True(line.IsInside(new Rect(0, 0, 100, 100)));
        Assert.False(line.IsInside(new Rect(0, 0, 30, 30)));
    }

    [Fact]
    public void Translate_moves_every_point()
    {
        var line = new Line(new Point(1, 2), new Point(3, 4));

        line.Translate(new Vector(10, -2));

        Assert.Equal(new Point(11, 0), line.Start);
        Assert.Equal(new Point(13, 2), line.End);
    }

    [Fact]
    public void Clone_is_deep_and_keeps_all_properties()
    {
        var original = new RoundRectangle(new Point(0, 0), new Point(10, 10))
        {
            StrokeColor = Colors.Red,
            Thickness = 4,
            LineStyle = LineStyle.DashDot,
            ZIndex = 7,
            IsFilled = true,
            FillColor = Colors.Green,
            RadiusX = 3,
            RadiusY = 5,
        };

        var clone = Assert.IsType<RoundRectangle>(original.Clone());
        clone.Translate(new Vector(100, 100));

        Assert.Equal(new Point(0, 0), original.Start);
        Assert.Equal(new Point(100, 100), clone.Start);
        Assert.Equal(
            (original.StrokeColor, original.Thickness, original.LineStyle, original.ZIndex, original.IsFilled, original.FillColor, original.RadiusX, original.RadiusY),
            (clone.StrokeColor, clone.Thickness, clone.LineStyle, clone.ZIndex, clone.IsFilled, clone.FillColor, clone.RadiusX, clone.RadiusY));
    }

    [Fact]
    public void Svg_uses_quoted_attributes_and_real_radii()
    {
        var ellipse = new Ellipse(new Point(0, 0), new Point(40, 20)) { StrokeColor = Colors.Blue, Thickness = 2 };

        Assert.Equal(
            "<ellipse cx=\"20\" cy=\"10\" rx=\"20\" ry=\"10\" style=\"fill:none;stroke:#0000ff;stroke-opacity:1;stroke-width:2\" />",
            ellipse.ToSvg());
    }
}
