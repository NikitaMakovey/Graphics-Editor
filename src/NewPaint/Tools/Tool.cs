using Avalonia;

namespace NewPaint.Tools;

/// <summary>
/// Base class for canvas tools. Positions are in screen (canvas control) coordinates;
/// tools convert to document coordinates via <see cref="Editor.Viewport"/>.
/// </summary>
public abstract class Tool
{
    protected Tool(Editor editor) => Editor = editor;

    protected Editor Editor { get; }

    /// <summary>True between a press and the matching release.</summary>
    public bool IsPressed { get; private set; }

    public void Press(Point screen, bool secondaryButton)
    {
        if (IsPressed)
            return;
        IsPressed = true;
        OnPress(screen, secondaryButton);
    }

    public void Move(Point screen)
    {
        if (IsPressed)
            OnDrag(screen);
    }

    public void Release(Point screen)
    {
        if (!IsPressed)
            return;
        OnDrag(screen);
        IsPressed = false;
        OnRelease();
    }

    /// <summary>Pointer capture lost / tool switched mid-drag: finish what was started.</summary>
    public void Cancel()
    {
        if (!IsPressed)
            return;
        IsPressed = false;
        OnRelease();
    }

    protected abstract void OnPress(Point screen, bool secondaryButton);

    protected abstract void OnDrag(Point screen);

    protected virtual void OnRelease()
    {
    }

    protected Point ToWorld(Point screen) => Editor.Viewport.ToWorld(screen);
}
