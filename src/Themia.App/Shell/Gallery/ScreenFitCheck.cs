#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Core.Widgets;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19346] Debug only: <c>Themia.exe --check screen-fit &lt;outDir&gt;</c>. A real <see cref="AppHost"/> over a detached
/// store and three real <see cref="DesktopWindow"/>s on stand-in displays off-screen: the primary 1920 × 1080 pixels (the
/// view is made on it), a 2560 × 1600 (another shape, larger) and a 1366 × 768 (the made-on shape, smaller), all showing
/// one view. Checks, PASS or FAIL per line: the made-on screen by the rule ([S-19300], nothing stored by showing it); each
/// display's zoom and stretch and every card painted at its fraction, joins kept, no new overlap, none past the edge
/// ([S-19302]); a move, a grip, a nudge and a block resize on the stretched display storing whole made-on cells as on
/// the made-on display ([S-19343]); a new widget, a ready-made group, a paste from a view made on another screen and a
/// drag off the gallery ([S-19340]..[S-19342]); a fence's cells told on each display ([S-19345]); a display's size changed
/// (nothing stored, [S-19344]); Fit to this display on the 2560 × 1600 ([S-19350]..[S-19355]) and its undo. Writes
/// <c>screen-fit.txt</c> and <c>fit-before-*.png</c> / <c>fit-after-*.png</c> (each stand-in before and after the fit).
/// Nothing reaches the real displays or the user's state.
/// </summary>
internal static class ScreenFitCheck
{
    private const string Scope = "screen-fit-check";
    private const string MadeId = "screen-fit-made";
    private const string WideId = "screen-fit-wide";
    private const string SmallId = "screen-fit-small";

    /// <summary>A DIP: the painted edges are put on whole DIPs and device pixels ([S-11872]).</summary>
    private const double Rounding = 1;

    private static readonly WidgetId Clock = new("clock");

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "screen-fit",
        "<outDir>",
        """
        one view made on a 1920 x 1080 display shown on a 2560 x 1600 and a 1366 x 768 stand-in through a real host and
        surfaces: the made-on rule, zoom and stretch, cards at their fractions, gestures and placement on the stretched
        display on the view's grid, a fence's cells per display, a display resized storing nothing, Fit to this display
        with pictures before and after, PASS or FAIL [S-19340]..[S-19355]
        """,
        run => RunAsync(run.PathArg(0)));

    private static async Task<int> RunAsync(string outDir)
    {
        var report = new CheckReport(Scope, Path.Combine(outDir, "screen-fit.txt"));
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
            var viewId = view.Id;

            var madeBounds = StandInDesktop.OffScreen(1920, 1080);
            var wideBounds = StandInDesktop.OffScreen(2560, 1600, left: 1920);
            var smallBounds = StandInDesktop.OffScreen(1366, 768, left: 1920 + 2560);
            foreach (var id in new[] { MadeId, WideId, SmallId })
            {
                state.ShowViewOn(id, viewId);
            }

            desk = StandInDesktop.Create(Scope, state);
            var host = desk.Host;

            // [S-19300] The made-on screen is the primary's, written once the displays have settled: nothing before.
            Check(!host.State.FindView(viewId)!.Layouts[0].Bound, "before any display settled the view is a design, bound to no grid");
            var made = desk.Add(new MonitorTarget(MadeId, IdResolved: true, MadeId, madeBounds, madeBounds, IsPrimary: true));
            var wide = desk.Add(new MonitorTarget(WideId, IdResolved: true, WideId, wideBounds, wideBounds, IsPrimary: false));
            var small = desk.Add(new MonitorTarget(SmallId, IdResolved: true, SmallId, smallBounds, smallBounds, IsPrimary: false));
            desk.Show();
            StandInDesktop stand = desk;
            await stand.ReadyAsync("three displays").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync("the surfaces settled").ConfigureAwait(true);

            var own = made.OwnMetrics;
            var madeOn = host.State.FindView(viewId)!.Layouts[0].Screen;
            Check(madeOn is { } m0 && Near(m0.Width, own.Width) && Near(m0.Height, own.Height),
                $"the view is made on the primary: {Size(madeOn)} (the primary {own.Width:0.#}x{own.Height:0.#} DIPs)");

            // The arrangement, laid on the made-on display at natural size on whole cells: a joined pair, one alone, a fence.
            var layout = made.Metrics;
            var cell = DesktopCell.Grid(DesktopCell.Current, DesktopCell.CurrentLayout);
            var box = DesktopGrid.IconSize(cell, layout);
            WidgetInstance At(double x, double y)
            {
                var rect = PlacementPayload.NewSize(Clock, 200, 160, layout, new PlacementSizes(1));
                var (cols, rows) = GridGeometry.GridDims(layout);
                var w = WidgetInstance.Create(Clock, rect with { X = Math.Round(x * cols) / cols, Y = Math.Round(y * rows) / rows });
                w.Rect = SizeFit.Shown(w.Rect, SizeFit.Limits(w, layout, 1), layout);
                return w;
            }

            var pairA = At(0.08, 0.15);
            var pairB = At(pairA.Rect.Right, 0.15);
            var lone = At(0.45, 0.55);
            var fence = WidgetInstance.Create(new WidgetId("fence"), FenceCells.Snap(new FracRect(0.7, 0.12, 3 * box.W, 0.3), false, layout, box));
            var widgets = new (string Name, WidgetInstance Widget)[] { ("pair-a", pairA), ("pair-b", pairB), ("lone", lone), ("fence", fence) };
            host.Mutate(s => { foreach (var it in widgets) { s.FindView(viewId)!.Add(it.Widget, s.FindView(viewId)!.Layouts[0], LayoutScreens.Unshown); } }, undo: null);
            await stand.ReadyAsync("the widgets added").ConfigureAwait(true);
            host.SettleSurfaces();
            await stand.ReadyAsync("the surfaces settled").ConfigureAwait(true);

            host.StartHistoryForCheck();
            var surfaces = new[] { (made, "made-on"), (wide, "2560x1600"), (small, "1366x768") };
            var stored = Rects(host, viewId);
            Shows(host, viewId, surfaces, widgets, Say, Check);

            // Showing it on the others stored nothing.
            Check(Rects(host, viewId).SequenceEqual(stored) && host.State.FindView(viewId)!.Layouts[0].Screen == madeOn, "showing the view on the other displays stored nothing");

            // [S-19345] A fence's cells told on each display in its own stretch.
            foreach (var (surface, name) in surfaces)
            {
                var told = surface.FenceCellsHere(fence.Id);
                var (title, cellBox) = FenceCells.InContent(surface.Metrics, DesktopGrid.IconSize(cell, surface.Metrics));
                Check(told is { } t && Near(t.Title, title) && Near(t.Box.Width, cellBox.Width) && Near(t.Box.Height, cellBox.Height),
                    $"{name}: the fence's cells are told in this display's stretch: title {told?.Title:0.#}, box {told?.Box.Width:0.#}x{told?.Box.Height:0.#} (expected {title:0.#}, {cellBox.Width:0.#}x{cellBox.Height:0.#})");
                var drawn = GridGeometry.PaintedCell(fence.Rect, surface.Metrics, 1);
                var titleDrawn = GridGeometry.PaintedCell(fence.Rect with { H = FenceCells.TitleHeight(surface.Metrics) }, surface.Metrics, 1);
                Check(Math.Abs((titleDrawn.Height / surface.Metrics.Zoom) - title) <= Rounding / surface.Metrics.Zoom,
                    $"{name}: the fence's title rows drawn {titleDrawn.Height:0.#} DIPs tall are its told title at the zoom ({title * surface.Metrics.Zoom:0.#}); the fence {drawn.Width:0.#}x{drawn.Height:0.#}");
                var slot = DesktopFences.DropCell(surface.Layout, new FracRect(fence.Rect.X + (box.W * 0.4), fence.Rect.Y + FenceCells.TitleHeight(surface.Metrics) + (box.H * 0.3), box.W, box.H), surface.Metrics, box, new HashSet<string>());
                var slotDrawn = GridGeometry.PaintedCell(slot, surface.Metrics, 1);
                Check(Near(slotDrawn.X, drawn.X) && Near(slotDrawn.Y, titleDrawn.Bottom),
                    $"{name}: an icon dropped at the fence's first cell lands on the cell drawn there ({slotDrawn.X:0.#}, {slotDrawn.Y:0.#}; the body starts at {drawn.X:0.#}, {titleDrawn.Bottom:0.#})");
            }

            // [S-19343] The gestures on the stretched display against the same on the made-on one.
            var limits = SizeFit.Limits(lone, layout, 1);
            foreach (var (surface, name) in new[] { (wide, "2560x1600"), (small, "1366x768") })
            {
                var there = surface.Metrics;
                var shown = there.Shown;
                var (fx, fy) = GridGeometry.FractionAt(new DipPoint(shown.Width * 0.137, shown.Height * 0.093), there);
                var (gx, gy) = GridGeometry.FractionAt(new DipPoint(made.Metrics.Shown.Width * 0.137, made.Metrics.Shown.Height * 0.093), made.Metrics);
                Check(Near(fx, gx, 1e-9) && Near(fy, gy, 1e-9), $"{name}: the same share of each display is the same fraction ({fx:0.#####}, {fy:0.#####})");

                var start = host.State.FindView(viewId)!.Layouts[0].Find(lone.Id)!.Rect;
                var gestures = new (string What, Func<ScreenMetrics, FracRect[]> Do)[]
                {
                    ("a move", s => [BlockGeometry.Apply(start, BlockGeometry.Move([start], fx, fy, s), s)]),
                    ("a grip", s => [GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.BottomRight, fx, fy, s), s, ResizeHandle.BottomRight, limits)]),
                    ("a nudge", s => [KeyboardNudge.Move([start], NudgeDirection.Right, NudgeStep.Far, s)[0]]),
                    ("a block resize", s => [.. BlockResize.Resize([pairA.Rect, pairB.Rect], [limits, limits], ResizeHandle.Right, fx, 0, s)]),
                };
                foreach (var (what, gesture) in gestures)
                {
                    var here = gesture(there);
                    var onMade = gesture(made.Metrics);
                    Check(here.SequenceEqual(onMade) && here.All(r => OnLines(r, there)),
                        $"{name}: {what} stores {string.Join(" ", here.Select(Cells(there)))}, on whole cells, as on the made-on display");
                }

                // Landed through the host from this display: the stored rect is the gesture's.
                var moved = gestures[0].Do(there)[0];
                host.Land(surface, [new Landing(lone.Id, moved)], UndoAction.Move);
                await stand.ReadyAsync($"a move on {name}").ConfigureAwait(true);
                var kept = host.State.FindView(viewId)!.Layouts[0].Find(lone.Id)!.Rect;
                Check(kept == moved, $"{name}: the move landed through the host is stored as made: {Cells(there)(kept)}");
                host.Undo();
                await stand.ReadyAsync("undone").ConfigureAwait(true);
            }

            Check(Rects(host, viewId).SequenceEqual(stored), "the gestures undone, the arrangement is as it was");

            // [S-19342] [S-19340] [S-19341] Placement on the stretched display, at natural size in the view's layout.
            {
                var there = wide.Metrics;
                var sizes = wide.SizesNow;
                var natural = Assert(PlacementPayload.ForNew(Clock, 200, 160).Plan(0.3, 0.75, there, sizes).Added);
                var onMade = Assert(PlacementPayload.ForNew(Clock, 200, 160).Plan(0.3, 0.75, made.Metrics, made.SizesNow).Added);
                Check(natural.Select(w => w.Rect).SequenceEqual(onMade.Select(w => w.Rect)) && OnLines(natural[0].Rect, there),
                    $"2560x1600: Add places a clock at {Cells(there)(natural[0].Rect)}, as on the made-on display");

                var recipe = ReadyMadeGroups.Offered()[0];
                var group = PlacementPayload.ForReadyMade(recipe).Plan(0.2, 0.6, there, sizes).Added.Select(w => w.Rect).ToList();
                var groupMade = PlacementPayload.ForReadyMade(recipe).Plan(0.2, 0.6, made.Metrics, made.SizesNow).Added.Select(w => w.Rect).ToList();
                Check(group.SequenceEqual(groupMade) && group.All(r => OnLines(r, there)), $"2560x1600: the ready-made group {recipe.Id} comes out as on the made-on display ({group.Count} widgets)");

                // A paste from a view made on a 1280 x 720 screen: its DIPs kept.
                var from = ViewState.Create("from");
                from.Layouts[0].Bind(new GridSpace(128, 72));
                var fromScreen = new ScreenMetrics(1280, 720);
                var copy = WidgetInstance.Create(Clock, PlacementPayload.NewSize(Clock, 200, 160, fromScreen, new PlacementSizes(1)) with { X = 0.1, Y = 0.1 });
                from.Add(copy, from.Layouts[0], LayoutScreens.Unshown);
                var pasted = Assert(PlacementPayload.FromView(from.Layouts.Single(), [copy.Id], PlacementMode.Copy)!.Plan(0.5, 0.3, there, sizes).Added)[0].Rect;
                var dipsBefore = (copy.Rect.W * 1280, copy.Rect.H * 720);
                var dipsAfter = (pasted.W * there.Width, pasted.H * there.Height);
                Check(Math.Abs(dipsAfter.Item1 - dipsBefore.Item1) <= 10 && Math.Abs(dipsAfter.Item2 - dipsBefore.Item2) <= 10 && OnLines(pasted, there),
                    $"2560x1600: a clock pasted from a view made on 1280x720 keeps its size: {dipsBefore.Item1:0}x{dipsBefore.Item2:0} DIPs there, {dipsAfter.Item1:0}x{dipsAfter.Item2:0} here");

                // A card dragged off the gallery (pictured on the display's own grid): landed at its DIPs in the view's layout, under the pointer.
                var display = wide.Metrics.DisplayLayout();
                var gallery = ViewState.Create("gallery");
                gallery.Layouts[0].Bind(LayoutGrids.Of(display.Shown));
                var card = WidgetInstance.Create(Clock, PlacementPayload.NewSize(Clock, 200, 160, display, new PlacementSizes(1)) with { X = 0.3, Y = 0.4 });
                gallery.Add(card, gallery.Layouts[0], LayoutScreens.Unshown);
                var held = (X: card.Rect.X + (card.Rect.W / 3), Y: card.Rect.Y + (card.Rect.H / 2));
                var payload = PlacementPayload.ForGallery(gallery.Layouts.Single(), [card.Id], held.X, held.Y, display.Shown)!;
                var ghost = payload.Outlines(held.X, held.Y, there, sizes)[0].Rect;
                var dropped = Assert(payload.Plan(held.X, held.Y, there, sizes).Added)[0].Rect;
                var dropDips = (dropped.W * there.Width, dropped.H * there.Height);
                Check(ghost == dropped && Math.Abs(dropDips.Item1 - (card.Rect.W * display.Width)) <= 10 && held.X >= dropped.X && held.X <= dropped.Right && OnLines(dropped, there),
                    $"2560x1600: a card dragged off the gallery is held at the size it lands ({dropDips.Item1:0}x{dropDips.Item2:0} DIPs of content), under the pointer, on whole cells");
            }

            // [S-19344] The small display changes size and shape: it refits, nothing is stored.
            {
                var before = Rects(host, viewId);
                var bounds = StandInDesktop.OffScreen(1440, 900, left: 1920 + 2560);
                small.UpdateMonitor(new MonitorTarget(SmallId, IdResolved: true, SmallId, bounds, bounds, IsPrimary: false));
                host.SettleSurfaces();
                await stand.ReadyAsync("the small display resized").ConfigureAwait(true);
                Check(Rects(host, viewId).SequenceEqual(before) && host.State.FindView(viewId)!.Layouts[0].Screen == madeOn,
                    $"the 1366x768 display became 1440x900: nothing stored (made on {Size(host.State.FindView(viewId)!.Layouts[0].Screen)})");
                Shows(host, viewId, [(small, "1440x900")], widgets, Say, Check);
            }

            // [S-19350]..[S-19355] Fit to this display on the 2560 x 1600.
            var pictured = new[] { (made, "made-on"), (wide, "wide"), (small, "small") };
            foreach (var (surface, name) in pictured)
            {
                await Picture(surface, Path.Combine(outDir, $"fit-before-{name}.png")).ConfigureAwait(true);
            }

            var target = Themia.Core.Model.ViewFit.Target(madeOn, wide.OwnMetrics.Shown);
            Check(target is not null, $"Fit to this display is offered on the 2560x1600 (fitted to {Size(target)})");
            Say($"  on the 1440x900 it is {(Themia.Core.Model.ViewFit.Target(madeOn, small.OwnMetrics.Shown) is { } other ? $"offered too (fitted to {Size(other)})" : "not offered")}, by the same rule");
            var zoomBefore = wide.Metrics.Zoom;
            var fitted = host.FitViewToDisplay(wide, viewId);
            host.SettleSurfaces();
            await stand.ReadyAsync("fitted").ConfigureAwait(true);
            var after = host.State.FindView(viewId)!;
            Check(fitted && after.Layouts[0].Screen == target, $"fitted: the view is now made on {Size(after.Layouts[0].Screen)}");
            // [S-19621] The fitted screen is the display's shape in whole cells, so each axis is stretched by under a cell.
            var fittedOn = after.Layouts[0].Extent;
            bool WithinACell(double stretch, double extent) => (stretch - 1) * extent is var over && over > -1e-6 && over < GridGeometry.CellDip;
            Check(Near(wide.Metrics.Zoom, zoomBefore, 1e-6) && WithinACell(wide.Metrics.StretchAcross, fittedOn.Width) && WithinACell(wide.Metrics.StretchDown, fittedOn.Height),
                $"2560x1600: the zoom stays {wide.Metrics.Zoom:0.####} (was {zoomBefore:0.####}), the cells are square but for under a cell's strip (stretch {wide.Metrics.StretchAcross:0.####} x {wide.Metrics.StretchDown:0.####})");
            foreach (var (name, widget) in widgets.Where(it => it.Name != "fence"))
            {
                var now = after.Layouts[0].Find(widget.Id)!.Rect;
                Check(OnLines(now, wide.Metrics), $"2560x1600: {name} stands on whole cells of the new grid: {Cells(wide.Metrics)(now)}");
            }

            Check(Near(after.Layouts[0].Find(pairA.Id)!.Rect.Right, after.Layouts[0].Find(pairB.Id)!.Rect.X, 1e-9), "the joined pair still touches");
            Shows(host, viewId, surfaces.Select(s => s.Item1 == small ? (small, "1440x900") : s).ToArray(), widgets, Say, Check);
            foreach (var (surface, name) in pictured)
            {
                await Picture(surface, Path.Combine(outDir, $"fit-after-{name}.png")).ConfigureAwait(true);
            }

            host.Undo();
            await stand.ReadyAsync("the fit undone").ConfigureAwait(true);
            Check(host.State.FindView(viewId)!.Layouts[0].Screen == madeOn && Rects(host, viewId).SequenceEqual(stored),
                $"undone in one step: made on {Size(host.State.FindView(viewId)!.Layouts[0].Screen)} again, the boxes back");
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

    /// <summary>[S-19302] Each display's zoom and stretch, every card painted at its fraction, joins kept, no overlap, none past the edge.</summary>
    private static void Shows(AppHost host, string viewId, (DesktopWindow Surface, string Name)[] surfaces, (string Name, WidgetInstance Widget)[] widgets, Action<string> say, Action<bool, string> check)
    {
        var view = host.State.FindView(viewId)!;
        foreach (var (surface, name) in surfaces)
        {
            var s = surface.Metrics;
            var shown = s.Shown;
            var zoom = Math.Min(shown.Width / s.Width, shown.Height / s.Height);
            say($"  {name}: shown {shown.Width:0.#}x{shown.Height:0.#} DIPs, layout {s.Width:0.#}x{s.Height:0.#}, zoom {s.Zoom:0.####}, stretch {s.StretchAcross:0.####} x {s.StretchDown:0.####}");
            check(Near(s.Zoom, zoom, 1e-9) && Near(s.Width * s.Zoom * s.StretchAcross, shown.Width, 1e-6) && Near(s.Height * s.Zoom * s.StretchDown, shown.Height, 1e-6),
                $"{name}: zoom min(W/W0, H/H0) = {zoom:0.####} and the stretch fills the display");
            var boxes = new List<DipRect>();
            foreach (var (label, widget) in widgets)
            {
                var rect = view.Layouts[0].Find(widget.Id)?.Rect ?? widget.Rect;
                if (surface.CardFor(widget.Id) is not { } card)
                {
                    check(false, $"{name}: {label} has no card");
                    continue;
                }

                var drawn = new DipRect(Canvas.GetLeft(card), Canvas.GetTop(card), card.Width, card.Height);
                var at = new DipRect(s.Origin.X + (rect.X * shown.Width), s.Origin.Y + (rect.Y * shown.Height), rect.W * shown.Width, rect.H * shown.Height);
                boxes.Add(drawn);
                check(Near(drawn.X, at.X, Rounding) && Near(drawn.Y, at.Y, Rounding) && Near(drawn.Width, at.Width, Rounding + 0.5) && Near(drawn.Height, at.Height, Rounding + 0.5)
                        && drawn.X >= -Rounding && drawn.Y >= -Rounding && drawn.X + drawn.Width <= shown.Width + Rounding && drawn.Y + drawn.Height <= shown.Height + Rounding,
                    $"{name}: {label,-7} painted {drawn.X:0.#},{drawn.Y:0.#} {drawn.Width:0.#}x{drawn.Height:0.#} at its fraction ({at.X:0.#},{at.Y:0.#} {at.Width:0.#}x{at.Height:0.#}), inside the display");
            }

            if (boxes.Count == widgets.Length)
            {
                check(Math.Abs(boxes[1].X - (boxes[0].X + boxes[0].Width)) < 0.5, $"{name}: the joined pair meets ({boxes[1].X - (boxes[0].X + boxes[0].Width):0.##} DIPs apart)");
                var overlap = false;
                for (var i = 0; i < boxes.Count; i++)
                {
                    for (var j = i + 1; j < boxes.Count; j++)
                    {
                        overlap |= Math.Min(boxes[i].X + boxes[i].Width, boxes[j].X + boxes[j].Width) - Math.Max(boxes[i].X, boxes[j].X) > 0.5
                            && Math.Min(boxes[i].Y + boxes[i].Height, boxes[j].Y + boxes[j].Height) - Math.Max(boxes[i].Y, boxes[j].Y) > 0.5;
                    }
                }

                check(!overlap, $"{name}: no two cards overlap");
            }
        }
    }

    private static List<FracRect> Rects(AppHost host, string viewId) => [.. host.State.FindView(viewId)!.Layouts[0].Widgets.Select(w => w.Rect)];

    private static IReadOnlyList<WidgetInstance> Assert(IReadOnlyList<WidgetInstance> added)
        => added.Count > 0 ? added : throw new InvalidOperationException("the placement added nothing");

    private static bool Near(double a, double b, double within = 0.5) => Math.Abs(a - b) <= within;

    private static string Size(SizeDip? size) => size is { } s ? $"{s.Width:0.##}x{s.Height:0.##}" : "none";

    private static bool OnLines(FracRect r, ScreenMetrics screen)
    {
        var (cols, rows) = GridGeometry.GridDims(screen);
        static bool Whole(double v) => Math.Abs(v - Math.Round(v)) < 1e-6;
        return Whole(r.X * cols) && Whole(r.Right * cols) && Whole(r.Y * rows) && Whole(r.Bottom * rows);
    }

    private static Func<FracRect, string> Cells(ScreenMetrics screen)
    {
        var (cols, rows) = GridGeometry.GridDims(screen);
        return r => $"cells {r.X * cols:0.##},{r.Y * rows:0.##} {r.W * cols:0.##}x{r.H * rows:0.##}";
    }

    private static async Task Picture(DesktopWindow surface, string path)
    {
        var root = surface.DebugRoot;
        await RenderHarness.SettleAsync(root, Path.GetFileName(path)).ConfigureAwait(true);
        await RenderHarness.SaveAsync(root, path, Scope).ConfigureAwait(true);
    }
}
#endif
