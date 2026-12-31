#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24760] Debug only: <c>Themia.exe --check display-changes &lt;out.txt&gt;</c>. The real display pass
/// (<see cref="AppHost.ReconcileDisplays"/>) of a real host, over displays this check says Windows reports
/// (<see cref="Monitors.StandIn"/>): other resolutions, upright and very wide ones, a display unplugged and plugged in again,
/// renumbered, on another connector, waking without its path, none at all, and all of it with something held, open or
/// selected. After every step each display that should have one has one surface over it, its cards on its own grid lines and in
/// reach, every surface settled, and nothing stored but what the step says. Last a storm: a run of changes from a seed, and the
/// first displays again, which show what they showed. Run it through <c>scripts/own-desktop.py</c>.
/// </summary>
internal sealed class DisplayChangesCheck
{
    private const string Scope = "display-changes-check";
    private const string PathA = @"\\?\display#del40f6#5&2b2a8e3c&0&uid4357#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string PathB = @"\\?\display#gsm5b7f#5&2b2a8e3c&0&uid4358#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string PathBElsewhere = @"\\?\display#gsm5b7f#7&1c0d9f11&0&uid1220#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string PathRemote = @"\\?\display#rdpidd#1&28a6823a&0&uid256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    /// <summary>What displays there are: the common ones, upright, very wide, a small laptop at a high scale, and the least Windows sets.</summary>
    private static readonly (int Width, int Height)[] Sizes =
    [
        (3840, 2160), (1920, 1080), (1920, 1200), (1366, 768), (1280, 720), (1024, 768), (800, 600), (640, 480),
        (1080, 1920), (1440, 2560), (3440, 1440), (5120, 1440), (7680, 4320),
    ];

    private readonly CheckReport _report;
    private readonly StandInDesktop _stand;
    private readonly int _seed;
    private List<MonitorTarget> _reported = [];

    private DisplayChangesCheck(CheckReport report, StandInDesktop stand, int seed) => (_report, _stand, _seed) = (report, stand, seed);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "display-changes",
        "<out.txt> [--seed n]",
        """
        the real display pass over displays that change: resolutions, a display unplugged and back, renumbered, on another connector,
        without its path, none reported, with a widget held, a page open or something selected; then a storm of changes from a seed.
        Every surface over its display, every card on its lines, nothing stored, PASS or FAIL [S-24760]
        """,
        run => RunAsync(run, run.PathArg(0)));

    private AppHost Host => _stand.Host;

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        Log.AddSink(static record =>
        {
            if (record.Level >= LogLevel.Warn)
            {
                Console.WriteLine(LogFormat.Record(record));
            }
        });

        StandInDesktop? stand = null;
        try
        {
            var state = AppState.CreateDefault();
            var second = state.Views.Count > 1 ? state.Views[1] : null;
            if (second is null)
            {
                second = ViewState.Create("Second", new GridSpace(192, 108));
                state.Views.Add(second);
            }

            ScratchViews.Place(second, WidgetInstance.Create(new WidgetId("notes"), second.Design.Grid.Frac(new CellBox(60, 30, 31, 40))));
            // The first display's view last: a display given "the last view shown" ([S-847]) would show that one.
            state.ShowViewOn(PathB, second.Id);
            state.ShowViewOn(PathA, state.Views[0].Id);

            stand = StandInDesktop.Create(Scope, state);
            stand.Host.StandInsForCheck();
            var check = new DisplayChangesCheck(report, stand, int.TryParse(run.Option("--seed"), out var seed) ? seed : 1);
            await check.StepsAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            stand?.Dispose();
            Monitors.StandIn = null;
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>A display as Windows reports it, off-screen: <paramref name="x"/> pixels right of the far corner.</summary>
    private static MonitorTarget Display(string id, int width, int height, int x = 0, bool primary = false, int taskbar = 48, string gdi = @"\\.\DISPLAY1", bool resolved = true)
        => StandInDesktop.Display(id, StandInDesktop.OffScreen(width, height, x), taskbar) with { GdiName = gdi, IsPrimary = primary, IdResolved = resolved };

    private static MonitorTarget A(int width = 2560, int height = 1440, int taskbar = 48, string gdi = @"\\.\DISPLAY1") => Display(PathA, width, height, primary: true, taskbar: taskbar, gdi: gdi);

    private static MonitorTarget B(int width = 1920, int height = 1080, bool primary = false, string id = PathB, string gdi = @"\\.\DISPLAY2", bool resolved = true)
        => Display(id, width, height, 8000, primary, gdi: gdi, resolved: resolved);

    private async Task StepsAsync()
    {
        Monitors.StandIn = () => [.. _reported];
        var viewA = Host.State.Views[0].Id;
        var viewB = Host.State.MonitorViews[PathB];

        await ReportAsync("two displays at the start", A(), B()).ConfigureAwait(true);
        Host.StartHistoryForCheck();
        var stored = Stored();
        var first = Drawn();

        foreach (var (width, height) in Sizes)
        {
            await ReportAsync($"the first display at {width} x {height}", A(width, height), B()).ConfigureAwait(true);
        }

        await ReportAsync("the first display as it was", A(), B()).ConfigureAwait(true);
        Expect(Drawn() == first, "it shows exactly what it showed");
        Expect(Stored() == stored, "no resolution stored anything");

        var kept = Surface(PathA);
        await ReportAsync("the second display unplugged", A()).ConfigureAwait(true);
        Expect(ReferenceEquals(Surface(PathA), kept), "the other display's surface is the one it was");
        await ReportAsync("plugged in again, the numbers and the order turned round", B(gdi: @"\\.\DISPLAY1"), A(gdi: @"\\.\DISPLAY2")).ConfigureAwait(true);
        Expect(Drawn() == first && Stored() == stored, "both show what they showed, nothing stored");

        await ReportAsync("no display reported").ConfigureAwait(true);
        Expect(Host.Surfaces.Count == 2, "the surfaces stay");

        await ReportAsync("the second display the primary one", A() with { IsPrimary = false }, B(primary: true)).ConfigureAwait(true);
        await ReportAsync("a remote session's display alone", Display(PathRemote, 1600, 900, primary: true)).ConfigureAwait(true);
        await ReportAsync("the remote session ended", A(), B()).ConfigureAwait(true);
        Expect(Drawn() == first, "both show what they showed");

        await ReportAsync("a display of no size among them", A(), B(), Display(PathRemote, 0, 0, 12000, taskbar: 0)).ConfigureAwait(true);
        await ReportAsync("and gone", A(), B()).ConfigureAwait(true);

        await ReportAsync("the second display unplugged", A()).ConfigureAwait(true);
        await ReportAsync("it wakes without its path", A(), B(id: @"\\.\DISPLAY2", resolved: false)).ConfigureAwait(true);
        await ReportAsync("it says its path", A(), B()).ConfigureAwait(true);
        Expect(Surface(PathB)?.CurrentViewId == viewB, "it shows its own view");

        await ReportAsync("the second display unplugged", A()).ConfigureAwait(true);
        await ReportAsync("plugged into another connector", A(), B(id: PathBElsewhere)).ConfigureAwait(true);
        Expect(Surface(PathBElsewhere)?.CurrentViewId == viewB, "it shows the view it showed on the first one");
        await ReportAsync("back on its own", A(), B()).ConfigureAwait(true);
        Expect(Surface(PathB)?.CurrentViewId == viewB && Surface(PathA)?.CurrentViewId == viewA, "both show their own view");

        await HeldAsync(viewB).ConfigureAwait(true);
        await DeadWindowAsync().ConfigureAwait(true);
        await ScalesAsync(first).ConfigureAwait(true);
        Expect(Stored() == stored, "nothing of it stored anything");
        await StormAsync().ConfigureAwait(true);
        await ReportAsync("the first displays again", A(), B()).ConfigureAwait(true);
        Expect(Drawn() == first, "both show what they showed at the start");
        Expect(Stored() == stored, "and nothing is stored");
    }

    /// <summary>Edit mode, a selection, a widget held, a placement, a gallery and a page, each with its display going or changing under it.</summary>
    private async Task HeldAsync(string viewB)
    {
        await ReportAsync("two displays, to edit", A(), B()).ConfigureAwait(true);
        Host.SetEditMode(true);
        await RestAsync("edit mode").ConfigureAwait(true);
        var notes = Host.State.FindView(viewB)!.Widgets[0].Id;
        var stored = Stored();

        Host.Select(notes);
        await ReportAsync("the display of the selected widget unplugged", A()).ConfigureAwait(true);
        Expect(Host.Selection.IsEmpty, "a widget no display shows is not selected");
        Host.DeleteSelected();
        Expect(Host.State.FindView(viewB)!.Find(notes) is not null, "Delete takes away nothing out of sight");
        if (Host.State.FindView(viewB)!.Find(notes) is null)
        {
            Host.Undo();
        }

        await ReportAsync("it is back", A(), B()).ConfigureAwait(true);

        foreach (var (what, next) in new (string, MonitorTarget[])[]
        {
            ("its display unplugged", [A()]),
            ("its display at 1280 x 720", [A(), B(1280, 720)]),
            ("the taskbar of its display grown", [A(), Display(PathB, 1920, 1080, 8000, taskbar: 120, gdi: @"\\.\DISPLAY2")]),
        })
        {
            var surface = Surface(PathB)!;
            var card = surface.CardFor(notes)!;
            Host.Select(notes);
            surface.BeginMove(card);
            surface.PreviewMove(card, -0.2, 0.1);
            surface.FlushMove();
            Expect(Host.HoldsWidgets, "a widget is held");
            await ReportAsync($"a widget held, {what}", next).ConfigureAwait(true);
            Expect(!Host.HoldsWidgets, "nothing is held any more");
            Expect(Stored() == stored, "and it is stored where it was");
            await ReportAsync("the displays as they were", A(), B()).ConfigureAwait(true);
        }

        Host.BeginPlacement(new WidgetPick(new WidgetId("clock")));
        await ReportAsync("a widget to place, a display unplugged", A()).ConfigureAwait(true);
        Expect(Host.Placing is not null, "it can still be placed on the other");
        Host.CancelPlacement();
        await ReportAsync("the displays as they were", A(), B()).ConfigureAwait(true);

        Surface(PathB)!.OpenWidgetGallery();
        await ReportAsync("the gallery open, its display unplugged", A()).ConfigureAwait(true);
        await ReportAsync("the displays as they were", A(), B()).ConfigureAwait(true);
        foreach (var (width, height) in new[] { (800, 600), (1080, 1920), (1920, 1080) })
        {
            Surface(PathB)!.OpenWidgetGallery();
            await ReportAsync($"the gallery open, its display at {width} x {height}", A(), B(width, height)).ConfigureAwait(true);
        }

        Host.Select(null);
        Host.SetEditMode(false);
        await RestAsync("edit mode left").ConfigureAwait(true);
        Expect(Stored() == stored, "nothing of it stored anything");
    }

    /// <summary>A surface whose window Windows took away: the next pass builds it again.</summary>
    private async Task DeadWindowAsync()
    {
        var dead = Surface(PathB)!;
        dead.LoseWindowForCheck();
        Expect(!dead.IsAlive, "the second display's window is gone under it");
        await ReportAsync("the next display message", A(), B()).ConfigureAwait(true);
        Expect(Surface(PathB) is { } again && !ReferenceEquals(again, dead), "it has a new one");
    }

    /// <summary>
    /// [S-24845] The display's scale changed twice in quick succession (issue 220). The real scale is this PC's and stays: the check
    /// says what Windows reports for the display and for the surface's window; a surface made anew has a real window, at the real scale.
    /// </summary>
    private async Task ScalesAsync(string first)
    {
        var real = Surface(PathA)!.Dpi;
        var recommended = real + 24;
        Monitors.StandIn = null;
        var displays = Monitors.All();
        Monitors.StandIn = () => [.. _reported];
        Expect(displays.Count == 0 || displays.Exists(d => d.Dpi == real), $"a window here is at the scale of one of this PC's displays ({real} DPI; {string.Join(", ", displays.Select(d => d.Dpi))})");

        var at = Surface(PathA)!;
        at.DpiForCheck = recommended;
        await ReportAsync("the first display at another scale, its window with it", A() with { Dpi = recommended }, B()).ConfigureAwait(true);
        Expect(ReferenceEquals(Surface(PathA), at), "its surface is the one it was");

        await ReportAsync("the scale changed again, which the window missed", A() with { Dpi = real }, B()).ConfigureAwait(true);
        var anew = Surface(PathA);
        Expect(anew is not null && !ReferenceEquals(anew, at) && anew.Dpi == real, "it has a new surface at the display's scale");
        Expect(Drawn() == first, "it shows what it showed");
        await ReportAsync("the next display message", A() with { Dpi = real }, B()).ConfigureAwait(true);
        Expect(ReferenceEquals(Surface(PathA), anew), "the new surface stays");

        // A window told only after the first pass: the pass itself, then the word, then the second look.
        _reported = [A() with { Dpi = recommended }, B()];
        Host.ReconcileDisplays();
        anew!.DpiForCheck = recommended;
        await RestAsync("a window told a moment later").ConfigureAwait(true);
        Judge("a window told a moment later", quiet: false);
        Expect(ReferenceEquals(Surface(PathA), anew), "its surface is the one it was");

        // Windows that never follow: made anew once, then left.
        anew.DpiForCheck = 0;
        await ReportAsync("a scale no window takes", A() with { Dpi = recommended }, B()).ConfigureAwait(true);
        var left = Surface(PathA);
        Expect(left is not null && !ReferenceEquals(left, anew), "one new surface");
        await ReportAsync("the next display message", A() with { Dpi = recommended }, B()).ConfigureAwait(true);
        Expect(ReferenceEquals(Surface(PathA), left), "and no other");
        await ReportAsync("the displays as they were", A(), B()).ConfigureAwait(true);
        Expect(Drawn() == first, "both show what they showed");
    }

    /// <summary>Changes in any order, several before a pass has run as Windows sends them, from the seed.</summary>
    private async Task StormAsync()
    {
        _report.Say($"a storm of changes, seed {_seed}");
        var random = new Random(_seed);
        for (var i = 0; i < 40; i++)
        {
            for (var burst = random.Next(1, 4); burst > 0; burst--)
            {
                _reported = [];
                if (random.Next(5) > 0)
                {
                    var (w, h) = Sizes[random.Next(Sizes.Length)];
                    _reported.Add(A(w, h, taskbar: random.Next(3) * 48));
                }

                if (random.Next(3) > 0)
                {
                    var (w, h) = Sizes[random.Next(Sizes.Length)];
                    _reported.Insert(random.Next(_reported.Count + 1), B(w, h, primary: _reported.Count == 0));
                }

                Host.RequestDisplayPass();
            }

            await RestAsync($"change {i + 1}").ConfigureAwait(true);
            Judge($"change {i + 1}: {string.Join(" + ", _reported.Select(m => $"{m.Bounds.Width} x {m.Bounds.Height}"))}", quiet: true);
        }
    }

    private DesktopWindow? Surface(string id) => Host.Surfaces.FirstOrDefault(s => s.Monitor.Id == id);

    private bool Expect(bool ok, string what) => _report.Expect(ok, "  " + what);

    /// <summary>Windows reports <paramref name="monitors"/>: the message that says so, the pass it asks for, and every surface judged.</summary>
    private async Task ReportAsync(string what, params MonitorTarget[] monitors)
    {
        _reported = [.. monitors];
        Host.RequestDisplayPass();
        await RestAsync(what).ConfigureAwait(true);
        Judge(what, quiet: false);
    }

    /// <summary>The pass asked for has run and every surface is at rest.</summary>
    private async Task RestAsync(string what)
    {
        await RenderSettle.FramesAsync(2).ConfigureAwait(true);
        foreach (var surface in Host.Surfaces.ToList())
        {
            await RenderHarness.SettleAsync(surface.DebugRoot, what, busy: () => surface.IsAlive ? surface.NotAtRestForCheck : null, looks: false).ConfigureAwait(true);
        }
    }

    /// <summary>The invariants of every step.</summary>
    private void Judge(string what, bool quiet)
    {
        var wrong = new List<string>();
        var wanted = _reported.Where(m => m.Bounds is { Width: > 0, Height: > 0 }).Select(m => m.Id).Order(StringComparer.Ordinal).ToList();
        if (_reported.Count > 0 && !wanted.SequenceEqual(Host.Surfaces.Select(s => s.Monitor.Id).Order(StringComparer.Ordinal)))
        {
            wrong.Add($"surfaces for {Host.Surfaces.Count} of {wanted.Count} displays");
        }

        foreach (var surface in Host.Surfaces)
        {
            var name = $"{surface.Monitor.Bounds.Width} x {surface.Monitor.Bounds.Height}";
            if (!surface.IsAlive || !surface.Surface.Writable)
            {
                wrong.Add($"{name}: {(surface.IsAlive ? "never settled" : "its window is gone")}");
                continue;
            }

            var over = GridGeometry.SurfaceWindow(surface.Monitor.Info.Bounds);
            if (!Win32.GetWindowRect(surface.Hwnd, out var at) || at.Left != (int)over.X || at.Top != (int)over.Y || at.Width != (int)over.Width || at.Height != (int)over.Height)
            {
                wrong.Add($"{name}: its window is at {at.Left},{at.Top} {at.Width} x {at.Height}");
            }

            var shown = surface.Layout;
            var scale = surface.Monitor.Bounds.Width / surface.Metrics.Display.Width;
            if (shown.Grid != GridGeometry.GridDims(surface.Metrics))
            {
                wrong.Add($"{name}: shown on a grid of {shown.Grid}");
            }

            foreach (var widget in shown.Widgets)
            {
                var cell = GridGeometry.PaintedCell(widget.Rect, surface.Metrics, scale);
                if (surface.CardFor(widget.Id) is not { } card)
                {
                    wrong.Add($"{name}: {widget.Kind.Value} has no card");
                }
                else if (Math.Abs(Canvas.GetLeft(card) - cell.X) > 0.01 || Math.Abs(Canvas.GetTop(card) - cell.Y) > 0.01 || Math.Abs(card.Width - cell.Width) > 0.01 || Math.Abs(card.Height - cell.Height) > 0.01)
                {
                    wrong.Add($"{name}: {widget.Kind.Value} is drawn off its cells");
                }

                var work = surface.Metrics.GridArea;
                if (widget.Rect.X >= work.Right || widget.Rect.Y >= work.Bottom || widget.Rect.Right <= work.X || widget.Rect.Bottom <= work.Y)
                {
                    wrong.Add($"{name}: {widget.Kind.Value} is out of sight");
                }
            }
        }

        if (!quiet || wrong.Count > 0)
        {
            _report.Expect(wrong.Count == 0, wrong.Count == 0 ? what : $"{what}: {string.Join("; ", wrong.Distinct().Take(6))}");
        }
    }

    /// <summary>Every view's boxes as stored.</summary>
    private string Stored()
        => string.Join("\n", Host.State.Views.Select(v => $"{v.Id} {v.Design.Grid} {v.Design.KnownArea}: {Boxes(v.Design)}"));

    /// <summary>What each display shows, and where.</summary>
    private string Drawn()
        => string.Join("\n", Host.Surfaces.OrderBy(s => s.Monitor.Id, StringComparer.Ordinal).Select(s => $"{s.Monitor.Id} {s.CurrentViewId}: {Boxes(s.Layout)}"));

    private static string Boxes(Arrangement on)
        => string.Join("; ", on.Widgets.OrderBy(w => w.Id, StringComparer.Ordinal).Select(w => $"{w.Id} {GridBoxes.Cells(w.Rect, on.Grid)}"));
}
#endif
