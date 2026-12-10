using System.Globalization;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using NewPaint.Figures;

namespace NewPaint.Serialization;

/// <summary>
/// Saves and loads drawings as a small, human-readable XML document:
/// <code>
/// &lt;drawing version="1"&gt;
///   &lt;Rectangle stroke="#FF000000" thickness="2" lineStyle="Dash" z="1" filled="true" fill="#FFFFFFFF"&gt;
///     &lt;point x="10" y="20" /&gt;
///     &lt;point x="110" y="80" /&gt;
///   &lt;/Rectangle&gt;
/// &lt;/drawing&gt;
/// </code>
/// </summary>
public static class DrawingSerializer
{
    public const int FormatVersion = 1;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static readonly Dictionary<string, Func<Figure>> Factories = new()
    {
        ["Line"] = () => new Line(),
        ["Pencil"] = () => new Pencil(),
        ["Rectangle"] = () => new Rectangle(),
        ["RoundRectangle"] = () => new RoundRectangle(),
        ["Ellipse"] = () => new Ellipse(),
    };

    public static string Serialize(IEnumerable<Figure> figures) =>
        ToXml(figures).ToString();

    public static XDocument ToXml(IEnumerable<Figure> figures) =>
        new(new XElement("drawing",
            new XAttribute("version", FormatVersion),
            figures.Select(ToElement)));

    public static List<Figure> Deserialize(string xml) => FromXml(XDocument.Parse(xml));

    public static List<Figure> FromXml(XDocument document)
    {
        var root = document.Root;
        if (root is null || root.Name.LocalName != "drawing")
            throw new FormatException("Not a NewPaint drawing: missing <drawing> root element.");

        return root.Elements().Select(FromElement).ToList();
    }

    public static void Save(string path, IEnumerable<Figure> figures)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        ToXml(figures).Save(path);
    }

    public static List<Figure> Load(string path) => FromXml(XDocument.Load(path));

    private static XElement ToElement(Figure figure)
    {
        var e = new XElement(figure.Kind,
            new XAttribute("stroke", Hex(figure.StrokeColor)),
            new XAttribute("thickness", Num(figure.Thickness)),
            new XAttribute("lineStyle", figure.LineStyle),
            new XAttribute("z", figure.ZIndex));

        if (figure is FillableFigure fillable)
        {
            e.Add(new XAttribute("filled", fillable.IsFilled ? "true" : "false"));
            e.Add(new XAttribute("fill", Hex(fillable.FillColor)));
        }

        if (figure is RoundRectangle rr)
        {
            e.Add(new XAttribute("rx", Num(rr.RadiusX)));
            e.Add(new XAttribute("ry", Num(rr.RadiusY)));
        }

        e.Add(figure.Points.Select(p => new XElement("point",
            new XAttribute("x", Num(p.X)),
            new XAttribute("y", Num(p.Y)))));
        return e;
    }

    private static Figure FromElement(XElement e)
    {
        var kind = e.Name.LocalName;
        if (!Factories.TryGetValue(kind, out var factory))
            throw new FormatException($"Unknown figure type '{kind}'.");

        var figure = factory();
        figure.StrokeColor = ParseColor(e, "stroke", Colors.Black);
        figure.Thickness = ParseDouble(e, "thickness", 1.0);
        figure.LineStyle = Enum.TryParse<LineStyle>((string?)e.Attribute("lineStyle"), out var ls) ? ls : LineStyle.Solid;
        figure.ZIndex = int.TryParse((string?)e.Attribute("z"), NumberStyles.Integer, Invariant, out var z) ? z : Figure.DefaultZIndex;

        if (figure is FillableFigure fillable)
        {
            fillable.IsFilled = (string?)e.Attribute("filled") == "true";
            fillable.FillColor = ParseColor(e, "fill", Colors.White);
        }

        if (figure is RoundRectangle rr)
        {
            rr.RadiusX = ParseDouble(e, "rx", RoundRectangle.DefaultRadius);
            rr.RadiusY = ParseDouble(e, "ry", RoundRectangle.DefaultRadius);
        }

        foreach (var p in e.Elements("point"))
            figure.Points.Add(new Point(ParseDouble(p, "x", 0), ParseDouble(p, "y", 0)));

        var required = figure is Pencil ? 1 : 2;
        if (figure.Points.Count < required || (figure is not Pencil && figure.Points.Count != 2))
            throw new FormatException($"Figure '{kind}' has {figure.Points.Count} point(s).");

        return figure;
    }

    private static string Hex(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    private static string Num(double value) => value.ToString("R", Invariant);

    private static double ParseDouble(XElement e, string name, double fallback)
    {
        var raw = (string?)e.Attribute(name);
        if (raw is null)
            return fallback;
        if (!double.TryParse(raw, NumberStyles.Float, Invariant, out var value) || !double.IsFinite(value))
            throw new FormatException($"Invalid number '{raw}' in attribute '{name}'.");
        return value;
    }

    private static Color ParseColor(XElement e, string name, Color fallback)
    {
        var raw = (string?)e.Attribute(name);
        if (raw is null)
            return fallback;
        return Color.TryParse(raw, out var c) ? c : throw new FormatException($"Invalid colour '{raw}'.");
    }
}
