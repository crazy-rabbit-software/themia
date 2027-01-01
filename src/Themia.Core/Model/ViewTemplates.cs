using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-22971] One widget of a prefilled view: its kind (or <c>kind/preset</c>), its box in DIPs from the view's corner, what differs from the kind's defaults, and whether it sits bare on the wallpaper.</summary>
public sealed record ViewTemplateWidget(string Kind, ReadyMadeBox Box, string? Config = null, bool Bare = false);

/// <summary>[S-24450] Where a view's widgets stand on the desktop, always in the middle across.</summary>
public enum ViewStands
{
    /// <summary>In the middle, the wallpaper all round them.</summary>
    Middle,

    /// <summary>A band low on it, the wallpaper above; as low as the bar of views leaves it in sight.</summary>
    Low,
}

/// <summary>[S-22971] A view offered filled: what it is for, and its widgets together at one place of the desktop whatever its size. Pure data; its words go through <see cref="Str"/>.</summary>
public sealed record ViewTemplate(string Id, Str Name, Str About, string Glyph, ViewStands Stands, IReadOnlyList<ViewTemplateWidget> Widgets)
{
    /// <summary>How many widgets it brings (the free allowance counts them).</summary>
    public int Count => Widgets.Count;

    internal double Width => Widgets.Max(w => w.Box.Right);

    internal double Height => Widgets.Max(w => w.Box.Bottom);
}

/// <summary>
/// [S-22971] The views Add a view offers filled (owner, 2026-12-25: "there should be a few views that you can choose from that are
/// prefilled with ideas of how you could use themia"). Adding one is an entry in <see cref="All"/> and its two strings.
/// [S-24450]..[S-24454] Every widget has the size it reads best at, chosen first, and the layout follows from them, one gap between all
/// (owner, 2026-12-26: "the widgets are designed for smaller sizes, keep that in mind. dont try to scale the widgets just because there
/// is the space"; "what are the sizes that a user would display it himself"): a large desktop has more wallpaper round them, only one too
/// small shrinks them. The sizes are held by <c>ViewTemplatesTests.S24453_</c>.
/// </summary>
public static class ViewTemplates
{
    /// <summary>[S-24451] The room between two widgets, one cell: beside and under each, in DIPs.</summary>
    internal const double Gap = GridGeometry.CellDip;

    /// <summary>The room between the widgets and the desktop's edge, in cells.</summary>
    private const int Margin = 2;

    /// <summary>
    /// [S-24455] The cells at the desktop's foot no widget of these views stands on: the bar of views is there while one is chosen
    /// ([S-24391], 139 DIPs), and what is shown then is what is added ([S-24394]).
    /// </summary>
    internal const int Foot = 16;

    private const string Area = """{ "chart": "area" }""";

    // Every box in cells. A list's height is whole rows under its head: 30 + 30 a row (tasks, table, folder, clipboard), 30 + 40 a row (mail).

    /// <summary>One thing at a time: a large clock on the wallpaper, and under it the tasks, the session and a note.</summary>
    public static ViewTemplate Focus { get; } = new("focus", Str.ViewTemplates_Focus, Str.ViewTemplates_FocusAbout, Glyphs.Timer, ViewStands.Middle,
    [
        At("clock", 0, 0, 61, 21) with { Bare = true },
        At("tasks", 0, 22, 30, 27),
        At("focusSession", 31, 22, 30, 6),
        At("notes", 31, 29, 30, 20),
    ]);

    /// <summary>The day at a glance: the time, the week and the weather; the day's events; the tasks and the mail.</summary>
    public static ViewTemplate Day { get; } = new("day", Str.ViewTemplates_Day, Str.ViewTemplates_DayAbout, Glyphs.Calendar, ViewStands.Middle,
    [
        At("clock", 0, 0, 30, 11),
        At("date", 0, 12, 30, 10, """{ "style": "week" }"""),
        At("weatherNow", 0, 23, 30, 19),
        At("calendarDay", 31, 0, 30, 42),
        At("tasks", 62, 0, 30, 18),
        At("email", 62, 19, 30, 23),
    ]);

    /// <summary>What the computer is doing, in a low band: the busiest apps, its readings over time and the drives.</summary>
    public static ViewTemplate Pc { get; } = new("pc", Str.ViewTemplates_Pc, Str.ViewTemplates_PcAbout, Glyphs.Cpu, ViewStands.Low,
    [
        At("topProcesses", 0, 0, 32, 27, """{ "style": "table" }"""),
        At("cpu", 33, 0, 30, 13, Area),
        At("gpu", 33, 14, 30, 13, Area),
        At("memory", 64, 0, 30, 13, Area),
        At("network", 64, 14, 30, 13, Area),
        At("disk", 95, 0, 30, 13, Area),
        At("drives", 95, 14, 30, 13, """{ "style": "standing" }"""),
    ]);

    /// <summary>The weather now and the days ahead, one over the other; beside them the rain of the next hour, the air, the sun and the moon.</summary>
    public static ViewTemplate Weather { get; } = new("weather", Str.ViewTemplates_Weather, Str.ViewTemplates_WeatherAbout, Glyphs.Weather, ViewStands.Middle,
    [
        At("weatherNow", 0, 0, 59, 20),
        At("weatherForecast", 0, 21, 59, 21, """{ "style": "curve" }"""),
        At("rainNextHour", 60, 0, 30, 13),
        At("airQuality", 60, 14, 30, 6),
        At("sun", 60, 21, 30, 10),
        At("moon", 60, 32, 30, 10),
    ]);

    /// <summary>A small player low on the desktop: the song and the sound's own picture, the volume and that of each app.</summary>
    public static ViewTemplate Music { get; } = new("music", Str.ViewTemplates_Music, Str.ViewTemplates_MusicAbout, Glyphs.Music, ViewStands.Low,
    [
        At("music", 0, 0, 40, 10),
        At("audioVisualizer", 0, 11, 40, 11, """{ "style": "bars", "head": { "place": "hidden" } }"""),
        At("volume", 41, 0, 30, 6),
        At("mixer", 41, 7, 30, 15),
    ]);

    /// <summary>What goes on: a feed of one's own, beside it a few prices and a line to think about.</summary>
    public static ViewTemplate News { get; } = new("news", Str.ViewTemplates_News, Str.ViewTemplates_NewsAbout, Glyphs.Rss, ViewStands.Middle,
    [
        At("rss", 0, 0, 40, 41),
        At("stock", 41, 0, 30, 13, """{ "symbol": "NVDA", "displayName": "NVIDIA", "chart": "candles" }"""),
        At("stock", 72, 0, 30, 13, """{ "symbol": "AAPL", "displayName": "Apple", "chart": "candles" }"""),
        At("stock", 41, 14, 30, 13, """{ "symbol": "MSFT", "displayName": "Microsoft", "chart": "candles" }"""),
        At("stock", 72, 14, 30, 13, """{ "symbol": "AMZN", "displayName": "Amazon", "chart": "candles" }"""),
        At("stock", 41, 28, 30, 13, """{ "shows": "exchangeRate", "baseCurrency": "EUR", "quoteCurrency": "USD", "chart": "candles" }"""),
        At("quote", 72, 28, 30, 13),
    ]);

    /// <summary>Files to hand, in a low band: what was downloaded and opened last, the clipboard, the drives and the Recycle Bin.</summary>
    public static ViewTemplate Files { get; } = new("files", Str.ViewTemplates_Files, Str.ViewTemplates_FilesAbout, Glyphs.Folder, ViewStands.Low,
    [
        At("folder", 0, 0, 30, 21, """{ "style": "list", "path": "%USERPROFILE%\\Downloads" }"""),
        At("recentFiles", 31, 0, 39, 21, """{ "style": "details" }"""),
        At("clipboard", 71, 0, 30, 21),
        At("drives", 102, 0, 30, 14, """{ "style": "standing" }"""),
        At("recycleBin", 102, 15, 30, 6),
    ]);

    /// <summary>Every prefilled view, in the page's order.</summary>
    public static IReadOnlyList<ViewTemplate> All { get; } = [Focus, Day, Pc, Weather, Music, News, Files];

    /// <summary>The prefilled view named <paramref name="id"/>, or null.</summary>
    public static ViewTemplate? Find(string? id) => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

    /// <summary>The prefilled views this build can make: every widget of each one installed.</summary>
    public static IReadOnlyList<ViewTemplate> Offered()
        => [.. All.Where(t => t.Widgets.All(w => WidgetPick.TryParse(w.Kind, out _)))];

    /// <summary>
    /// [S-24451] [S-24452] Every widget of <paramref name="template"/> with its box on <paramref name="on"/>, in whole cells inside its visible area, at
    /// the display's content <paramref name="scale"/> ([S-6532]), or as much smaller as they need to stand on it. The gap is one cell at every size.
    /// </summary>
    public static IReadOnlyList<(ViewTemplateWidget Widget, CellBox Box)> Laid(ViewTemplate template, ScaleScreen on, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(template);
        var size = Size(template, on, scale);

        // A box goes to where its neighbour begins, less the one cell between them, so two edges in line stay in line.
        int Begins(double dip) => (int)Math.Round(dip * size / GridGeometry.CellDip, MidpointRounding.AwayFromZero);
        int Ends(double dip) => Begins(dip + Gap) - 1;

        var (width, height) = (Ends(template.Width), Ends(template.Height));
        var x = Math.Max(0, (on.Area.Cols - width) / 2);
        var lowest = on.Area.Rows - Foot - height;
        var y = template.Stands == ViewStands.Middle ? Math.Min(lowest, (on.Area.Rows - height) / 2) : lowest;
        y = Math.Clamp(Math.Max(Margin, y), 0, Math.Max(0, on.Area.Rows - height));
        return [.. template.Widgets.Select(widget =>
        {
            var (left, top) = (Begins(widget.Box.X), Begins(widget.Box.Y));
            return (widget, new CellBox(x + left, y + top, Math.Max(1, Ends(widget.Box.Right) - left), Math.Max(1, Ends(widget.Box.Bottom) - top)));
        })];
    }

    /// <summary>[S-24452] How large the widgets of <paramref name="template"/> are laid on <paramref name="on"/>: the display's content <paramref name="scale"/>, never more, or as much smaller as they need to stand on it.</summary>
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

    /// <summary>How large the widgets may be for all of them to stand on <paramref name="area"/>, its margins round them.</summary>
    private static double Room(ViewTemplate template, GridSpace area)
    {
        static double Fits(int cells, double dips) => (cells - (2 * Margin) + 1) * GridGeometry.CellDip / (dips + Gap);
        return Math.Max(0.1, Math.Min(Fits(area.Cols, template.Width), Fits(area.Rows, template.Height)));
    }

    /// <summary>A widget at its box in cells from the view's corner.</summary>
    private static ViewTemplateWidget At(string kind, int x, int y, int w, int h, string? config = null)
        => new(kind, new(x * GridGeometry.CellDip, y * GridGeometry.CellDip, w * GridGeometry.CellDip, h * GridGeometry.CellDip), config);
}
