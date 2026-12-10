using Avalonia;

namespace NewPaint.Tools;

/// <summary>Drag to pan the view.</summary>
public sealed class HandTool(Editor editor) : Tool(editor)
{
    private Point _last;

    protected override void OnPress(Point screen, bool secondaryButton) => _last = screen;

    protected override void OnDrag(Point screen)
    {
        Editor.Viewport.Pan(screen - _last);
        _last = screen;
    }
}
