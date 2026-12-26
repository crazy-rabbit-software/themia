using System.Diagnostics.CodeAnalysis;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-22971] One widget of a prefilled view: its kind (or <c>kind/preset</c>), its box in DIPs from its block's corner, what differs from the kind's defaults, and whether it sits bare on the wallpaper.</summary>
public sealed record ViewTemplateWidget(string Kind, ReadyMadeBox Box, string? Config = null, bool Bare = false);

/// <summary>[S-22971] The side of the desktop a block stands at.</summary>
public enum BlockAcross
{
    Left,
    Centre,
    Right,
}

/// <summary>[S-22971] Where down that side it stands.</summary>
public enum BlockDown
{
    Top,
    Middle,
    Bottom,
}

/// <summary>[S-22971] Widgets that stand together, at one place of the desktop whatever its size.</summary>
public sealed record ViewTemplateBlock(BlockAcross Across, BlockDown Down, IReadOnlyList<ViewTemplateWidget> Widgets)
{
    internal double Width => Widgets.Max(w => w.Box.Right);

    internal double Height => Widgets.Max(w => w.Box.Bottom);
}

/// <summary>[S-22971] A view offered filled: what it is for, and its widgets in blocks at the desktop's sides. Pure data; its words go through <see cref="Str"/>.</summary>
public sealed record ViewTemplate(string Id, Str Name, Str About, string Glyph, IReadOnlyList<ViewTemplateBlock> Blocks)
{
    /// <summary>How many widgets it brings (the free allowance counts them).</summary>
    public int Count => Blocks.Sum(b => b.Widgets.Count);
}

/// <summary>
/// [S-22971] The views Add a view offers filled (owner, 2026-12-25: "there should be a few views that you can choose from that are
/// prefilled with ideas of how you could use themia"). Adding one is an entry in <see cref="All"/> and its two strings. Each is
/// laid out for the display it is made on, in whole cells of its grid: a block keeps its size and stands at its side; only on a
/// desktop too small for the blocks do all of them shrink together. <c>ViewTemplatesTests</c> hold every entry to the rules.
/// </summary>
public static class ViewTemplates
{
    /// <summary>The room between the blocks and the desktop's edge, and between two blocks, in cells.</summary>
    private const int Margin = 2;

    /// <summary>The width every column of these views has, in DIPs.</summary>
    private const double Column = 300;

    /// <summary>One thing at a time: the clock and the session in the middle, the tasks and a note at the sides.</summary>
    public static ViewTemplate Focus { get; } = new("focus", Str.ViewTemplates_Focus, Str.ViewTemplates_FocusAbout, Glyphs.Timer,
    [
        new(BlockAcross.Left, BlockDown.Top, [Row("notes", 0, 400)]),
        new(BlockAcross.Centre, BlockDown.Top,
        [
            new("clock", new(0, 0, 440, 140), Bare: true),
            new("focusSession", new(0, 150, 440, 130)),
        ]),
        new(BlockAcross.Right, BlockDown.Top, [Row("tasks", 0, 400)]),
    ]);

    /// <summary>The day at a glance: the date, the next meeting and the day's events, the inbox and the tasks.</summary>
    public static ViewTemplate Day { get; } = new("day", Str.ViewTemplates_Day, Str.ViewTemplates_DayAbout, Glyphs.Calendar,
    [
        new(BlockAcross.Left, BlockDown.Top, [Row("clock", 0, 80), Row("date", 80, 60), Row("meeting", 140, 60), Row("calendarDay", 200, 340)]),
        new(BlockAcross.Right, BlockDown.Top, [Row("email", 0, 270), Row("tasks", 270, 270)]),
    ]);

    /// <summary>What the computer is doing: its readings over time, the busiest apps and the drives.</summary>
    public static ViewTemplate Pc { get; } = new("pc", Str.ViewTemplates_Pc, Str.ViewTemplates_PcAbout, Glyphs.Cpu,
    [
        new(BlockAcross.Left, BlockDown.Top, [Row("topProcesses", 0, 470), Row("drives", 470, 130)]),
        new(BlockAcross.Right, BlockDown.Top, [Row("cpu", 0, 120), Row("gpu", 120, 120), Row("memory", 240, 120), Row("disk", 360, 120), Row("network", 480, 120)]),
    ]);

    /// <summary>The weather now, the days ahead, and the sky.</summary>
    public static ViewTemplate Weather { get; } = new("weather", Str.ViewTemplates_Weather, Str.ViewTemplates_WeatherAbout, Glyphs.Weather,
    [
        new(BlockAcross.Left, BlockDown.Top, [Row("weatherNow", 0, 200), Row("rainNextHour", 200, 160), Row("weatherForecast", 360, 270)]),
        new(BlockAcross.Right, BlockDown.Top, [Row("sun", 0, 160), Row("moon", 160, 160), Row("airQuality", 320, 160)]),
    ]);

    /// <summary>Music along the foot of the desktop: the cover, the sound's own picture, the volume of each app.</summary>
    public static ViewTemplate Music { get; } = new("music", Str.ViewTemplates_Music, Str.ViewTemplates_MusicAbout, Glyphs.Music,
    [
        new(BlockAcross.Left, BlockDown.Bottom, [new("music", new(0, 0, Column, 330), Config: """{ "style": "Cover" }""")]),
        new(BlockAcross.Centre, BlockDown.Bottom, [new("audioVisualizer", new(0, 0, 580, 160), Bare: true)]),
        new(BlockAcross.Right, BlockDown.Top, [new("clock", new(0, 0, Column, 100), Bare: true)]),
        new(BlockAcross.Right, BlockDown.Bottom, [Row("volume", 0, 60), Row("mixer", 60, 180)]),
    ]);

    /// <summary>What goes on: a feed of one's own beside a few prices and a line to think about.</summary>
    public static ViewTemplate News { get; } = new("news", Str.ViewTemplates_News, Str.ViewTemplates_NewsAbout, Glyphs.Rss,
    [
        new(BlockAcross.Left, BlockDown.Top, [Row("rss", 0, 540)]),
        new(BlockAcross.Right, BlockDown.Top,
        [
            Stock("AAPL", "Apple", 0),
            Stock("MSFT", "Microsoft", 130),
            Stock("NVDA", "NVIDIA", 260),
            Row("quote", 390, 150),
        ]),
    ]);

    /// <summary>Files to hand: what was downloaded and opened last, the clipboard and the drives.</summary>
    public static ViewTemplate Files { get; } = new("files", Str.ViewTemplates_Files, Str.ViewTemplates_FilesAbout, Glyphs.Folder,
    [
        new(BlockAcross.Left, BlockDown.Top,
        [
            new("folder", new(0, 0, Column, 270), Config: """{ "style": "list", "path": "%USERPROFILE%\\Downloads" }"""),
            Row("recentFiles", 270, 270),
        ]),
        new(BlockAcross.Right, BlockDown.Top, [Row("clipboard", 0, 350), Row("drives", 350, 130), Row("recycleBin", 480, 60)]),
    ]);

    /// <summary>Every prefilled view, in the page's order.</summary>
    public static IReadOnlyList<ViewTemplate> All { get; } = [Focus, Day, Pc, Weather, Music, News, Files];

    /// <summary>The prefilled view named <paramref name="id"/>, or null.</summary>
    public static ViewTemplate? Find(string? id) => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

    /// <summary>The prefilled views this build can make: every widget of each one installed.</summary>
    public static IReadOnlyList<ViewTemplate> Offered()
        => [.. All.Where(t => t.Blocks.SelectMany(b => b.Widgets).All(w => WidgetPick.TryParse(w.Kind, out _)))];

    /// <summary>
    /// Every widget of <paramref name="template"/> with its box on <paramref name="on"/>, in whole cells inside its visible area, at
    /// the display's content <paramref name="scale"/> ([S-6532]), or as much smaller as the blocks need to stand clear of each other.
    /// </summary>
    public static IReadOnlyList<(ViewTemplateWidget Widget, CellBox Box)> Laid(ViewTemplate template, ScaleScreen on, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(template);
        var size = Size(template, on, scale);
        int Cell(double dip) => (int)Math.Round(dip * size / GridGeometry.CellDip, MidpointRounding.AwayFromZero);

        var laid = new List<(ViewTemplateWidget, CellBox)>(template.Count);
        foreach (var block in template.Blocks)
        {
            var (width, height) = (Cell(block.Width), Cell(block.Height));
            var x = block.Across switch
            {
                BlockAcross.Left => Margin,
                BlockAcross.Centre => (on.Area.Cols - width) / 2,
                _ => on.Area.Cols - Margin - width,
            };
            var y = block.Down switch
            {
                BlockDown.Top => Margin,
                BlockDown.Middle => (on.Area.Rows - height) / 2,
                _ => on.Area.Rows - Margin - height,
            };
            foreach (var widget in block.Widgets)
            {
                // Each edge to its own line, so what touches in the block touches here.
                var (left, top) = (Cell(widget.Box.X), Cell(widget.Box.Y));
                laid.Add((widget, new CellBox(Math.Max(0, x) + left, Math.Max(0, y) + top, Math.Max(1, Cell(widget.Box.Right) - left), Math.Max(1, Cell(widget.Box.Bottom) - top))));
            }
        }

        return laid;
    }

    /// <summary>How large the widgets of <paramref name="template"/> are laid on <paramref name="on"/>: the display's content <paramref name="scale"/>, or as much smaller as they need to stand clear of each other.</summary>
    internal static double Size(ViewTemplate template, ScaleScreen on, double scale)
        => Math.Min(double.IsFinite(scale) && scale > 0 ? scale : 1, Room(template, on.Area));

    /// <summary>
    /// A view of <paramref name="template"/> for the display <paramref name="made"/> (null: the first-run views' design grid), every id
    /// new, named and marked as the template is.
    /// </summary>
    public static ViewState View(ViewTemplate template, ScaleScreen? made, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(template);
        var on = made ?? new ScaleScreen(Arrangement.DesignGrid, FirstRunDesktop.Area);
        var view = ViewState.Create(template.Name.Text(), on.Grid, on.Area);
        view.Icon = template.Glyph;
        foreach (var (widget, box) in Laid(template, on, scale))
        {
            if (FirstRunDesktop.Build(new FirstRunDesktop.Seed(widget.Kind, new FracRect(on.Grid.X(box.X), on.Grid.Y(box.Y), on.Grid.X(box.W), on.Grid.Y(box.H)), widget.Bare, widget.Config)) is { } built)
            {
                view.Add(built);
            }
        }

        return view;
    }

    /// <summary>How large the blocks may be for all of them to stand on <paramref name="area"/> clear of one another.</summary>
    private static double Room(ViewTemplate template, GridSpace area)
    {
        double Widest(BlockAcross side) => template.Blocks.Where(b => b.Across == side).Select(b => b.Width).DefaultIfEmpty(0).Max();
        var sides = Math.Max(Widest(BlockAcross.Left), Widest(BlockAcross.Right));
        var centre = Widest(BlockAcross.Centre);
        var (wide, gaps) = centre > 0 ? (centre + (2 * sides), 4) : (2 * sides, 3);
        var across = (area.Cols - (gaps * Margin)) * GridGeometry.CellDip / wide;
        var down = template.Blocks.GroupBy(b => b.Across)
            .Min(side => (area.Rows - ((side.Count() + 1) * Margin)) * GridGeometry.CellDip / side.Sum(b => b.Height));

        // A cell to spare: each edge is rounded to its own line.
        return Math.Max(0.1, Math.Min(across, down) - 0.02);
    }

    private static ViewTemplateWidget Row(string kind, double top, double height) => new(kind, new(0, top, Column, height));

    [SuppressMessage("Globalization", "CA1303", Justification = "A company's name is the same in every language.")]
    private static ViewTemplateWidget Stock(string symbol, string name, double top)
        => Row("stock", top, 130) with { Config = $$"""{ "symbol": "{{symbol}}", "displayName": "{{name}}" }""" };
}
