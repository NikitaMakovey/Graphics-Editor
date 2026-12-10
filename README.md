# NewPaint: a small vector graphics editor in C#

NewPaint is a small vector drawing program. I wrote it in 2019 as homework for
A. S. Klenin's programming course, 1st semester of Applied Mathematics & Computer
Science at Far Eastern Federal University. The original was a Windows-only WPF
(.NET Framework 4.6.1) app. In 2026 I ported it to [Avalonia](https://avaloniaui.net/)
on .NET 10, so it now runs on macOS, Linux and Windows. The features, tools and
layout of the original are kept.

![NewPaint screenshot](docs/screenshot.png)

## Features

- Tools: **pencil** (free-hand), **line**, **rectangle**, **rounded rectangle**,
  **ellipse**. Drag with the left mouse button to draw an outline. Drag with the
  right mouse button to draw a closed shape filled with the second colour.
- **Selection** (drag a rectangle; it selects figures that lie fully inside) and a
  **properties panel**: stroke thickness, line style (solid / dash / dot / dash-dot),
  Z-index, fill on/off, fill colour, and corner radii for rounded rectangles.
- 16-colour palette with *current* (outline) and *second* (fill) colours. Picking an
  outline colour also recolours the selected figures.
- **Hand** tool to pan, **zoom** tool (drag a rectangle to zoom into it), mouse-wheel
  zoom (x1.5 per step, around the cursor), scroll bars and "reset zoom".
- **Undo / redo**, cut / copy / paste (paste goes to the mouse position), delete the
  selection, or clear everything when nothing is selected.
- **Save / open** drawings as XML. **Export** to PNG (the canvas as displayed) and
  SVG (the whole drawing).
- The last session is saved on exit and restored on the next start.

## Running

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```sh
# macOS
brew install --cask dotnet-sdk
# Linux / Windows: see https://learn.microsoft.com/dotnet/core/install/
```

Then:

```sh
git clone https://github.com/NikitaMakovey/Graphics-Editor.git
cd Graphics-Editor
dotnet run --project src/NewPaint                       # empty canvas or last session
dotnet run --project src/NewPaint -- samples/house.xml  # open the sample drawing
```

Build and run the tests:

```sh
dotnet build
dotnet test
```

```
Passed!  - Failed:     0, Passed:    36, Skipped:     0, Total:    36, Duration: 1 s - NewPaint.Tests.dll (net10.0)
```

The tests cover the non-UI logic: figure geometry, cloning, XML round-trip (also
under a decimal-comma culture), SVG export, the undo/redo history, and every tool
driven through the editor model. Three more tests run the real main window on
Avalonia's headless platform: one draws with the mouse and undoes with Ctrl+Z, one
exports the canvas to PNG, and one checks that a missing file on the command line
shows an error instead of crashing. CI runs `dotnet build` and `dotnet test` on Ubuntu,
macOS and Windows.

## Controls

| Action | Mouse / key |
| --- | --- |
| Pencil / Line / Rectangle / Rounded rect. / Ellipse | `P` / `L` / `R` / `U` / `E` |
| Hand (pan) / Zoom / Select | `H` / `Z` / `S` |
| Filled shape | drag with the right mouse button |
| Zoom in / out | mouse wheel |
| Reset zoom and pan | `0` |
| Undo / Redo | `Ctrl+Z` / `Ctrl+Y` or `Ctrl+Shift+Z` |
| Cut / Copy / Paste | `Ctrl+X` / `Ctrl+C` / `Ctrl+V` |
| Delete selection (or clear all) | `Delete` / `Backspace` |
| New / Open / Save / Save as | `Ctrl+N` / `Ctrl+O` / `Ctrl+S` / `Ctrl+Shift+S` |

On macOS, `Cmd` works in place of `Ctrl`.

## Project structure

```
NewPaint.slnx
src/NewPaint/
  Figures/          Figure base class, Line, Pencil, Rectangle, RoundRectangle, Ellipse
  Tools/            Tool base class and one class per tool (drawing, hand, zoom, selection)
  Model/            Document (figures + undo history), UndoRedoHistory, Viewport (pan/zoom)
  Serialization/    XML save/load
  Export/           PNG and SVG export
  Editor.cs         shared editor state: selection, colours, clipboard, edit commands
  DrawingCanvas.cs  custom control that renders the document
  MainWindow.axaml  UI layout; MainWindow.axaml.cs wires it to the editor
  Assets/           tool icons (the original 2019 bitmaps, converted to PNG)
tests/NewPaint.Tests/   xUnit tests (model + headless UI smoke tests)
samples/house.xml       sample drawing (the one in the screenshot)
```

## Changes from the 2019 version

The original code is in the first commits of this repository. Besides the WPF to
Avalonia port:

- The global static state (`GlobalVars`, `MainWindow.appWindow`) is gone. Tools work
  on an `Editor` object, so the logic can be tested without a UI.
- Pan and zoom used to rewrite the coordinates of every figure on each redraw. That
  lost precision and made saved files depend on the current view. Figures now stay
  in document coordinates, and a view transform is applied when drawing.
- Undo/redo had toolbar buttons but no code behind them. They are now implemented.
- The save format is a small explicit XML schema. Before, `XmlSerializer` dumped
  WPF `Pen`/`Brush` objects, so old `.xml` files cannot be loaded.
- Fixed bugs: a hard-coded `C:/Users/...` resource path (the app only started on the
  author's PC); invalid SVG output (unquoted attributes, a stray quote, ellipse radii
  twice too large, `.html` extension); a division by zero when you clicked with the
  zoom tool; pasted figures shared their pen objects with the source figure.
- Removed committed `bin/`/`obj/` output and a stale duplicate `.csproj`.
  Renamed `Resourses` to `Assets`.
- The separate "export window" (path + name text boxes) became standard
  open/save dialogs, and the session file moved from the working directory to the
  per-user application data folder.
