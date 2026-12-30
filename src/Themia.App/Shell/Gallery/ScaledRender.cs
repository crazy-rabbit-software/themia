#if DEBUG
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Interop;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20898] Debug only: <c>Themia.exe --render scaled &lt;outDir&gt; [--displays WxH[+bar],..]</c>. The ready-made views (Home, Work)
/// and a sample desktop (cards that touch, stand a cell apart and in equal columns, a rolled-up list, a fence, desktop icons),
/// each as displays of other sizes show it: a real <see cref="Services.AppHost"/> over a detached store and one real surface a
/// display, at 100 %, its taskbar at the foot. Per view and display the surface's own picture with its grid drawn over it
/// (<c>&lt;view&gt;-&lt;w&gt;x&lt;h&gt;.png</c>), and per view one sheet of every display beside the design
/// (<c>&lt;view&gt;-sheet.png</c>): the boxes the display shows on its grid lines at one scale, each named with its cells; a
/// seam that held in the design green, one that no longer does red; what is off its cells, outside the screen or came to
/// overlap outlined red; and under each screen the counts. A size is in DIPs, as Windows scales it.
/// </summary>
internal static class ScaledRender
{
    private const string Scope = "scaled-render";
    private const string Id = "scaled-render-display";

    /// <summary>The taskbar at the foot of every display that names none of its own (<c>+bar</c>), DIPs.</summary>
    private const int Taskbar = 48;

    /// <summary>A sheet's cell and its margins, DIPs; and how wide its rows of screens go.</summary>
    private const double Cell = 4;
    private const double Gap = 24;
    private const double Head = 44;
    private const double Widest = 2100;

    /// <summary>QHD, full HD, a full HD laptop at 125 %, an ultrawide, a display on its side, a netbook and one smaller than any the widgets fit.</summary>
    private const string Common = "2560x1440,1920x1080,1536x864,3440x1440,1080x1920,1024x600,640x480";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "scaled",
        "<outDir> [--displays WxH[+bar],..] [--raster 100]",
        $"""
        the ready-made views (Home, Work) and a sample desktop as displays of other sizes ({Common} by default, in DIPs; +bar: the height of its taskbar, 48 where none is named) show
        them: every display's own picture with its grid over it (<view>-<w>x<h>.png), and a sheet a view with all of them
        beside the design, each box on its lines with its cells, kept and lost seams and overlaps marked (<view>-sheet.png)
        [S-20891] [S-20898]
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        if (Parse(run.Option("--displays") ?? Common) is not { } sizes)
        {
            Console.WriteLine($"scaled: '{run.Option("--displays")}' is not a list of WxH or WxH+bar");
            return RenderCommandLine.UsageError;
        }

        System.IO.Directory.CreateDirectory(outDir);
        var state = AppState.CreateDefault();
        Fill(state);
        state.Views.Add(Sample());
        var made = state.Views.ToDictionary(v => v.Id, Boxes, StringComparer.Ordinal);
        var shown = state.Views.ToDictionary(v => v.Id, _ => new List<(string Name, ScaleScreen Screen, IReadOnlyList<Part> Parts)>(), StringComparer.Ordinal);
        foreach (var (width, height, bar) in sizes)
        {
            await DisplayAsync(state, width, height, bar, outDir, run, shown).ConfigureAwait(true);
        }

        using var harness = RenderHarness.Open(run);
        var sheet = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        RenderRaster.Show(RenderRaster.MakeWindow(harness, "Themia scaled render", new Grid { Children = { sheet } }), Widest, 1400);
        foreach (var view in state.Views)
        {
            Draw(sheet, view, [("Design", new ScaleScreen(view.Design.Grid, view.Design.Area), Parts(view.Design)), .. shown[view.Id]]);
            var name = $"{Safe(view.Name)}-sheet.png";
            await RenderHarness.SettleAsync(sheet, name).ConfigureAwait(true);
            await RenderHarness.SaveAsync(sheet, System.IO.Path.Combine(outDir, name), Scope).ConfigureAwait(true);
        }

        // [S-20896] Shown on every display, no view's stored arrangement is another.
        var stored = state.Views.Where(v => Boxes(v) != made[v.Id]).Select(v => v.Name).ToList();
        Console.WriteLine(stored.Count == 0 ? "scaled: nothing stored" : $"scaled: FAIL: showing changed the stored arrangement of {string.Join(", ", stored)}");
        return stored.Count == 0 ? RenderCommandLine.Passed : RenderCommandLine.Failed;
    }

    /// <summary>[S-24808] The ready-made views as the first read of a desktop with a few files leaves them.</summary>
    private static void Fill(AppState state)
    {
        List<DesktopItem> items = [.. new[] { "Budget.xlsx", "Holiday.jpg", "Invoice.pdf", "Letter.docx", "Notes.txt", "Photo.png", "Plan.docx", "Report.pdf", "Slides.pptx", "Song.mp3", "Trip.zip" }
            .Select(name => new DesktopItem(@"C:\Users\sample\Desktop\" + name, name, DesktopItemKind.File))];
        DesktopReconcile.Apply(state, DesktopReconcile.Plan(state, items, []), Screen.Metrics, _ => new SizeDip(80, 100), (item, rect) =>
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), rect);
            ((IDesktopItemConfig)icon.Config).Item = item.Key;
            return icon;
        });
        foreach (var view in state.Views)
        {
            _ = DesktopFences.Lay(view.Design, Screen.Metrics); // ignore: whether an icon moved; they were laid nowhere yet
        }
    }

    private static string Boxes(ViewState view)
        => $"{view.Design.Grid} {string.Join(';', view.Design.Widgets.Select(w => $"{w.Id} {GridBoxes.Cells(w.Rect, view.Design.Grid)}"))}";

    /// <summary>One display of <paramref name="width"/> × <paramref name="height"/> DIPs showing each view in turn: what it shows and its picture.</summary>
    private static async Task DisplayAsync(
        AppState state, int width, int height, int bar, string outDir, RenderRun run, Dictionary<string, List<(string, ScaleScreen, IReadOnlyList<Part>)>> shown)
    {
        state.ShowViewOn(Id, state.Views[0].Id);
        var desk = StandInDesktop.Create(Scope, state);
        try
        {
            using var machine = RenderMachine.Install(desk.Host.Ticker, run.Dispatcher);
            var surface = desk.AddAtHundred(StandInDesktop.Display(Id, StandInDesktop.OffScreen(width, height), bar) with { IsPrimary = true });
            desk.Show();
            foreach (var view in state.Views.ToList())
            {
                desk.Host.Mutate(s => s.ShowViewOn(Id, view.Id), undo: null);
                var name = $"{Safe(view.Name)}-{width}x{height}{(bar == Taskbar ? string.Empty : $"-bar{bar}")}";
                await desk.ReadyAsync(name).ConfigureAwait(true);
                var arrangement = desk.Host.ShownArrangement(view, surface.Surface);
                shown[view.Id].Add(($"{width} x {height}{(bar == Taskbar ? string.Empty : $", taskbar {bar}")}", ScaleScreen.Of(surface.Metrics), Parts(arrangement)));
                await PictureAsync(surface, System.IO.Path.Combine(outDir, name + ".png")).ConfigureAwait(true);
            }
        }
        finally
        {
            desk.Dispose();
        }
    }

    /// <summary>The surface over a plain ground, its grid lines over its cards.</summary>
    private static async Task PictureAsync(DesktopWindow surface, string path)
    {
        var root = (Panel)surface.DebugRoot;
        var ground = new Rectangle { Fill = Brush(38, 50, 66), IsHitTestVisible = false };
        var grid = new SnapGridOverlay();
        grid.Draw(surface.Metrics, 1);
        root.Children.Insert(0, ground);
        root.Children.Add(grid);
        await RenderHarness.SettleAsync(root, System.IO.Path.GetFileName(path)).ConfigureAwait(true);
        await RenderHarness.SaveAsync(root, path, Scope).ConfigureAwait(true);
        root.Children.Remove(grid);
        root.Children.Remove(ground);
    }

    /// <summary>A widget as a sheet draws it: its id, its words, the cells it stands in, whether they are whole ones, and what it is.</summary>
    private sealed record Part(string Id, string Name, CellBox Box, bool Whole, bool Icon, bool Held);

    private static List<Part> Parts(Arrangement arrangement)
    {
        var held = DesktopFences.Held(arrangement.View);
        return [.. arrangement.Widgets.Select(w =>
        {
            var (box, whole) = GridBoxes.Cells(FenceCells.Standing(w, arrangement.Grid), arrangement.Grid);
            var item = (w.Config as IDesktopItemConfig)?.Item;
            return new Part(w.Id, item is null ? w.Kind.Value : System.IO.Path.GetFileName(item), box, whole, item is not null, item is not null && held.Contains(item));
        })];
    }

    private static void Draw(Canvas sheet, ViewState view, IReadOnlyList<(string Name, ScaleScreen Screen, IReadOnlyList<Part> Parts)> screens)
    {
        sheet.Children.Clear();
        sheet.Background = Brush(24, 26, 30);
        var made = screens[0].Parts;
        var (x, y, tallest, widest) = (Gap, Gap, 0.0, 0.0);
        foreach (var (name, screen, parts) in screens)
        {
            var (w, h) = (screen.Grid.Cols * Cell, screen.Grid.Rows * Cell);
            if (x > Gap && x + w + Gap > Widest)
            {
                (x, y, tallest) = (Gap, y + tallest + Head + Gap, 0);
            }

            var bad = new List<string>();
            Box(sheet, x, y + Head, w, h, Brush(44, 48, 56), null);
            Box(sheet, x, y + Head + (screen.Area.Rows * Cell), w, h - (screen.Area.Rows * Cell), Brush(20, 20, 22), null);
            var grid = new SnapGridOverlay { Width = w, Height = h };
            grid.Draw(w, h, (Cell, Cell), 1);
            Put(sheet, grid, x, y + Head);

            foreach (var part in parts.OrderBy(p => p.Icon))
            {
                var box = part.Box;
                var free = !part.Held;
                var off = !part.Whole || (free && (box.X < 0 || box.Y < 0 || box.Right > screen.Area.Cols || box.Bottom > screen.Area.Rows));
                var over = free && parts.Any(o => o != part && !o.Held && o.Box.Overlaps(box) && !Of(made, o.Id).Overlaps(Of(made, part.Id)));
                if (off || over)
                {
                    bad.Add($"{part.Name} {(off ? "off" : "over another")}");
                }

                var at = (X: x + (box.X * Cell), Y: y + Head + (box.Y * Cell));
                Box(sheet, at.X, at.Y, box.W * Cell, box.H * Cell, part.Icon ? Brush(196, 150, 60, 150) : Brush(80, 130, 200, 150), off || over ? Brush(255, 60, 60) : Brush(200, 215, 235));
                if (free)
                {
                    Words(sheet, $"{part.Name}\n{box.W} x {box.H}", at.X + 3, at.Y + 1, 9, box.W * Cell);
                }
            }

            // Every pair that met in the design: the seam green where they still meet, red where they do not.
            var (kept, lost) = (0, 0);
            foreach (var (a, b) in Meeting(made))
            {
                var (p, q) = (Of(parts, a), Of(parts, b));
                var meets = Seam(p, q);
                (kept, lost) = meets is null ? (kept, lost + 1) : (kept + 1, lost);
                var line = meets ?? new CellBox(Math.Min(p.Right, q.Right), Math.Min(p.Bottom, q.Bottom), 1, 1);
                Box(sheet, x + (line.X * Cell) - 1, y + Head + (line.Y * Cell) - 1, (line.W * Cell) + 2, (line.H * Cell) + 2, meets is null ? Brush(255, 40, 40) : Brush(80, 220, 120), null);
            }

            Words(sheet, $"{name}   {screen.Grid.Cols} x {screen.Grid.Rows} cells, {screen.Area.Rows} rows over the taskbar", x, y, 13, 520);
            Words(sheet, $"seams kept {kept}, lost {lost}{(bad.Count > 0 ? "; " + string.Join(", ", bad) : string.Empty)}", x, y + 20, 11, Math.Max(w, 520));
            Console.WriteLine($"scaled: {view.Name} on {name}: seams kept {kept}, lost {lost}; {(bad.Count > 0 ? string.Join(", ", bad) : "every box on its cells, inside, none over another")}");
            widest = Math.Max(widest, x + Math.Max(w, 520) + Gap);
            tallest = Math.Max(tallest, h);
            x += Math.Max(w, 520) + Gap;
        }

        (sheet.Width, sheet.Height) = (Math.Max(widest, 600), y + tallest + Head + Gap);

        static CellBox Of(IReadOnlyList<Part> parts, string id) => parts.First(p => p.Id == id).Box;
    }

    /// <summary>The cards that share an edge.</summary>
    private static List<(string, string)> Meeting(IReadOnlyList<Part> parts)
    {
        var cards = parts.Where(p => !p.Icon).ToList();
        return [.. cards.SelectMany((a, i) => cards.Skip(i + 1).Where(b => Seam(a.Box, b.Box) is not null).Select(b => (a.Id, b.Id)))];
    }

    /// <summary>The edge two boxes share, as a box of no width or no height; null where they do not meet.</summary>
    private static CellBox? Seam(CellBox a, CellBox b)
    {
        var (left, right, top, foot) = (Math.Max(a.X, b.X), Math.Min(a.Right, b.Right), Math.Max(a.Y, b.Y), Math.Min(a.Bottom, b.Bottom));
        return (left == right && foot > top) || (top == foot && right > left) ? new CellBox(left, top, right - left, foot - top) : null;
    }

    /// <summary>The screen the sample is made on: 2560 × 1440 with its taskbar.</summary>
    private static ScaleScreen Screen => new(new GridSpace(256, 144), new GridSpace(256, 139));

    /// <summary>A desktop as people make them, on that screen: what the ready-made views have none of.</summary>
    private static ViewState Sample()
    {
        var view = ViewState.Create("Sample", Screen.Grid, Screen.Area);
        var grid = view.Design.Grid;
        WidgetInstance Add(string kind, int x, int y, int w, int h)
        {
            var widget = WidgetInstance.Create(new WidgetId(kind), grid.Frac(new CellBox(x, y, w, h)));
            ScratchViews.Place(view, widget);
            return widget;
        }

        WidgetInstance Icon(string name, int x, int y)
        {
            var icon = Add("desktopItem", x, y, 8, 9);
            ((IDesktopItemConfig)icon.Config).Item = @"C:\Users\sample\Desktop\" + name;
            return icon;
        }

        // Icons in two columns at the left, a cell off the edges.
        for (var i = 0; i < 9; i++)
        {
            Icon($"File {i + 1}.txt", 1 + (8 * (i / 6)), 1 + (9 * (i % 6)));
        }

        // Three equal columns a cell apart under one header, touching.
        Add("header", 40, 4, 122, 5);
        Add("notes", 40, 9, 40, 60);
        Add("notes", 81, 9, 40, 60);
        Add("notes", 122, 9, 40, 60);

        // A block of touching cards at the right edge, a clock over it, one of them rolled up.
        Add("clock", 216, 0, 40, 18);
        Add("calendar", 200, 18, 56, 50);
        var rolled = ((IHeaded)Add("notes", 200, 68, 56, 40).Config).Head;
        RollUps.Allow(rolled, true);
        RollUps.Roll(rolled, true);

        // A fence with three items, and two small tiles a cell apart at the foot.
        var fence = Add("fence", 40, 80, 60, 40);
        foreach (var name in new[] { "Plan.docx", "Budget.xlsx", "Photo.png" })
        {
            ((IHoldsDesktopItems)fence.Config).Items.Add(((IDesktopItemConfig)Icon(name, 40, 80).Config).Item);
        }

        Add("cpu", 120, 125, 30, 14);
        Add("memory", 151, 125, 30, 14);
        fence.Rect = FenceCells.Boxed(fence.Rect, Screen.Metrics, (IHoldsDesktopItems)fence.Config);
        _ = DesktopFences.Lay(view.Design, Screen.Metrics); // ignore: whether an icon moved; they were laid nowhere yet
        return view;
    }

    private static void Box(Canvas on, double x, double y, double w, double h, Brush fill, Brush? rim)
        => Put(on, new Rectangle { Width = Math.Max(0, w), Height = Math.Max(0, h), Fill = fill, Stroke = rim, StrokeThickness = rim is null ? 0 : 1 }, x, y);

    private static void Words(Canvas on, string text, double x, double y, double size, double width)
        => Put(on, new TextBlock { Text = text, FontSize = size, MaxWidth = width, TextTrimming = TextTrimming.Clip, Foreground = Brush(235, 238, 242) }, x, y);

    private static void Put(Canvas on, FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        on.Children.Add(element);
    }

    /// <summary>A sheet's own colours: a drawing for a reviewer, not design colours.</summary>
    private static SolidColorBrush Brush(byte r, byte g, byte b, byte a = 255) => new(Windows.UI.Color.FromArgb(a, r, g, b));

    /// <summary>"2560x1440,1920x1080": the displays; null for a list that is not that.</summary>
    private static List<(int Width, int Height, int Bar)>? Parse(string text)
    {
        var list = new List<(int, int, int)>();
        foreach (var part in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var (screen, bar) = part.Split('+') is [var before, var after] ? (before, after) : (part, Taskbar.ToString(CultureInfo.InvariantCulture));
            var size = screen.Split('x', 'X');
            if (size.Length != 2 || !int.TryParse(size[0], CultureInfo.InvariantCulture, out var width) || !int.TryParse(size[1], CultureInfo.InvariantCulture, out var height)
                || !int.TryParse(bar, CultureInfo.InvariantCulture, out var taskbar) || taskbar < 0 || taskbar > 200
                || width < 320 || height < 240 || width > 8000 || height > 8000)
            {
                return null;
            }

            list.Add((width, height, taskbar));
        }

        return list.Count > 0 ? list : null;
    }

    private static string Safe(string name) => string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '-'));
}
#endif
