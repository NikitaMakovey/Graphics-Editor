using System.Globalization;
using Avalonia;
using Avalonia.Media;
using NewPaint.Export;
using NewPaint.Figures;
using NewPaint.Serialization;

namespace NewPaint.Tests;

public class SerializerTests
{
    private static List<Figure> SampleFigures()
    {
        var pencil = new Pencil { StrokeColor = Colors.Green, Thickness = 3 };
        pencil.Points.AddRange([new Point(1.5, 2.25), new Point(3, 4), new Point(5.125, 6)]);

        return
        [
            new Line(new Point(0, 0), new Point(10, 20)) { StrokeColor = Colors.Red, LineStyle = LineStyle.Dash },
            pencil,
            new Rectangle(new Point(5, 5), new Point(50, 40)) { IsFilled = true, FillColor = Color.FromArgb(128, 1, 2, 3), ZIndex = 3 },
            new RoundRectangle(new Point(0, 0), new Point(30, 30)) { RadiusX = 4, RadiusY = 6, LineStyle = LineStyle.DashDot },
            new Ellipse(new Point(10, 10), new Point(20, 30)) { Thickness = 0.5, LineStyle = LineStyle.Dot },
        ];
    }

    [Fact]
    public void Round_trip_preserves_every_figure()
    {
        var figures = SampleFigures();

        var restored = DrawingSerializer.Deserialize(DrawingSerializer.Serialize(figures));

        Assert.Equal(figures.Count, restored.Count);
        for (int i = 0; i < figures.Count; i++)
        {
            Assert.IsType(figures[i].GetType(), restored[i]);
            // Serialising both sides again compares every stored property at once.
            Assert.Equal(DrawingSerializer.Serialize([figures[i]]), DrawingSerializer.Serialize([restored[i]]));
        }
    }

    [Fact]
    public void Round_trip_is_culture_independent()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU"); // decimal comma
            var xml = DrawingSerializer.Serialize(SampleFigures());
            Assert.Contains("x=\"1.5\"", xml);
            var restored = DrawingSerializer.Deserialize(xml);
            Assert.Equal(new Point(1.5, 2.25), restored[1].Points[0]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Save_and_load_file()
    {
        var path = Path.Combine(Path.GetTempPath(), $"newpaint-{Guid.NewGuid():N}", "drawing.xml");
        try
        {
            DrawingSerializer.Save(path, SampleFigures());
            Assert.Equal(5, DrawingSerializer.Load(path).Count);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Theory]
    [InlineData("<figures />")]
    [InlineData("<drawing><Star /></drawing>")]
    [InlineData("<drawing><Line><point x=\"1\" y=\"1\" /></Line></drawing>")]
    [InlineData("<drawing><Line thickness=\"abc\"><point x=\"1\" y=\"1\" /><point x=\"2\" y=\"2\" /></Line></drawing>")]
    public void Invalid_documents_are_rejected(string xml) =>
        Assert.Throws<FormatException>(() => DrawingSerializer.Deserialize(xml));

    [Fact]
    public void Sample_drawing_in_repository_loads()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "samples", "house.xml");
        var figures = DrawingSerializer.Load(path);
        Assert.NotEmpty(figures);
    }

    [Fact]
    public void Svg_export_is_well_formed_xml_with_one_element_per_figure()
    {
        var svg = Exporter.ToSvg(SampleFigures());

        var doc = System.Xml.Linq.XDocument.Parse(svg);
        Assert.Equal("svg", doc.Root!.Name.LocalName);
        // background rect + 5 figures
        Assert.Equal(6, doc.Root.Elements().Count());
    }
}
