using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Media.Imaging;
using NewPaint.Figures;

namespace NewPaint.Export;

public static class Exporter
{
    private const double Margin = 10;

    /// <summary>
    /// Builds a standalone SVG document containing all figures (in document coordinates),
    /// sized to their bounding box plus a small margin, on a white background.
    /// </summary>
    public static string ToSvg(IEnumerable<Figure> figuresInPaintOrder)
    {
        var figures = figuresInPaintOrder.ToList();
        var bounds = figures.Count == 0
            ? new Rect(0, 0, 1, 1)
            : figures.Select(f => f.Bounds.Inflate(f.Thickness / 2)).Aggregate((a, b) => a.Union(b));
        bounds = bounds.Inflate(Margin);

        static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(bounds.Width)}\" height=\"{F(bounds.Height)}\" " +
                      $"viewBox=\"{F(bounds.X)} {F(bounds.Y)} {F(bounds.Width)} {F(bounds.Height)}\">");
        sb.AppendLine($"  <rect x=\"{F(bounds.X)}\" y=\"{F(bounds.Y)}\" width=\"{F(bounds.Width)}\" height=\"{F(bounds.Height)}\" fill=\"#ffffff\" />");
        foreach (var figure in figures)
            sb.Append("  ").AppendLine(figure.ToSvg());
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    public static void SaveSvg(string path, IEnumerable<Figure> figuresInPaintOrder) =>
        File.WriteAllText(path, ToSvg(figuresInPaintOrder));

    /// <summary>Renders <paramref name="visual"/> (the canvas, as currently displayed) to a PNG file.</summary>
    public static void SavePng(string path, Visual visual)
    {
        var size = visual.Bounds.Size;
        var pixelSize = new PixelSize(Math.Max(1, (int)Math.Ceiling(size.Width)), Math.Max(1, (int)Math.Ceiling(size.Height)));
        using var bitmap = new RenderTargetBitmap(pixelSize, new Vector(96, 96));
        bitmap.Render(visual);
        bitmap.Save(path);
    }
}
