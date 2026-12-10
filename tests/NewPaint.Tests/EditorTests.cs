using Avalonia;
using Avalonia.Media;
using NewPaint.Figures;
using NewPaint.Tools;

namespace NewPaint.Tests;

public class EditorTests
{
    private static Editor NewEditor() => new() { ViewSize = new Size(800, 600) };

    private static void Drag(Tool tool, Point from, Point to, bool secondary = false)
    {
        tool.Press(from, secondary);
        tool.Move(to);
        tool.Release(to);
    }

    [Fact]
    public void Rectangle_tool_creates_outline_or_filled_shape()
    {
        var editor = NewEditor();
        editor.PrimaryColor = Colors.Red;
        editor.SecondaryColor = Colors.Yellow;
        var tool = new RectangleTool(editor);

        Drag(tool, new Point(10, 10), new Point(60, 40));
        Drag(tool, new Point(100, 100), new Point(150, 150), secondary: true);

        var outline = Assert.IsType<Rectangle>(editor.Document.Figures[0]);
        var filled = Assert.IsType<Rectangle>(editor.Document.Figures[1]);
        Assert.Equal(new Rect(10, 10, 50, 30), outline.Bounds);
        Assert.Equal(Colors.Red, outline.StrokeColor);
        Assert.False(outline.IsFilled);
        Assert.True(filled.IsFilled);
        Assert.Equal(Colors.Yellow, filled.FillColor);
        Assert.All(editor.Document.Figures, f => Assert.Equal(Figure.DefaultZIndex, f.ZIndex));
    }

    [Fact]
    public void Pencil_records_the_drag_path()
    {
        var editor = NewEditor();
        var tool = new PencilTool(editor);

        tool.Press(new Point(0, 0), false);
        tool.Move(new Point(5, 5));
        tool.Move(new Point(10, 0));
        tool.Release(new Point(10, 0));

        var pencil = Assert.IsType<Pencil>(Assert.Single(editor.Document.Figures));
        Assert.Equal([new Point(0, 0), new Point(5, 5), new Point(10, 0)], pencil.Points);
    }

    [Fact]
    public void Tools_draw_in_document_coordinates_when_zoomed_and_panned()
    {
        var editor = NewEditor();
        editor.Viewport.ZoomAt(new Point(0, 0), 2);
        editor.Viewport.Pan(new Vector(100, 0));

        Drag(new LineTool(editor), new Point(100, 0), new Point(120, 40));

        var line = Assert.IsType<Line>(Assert.Single(editor.Document.Figures));
        Assert.Equal(new Point(0, 0), line.Start);
        Assert.Equal(new Point(10, 20), line.End);
    }

    [Fact]
    public void Each_figure_is_one_undo_step()
    {
        var editor = NewEditor();
        var tool = new EllipseTool(editor);
        Drag(tool, new Point(0, 0), new Point(10, 10));
        Drag(tool, new Point(20, 20), new Point(30, 30));

        editor.Undo();
        Assert.Single(editor.Document.Figures);
        editor.Undo();
        Assert.Empty(editor.Document.Figures);
        editor.Redo();
        editor.Redo();
        Assert.Equal(2, editor.Document.Figures.Count);
    }

    [Fact]
    public void Undo_restores_properties_changed_through_the_panel()
    {
        var editor = NewEditor();
        Drag(new RectangleTool(editor), new Point(0, 0), new Point(10, 10));
        editor.SelectInside(new Rect(-1, -1, 20, 20));

        editor.ApplyProperties(new FigureProperties(5, LineStyle.Dash, 3, true, 0, 0));
        Assert.Equal(5, editor.Document.Figures[0].Thickness);

        editor.Undo();
        var rect = Assert.IsType<Rectangle>(editor.Document.Figures[0]);
        Assert.Equal((1.0, LineStyle.Solid, 1, false), (rect.Thickness, rect.LineStyle, rect.ZIndex, rect.IsFilled));
        Assert.Empty(editor.Selection);
    }

    [Fact]
    public void Selection_tool_selects_only_fully_enclosed_figures()
    {
        var editor = NewEditor();
        var line = new LineTool(editor);
        Drag(line, new Point(10, 10), new Point(20, 20));
        Drag(line, new Point(10, 10), new Point(300, 300));

        Drag(new SelectionTool(editor), new Point(0, 0), new Point(50, 50));

        var selected = Assert.Single(editor.Selection);
        Assert.Same(editor.Document.Figures[0], selected);
        Assert.Null(editor.RubberBand);
    }

    [Fact]
    public void Delete_removes_selection_or_clears_everything()
    {
        var editor = NewEditor();
        var line = new LineTool(editor);
        Drag(line, new Point(10, 10), new Point(20, 20));
        Drag(line, new Point(100, 100), new Point(200, 200));
        Drag(line, new Point(300, 300), new Point(400, 400));

        editor.SelectInside(new Rect(0, 0, 50, 50));
        editor.DeleteSelectionOrClear();
        Assert.Equal(2, editor.Document.Figures.Count);

        editor.DeleteSelectionOrClear();
        Assert.Empty(editor.Document.Figures);
    }

    [Fact]
    public void Copy_paste_places_a_copy_centred_on_the_target()
    {
        var editor = NewEditor();
        Drag(new LineTool(editor), new Point(0, 0), new Point(10, 10));
        editor.SelectInside(new Rect(-1, -1, 20, 20));

        editor.Copy();
        editor.Paste(new Point(100, 100));

        Assert.Equal(2, editor.Document.Figures.Count);
        var pasted = Assert.IsType<Line>(editor.Document.Figures[1]);
        Assert.Equal(new Point(95, 95), pasted.Start);
        Assert.Equal(new Point(105, 105), pasted.End);
        Assert.Same(pasted, Assert.Single(editor.Selection));
    }

    [Fact]
    public void Cut_removes_and_paste_restores()
    {
        var editor = NewEditor();
        Drag(new LineTool(editor), new Point(0, 0), new Point(10, 10));
        editor.SelectInside(new Rect(-1, -1, 20, 20));

        editor.Cut();
        Assert.Empty(editor.Document.Figures);
        editor.Paste(new Point(5, 5));
        Assert.Single(editor.Document.Figures);
    }

    [Fact]
    public void Zoom_tool_fits_the_dragged_area_into_the_view()
    {
        var editor = NewEditor(); // 800x600 view
        Drag(new ZoomTool(editor), new Point(100, 100), new Point(300, 200));

        Assert.Equal(4, editor.Viewport.Zoom, precision: 6); // min(800/200, 600/100)
        Assert.Equal(new Point(0, 0), editor.Viewport.ToScreen(new Point(100, 100)));
    }

    [Fact]
    public void Zoom_tool_ignores_a_plain_click()
    {
        var editor = NewEditor();
        Drag(new ZoomTool(editor), new Point(100, 100), new Point(100, 100));

        Assert.Equal(1, editor.Viewport.Zoom);
    }

    [Fact]
    public void Hand_tool_pans_the_view()
    {
        var editor = NewEditor();
        Drag(new HandTool(editor), new Point(10, 10), new Point(40, 30));

        Assert.Equal(new Vector(30, 20), editor.Viewport.Offset);
    }

    [Fact]
    public void Wheel_zoom_keeps_the_point_under_the_cursor_fixed()
    {
        var editor = NewEditor();
        var anchor = new Point(200, 150);
        var before = editor.Viewport.ToWorld(anchor);

        editor.Viewport.ZoomAt(anchor, Model.Viewport.WheelStep);

        Assert.Equal(1.5, editor.Viewport.Zoom);
        Assert.Equal(before, editor.Viewport.ToWorld(anchor));
    }
}
