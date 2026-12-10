using Avalonia;

namespace NewPaint.Model;

/// <summary>
/// Maps document (world) coordinates to screen coordinates:
/// <c>screen = world * Zoom + Offset</c>.
/// </summary>
public sealed class Viewport
{
    public const double MinZoom = 0.05;
    public const double MaxZoom = 50;

    /// <summary>Zoom step used by the mouse wheel (same factor as the original app).</summary>
    public const double WheelStep = 1.5;

    public double Zoom { get; private set; } = 1.0;

    public Vector Offset { get; private set; }

    public Matrix Transform => Matrix.CreateScale(Zoom, Zoom) * Matrix.CreateTranslation(Offset);

    public event EventHandler? Changed;

    public Point ToScreen(Point world) => new(world.X * Zoom + Offset.X, world.Y * Zoom + Offset.Y);

    public Point ToWorld(Point screen) => new((screen.X - Offset.X) / Zoom, (screen.Y - Offset.Y) / Zoom);

    public Rect ToScreen(Rect world) => new(ToScreen(world.TopLeft), ToScreen(world.BottomRight));

    /// <summary>Move the view by a delta given in screen pixels.</summary>
    public void Pan(Vector screenDelta)
    {
        Offset += screenDelta;
        OnChanged();
    }

    public void SetOffset(Vector offset)
    {
        Offset = offset;
        OnChanged();
    }

    /// <summary>Multiply zoom by <paramref name="factor"/> keeping the screen point <paramref name="anchor"/> fixed.</summary>
    public void ZoomAt(Point anchor, double factor)
    {
        var world = ToWorld(anchor);
        Zoom = Math.Clamp(Zoom * factor, MinZoom, MaxZoom);
        Offset = new Vector(anchor.X - world.X * Zoom, anchor.Y - world.Y * Zoom);
        OnChanged();
    }

    /// <summary>Zoom so that <paramref name="worldArea"/> fills a view of <paramref name="viewSize"/>.</summary>
    public void ZoomToArea(Rect worldArea, Size viewSize)
    {
        if (worldArea.Width < 1e-6 || worldArea.Height < 1e-6 || viewSize.Width <= 0 || viewSize.Height <= 0)
            return;

        Zoom = Math.Clamp(Math.Min(viewSize.Width / worldArea.Width, viewSize.Height / worldArea.Height), MinZoom, MaxZoom);
        Offset = new Vector(-worldArea.X * Zoom, -worldArea.Y * Zoom);
        OnChanged();
    }

    public void Reset()
    {
        Zoom = 1.0;
        Offset = default;
        OnChanged();
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
