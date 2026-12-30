using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-893] The first-run desktop as data: which widgets (by id), where on the 2560×1440 grid it was
/// laid out on, whether each sits bare on the wallpaper, and what of its default config differs, as a
/// JSON fragment in the state file's own shape. Built through each widget's descriptor and the state's
/// JSON, so the seed names no config type; a widget this build does not have is left out, logged.
/// The product's choice of widgets, not a per-widget table: a widget's own rules stay its own.
/// </summary>
internal static class FirstRunDesktop
{
    private const string Scope = "first-run";

    /// <summary>
    /// One seeded widget. <paramref name="Id"/> is a pick ([S-16682]: a kind's id, or <c>kind/preset</c>);
    /// <paramref name="Config"/> is merged over its new config, property by property. <paramref name="Align"/>: where its content stands, null the kind's own.
    /// </summary>
    internal sealed record Seed(string Id, FracRect Rect, bool Bare = false, string? Config = null, ContentAlign? Align = null);

    /// <summary>
    /// [S-893] Home: the desktop's icons in a fence top left ([S-24808]) over the note that says how Themia is used ([S-24807]), the
    /// quick settings along the top centre, the weather and a clock top right, and the four meters as cards down the right edge.
    /// [S-24810] All of it a cell off the screen's edges. The clock first, so a reset or a recovery shows it on top. In the current
    /// language, as the views' names are.
    /// </summary>
    internal static IReadOnlyList<Seed> Home =>
    [
        // Its figures end where the meters' cards do.
        new("clock", Cells(224, 1, 31, 13), Bare: true, Align: ContentAlign.Right),

        // [S-24809] The weather where the device is; never someone else's town.
        new("weatherNow", Cells(204, 1, 19, 13), Bare: true),

        // The meters stand on each other, so they join to one card.
        new("cpu", Meter(0)),
        new("memory", Meter(1)),
        new("gpu", Meter(2)),
        new("network", Meter(3)),

        // Square tiles side by side along the top, about the screen's centre (cells 110 to 146 of 256).
        new("quickToggle/doNotDisturb", Tile(0)),
        new("quickToggle/colorFilters", Tile(1)),
        new("quickToggle/nightLight", Tile(2)),
        new("quickToggle/airplaneMode", Tile(3)),
        new("quickToggle/bluetooth", Tile(4)),
        new("quickToggle/wifi", Tile(5)),

        new("fence", Cells(1, 1, 60, 64), Config: $$"""{"name":"{{JsonEncodedText.Encode(Str.Shell_View_DefaultName.Text())}}","rules":{"everything":true} }"""),
        new("notes", Cells(1, 66, 60, 58), Config: """{"introduces":true}"""),
    ];

    /// <summary>
    /// [S-893] Work: the month as a wall calendar, tasks and a note side by side across the top left, a clock
    /// with the date top right, a cell off the edges ([S-24810]). Calendar and tasks show their Set up button until an account exists
    /// ([S-1860]); notes work at once.
    /// </summary>
    internal static IReadOnlyList<Seed> Work { get; } =
    [
        new("clock", Cells(232, 1, 23, 12), Bare: true, Align: ContentAlign.Right),
        new("calendar", Cells(1, 1, 80, 71), Config: """{"style":"events"}"""),
        new("tasks", Cells(81, 1, 51, 71)),
        new("notes", Cells(132, 1, 51, 71)),
    ];

    /// <summary>
    /// [S-20903] The visible area the views are designed for: the design grid over a taskbar of 48 DIPs. Stated, so what stands
    /// at the foot of it (Home's meters) stands on the taskbar of every display from the first show.
    /// </summary>
    internal static GridSpace Area { get; } = new(256, 139);

    /// <summary>A view named <paramref name="name"/> holding <paramref name="seeds"/>, every id new.</summary>
    internal static ViewState View(string name, IReadOnlyList<Seed> seeds)
    {
        var view = ViewState.Create(name, Arrangement.DesignGrid, Area);
        foreach (var seed in seeds)
        {
            if (Build(seed) is { } widget)
            {
                // A new view's one layout, which no display shows yet: nothing to spread to.
                view.Add(widget);
            }
        }

        return view;
    }

    /// <summary>
    /// The widget a seed stands for: its descriptor's default config with the seed's fragment over
    /// it, read back through the state's JSON and copied, so every id inside it (a shortcut's own) is new
    /// on each call as a pasted copy's are. Null for a widget this build does not have.
    /// </summary>
    internal static WidgetInstance? Build(Seed seed)
    {
        if (!WidgetPick.TryParse(seed.Id, out var id))
        {
            Log.Warn(Scope, $"the first-run desktop names a widget this build does not have ('{seed.Id}'); it is left out");
            return null;
        }

        var widget = WidgetInstance.Create(id, seed.Rect);
        if (seed.Config is { } fragment)
        {
            widget.Config = StateJson.Merged(widget.Config, fragment);
        }

        // [S-24809] Weather with no place of its own is the weather here.
        DevicePlaces.StartHere(widget.Config);

        if (seed.Bare)
        {
            widget.Background = FillChoice.Transparent();
        }

        widget.Align = seed.Align;

        return widget;
    }

    /// <summary>A box of whole cells of the grid the first-run views are designs on ([S-19620], <see cref="Arrangement.DesignGrid"/>), as fractions.</summary>
    private static FracRect Cells(int x, int y, int w, int h) => Arrangement.DesignGrid.Frac(new CellBox(x, y, w, h));

    /// <summary>The lowest ends a cell over the taskbar (<see cref="Area"/>).</summary>
    private static FracRect Meter(int i) => Cells(224, 94 + (11 * i), 31, 11);

    private static FracRect Tile(int i) => Cells(110 + (6 * i), 1, 6, 6);
}
