using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using NewPaint.Export;
using NewPaint.Figures;
using NewPaint.Serialization;
using NewPaint.Tools;

namespace NewPaint;

public partial class MainWindow : Window
{
    private static readonly Color[] PaletteColors =
    [
        Colors.Black, Colors.White, Colors.Brown, Colors.Yellow,
        Colors.Blue, Colors.DarkSlateBlue, Colors.LightBlue, Colors.SlateBlue,
        Colors.Pink, Colors.Purple, Colors.MediumPurple, Colors.Red,
        Colors.Green, Colors.Goldenrod, Colors.LightYellow, Colors.LightGreen,
    ];

    private static readonly FilePickerFileType DrawingFileType = new("NewPaint drawing") { Patterns = ["*.xml"] };
    private static readonly FilePickerFileType PngFileType = new("PNG image") { Patterns = ["*.png"] };
    private static readonly FilePickerFileType SvgFileType = new("SVG image") { Patterns = ["*.svg"] };

    private readonly Editor _editor = new();
    private readonly Dictionary<Tool, Button> _toolButtons = new();
    private readonly Dictionary<Key, Tool> _toolHotkeys = new();

    private Tool _activeTool = null!;
    private Button _chosenSwatch;
    private Point _lastPointer;
    private bool _pointerOverCanvas;
    private string? _currentFile;
    private bool _syncingScrollBars;

    // Parameterless constructor for the XAML previewer.
    public MainWindow() : this(null)
    {
    }

    public MainWindow(string? fileToOpen)
    {
        InitializeComponent();
        _chosenSwatch = PrimarySwatch;

        CanvasView.Editor = _editor;
        BuildToolBar();
        BuildPalette();
        WireCanvas();

        _editor.Changed += (_, _) => UpdateStatus();
        _editor.SelectionChanged += (_, _) => UpdatePropertiesPanel();
        _editor.Viewport.Changed += (_, _) => SyncScrollBars();
        ScrollBarX.Scroll += (_, _) => OnScrollBarScrolled();
        ScrollBarY.Scroll += (_, _) => OnScrollBarScrolled();

        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        Closing += (_, _) => SaveSession();

        if (fileToOpen is not null)
            OpenFile(fileToOpen);
        else
            LoadSession();

        UpdateStatus();
    }

    // ---- setup -------------------------------------------------------------

    private void BuildToolBar()
    {
        var pencil = new PencilTool(_editor);

        AddActionButton("Undo", "Undo (Ctrl+Z)", () => _editor.Undo());
        AddActionButton("Redo", "Redo (Ctrl+Y)", () => _editor.Redo());
        AddActionButton("ClearAll", "Delete selection, or clear everything when nothing is selected (Del)",
            () => _editor.DeleteSelectionOrClear());
        AddToolButton(pencil, "PencilTool", "Pencil (P)", Key.P);
        AddToolButton(new LineTool(_editor), "LineTool", "Line (L)", Key.L);
        AddToolButton(new RectangleTool(_editor), "RectangleTool", "Rectangle (R). Right button: filled", Key.R);
        AddToolButton(new RoundRectangleTool(_editor), "RoundRectangleTool", "Rounded rectangle (U). Right button: filled", Key.U);
        AddToolButton(new EllipseTool(_editor), "EllipseTool", "Ellipse (E). Right button: filled", Key.E);
        AddToolButton(new HandTool(_editor), "HandTool", "Hand: drag to pan (H)", Key.H);
        AddToolButton(new ZoomTool(_editor), "ZoomTool", "Zoom: drag a rectangle to zoom into it (Z)", Key.Z);
        AddActionButton("ResetViewTool", "Reset zoom and pan (0)", () => _editor.Viewport.Reset());
        AddToolButton(new SelectionTool(_editor), "SelectionTool", "Select: drag a rectangle around figures (S)", Key.S);

        SetActiveTool(pencil);
    }

    private Button CreateIconButton(string icon, string tip)
    {
        var uri = new Uri($"avares://NewPaint/Assets/Icons/{icon}.png");
        var button = new Button
        {
            Content = new Image { Source = new Bitmap(AssetLoader.Open(uri)), Width = 32, Height = 32 },
            Focusable = false,
        };
        button.Classes.Add("tool");
        ToolTip.SetTip(button, tip);
        ToolBar.Children.Add(button);
        return button;
    }

    private void AddActionButton(string icon, string tip, Action action) =>
        CreateIconButton(icon, tip).Click += (_, _) => action();

    private void AddToolButton(Tool tool, string icon, string tip, Key hotkey)
    {
        var button = CreateIconButton(icon, tip);
        button.Click += (_, _) => SetActiveTool(tool);
        _toolButtons[tool] = button;
        _toolHotkeys[hotkey] = tool;
    }

    private void BuildPalette()
    {
        foreach (var color in PaletteColors)
        {
            var button = new Button { Background = new SolidColorBrush(color), Focusable = false };
            button.Classes.Add("swatch");
            button.Click += (_, _) => PaletteColor_Click(color);
            Palette.Children.Add(button);
        }
    }

    private void WireCanvas()
    {
        CanvasView.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(CanvasView);
            var kind = point.Properties.PointerUpdateKind;
            if (kind is not (PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.RightButtonPressed))
                return;
            CanvasView.Focus();
            _activeTool.Press(point.Position, kind == PointerUpdateKind.RightButtonPressed);
            e.Handled = true;
        };
        CanvasView.PointerMoved += (_, e) =>
        {
            _lastPointer = e.GetPosition(CanvasView);
            _activeTool.Move(_lastPointer);
            UpdateStatus();
        };
        CanvasView.PointerReleased += (_, e) =>
        {
            _activeTool.Release(e.GetPosition(CanvasView));
            e.Handled = true;
        };
        CanvasView.PointerCaptureLost += (_, _) => _activeTool.Cancel();
        CanvasView.PointerEntered += (_, _) => _pointerOverCanvas = true;
        CanvasView.PointerExited += (_, _) => _pointerOverCanvas = false;
        CanvasView.PointerWheelChanged += (_, e) =>
        {
            var factor = e.Delta.Y > 0 ? Model.Viewport.WheelStep : 1 / Model.Viewport.WheelStep;
            _editor.Viewport.ZoomAt(e.GetPosition(CanvasView), factor);
            e.Handled = true;
        };
    }

    private void SetActiveTool(Tool tool)
    {
        _activeTool?.Cancel();
        _editor.ClearSelection();
        _activeTool = tool;
        foreach (var (t, button) in _toolButtons)
            button.Classes.Set("active", t == tool);
        CanvasView.Cursor = new Cursor(tool switch
        {
            HandTool => StandardCursorType.Hand,
            SelectionTool or ZoomTool => StandardCursorType.Arrow,
            _ => StandardCursorType.Cross,
        });
    }

    // ---- keyboard ------------------------------------------------------------

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        // Leave typing in the properties panel alone.
        if (e.Source is TextBox)
            return;

        var command = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        e.Handled = true;
        switch (e.Key)
        {
            case Key.Z when command && shift:
            case Key.Y when command:
                _editor.Redo();
                break;
            case Key.Z when command:
                _editor.Undo();
                break;
            case Key.X when command:
                _editor.Cut();
                break;
            case Key.C when command:
                _editor.Copy();
                break;
            case Key.V when command:
                Paste();
                break;
            case Key.N when command:
                NewDrawing();
                break;
            case Key.O when command:
                _ = OpenAsync();
                break;
            case Key.S when command && shift:
                _ = SaveAsAsync();
                break;
            case Key.S when command:
                _ = SaveAsync();
                break;
            case Key.Delete or Key.Back:
                _editor.DeleteSelectionOrClear();
                break;
            case Key.D0 or Key.NumPad0 when !command:
                _editor.Viewport.Reset();
                break;
            case Key.Escape:
                _editor.ClearSelection();
                break;
            default:
                if (!command && _toolHotkeys.TryGetValue(e.Key, out var tool))
                    SetActiveTool(tool);
                else
                    e.Handled = false;
                break;
        }
    }

    // ---- colours -------------------------------------------------------------

    private void ChosenColor_Click(object? sender, RoutedEventArgs e)
    {
        _chosenSwatch = (Button)sender!;
        PrimarySwatch.Classes.Set("current", _chosenSwatch == PrimarySwatch);
        SecondarySwatch.Classes.Set("current", _chosenSwatch == SecondarySwatch);
    }

    private void PaletteColor_Click(Color color)
    {
        _chosenSwatch.Background = new SolidColorBrush(color);
        if (_chosenSwatch == PrimarySwatch)
        {
            _editor.PrimaryColor = color;
            // As in the original: picking an outline colour recolours the selection.
            _editor.ApplyStrokeColor(color);
        }
        else
        {
            _editor.SecondaryColor = color;
        }
    }

    // ---- properties panel ----------------------------------------------------

    private void UpdatePropertiesPanel()
    {
        var selection = _editor.Selection;
        var any = selection.Count > 0;

        NoSelectionHint.IsVisible = !any;
        StandardProps.IsVisible = any;
        ApplyButton.IsVisible = any;
        FillProps.IsVisible = selection.OfType<FillableFigure>().Any();
        RoundProps.IsVisible = selection.OfType<RoundRectangle>().Any();

        if (!any)
            return;

        // Show the values of the last selected figure, like the original did.
        var last = selection[^1];
        ThicknessInput.Value = (decimal)Math.Clamp(last.Thickness, 1, 10000);
        LineStyleInput.SelectedIndex = (int)last.LineStyle;
        ZIndexInput.Value = Math.Clamp(last.ZIndex, 1, 10000);
        if (selection.OfType<FillableFigure>().LastOrDefault() is { } fillable)
            FillInput.IsChecked = fillable.IsFilled;
        if (selection.OfType<RoundRectangle>().LastOrDefault() is { } rr)
        {
            RadiusXInput.Value = (decimal)rr.RadiusX;
            RadiusYInput.Value = (decimal)rr.RadiusY;
        }
    }

    private void Apply_Click(object? sender, RoutedEventArgs e)
    {
        _editor.ApplyProperties(new FigureProperties(
            Thickness: (double)(ThicknessInput.Value ?? 1),
            LineStyle: (LineStyle)Math.Max(0, LineStyleInput.SelectedIndex),
            ZIndex: (int)(ZIndexInput.Value ?? Figure.DefaultZIndex),
            IsFilled: FillInput.IsChecked == true,
            RadiusX: (double)(RadiusXInput.Value ?? 0),
            RadiusY: (double)(RadiusYInput.Value ?? 0)));
    }

    private void FillColor_Click(object? sender, RoutedEventArgs e) =>
        _editor.ApplyFillColor(_editor.SecondaryColor);

    // ---- view / scroll bars --------------------------------------------------

    private void SyncScrollBars()
    {
        _syncingScrollBars = true;
        ScrollBarX.Value = Math.Clamp(-_editor.Viewport.Offset.X, ScrollBarX.Minimum, ScrollBarX.Maximum);
        ScrollBarY.Value = Math.Clamp(-_editor.Viewport.Offset.Y, ScrollBarY.Minimum, ScrollBarY.Maximum);
        _syncingScrollBars = false;
    }

    private void OnScrollBarScrolled()
    {
        if (!_syncingScrollBars)
            _editor.Viewport.SetOffset(new Vector(-ScrollBarX.Value, -ScrollBarY.Value));
    }

    private void UpdateStatus()
    {
        var world = _editor.Viewport.ToWorld(_lastPointer);
        var file = _currentFile is null ? "untitled" : Path.GetFileName(_currentFile);
        StatusText.Text =
            $"{file}   |   {_editor.Document.Figures.Count} figure(s), {_editor.Selection.Count} selected   |   " +
            $"zoom {_editor.Viewport.Zoom * 100:0}%   |   x {world.X:0}, y {world.Y:0}";
    }

    // ---- menu handlers -------------------------------------------------------

    private void New_Click(object? sender, RoutedEventArgs e) => NewDrawing();
    private async void Open_Click(object? sender, RoutedEventArgs e) => await OpenAsync();
    private async void Save_Click(object? sender, RoutedEventArgs e) => await SaveAsync();
    private async void SaveAs_Click(object? sender, RoutedEventArgs e) => await SaveAsAsync();
    private async void ExportPng_Click(object? sender, RoutedEventArgs e) => await ExportPngAsync();
    private async void ExportSvg_Click(object? sender, RoutedEventArgs e) => await ExportSvgAsync();
    private void Exit_Click(object? sender, RoutedEventArgs e) => Close();
    private void Undo_Click(object? sender, RoutedEventArgs e) => _editor.Undo();
    private void Redo_Click(object? sender, RoutedEventArgs e) => _editor.Redo();
    private void Cut_Click(object? sender, RoutedEventArgs e) => _editor.Cut();
    private void Copy_Click(object? sender, RoutedEventArgs e) => _editor.Copy();
    private void Paste_Click(object? sender, RoutedEventArgs e) => Paste();
    private void Delete_Click(object? sender, RoutedEventArgs e) => _editor.DeleteSelectionOrClear();
    private void ResetView_Click(object? sender, RoutedEventArgs e) => _editor.Viewport.Reset();

    private void Paste()
    {
        // Paste at the mouse position (as the original did), or at the canvas centre.
        var screen = _pointerOverCanvas ? _lastPointer : new Point(CanvasView.Bounds.Width / 2, CanvasView.Bounds.Height / 2);
        _editor.Paste(_editor.Viewport.ToWorld(screen));
    }

    private void NewDrawing()
    {
        _editor.NewDrawing();
        _currentFile = null;
        UpdateStatus();
    }

    // ---- files ---------------------------------------------------------------

    private void OpenFile(string path)
    {
        try
        {
            _editor.Load(DrawingSerializer.Load(path));
            _currentFile = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or System.Xml.XmlException)
        {
            ShowError($"Cannot open '{path}': {ex.Message}");
        }
        UpdateStatus();
    }

    private async Task OpenAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open drawing",
            FileTypeFilter = [DrawingFileType],
            AllowMultiple = false,
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
            OpenFile(path);
    }

    private async Task SaveAsync()
    {
        if (_currentFile is null)
            await SaveAsAsync();
        else
            SaveTo(_currentFile);
    }

    private async Task SaveAsAsync()
    {
        var path = await PickSavePathAsync("Save drawing", DrawingFileType, "xml");
        if (path is not null)
            SaveTo(path);
    }

    private void SaveTo(string path)
    {
        try
        {
            DrawingSerializer.Save(path, _editor.Document.Figures);
            _currentFile = path;
            UpdateStatus();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Cannot save '{path}': {ex.Message}");
        }
    }

    private async Task ExportPngAsync()
    {
        var path = await PickSavePathAsync("Export PNG", PngFileType, "png");
        if (path is null)
            return;
        // Do not bake selection boxes into the image.
        var selection = _editor.Selection.ToList();
        _editor.ClearSelection();
        try
        {
            Exporter.SavePng(path, CanvasView);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Cannot export '{path}': {ex.Message}");
        }
        _editor.Select(selection);
    }

    private async Task ExportSvgAsync()
    {
        var path = await PickSavePathAsync("Export SVG", SvgFileType, "svg");
        if (path is null)
            return;
        try
        {
            Exporter.SaveSvg(path, _editor.Document.InPaintOrder());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Cannot export '{path}': {ex.Message}");
        }
    }

    private async Task<string?> PickSavePathAsync(string title, FilePickerFileType type, string extension)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            FileTypeChoices = [type],
            DefaultExtension = extension,
            SuggestedFileName = Path.GetFileNameWithoutExtension(_currentFile) ?? "drawing",
            ShowOverwritePrompt = true,
        });
        return file?.TryGetLocalPath();
    }

    // ---- last session (auto-save on exit, auto-load on start) ----------------

    private static string SessionPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NewPaint", "last_session.xml");

    private void LoadSession()
    {
        if (!File.Exists(SessionPath))
            return;
        try
        {
            _editor.Load(DrawingSerializer.Load(SessionPath));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ignoring unreadable session file {SessionPath}: {ex.Message}");
        }
    }

    private void SaveSession()
    {
        try
        {
            DrawingSerializer.Save(SessionPath, _editor.Document.Figures);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Could not save session to {SessionPath}: {ex.Message}");
        }
    }

    private void ShowError(string message)
    {
        // A file passed on the command line is opened from the constructor, before the
        // window is shown; a dialog cannot have a hidden owner, so wait until it opens.
        if (!IsVisible)
        {
            void ShowWhenOpened(object? sender, EventArgs e)
            {
                Opened -= ShowWhenOpened;
                ShowError(message);
            }

            Opened += ShowWhenOpened;
            return;
        }

        var dialog = new Window
        {
            Title = "NewPaint",
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 12,
                Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } },
            },
        };
        var ok = new Button { Content = "OK", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        ok.Click += (_, _) => dialog.Close();
        ((StackPanel)dialog.Content).Children.Add(ok);
        dialog.ShowDialog(this);
    }
}
