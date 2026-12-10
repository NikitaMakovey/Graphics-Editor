using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace NewPaint;

/// <summary>
/// Custom-drawn canvas (the WPF version used a <c>FrameworkElement</c> hosting a
/// <c>DrawingVisual</c>). Draws figures through the viewport transform, then selection
/// boxes and the rubber band in screen space so they keep a constant on-screen size.
/// </summary>
public sealed class DrawingCanvas : Control
{
    private static readonly IPen SelectionPen =
        new ImmutablePen(new ImmutableSolidColorBrush(Colors.DarkCyan), 2, new ImmutableDashStyle(new double[] { 3, 2 }, 0));

    private static readonly IPen RubberBandPen =
        new ImmutablePen(new ImmutableSolidColorBrush(Colors.Black), 1, new ImmutableDashStyle(new double[] { 4, 4 }, 0));

    private Editor? _editor;

    public DrawingCanvas()
    {
        ClipToBounds = true;
        Focusable = true;
    }

    public Editor? Editor
    {
        get => _editor;
        set
        {
            if (_editor is not null)
                _editor.Changed -= OnEditorChanged;
            _editor = value;
            if (_editor is not null)
                _editor.Changed += OnEditorChanged;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
        if (_editor is null)
            return;

        using (context.PushTransform(_editor.Viewport.Transform))
        {
            foreach (var figure in _editor.Document.InPaintOrder())
                figure.Draw(context);
        }

        foreach (var figure in _editor.Selection)
        {
            var box = _editor.Viewport.ToScreen(figure.Bounds).Inflate(figure.Thickness * _editor.Viewport.Zoom / 2 + 3);
            context.DrawRectangle(null, SelectionPen, box);
        }

        if (_editor.RubberBand is { } band)
            context.DrawRectangle(null, RubberBandPen, band);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (_editor is not null)
            _editor.ViewSize = e.NewSize;
    }

    private void OnEditorChanged(object? sender, EventArgs e) => InvalidateVisual();
}
