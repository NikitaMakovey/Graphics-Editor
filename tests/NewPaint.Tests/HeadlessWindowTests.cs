using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using NewPaint.Export;

[assembly: AvaloniaTestApplication(typeof(NewPaint.Tests.TestAppBuilder))]

namespace NewPaint.Tests;

public static class TestAppBuilder
{
    // Real Skia rendering without a display, so the canvas can be captured to PNG.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>Smoke tests that run the real main window on Avalonia's headless platform.</summary>
public class HeadlessWindowTests
{
    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "samples", "house.xml");

    [AvaloniaFact]
    public void Main_window_opens_a_drawing_and_exports_png()
    {
        var window = new MainWindow(SamplePath);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var canvas = window.FindControl<DrawingCanvas>("CanvasView")!;
        Assert.True(canvas.Bounds.Width > 100);
        Assert.NotEmpty(canvas.Editor!.Document.Figures);

        var path = Path.Combine(Path.GetTempPath(), $"newpaint-{Guid.NewGuid():N}.png");
        try
        {
            Exporter.SavePng(path, canvas);
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 1000);
            Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, bytes[..4]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void Mouse_drag_on_canvas_draws_with_the_pencil_and_ctrl_z_undoes_it()
    {
        var window = new MainWindow(SamplePath);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var canvas = window.FindControl<DrawingCanvas>("CanvasView")!;
        var editor = canvas.Editor!;
        var before = editor.Document.Figures.Count;

        // Canvas origin inside the window.
        var origin = canvas.TranslatePoint(new Point(0, 0), window)!.Value;
        window.MouseDown(origin + new Point(50, 50), MouseButton.Left);
        window.MouseMove(origin + new Point(80, 90));
        window.MouseMove(origin + new Point(120, 60));
        window.MouseUp(origin + new Point(120, 60), MouseButton.Left);

        Assert.Equal(before + 1, editor.Document.Figures.Count);

        window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(before, editor.Document.Figures.Count);
    }

    [AvaloniaFact]
    public void Opening_a_missing_file_from_the_command_line_shows_an_error_instead_of_crashing()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"newpaint-missing-{Guid.NewGuid():N}.xml");

        var window = new MainWindow(missing);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.True(window.IsVisible);
        Assert.Contains(window.OwnedWindows, w => w.IsVisible && w.Title == "NewPaint");
    }
}
