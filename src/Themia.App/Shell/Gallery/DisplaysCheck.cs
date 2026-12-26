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
using Themia.Core.Widgets;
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
/// each taskbar's strip tinted. [S-20891] [S-20895] At the end a view laid on the left display is shown on a coarser and on a
/// finer one: showing stores nothing, every card there on that display's grid lines, a widget dragged there lands where it was
/// dropped with nothing else moved there, [S-24502] every gesture is drawn in the pointer's cell and stands there once it is let go (on the coarser one within a cell), one undo takes it back, and a display gone stores nothing
/// (<c>display-coarser.png</c>, <c>display-finer.png</c>). Nothing reaches the real displays or the user's state.
/// </summary>
internal static class DisplaysCheck
{
    private const string Scope = "displays-check";
    private const string LeftId = "displays-check-taskbar-left";
    private const string RightId = "displays-check-taskbar-right";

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
        nothing stored moved; then a view on a coarser and a finer display: shown scaled with nothing stored, edited there,
        undone, PASS or FAIL [S-855] [S-19100] [S-19104] [S-20898]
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
                        var pitch = GridGeometry.CellDip;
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

            await OtherSizesAsync(stand, left, outDir, Say, Check).ConfigureAwait(true);
            await TaskbarAsync(stand, outDir, Say, Check).ConfigureAwait(true);
            await SteadyMoveAsync(stand, outDir, Say, Check).ConfigureAwait(true);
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

    /// <summary>[S-20891] [S-20895] A view laid on <paramref name="left"/> shown on a coarser and on a finer display, and edited on each.</summary>
    private static async Task OtherSizesAsync(StandInDesktop stand, DesktopWindow left, string outDir, Action<string> say, Action<bool, string> check)
    {
        var host = stand.Host;

        host.StartHistoryForCheck();
        var made = ScaleScreen.Of(left.Metrics);
        var view = ViewState.Create("Scaled", made.Grid, made.Area);
        foreach (var (kind, box) in new (string, CellBox)[]
        {
            ("clock", new(2, 3, 41, 17)), ("notes", new(43, 3, 31, 40)), ("notes", new(75, 3, 31, 40)), ("clock", new(106, 3, 41, 17)),
            ("calendar", new(11, 47, 47, 37)), ("header", new(120, 70, 29, 13)),
        })
        {
            ScratchViews.Place(view, WidgetInstance.Create(new WidgetId(kind), made.Grid.Frac(box)));
        }

        host.Mutate(s => { s.Views.Add(view); s.ShowViewOn(LeftId, view.Id); }, undo: null);
        await stand.ReadyAsync("the view of other sizes").ConfigureAwait(true);
        host.SettleSurfaces();

        Arrangement Design() => host.State.FindView(view.Id)!.Design;
        string Stored()
        {
            var design = Design();
            return $"{design.Grid} {design.Area}: {string.Join("; ", design.Widgets.Select(w => $"{w.Id} {GridBoxes.Cells(w.Rect, design.Grid)}"))}";
        }

        string Others(string id) => $"{Design().Grid} {Design().Area}: {string.Join("; ", Design().Widgets.Where(w => w.Id != id).Select(w => $"{w.Id} {w.Rect}"))}";

        foreach (var (name, width, height) in new[] { ("coarser", 1366, 768), ("finer", 1920, 1080) })
        {
            var stored = Stored();
            var id = "displays-check-" + name;
            host.Mutate(s => s.ShowViewOn(id, view.Id), undo: null);
            var surface = stand.AddAtHundred(StandInDesktop.Display(id, StandInDesktop.OffScreen(width, height, left: 6000)));
            stand.Show(surface);
            await stand.ReadyAsync($"the {name} display").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync($"the {name} display settled").ConfigureAwait(true);

            Arrangement Shown() => host.ShownArrangement(host.State.FindView(view.Id)!, surface.Surface);
            say($"  a view of {made.Grid.Cols} x {made.Grid.Rows} cells on a {name} display of {Shown().Grid.Cols} x {Shown().Grid.Rows}:");
            check(Stored() == stored, $"  {name}: showing it stores nothing");
            OnLines(name + ", shown", surface, Shown(), check);

            // The last card to a free place there, as a drag lands.
            var before = Shown().Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
            var moved = Shown().Widgets[^1];
            var (cells, _) = GridBoxes.Cells(moved.Rect, Shown().Grid);
            var to = Shown().Grid.Frac(cells with { X = Shown().Grid.Cols - cells.W - 3, Y = cells.Y - 9 });
            var kept = Others(moved.Id);
            host.Land(surface, [new Landing(moved.Id, to)], UndoAction.Move);
            host.SettleSurfaces();
            await stand.ReadyAsync($"a widget moved on the {name} display").ConfigureAwait(true);
            // [S-20900] On a coarser display the nearest place a design box shows; on a finer one the very drop.
            var (stands, dropped) = (GridBoxes.Cells(Shown().Find(moved.Id)!.Rect, Shown().Grid).Box, GridBoxes.Cells(to, Shown().Grid).Box);
            var most = name == "coarser" ? 1 : 0;
            check(Math.Abs(stands.X - dropped.X) <= most && Math.Abs(stands.Y - dropped.Y) <= most, $"  {name}: the widget stands where it was dropped, {most} cell(s) off at the most ({stands.X}, {stands.Y} for {dropped.X}, {dropped.Y})");
            check(Shown().Widgets.All(w => w.Id == moved.Id || w.Rect == before[w.Id]), $"  {name}: nothing else moved there");
            if (name == "coarser")
            {
                check(Others(moved.Id) == kept, $"  {name}: no other widget's stored box changed, the grid the same");
            }

            check(Stored() != stored, $"  {name}: the move is stored, on {host.State.FindView(view.Id)!.Design.Grid}");
            OnLines(name + ", edited", surface, Shown(), check);
            OnLines("left, following", left, host.ShownArrangement(host.State.FindView(view.Id)!, left.Surface), check);
            await Picture(surface, Path.Combine(outDir, $"display-{name}.png")).ConfigureAwait(true);

            host.Undo();
            await stand.ReadyAsync($"the move undone on the {name} display").ConfigureAwait(true);
            check(Stored() == stored, $"  {name}: one undo brings the stored arrangement back");
            check(Shown().Widgets.All(w => w.Rect == before[w.Id]), $"  {name}: and what the display shows");
            OnLines(name + ", undone", surface, Shown(), check);

            await GesturesAsync(stand, surface, Shown, name, say, check).ConfigureAwait(true);
            await stand.ReadyAsync($"the gestures undone on the {name} display").ConfigureAwait(true);
            check(Stored() == stored, $"  {name}: the undo of every gesture brings the stored arrangement back");

            stand.Remove(surface);
            host.SettleSurfaces();
            await stand.ReadyAsync($"the {name} display gone").ConfigureAwait(true);
            check(Stored() == stored, $"  {name}: the display gone stores nothing");
        }
    }

    /// <summary>[S-24502] Every gesture on <paramref name="surface"/> held and let go: held it is drawn in the pointer's cell, as large as it was; it stands there after, on a coarser display within a cell. [S-20904] A run of arrows stands where it was drawn. Each undone.</summary>
    private static async Task GesturesAsync(StandInDesktop stand, DesktopWindow surface, Func<Arrangement> shown, string name, Action<string> say, Action<bool, string> check)
    {
        var host = stand.Host;
        var metrics = surface.Metrics;
        var grid = GridGeometry.GridDims(metrics);
        host.SetEditMode(true);
        await stand.ReadyAsync($"edit mode on the {name} display").ConfigureAwait(true);
        var cards = shown().Widgets.Select(w => w.Id).ToList();
        var (clock, notes, calendar, header) = (cards[0], cards[1], cards[4], cards[5]);
        WidgetCard Card(string id) => surface.CardFor(id) ?? throw new InvalidOperationException($"no card for {id}");

        var (beside, tried) = (0, 0);
        async Task LandedAsync(string what, IReadOnlyDictionary<string, FracRect> drawn, IReadOnlyDictionary<string, FracRect>? asked)
        {
            await stand.ReadyAsync($"{what} on the {name} display", looks: false).ConfigureAwait(true);
            var most = asked is not null && name == "coarser" ? 1 : 0;
            var landed = drawn.Select(d => (Drawn: GridBoxes.Cells(d.Value, grid).Box, Stands: GridBoxes.Cells(shown().Find(d.Key)!.Rect, grid).Box)).ToList();
            (beside, tried) = (beside + landed.Count(l => l.Drawn != l.Stands), tried + landed.Count);
            var off = landed.Where(l => new[] { l.Drawn.X - l.Stands.X, l.Drawn.Y - l.Stands.Y, l.Drawn.Right - l.Stands.Right, l.Drawn.Bottom - l.Stands.Bottom }.Max(Math.Abs) > most).Select(l => $"{l.Drawn} drawn, {l.Stands} landed").ToList();
            if (asked is not null)
            {
                check(asked.All(a => Lattice.Same(a.Value, drawn[a.Key])), $"  {name}: {what} is drawn in the pointer's cell, as large as it was");
            }

            check(off.Count == 0, $"  {name}: {what} lands where it was drawn{string.Concat(off.Select(o => $"; {o}"))}");
            host.Undo();
            await stand.ReadyAsync($"{what} undone on the {name} display", looks: false).ConfigureAwait(true);
        }

        foreach (var (id, dx, dy) in new[] { (clock, 9, 22), (header, -13, 3), (notes, 5, 8), (header, -40, -21), (clock, 60, 1) })
        {
            host.Select(id);
            var card = Card(id);
            var start = card.LiveRect;
            surface.BeginMove(card);
            surface.PreviewMove(card, dx / (double)grid.Cols, dy / (double)grid.Rows);
            surface.FlushMove();
            var drawn = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [id] = card.LiveRect };
            var asked = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [id] = start with { X = start.X + (dx / (double)grid.Cols), Y = start.Y + (dy / (double)grid.Rows) } };
            surface.CommitMove(card);
            await LandedAsync("a move", drawn, asked).ConfigureAwait(true);
        }

        foreach (var (id, w, h) in new[] { (calendar, 3, 4), (header, 2, 1), (notes, -2, 5) })
        {
            host.Select(id);
            var card = Card(id);
            card.PreviewResize(card.GripTo(card.LiveRect, ResizeHandle.BottomRight, w / (double)grid.Cols, h / (double)grid.Rows, metrics));
            var asked = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [id] = card.LiveRect };
            surface.OnGeometryPreview(card);
            var drawn = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [id] = card.LiveRect };
            surface.OnGeometryCommitted(card);
            await LandedAsync("a resize", drawn, asked).ConfigureAwait(true);
        }

        host.SelectMany(shown().View.Id, [calendar, header]);
        await stand.ReadyAsync("two selected", looks: false).ConfigureAwait(true);
        Dictionary<string, FracRect> Two() => new(StringComparer.Ordinal) { [calendar] = Card(calendar).LiveRect, [header] = Card(header).LiveRect };
        if (surface.HoldBlockForCheck(ResizeHandle.BottomRight, new Windows.Foundation.Point(600, 500), new Windows.Foundation.Point(630, 470)))
        {
            var drawn = Two();
            surface.LetBlockGoForCheck();
            await LandedAsync("a block's resize", drawn, drawn).ConfigureAwait(true);
        }
        else
        {
            check(false, $"  {name}: two selected widgets have a frame to hold");
        }

        foreach (var (what, command, direction, presses) in new[] { ("a run of arrows", EditCommand.Move, NudgeDirection.Right, 3), ("a resize by keys", EditCommand.Resize, NudgeDirection.Down, 2) })
        {
            host.Select(header);
            for (var i = 0; i < presses; i++)
            {
                surface.EditKeyForCheck(new EditKeyAction(command, direction, NudgeStep.Cell));
            }

            var drawn = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [header] = Card(header).LiveRect };
            surface.KeysUpForCheck();
            await LandedAsync(what, drawn, null).ConfigureAwait(true);
        }

        foreach (var (x, y) in new[] { (0.62, 0.7), (0.31, 0.83) })
        {
            host.BeginPlacement(new WidgetPick(new WidgetId("clock")));
            var at = GridGeometry.PointAt(x, y, metrics);
            var ghost = surface.MovePlacementForCheck(new Windows.Foundation.Point(at.X, at.Y))[0].Rect;
            var before = shown().Widgets.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
            check(host.CompletePlacement(surface, x, y), $"  {name}: a widget is placed");
            await stand.ReadyAsync("placed", looks: false).ConfigureAwait(true);
            var added = shown().Widgets.First(w => !before.Contains(w.Id));
            await LandedAsync("a placement", new Dictionary<string, FracRect>(StringComparer.Ordinal) { [added.Id] = ghost }, new Dictionary<string, FracRect>(StringComparer.Ordinal) { [added.Id] = ghost }).ConfigureAwait(true);
        }

        say($"  {name}: {beside} of {tried} gestures stand beside where they were let go");
        check(name == "coarser" || beside == 0, $"  {name}: every one stands where it was let go, or within a cell on the coarser one");
        host.Select(null);
        host.SetEditMode(false);
    }

    /// <summary>[S-20896] [S-20901] A taskbar that comes, hides and comes back on a display of the very grid its view was made on; and a view that states its visible area with its first edit there.</summary>
    private static async Task TaskbarAsync(StandInDesktop stand, string outDir, Action<string> say, Action<bool, string> check)
    {
        var host = stand.Host;
        const string id = "displays-check-taskbar";
        var bounds = StandInDesktop.OffScreen(1920, 1080, left: 6000);
        var grid = new GridSpace(192, 108);
        var made = ViewState.Create("Bare", grid, grid);
        var first = ViewState.Create("First", grid);
        foreach (var view in new[] { made, first })
        {
            foreach (var (kind, box) in new (string, CellBox)[] { ("clock", new(2, 3, 41, 17)), ("notes", new(43, 3, 31, 40)), ("clock", new(2, 91, 41, 17)), ("notes", new(43, 68, 31, 40)) })
            {
                ScratchViews.Place(view, WidgetInstance.Create(new WidgetId(kind), grid.Frac(box)));
            }
        }

        host.Mutate(s => { s.Views.Add(made); s.Views.Add(first); s.ShowViewOn(id, made.Id); }, undo: null);
        var surface = stand.AddAtHundred(StandInDesktop.Display(id, bounds, taskbar: 0));
        stand.Show(surface);
        await stand.ReadyAsync("the display without a taskbar").ConfigureAwait(true);
        host.SettleSurfaces();

        Arrangement Shown(ViewState view) => host.ShownArrangement(host.State.FindView(view.Id)!, surface.Surface);
        string Stored(ViewState view) => host.State.FindView(view.Id)!.Design is var design ? $"{design.Grid} {design.KnownArea}: {Placed(design)}" : string.Empty;
        static string Placed(Arrangement on) => string.Join("; ", on.Widgets.Select(w => $"{w.Id} {GridBoxes.Cells(w.Rect, on.Grid)}"));

        say("  a taskbar on a display of the grid the view was made on:");
        var stored = Stored(made);
        check(ReferenceEquals(Shown(made), host.State.FindView(made.Id)!.Design), "  without one: the view as it is stored");
        host.ChangeMonitorForCheck(surface, StandInDesktop.Display(id, bounds, taskbar: 48));
        await stand.ReadyAsync("the taskbar there").ConfigureAwait(true);
        var brought = Placed(Shown(made));
        var foot = Shown(made).Widgets.Max(w => GridBoxes.Cells(w.Rect, grid).Box.Bottom);
        check(foot == 103, $"  it came: the lowest card ends on it (line {foot} of 103)");
        check(Stored(made) == stored, "  it came: nothing stored");
        OnLines("it came", surface, Shown(made), check);
        await Picture(surface, Path.Combine(outDir, "display-taskbar.png")).ConfigureAwait(true);

        host.ChangeMonitorForCheck(surface, StandInDesktop.Display(id, bounds, taskbar: 0));
        await stand.ReadyAsync("the taskbar hidden").ConfigureAwait(true);
        host.ChangeMonitorForCheck(surface, StandInDesktop.Display(id, bounds, taskbar: 48));
        await stand.ReadyAsync("the taskbar back").ConfigureAwait(true);
        check(Placed(Shown(made)) == brought && Stored(made) == stored, "  it hid and came back: nothing moved, nothing stored");

        var before = Placed(host.State.FindView(first.Id)!.Design);
        host.Mutate(s => s.ShowViewOn(id, first.Id), undo: null);
        await stand.ReadyAsync("the view with no area").ConfigureAwait(true);
        host.SettleSurfaces();
        var shown = host.State.FindView(first.Id)!.Design;
        check(shown.KnownArea is null && Placed(shown) == before, "  a view that does not say its visible area: shown, nothing stored");
        var moved = shown.Widgets[1].Id;
        host.Mutate(
            s =>
            {
                var on = host.EditArrangement(s.FindView(first.Id)!, surface.Surface)!;
                var widget = on.Find(moved)!;
                widget.Rect = widget.Rect with { X = on.Grid.X(100) };
            },
            undo: UndoAction.Move);
        await stand.ReadyAsync("the first edit").ConfigureAwait(true);
        check(host.State.FindView(first.Id)!.Design.KnownArea == new GridSpace(192, 103), "  the first edit on its own grid states it");
        host.Undo();
        await stand.ReadyAsync("the edit undone").ConfigureAwait(true);
        var undone = host.State.FindView(first.Id)!.Design;
        check(undone.KnownArea is null && Placed(undone) == before, "  one undo takes back the edit and the area");

        stand.Remove(surface);
        await stand.ReadyAsync("the display gone").ConfigureAwait(true);
        check(Stored(made) == stored, "  the display gone stores nothing");
    }

    /// <summary>
    /// [S-24500] [S-24502] [S-24503] A calendar dragged steadily over a 4K display that shows its view with a taskbar and a dock more than it was made
    /// with, at the PC's own scale: one cell at a time over all of it, never laid out anew, left where it was drawn.
    /// </summary>
    private static async Task SteadyMoveAsync(StandInDesktop stand, string outDir, Action<string> say, Action<bool, string> check)
    {
        var host = stand.Host;
        const string id = "displays-check-steady";
        var bounds = StandInDesktop.OffScreen(3840, 2160, left: 12000);
        var surface = stand.Add(new MonitorTarget(id, IdResolved: true, id, bounds, bounds with { Right = bounds.Right - 59, Bottom = bounds.Bottom - 72 }, IsPrimary: false));
        stand.Show(surface);
        await stand.ReadyAsync("the 4K display").ConfigureAwait(true);
        host.SettleSurfaces();

        // The view is made on the whole of its grid, read once the display knows its scale.
        var grid = GridGeometry.GridDims(surface.Metrics);
        var view = ViewState.Create("Steady", grid, grid);
        foreach (var (kind, box) in new (string, CellBox)[]
        {
            ("calendar", new(60, 40, 33, 28)), ("clock", new(2, 3, 41, 17)), ("notes", new(43, 3, 31, 40)), ("clock", new(2, grid.Rows - 17, 41, 17)), ("notes", new(grid.Cols - 31, 60, 31, 40)),
        })
        {
            ScratchViews.Place(view, WidgetInstance.Create(new WidgetId(kind), grid.Frac(box)));
        }

        host.Mutate(s => { s.Views.Add(view); s.ShowViewOn(id, view.Id); }, undo: null);
        await stand.ReadyAsync("the view on the 4K display").ConfigureAwait(true);
        check(Shown().Grid == grid && ScaleScreen.Of(surface.Metrics).Area is var area && area.Cols < grid.Cols && area.Rows < grid.Rows, $"  a view of {grid} shown on {ScaleScreen.Of(surface.Metrics).Area}");

        var scale = surface.DebugRoot.XamlRoot.RasterizationScale;
        Arrangement Shown() => host.ShownArrangement(host.State.FindView(view.Id)!, surface.Surface);
        var card = surface.CardFor(view.Design.Widgets[0].Id)!;
        var others = Shown().Widgets.Where(w => w.Id != card.Model.Id).ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
        say($"  a calendar dragged over 3840 x 2160 at {scale:P0}, a taskbar and a dock there:");
        host.SetEditMode(true);
        await stand.ReadyAsync("edit mode").ConfigureAwait(true);

        foreach (var across in new[] { true, false })
        {
            var from = card.LiveRect;
            var was = GridBoxes.Cells(from, grid).Box;
            var size = (card.ActualWidth, card.ActualHeight);
            var (steps, sized, skipped, resized) = (0, 0, 0, 0);
            void OnSized(object sender, SizeChangedEventArgs e) => resized++;
            surface.BeginMove(card);
            card.SizeChanged += OnSized;
            var length = across ? 3840 : 2160;
            int At() => GridBoxes.Cells(card.LiveRect, grid).Box is var box ? across ? box.X : box.Y : 0;

            // From where it stands to the near end, to the far end and back, three pixels a step.
            var start = (int)Math.Round((across ? from.X : from.Y) * length);
            var last = At();
            foreach (var at in Enumerable.Range(0, start / 3).Select(i => start - (3 * i)).Concat(Enumerable.Range(0, length / 3).Select(i => 3 * i)).Concat(Enumerable.Range(0, length / 6).Select(i => length - (3 * i))))
            {
                var by = (at - start) / (double)length;
                surface.PreviewMove(card, across ? by : 0, across ? 0 : by);
                surface.FlushMove();
                surface.DebugRoot.UpdateLayout();
                steps++;
                var box = GridBoxes.Cells(card.LiveRect, grid).Box;
                sized += (box.W, box.H) != (was.W, was.H) || (card.ActualWidth, card.ActualHeight) != size ? 1 : 0;

                // The visible minimum holds it at the end: the pointer comes back over what it went past.
                skipped += Math.Abs(At() - last) > 1 ? 1 : 0;
                last = At();
            }

            var name = across ? "across" : "down";
            check(sized == 0 && resized == 0, $"  {name}: as large at each of {steps} steps ({sized} of another size, its content laid out anew {resized} times)");
            check(skipped == 0, $"  {name}: one cell at a time ({skipped} jumps)");
            await Picture(surface, Path.Combine(outDir, $"display-steady-{name}.png")).ConfigureAwait(true);
            var drawn = card.LiveRect;
            surface.CommitMove(card);
            surface.PressEnded(card);
            await stand.ReadyAsync("let go").ConfigureAwait(true);
            card.SizeChanged -= OnSized;
            check(Lattice.Same(Shown().Find(card.Model.Id)!.Rect, drawn) && Lattice.Same(card.LiveRect, drawn) && resized == 0 && card.Carried is null, $"  {name}: let go it stands where it was drawn, as large");
            check(Shown().Widgets.All(w => w.Id == card.Model.Id || Lattice.Same(w.Rect, others[w.Id])), $"  {name}: nothing else moved");
        }

        OnLines("steady", surface, Shown(), check);
        host.SetEditMode(false);
        stand.Remove(surface);
        await stand.ReadyAsync("the 4K display gone").ConfigureAwait(true);
    }

    /// <summary>Every card of <paramref name="surface"/> painted on the pixels of its box's grid lines, whole cells of the display's grid.</summary>
    private static void OnLines(string name, DesktopWindow surface, Arrangement shown, Action<bool, string> check)
    {
        var scale = surface.Monitor.Bounds.Width / surface.Metrics.Display.Width;
        var off = shown.Widgets.Where(w =>
        {
            var cell = GridGeometry.PaintedCell(w.Rect, surface.Metrics, scale);
            return !GridBoxes.Cells(w.Rect, shown.Grid).Whole || surface.CardFor(w.Id) is not { } card
                || Math.Abs(Canvas.GetLeft(card) - cell.X) > 0.01 || Math.Abs(Canvas.GetTop(card) - cell.Y) > 0.01
                || Math.Abs(card.Width - cell.Width) > 0.01 || Math.Abs(card.Height - cell.Height) > 0.01;
        }).Select(w => w.Kind.Value).ToList();
        check(shown.Grid == GridGeometry.GridDims(surface.Metrics) && off.Count == 0, $"  {name}: every card on its grid lines{(off.Count > 0 ? ", but " + string.Join(", ", off) : string.Empty)}");
    }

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
    internal static async Task Picture(DesktopWindow surface, string path)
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
