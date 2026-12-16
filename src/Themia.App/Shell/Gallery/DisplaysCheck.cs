#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-855] [S-19100] Debug only: <c>Themia.exe --check displays &lt;outDir&gt;</c>. A real <see cref="AppHost"/> over a
/// detached store and two real <see cref="DesktopWindow"/>s on stand-in displays off-screen, side by side as the owner's
/// (two 2560 × 1440 panels, the taskbar 72 pixels wide on the left of one and on the right of the other), both showing
/// one view that fills the layout (a clock flush with its left, one at its right on the grid, a joined pair at the right, a
/// clock at its centre). Once the surfaces have settled, every card is checked against each display's own work area: a
/// card under that display's taskbar is a finding, the flush one stands on each display's visible desktop's own left
/// edge (the layout begins at each display's visible corner: no margin for the other's taskbar), and the right one ends on
/// the last grid line before its right edge ([S-19624]: no stored box stands between lines). Then where a new
/// widget lands when placed at either display's far edge, and where each display's edit bar stands (centred in its
/// own work area). [S-6608] Then a widget dragged half over each display's own taskbar (owner, 2026-11-21: "the widgets
/// should be able to go over the screen"): it lands there and stays through the settles that follow, partly behind the
/// taskbar, the visible minimum on both work areas. Last a second view laid on the left display alone (a widget hung over
/// its taskbar, one past the layout's right) is shown on the right display too: both stay exactly where they are stored
/// ([S-19104]), and a widget placed at either far edge lands clear of both taskbars. Writes
/// <c>displays.txt</c> (PASS or FAIL per check) and <c>display-left.png</c> / <c>display-right.png</c> (the first view,
/// the dragged widgets over the taskbars) and <c>display-left-work.png</c> / <c>display-right-work.png</c> (the second),
/// each taskbar's strip tinted. [S-19602]..[S-19613] Last a ready-made view of three clocks shown on the left display and
/// on a third stand-in of another size (1920 × 1080): the seed is bound once, to the first display's grid; the other shows
/// a preview and showing it stores nothing; every card's edges on both are grid lines' pixels; the first move on the
/// preview stores exactly that preview with the move; the small display made 1600 × 900 and back stores nothing, and the
/// old size shows its layout exactly as stored (<c>display-sizes-left.png</c>, <c>display-sizes-small.png</c>). Nothing
/// reaches the real displays or the user's state.
/// </summary>
internal static class DisplaysCheck
{
    private const string Scope = "displays-check";
    private const string LeftId = "displays-check-taskbar-left";
    private const string RightId = "displays-check-taskbar-right";
    private const string SmallId = "displays-check-small";

    /// <summary>The stand-in taskbar's width, physical pixels (Windows' 48 at 150 %).</summary>
    private const int Taskbar = 72;

    /// <summary>
    /// [S-11872] Under a DIP past a taskbar's edge is the card's edge put on its whole device pixel (a taskbar's edge is
    /// rarely on a whole DIP: 2488 pixels at 150 % is 1658.67): a pixel's rounding, not a widget under the taskbar.
    /// </summary>
    private const double Rounding = 1;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "displays",
        "<outDir>",
        """
        one view on two stand-in displays, the taskbar left on one and right on the other, through a real host and surfaces:
        the layout begun at each display's visible corner, every card clear of both taskbars, placement at the far edges, a
        widget dragged over each taskbar staying there (the visible minimum kept), a view shown on the other display with
        nothing stored moved; one view on two stand-ins of different sizes, each its own layout or a preview: showing stores
        nothing, the first move on the preview stores exactly it, a size change stores nothing, the seed bound once, PASS or
        FAIL [S-855] [S-19100] [S-19602]..[S-19613]
        """,
        run => RunAsync(run.PathArg(0)));

    private static async Task<int> RunAsync(string outDir)
    {
        var report = new CheckReport(Scope, Path.Combine(outDir, "displays.txt"));
        void Say(string line) => report.Say(line);
        void Check(bool ok, string what) => report.Expect(ok, what);

        Log.AddSink(static record =>
        {
            if (record.Level >= LogLevel.Info)
            {
                Console.WriteLine(LogFormat.Record(record));
            }
        });

        StandInDesktop? desk = null;
        try
        {
            Directory.CreateDirectory(outDir);
            var state = AppState.CreateDefault();
            var view = state.Views[0];
            view.RemoveAll(_ => true);

            // Off-screen, side by side: the left panel's taskbar on its left, the right panel's on its right (the outer edges).
            var leftBounds = StandInDesktop.OffScreen(2560, 1440);
            var rightBounds = StandInDesktop.OffScreen(2560, 1440, left: 2560);
            var leftMonitor = new MonitorTarget(LeftId, IdResolved: true, "displays-check-left", leftBounds, leftBounds with { Left = leftBounds.Left + Taskbar }, IsPrimary: false);
            var rightMonitor = new MonitorTarget(RightId, IdResolved: true, "displays-check-right", rightBounds, rightBounds with { Right = rightBounds.Right - Taskbar }, IsPrimary: false);

            state.ShowViewOn(LeftId, view.Id);
            state.ShowViewOn(RightId, view.Id);

            desk = StandInDesktop.Create(Scope, state);
            var host = desk.Host;
            var left = desk.Add(leftMonitor);
            var right = desk.Add(rightMonitor);
            desk.Show();
            StandInDesktop stand = desk;

            // Both roots loaded, laid out and settled, the intro ended ([S-15902]).
            await stand.ReadyAsync("both displays").ConfigureAwait(true);

            // The view filling the layout, each clock at the size the display paints it (its sizing on the grid): flush with
            // the layout's left (each display's visible desktop's own edge) and at its right on the grid (the last line
            // before the visible desktop's right edge, [S-19624]), a joined pair (touching cells) at the right, a clock at
            // the centre. Laid in one change, as an arrangement arrives.
            var screen = left.Metrics;
            var probe = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.4, 0.4, 0.1, 0.1));
            var size = SizeFit.Shown(probe.Rect, SizeFit.Limits(probe, screen, 1), screen);
            var (w, h) = (size.W, size.H);
            var t = (double)Taskbar / 2560;
            var end = screen.GridArea.Right;
            var widgets = new (string Name, WidgetInstance Widget)[]
            {
                ("flush-left", WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0.10, w, h))),
                ("flush-right", WidgetInstance.Create(new WidgetId("clock"), new FracRect(end - w, 0.35, w, h))),
                ("pair-a", WidgetInstance.Create(new WidgetId("clock"), new FracRect(end - (2 * w), 0.60, w, h))),
                ("pair-b", WidgetInstance.Create(new WidgetId("clock"), new FracRect(end - w, 0.60, w, h))),
                ("centred", WidgetInstance.Create(new WidgetId("clock"), new FracRect((end - w) / 2, 0.80, w, h))),
            };
            host.Mutate(s => { foreach (var it in widgets) { ScratchViews.Place(s.Views[0], it.Widget); } }, undo: null);
            await stand.ReadyAsync("the widgets added").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync("the surfaces settled").ConfigureAwait(true);

            Say($"displays-check: one view on two displays, the taskbar {Taskbar} px on the left of one and the right of the other");
            var running = host;
            foreach (var (surface, name) in new[] { (left, "left"), (right, "right") })
            {
                var work = WorkDips(surface);
                Say($"  display {name}: {surface.Metrics.Width:0}x{surface.Metrics.Height:0} DIPs, work area x {work.X:0.#}..{work.X + work.Width:0.#}");
                foreach (var (label, widget) in widgets)
                {
                    var model = ScratchViews.Layout(running.State.Views[0]).Find(widget.Id) ?? widget;
                    if (surface.CardFor(widget.Id) is not { } card)
                    {
                        Check(false, $"{name}: {label} has no card");
                        continue;
                    }

                    var box = new DipRect(Canvas.GetLeft(card), Canvas.GetTop(card), card.Width, card.Height);
                    var under = Under(box, work, surface.Metrics);
                    Check(under < Rounding, $"{name}: {label,-20} at x {box.X:0.#}..{box.X + box.Width:0.#} stored x {model.Rect.X:0.####}" +
                        (under >= Rounding ? $" UNDER THE TASKBAR by {under:0.#} DIPs" : string.Empty));

                    // [S-19100] The layout begins at this display's visible corner and ends at its visible desktop's far edge.
                    if (label == "flush-left")
                    {
                        Check(Math.Abs(box.X - work.X) < Rounding, $"{name}: the layout's left is the visible desktop's left (x {work.X:0.#}): the card flush with it stands at x {box.X:0.#}");
                    }
                    else if (label == "flush-right")
                    {
                        // [S-19624] The last grid line before the visible desktop's right: under a cell short of it, never past it.
                        var ends = box.X + box.Width;
                        var pitch = GridGeometry.CellDip * surface.Metrics.Shown.Width / surface.Metrics.Width;
                        Check(ends <= work.X + work.Width + Rounding && ends > work.X + work.Width - pitch - Rounding,
                            $"{name}: the layout's right on the grid is the last line before the visible desktop's right (x {work.X + work.Width:0.#}): the card at it ends at x {ends:0.#}");
                    }
                }

                // [S-2240] The pair still meets edge to edge.
                if (surface.CardFor(widgets[2].Widget.Id) is { } a && surface.CardFor(widgets[3].Widget.Id) is { } b)
                {
                    var seam = Canvas.GetLeft(b) - (Canvas.GetLeft(a) + a.Width);
                    Check(Math.Abs(seam) < 0.5, $"{name}: the joined pair meets ({seam:0.#} DIPs apart)");
                }
            }

            // Placement at either display's far edge: the new widget is clear of every taskbar of the displays showing the view.
            foreach (var (surface, name, x) in new[] { (left, "left", 0.995), (right, "right", 0.005), (left, "left", 0.005), (right, "right", 0.995) })
            {
                var payload = PlacementPayload.ForNew(new WidgetId("clock"), 200, 160);
                var landed = payload.Plan(x, 0.5, surface.Metrics, surface.SizesNow).Added[0].Rect;
                var onLeft = Under(Box(landed, left.Metrics), WorkDips(left), left.Metrics);
                var onRight = Under(Box(landed, right.Metrics), WorkDips(right), right.Metrics);
                Check(onLeft < Rounding && onRight < Rounding, $"placed on the {name} display at x {x}: lands at x {landed.X:0.####}..{landed.Right:0.####}" +
                    (onLeft >= Rounding ? $", under the left display's taskbar by {onLeft:0.#}" : string.Empty) +
                    (onRight >= Rounding ? $", under the right display's taskbar by {onRight:0.#}" : string.Empty));
            }

            // [S-6608] A widget dragged half its width over each display's own taskbar through the drag's rules (BlockMove's,
            // BlockGeometry.Move), landed as a drag lands (Land), then every settle that follows a change: it stays.
            foreach (var (surface, name, index, sign) in new[] { (left, "left", 0, -1.0), (right, "right", 1, 1.0) })
            {
                var id = widgets[index].Widget.Id;
                var model = ScratchViews.Layout(host.State.Views[0]).Find(id)!;
                var start = model.Rect;
                var dragged = BlockGeometry.Apply(start, BlockGeometry.Move([start], sign * start.W / 2, 0, surface.Metrics), surface.Metrics);
                host.Land(surface, [new Landing(id, dragged)], UndoAction.Move);
                host.Mutate(_ => { }, undo: null);
                host.SettleSurfaces();
                await stand.ReadyAsync($"a widget dragged over the {name} taskbar").ConfigureAwait(true);

                var kept = ScratchViews.Layout(host.State.Views[0]).Find(id)!.Rect;
                Check(kept == dragged, $"{name}: {widgets[index].Name} dragged over its taskbar to x {dragged.X:0.####}..{dragged.Right:0.####} stays at x {kept.X:0.####}..{kept.Right:0.####}");
                foreach (var (on, onName) in new[] { (left, "left"), (right, "right") })
                {
                    var work = WorkDips(on);
                    var box = on.CardFor(id) is { } card ? new DipRect(Canvas.GetLeft(card), Canvas.GetTop(card), card.Width, card.Height) : Box(kept, on.Metrics);
                    var shows = Math.Min(box.X + box.Width, work.X + work.Width) - Math.Max(box.X, work.X);
                    Check(shows >= GridGeometry.MinVisibleDip - Rounding, $"  on the {onName} display {shows:0.#} DIPs of it show on the work area (at least {GridGeometry.MinVisibleDip:0})");
                    if (ReferenceEquals(on, surface))
                    {
                        var under = Under(box, work, on.Metrics);
                        Check(under >= Rounding, $"  on the {onName} display {under:0.#} DIPs of it are behind the taskbar");
                    }
                }
            }

            // [S-852] Each display's edit bar between its own work area's sides, so centred in it (read from its margins:
            // edit mode is not entered, an activatable surface could take the foreground).
            foreach (var (surface, name) in new[] { (left, "left"), (right, "right") })
            {
                var work = WorkDips(surface);
                if (Find<EditBar>(surface.DebugRoot) is not { } bar)
                {
                    Check(false, $"{name}: no edit bar");
                    continue;
                }

                var from = bar.Margin.Left;
                var to = surface.Metrics.Width - bar.Margin.Right;
                Check(Math.Abs(from - work.X) <= 0.5 && Math.Abs(to - (work.X + work.Width)) <= 0.5,
                    $"{name}: the edit bar stands between x {from:0.#} and {to:0.#}, centred at {(from + to) / 2:0.#}; its work area's centre {work.X + (work.Width / 2):0.#}");
            }

            // [S-19103] The local grid's layer stands at the layout's corner: its lines are where the cards' edges are.
            foreach (var (surface, name) in new[] { (left, "left"), (right, "right") })
            {
                var corner = surface.Metrics.Origin;
                var grid = Find<LocalGridOverlay>(surface.DebugRoot);
                Check(grid is not null && Math.Abs(grid.Margin.Left - corner.X) < 1e-6 && Math.Abs(grid.Margin.Top - corner.Y) < 1e-6,
                    $"{name}: the local grid's layer stands at the layout's corner ({corner.X:0.#}, {corner.Y:0.#}): at ({grid?.Margin.Left:0.#}, {grid?.Margin.Top:0.#})");
            }

            foreach (var (surface, name) in new[] { (left, "left"), (right, "right") })
            {
                await Picture(surface, Path.Combine(outDir, $"display-{name}.png")).ConfigureAwait(true);
            }

            // [S-19104] A second view laid on the left display alone, then shown on the right display too.
            var second = ViewState.Create("Work");
            host.Mutate(s => { s.Views.Add(second); s.ShowViewOn(LeftId, second.Id); }, undo: null);
            await stand.ReadyAsync("a second view").ConfigureAwait(true);
            var hung = WidgetInstance.Create(new WidgetId("clock"), new FracRect(-w / 2, 0.2, w, h));
            var past = WidgetInstance.Create(new WidgetId("clock"), new FracRect(1 - t - (w / 2), 0.5, w, h));
            host.Mutate(s => { ScratchViews.Place(s.FindView(second.Id)!, hung); ScratchViews.Place(s.FindView(second.Id)!, past); }, undo: null);
            await stand.ReadyAsync("its widgets added").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync("the left display settled").ConfigureAwait(true);
            var hungAt = ScratchViews.Layout(host.State.FindView(second.Id)!).Find(hung.Id)!.Rect;
            var pastAt = ScratchViews.Layout(host.State.FindView(second.Id)!).Find(past.Id)!.Rect;
            host.ShowView(RightId, second.Id);
            await stand.ReadyAsync("the view shown on the right too").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync("the surfaces settled").ConfigureAwait(true);

            Say("  a second view laid on the left display alone, then shown on the right display too:");
            var pastNow = ScratchViews.Layout(host.State.FindView(second.Id)!).Find(past.Id)!.Rect;
            Check(pastNow == pastAt, $"  the widget past the layout's right (half behind the right display's taskbar) stays where it is stored: x {pastNow.X:0.####} (was {pastAt.X:0.####})");
            var hungNow = ScratchViews.Layout(host.State.FindView(second.Id)!).Find(hung.Id)!.Rect;
            Check(hungNow == hungAt, $"  the widget hung over the left display's taskbar stays: x {hungNow.X:0.####} (was {hungAt.X:0.####})");
            foreach (var (surface, name, x) in new[] { (left, "left", 0.005), (right, "right", 0.995) })
            {
                var landed = PlacementPayload.ForNew(new WidgetId("clock"), 200, 160).Plan(x, 0.5, surface.Metrics, surface.SizesNow).Added[0].Rect;
                var onLeft = Under(Box(landed, left.Metrics), WorkDips(left), left.Metrics);
                var onRight = Under(Box(landed, right.Metrics), WorkDips(right), right.Metrics);
                Check(onLeft < Rounding && onRight < Rounding, $"  placed on the {name} display at x {x}: lands at x {landed.X:0.####}..{landed.Right:0.####}, clear of both taskbars");
            }

            foreach (var (surface, name) in new[] { (left, "left"), (right, "right") })
            {
                await Picture(surface, Path.Combine(outDir, $"display-{name}-work.png")).ConfigureAwait(true);
            }

            await SizesAsync(desk, left, (w, h), outDir, Say, Check).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// [S-19602]..[S-19613] One view on two stand-ins of different sizes (the left display, a third of 1920 × 1080): each
    /// shows its own layout or a preview, showing stores nothing, the first move on the preview saves exactly it, a size
    /// change stores nothing and the old size shows the old layout as stored, the seed bound once to the first display.
    /// </summary>
    private static async Task SizesAsync(StandInDesktop desk, DesktopWindow left, (double W, double H) clock, string outDir, Action<string> say, Action<bool, string> check)
    {
        var host = desk.Host;
        var smallBounds = StandInDesktop.OffScreen(1920, 1080, left: 2 * 2560);
        var small = desk.Add(new MonitorTarget(SmallId, IdResolved: true, SmallId, smallBounds, smallBounds, IsPrimary: false));

        // A ready-made view: a design of three clocks, two touching, shown on the left display alone first.
        var design = ViewLayout.DesignGrid;
        var sizes = ViewState.Create("Sizes");
        var clocks = new[]
        {
            WidgetInstance.Create(new WidgetId("clock"), LayoutGrids.OnLines(new FracRect(0.05, 0.1, clock.W, clock.H), design)),
            WidgetInstance.Create(new WidgetId("clock"), LayoutGrids.OnLines(new FracRect(0.05 + clock.W, 0.1, clock.W, clock.H), design)),
            WidgetInstance.Create(new WidgetId("clock"), LayoutGrids.OnLines(new FracRect(0.6, 0.6, clock.W, clock.H), design)),
        };
        host.Mutate(s =>
        {
            s.Views.Add(sizes);
            foreach (var c in clocks)
            {
                ScratchViews.Place(sizes, c);
            }

            s.ShowViewOn(LeftId, sizes.Id);
        }, undo: null);
        await desk.ReadyAsync("a ready-made view on the left").ConfigureAwait(true);
        host.SettleSurfaces();
        await desk.ReadyAsync("the left display settled").ConfigureAwait(true);

        say("  one view on two displays of different sizes (the left 2560x1440, a third 1920x1080):");
        var view = host.State.FindView(sizes.Id)!;
        var seeded = view.Layouts.Count == 1 && view.FirstLayout.Bound && view.FirstLayout.Grid == left.Surface.Grid;
        check(seeded, $"  the seed is bound to the first display's grid ({left.Surface.Grid.Cols}x{left.Surface.Grid.Rows}): {view.Layouts.Count} layout(s), {view.FirstLayout.Grid.Cols}x{view.FirstLayout.Grid.Rows}, bound {view.FirstLayout.Bound}");
        var seedBoxes = Boxes(view.FirstLayout);

        // Shown on the third display too: it shows a preview, and nothing is stored.
        var stored = ViewsJson(host);
        host.ShowView(SmallId, sizes.Id);
        desk.Show(small);
        await desk.ReadyAsync("the view shown on the small display").ConfigureAwait(true);
        host.SettleSurfaces();
        await desk.ReadyAsync("the small display settled").ConfigureAwait(true);
        var preview = host.ShownLayout(view, small.Surface);
        check(!view.Layouts.Contains(preview) && preview.Grid == small.Surface.Grid, $"  the 1920x1080 display shows a preview of {preview.Grid.Cols}x{preview.Grid.Rows}, not stored");
        check(ReferenceEquals(host.ShownLayout(view, left.Surface), view.FirstLayout), "  the left display shows the view's layout of its size");
        check(ViewsJson(host) == stored, "  showing the view on the second size stored nothing");
        foreach (var (surface, name) in new[] { (left, "left"), (small, "small") })
        {
            OnGridLines(surface, view, name, check);
        }

        foreach (var (surface, name) in new[] { (left, "left"), (small, "small") })
        {
            await Picture(surface, Path.Combine(outDir, $"display-sizes-{name}.png")).ConfigureAwait(true);
        }

        // The first move on the preview saves exactly it, with the move.
        var moved = clocks[2].Id;
        var expected = Boxes(preview);
        var at = preview.Find(moved)!.Rect;
        var to = LayoutGrids.OnLines(at with { X = at.X - (20.0 / preview.Grid.Cols), Y = at.Y - (10.0 / preview.Grid.Rows) }, preview.Grid);
        expected[moved] = to;
        host.Land(small, [new Landing(moved, to)], UndoAction.Move);
        await desk.ReadyAsync("a move on the preview").ConfigureAwait(true);
        var saved = view.Layouts.FirstOrDefault(l => l.Grid == small.Surface.Grid);
        check(view.Layouts.Count == 2 && saved is not null && Same(Boxes(saved), expected),
            $"  the first move on the preview stored exactly it with the move: {view.Layouts.Count} layouts" + (saved is null ? string.Empty : $", the new {saved.Grid.Cols}x{saved.Grid.Rows}"));
        check(Same(Boxes(view.FirstLayout), seedBoxes), "  the left display's layout kept every box");
        OnGridLines(small, view, "small, saved", check);

        // A size change and back: nothing stored, the old size shows the old layout exactly.
        stored = ViewsJson(host);
        var savedBoxes = saved is null ? [] : Boxes(saved);
        var other = StandInDesktop.OffScreen(1600, 900, left: 2 * 2560);
        small.UpdateMonitor(new MonitorTarget(SmallId, IdResolved: true, SmallId, other, other, IsPrimary: false));
        host.SettleSurfaces();
        await desk.ReadyAsync("the small display made 1600x900").ConfigureAwait(true);
        var shownThen = host.ShownLayout(view, small.Surface);
        check(ViewsJson(host) == stored && !view.Layouts.Contains(shownThen), $"  made 1600x900 the display shows a preview of {shownThen.Grid.Cols}x{shownThen.Grid.Rows} and nothing is stored");
        small.UpdateMonitor(new MonitorTarget(SmallId, IdResolved: true, SmallId, smallBounds, smallBounds, IsPrimary: false));
        host.SettleSurfaces();
        await desk.ReadyAsync("the small display back at 1920x1080").ConfigureAwait(true);
        check(ViewsJson(host) == stored, "  back at 1920x1080 the stored state is byte for byte what it was");
        var back = host.ShownLayout(view, small.Surface);
        var painted = true;
        foreach (var (id, box) in savedBoxes)
        {
            painted &= small.CardFor(id) is { } card && Near(Canvas.GetLeft(card), small.Metrics.Origin.X + (box.X * small.Metrics.Width))
                && Near(Canvas.GetTop(card), small.Metrics.Origin.Y + (box.Y * small.Metrics.Height))
                && Near(card.Width, box.W * small.Metrics.Width) && Near(card.Height, box.H * small.Metrics.Height);
        }

        check(ReferenceEquals(back, saved) && painted, "  the old size shows the old layout exactly as stored, every card at its stored box");
        check(view.Layouts.Count == 2 && Same(Boxes(view.FirstLayout), seedBoxes) && view.FirstLayout.Grid == left.Surface.Grid, "  the seed was bound once: the first display's layout is as the seed left it");
    }

    /// <summary>[S-19622] Every card of <paramref name="view"/> on <paramref name="surface"/> with its four edges on grid lines' pixels.</summary>
    private static void OnGridLines(DesktopWindow surface, ViewState view, string name, Action<bool, string> check)
    {
        var metrics = surface.Metrics;
        var scale = surface.Monitor.Bounds.Width / metrics.Display.Width;
        var off = new List<string>();
        foreach (var widget in view.Widgets)
        {
            if (surface.CardFor(widget.Id) is not { } card)
            {
                off.Add(widget.Id + " (no card)");
                continue;
            }

            var (x, y) = (Canvas.GetLeft(card) - metrics.Origin.X, Canvas.GetTop(card) - metrics.Origin.Y);
            if (!OnLine(x, scale) || !OnLine(y, scale) || !OnLine(x + card.Width, scale) || !OnLine(y + card.Height, scale))
            {
                off.Add($"{widget.Id} at {x:0.##},{y:0.##} {card.Width:0.##}x{card.Height:0.##}");
            }
        }

        check(off.Count == 0, $"  {name}: every card's edges are grid lines' pixels" + (off.Count == 0 ? string.Empty : ": off " + string.Join("; ", off)));
    }

    /// <summary>A DIP from the layout's corner that is a grid line's device pixel (the line's DIP to its pixel, half up).</summary>
    private static bool OnLine(double dip, double scale)
    {
        var line = Math.Round(dip / GridGeometry.CellDip);
        return Math.Abs((dip * scale) - Math.Floor((line * GridGeometry.CellDip * scale) + 0.5)) < 0.51;
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 0.51;

    private static Dictionary<string, FracRect> Boxes(ViewLayout layout) => layout.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);

    private static bool Same(Dictionary<string, FracRect> a, Dictionary<string, FracRect> b)
        => a.Count == b.Count && a.All(pair => b.TryGetValue(pair.Key, out var other) && other == pair.Value);

    /// <summary>The views as the state file stores them.</summary>
    private static string ViewsJson(AppHost host)
        => System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(host.State, StateJson.AppState))!["views"]!.ToJsonString();

    /// <summary>The display's own work area in the surface's DIPs.</summary>
    private static DipRect WorkDips(DesktopWindow surface)
    {
        var bounds = surface.Monitor.Bounds;
        var work = surface.Monitor.WorkArea;
        var metrics = surface.Metrics;
        var scale = bounds.Width / metrics.Width;
        return new DipRect((work.Left - bounds.Left) / scale, (work.Top - bounds.Top) / scale, work.Width / scale, work.Height / scale);
    }

    /// <summary>[S-19100] A stored rect where the display shows it: from the layout's corner on it.</summary>
    private static DipRect Box(FracRect rect, ScreenMetrics screen)
        => new(screen.Origin.X + (rect.X * screen.Width), screen.Origin.Y + (rect.Y * screen.Height), rect.W * screen.Width, rect.H * screen.Height);

    /// <summary>
    /// How far, in DIPs, a box reaches under the taskbar: past a work area's edge that is inside the monitor (one at the
    /// monitor's own edge may be hung over, [S-6608]).
    /// </summary>
    private static double Under(DipRect box, DipRect work, ScreenMetrics screen)
    {
        var under = 0.0;
        if (work.X > 0.5)
        {
            under = Math.Max(under, Math.Min(work.X, box.X + box.Width) - box.X);
        }

        if (work.Y > 0.5)
        {
            under = Math.Max(under, Math.Min(work.Y, box.Y + box.Height) - box.Y);
        }

        if (work.X + work.Width < screen.Width - 0.5)
        {
            under = Math.Max(under, box.X + box.Width - Math.Max(work.X + work.Width, box.X));
        }

        if (work.Y + work.Height < screen.Height - 0.5)
        {
            under = Math.Max(under, box.Y + box.Height - Math.Max(work.Y + work.Height, box.Y));
        }

        return Math.Max(0, under);
    }

    private static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        if (root is T found)
        {
            return found;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (Find<T>(VisualTreeHelper.GetChild(root, i)) is { } inner)
            {
                return inner;
            }
        }

        return null;
    }

    /// <summary>The surface drawn, its taskbar's strip tinted: what the display shows outside it is cut away by the region.</summary>
    private static async Task Picture(DesktopWindow surface, string path)
    {
        var work = WorkDips(surface);
        var metrics = surface.Metrics;
        var strip = work.X > 0.5
            ? new DipRect(0, 0, work.X, metrics.Height)
            : new DipRect(work.X + work.Width, 0, metrics.Width - (work.X + work.Width), metrics.Height);
        var tint = new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = strip.Width,
            Height = strip.Height,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(strip.X, strip.Y, 0, 0),
            Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(150, 220, 30, 30)),
            IsHitTestVisible = false,
        };

        var root = (Panel)surface.DebugRoot;
        root.Children.Add(tint);
        await RenderHarness.SettleAsync(root, Path.GetFileName(path)).ConfigureAwait(true);
        await RenderHarness.SaveAsync(root, path, Scope).ConfigureAwait(true);
        root.Children.Remove(tint);
    }
}
#endif
