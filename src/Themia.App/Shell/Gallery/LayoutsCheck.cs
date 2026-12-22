#if DEBUG
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19623] Debug only: <c>Themia.exe --check layouts &lt;outDir&gt;</c>, the grid-lock check (WR-97). A real
/// <see cref="AppHost"/> over a detached store and real <see cref="DesktopWindow"/>s on four stand-in displays off-screen:
/// 2560 × 1440 at 100 % (the taskbar at its foot) and 3840 × 2160 at 150 % (the taskbar on the left, a 59-pixel dock at the
/// foot: the owner's set-up), one screen size that share one layout; 1920 × 1080 at 125 % (1536 × 864 DIPs: a strip
/// narrower than a cell at the right and the foot) and 1366 × 768 at 100 %. The gestures, placements, deletions, refits,
/// the desktop's icons and fences and the display changes go through the entry points the user's input reaches. After every
/// step three assertions, the same everywhere (<see cref="Locked"/>): every card on every stand-in painted on the device
/// pixels <see cref="GridGeometry.LinePixel"/> gives for the lines of its box in the layout that display shows; every box of
/// every layout of every view whole cells of its grid, the views' invariants clean, the state written and read back the same
/// with no repair and no error or grid-settle line in the log; no preview in the state or the written file. Each display
/// scenario ends in "nothing stored" (the written state byte for byte as it was) or "stored exactly this" (which layout was
/// added or changed, and nothing else). Writes <c>layouts.txt</c> and a picture of the stand-ins after the scenarios that
/// change what they show. Nothing reaches the real displays or the user's state.
/// </summary>
internal static partial class LayoutsCheck
{
    private const string Scope = "layouts-check";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "layouts",
        "<outDir>",
        """
        the grid-lock check (WR-97) through a real host and surfaces on four stand-in displays (2560x1440 at 100 % and
        3840x2160 at 150 % with a dock, one layout; 1920x1080 at 125 %; 1366x768 at 100 %): after every gesture, placement,
        deletion, refit, desktop step and display change every card painted on its box's grid-line pixels, every stored box
        whole cells, write and read the same, no preview stored; each display scenario "nothing stored" or "stored exactly
        this"; PASS or FAIL [S-19623] [S-19602]..[S-19613] [S-19620]..[S-19622]
        """,
        run => RunAsync(run.PathArg(0)));

    /// <summary>A stand-in display: its short name, its surface, the scale it stands in for now.</summary>
    private sealed class Display(string name, DesktopWindow surface, double scale)
    {
        public string Name { get; } = name;

        public DesktopWindow Surface { get; } = surface;

        public double Scale { get; private set; } = scale;

        /// <summary>[S-19608] The display's scale changed to <paramref name="scale"/> (its window keeps its own).</summary>
        public void SetScale(double scale)
        {
            Scale = scale;
            Surface.SetScaleForCheck(scale);
        }
    }

    private static async Task<int> RunAsync(string outDir)
    {
        var report = new CheckReport(Scope, Path.Combine(outDir, "layouts.txt"));
        var logged = new List<string>();
        Log.AddSink(record =>
        {
            if (record.Level >= LogLevel.Info)
            {
                Console.WriteLine(LogFormat.Record(record));
            }

            // [S-19620] An error, or a settle that had to put a card back on its lines (something stored it off them).
            if (record.Level >= LogLevel.Error || record.Message.Contains("off their display's grid lines", StringComparison.Ordinal))
            {
                logged.Add($"{record.Level} {record.Scope}: {record.Message}");
            }
        });

        StandInDesktop? desk = null;
        var started = DateTime.UtcNow;
        try
        {
            Directory.CreateDirectory(outDir);
            var run = await Run.StartAsync(report, logged, outDir).ConfigureAwait(true);
            desk = run.Desk;
            await run.AllAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Host.StartDeskForCheck(start: false);
            desk?.Dispose();
        }

        report.Say($"{Scope}: ran {(DateTime.UtcNow - started).TotalSeconds:0} s");
        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>One run of the check: the stand-in desktop, its views and the steps.</summary>
    private sealed partial class Run
    {
        private const string WideId = "layouts-check-wide";
        private const string UhdId = "layouts-check-uhd";
        private const string FhdId = "layouts-check-fhd";
        private const string SmallId = "layouts-check-small";

        private static readonly string DesktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        private readonly CheckReport _report;
        private readonly List<string> _logged;
        private readonly string _outDir;
        private readonly List<DesktopItem> _items = [];
        private readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);

        private Run(CheckReport report, List<string> logged, string outDir, StandInDesktop desk, string viewId, string laterId)
        {
            _report = report;
            _logged = logged;
            _outDir = outDir;
            Desk = desk;
            ViewId = viewId;
            LaterId = laterId;
        }

        public StandInDesktop Desk { get; }

        private AppHost Host => Desk.Host;

        /// <summary>The view every stand-in shows ("Layouts").</summary>
        private string ViewId { get; }

        /// <summary>A ready-made view no display shows at the start ("Later"): bound when first shown.</summary>
        private string LaterId { get; }

        private ViewState View => Host.State.FindView(ViewId)!;

        private ViewState Later => Host.State.FindView(LaterId)!;

        private List<Display> Displays { get; } = [];

        private Display Wide => Displays.Single(d => d.Name == "wide");

        private Display Uhd => Displays.Single(d => d.Name == "uhd");

        private Display Fhd => Displays.Single(d => d.Name == "fhd");

        private Display Small => Displays.Single(d => d.Name == "small");

        /// <summary>The widgets the check laid at the start, by name.</summary>
        private Dictionary<string, string> Ids { get; } = new(StringComparer.Ordinal);

        private static MonitorTarget WideMonitor()
        {
            var b = StandInDesktop.OffScreen(2560, 1440);
            return new(WideId, IdResolved: true, WideId, b, b with { Bottom = b.Bottom - 48 }, IsPrimary: false);
        }

        /// <summary>The owner's set-up: the taskbar on the left (48 DIPs at 150 %) and a 59-pixel dock at the foot.</summary>
        private static MonitorTarget UhdMonitor()
        {
            var b = StandInDesktop.OffScreen(3840, 2160, left: 2600);
            return new(UhdId, IdResolved: true, UhdId, b, b with { Left = b.Left + 72, Bottom = b.Bottom - 59 }, IsPrimary: false);
        }

        private static MonitorTarget FhdMonitor(int width = 1920, int height = 1080)
        {
            var b = StandInDesktop.OffScreen(width, height, left: 6500);
            return new(FhdId, IdResolved: true, FhdId, b, b with { Bottom = b.Bottom - 60 }, IsPrimary: false);
        }

        private static MonitorTarget SmallMonitor()
        {
            var b = StandInDesktop.OffScreen(1366, 768, left: 8500);
            return new(SmallId, IdResolved: true, SmallId, b, b with { Bottom = b.Bottom - 48 }, IsPrimary: false);
        }

        public static async Task<Run> StartAsync(CheckReport report, List<string> logged, string outDir)
        {
            var state = AppState.CreateDefault();
            state.Views.RemoveRange(2, state.Views.Count - 2);
            var view = state.Views[0];
            view.Name = "Layouts";
            view.RemoveAll(_ => true);
            var later = state.Views[1];
            later.Name = "Later";
            later.RemoveAll(_ => true);

            // A ready-made view (a design, [S-19613]) laid on its design's lines: two clocks that touch, a list, a fence and
            // three desktop icons.
            var design = ViewLayout.DesignGrid;
            FracRect At(double x, double y, double w, double h) => LayoutGrids.OnLines(new FracRect(x, y, w, h), design);
            var laid = new (string Name, WidgetInstance Widget)[]
            {
                ("clockA", WidgetInstance.Create(new WidgetId("clock"), At(0.10, 0.12, 0.07, 0.05))),
                ("clockB", WidgetInstance.Create(new WidgetId("clock"), At(0.17, 0.12, 0.07, 0.05))),
                ("tasks", WidgetInstance.Create(new WidgetId("tasks"), At(0.36, 0.14, 0.12, 0.25))),
                ("fence", WidgetInstance.Create(new WidgetId("fence"), At(0.62, 0.16, 0.14, 0.22))),
                ("iconA", WidgetInstance.Create(new WidgetId("desktopItem"), At(0.06, 0.55, 0.04, 0.07))),
                ("iconB", WidgetInstance.Create(new WidgetId("desktopItem"), At(0.06, 0.66, 0.04, 0.07))),
                ("iconC", WidgetInstance.Create(new WidgetId("desktopItem"), At(0.12, 0.55, 0.04, 0.07))),
            };

            var items = new List<DesktopItem>();
            foreach (var (name, widget) in laid)
            {
                if (widget.Config is IDesktopItemConfig icon)
                {
                    var key = Path.Combine(DesktopDir, $"Layouts Check {name}.lnk");
                    icon.Item = key;
                    items.Add(new DesktopItem(key, $"Layouts Check {name}", DesktopItemKind.Shortcut));
                }

                ScratchViews.Place(view, widget);
            }

            ScratchViews.Place(later, WidgetInstance.Create(new WidgetId("clock"), At(0.40, 0.40, 0.07, 0.05)));
            ScratchViews.Place(later, WidgetInstance.Create(new WidgetId("clock"), At(0.47, 0.40, 0.07, 0.05)));
            state.ShowViewOn(WideId, view.Id);

            var desk = StandInDesktop.Create(Scope, state);
            var run = new Run(report, logged, outDir, desk, view.Id, later.Id);
            run._items.AddRange(items);
            foreach (var (name, widget) in laid)
            {
                run.Ids[name] = widget.Id;
                run._names[widget.Id] = name;
            }

            // The host's gestures never take the foreground from the user's window ([S-14320]); the desk follows the host
            // as at the app's start, and the one undo history starts ([S-884]).
            desk.UseCheckButton(static () => false);
            desk.Host.StartDeskForCheck(start: true);
            return run;
        }

        public async Task AllAsync()
        {
            await SeedAsync().ConfigureAwait(true);
            await OneKeyAsync().ConfigureAwait(true);
            await PreviewAsync().ConfigureAwait(true);
            await FirstEditAsync().ConfigureAwait(true);
            await GesturesAsync().ConfigureAwait(true);
            await PlacementAsync().ConfigureAwait(true);
            await DeletionAsync().ConfigureAwait(true);
            await RefitAsync().ConfigureAwait(true);
            await DesktopAsync().ConfigureAwait(true);
            await OrderAsync().ConfigureAwait(true);
            await ResolutionAsync().ConfigureAwait(true);
            await ScaleAsync().ConfigureAwait(true);
            await GoneAsync().ConfigureAwait(true);
            await SeedLaterAsync().ConfigureAwait(true);
            await DropOnPreviewAsync().ConfigureAwait(true);
            await LayoutCommandsAsync().ConfigureAwait(true);
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The display scenarios that set the stand-ins up
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>[S-19613] The ready-made view shown on the wide display alone first: bound once, to its grid.</summary>
        private async Task SeedAsync()
        {
            Say("the seed: a ready-made view shown on the first display");
            await AddAsync("wide", WideMonitor(), 1.0, hundred: true).ConfigureAwait(true);
            Host.ListDesktopForCheck([.. _items]);
            await SettleAsync("the desktop listed").ConfigureAwait(true);
            var view = View;
            Expect(view.Layouts.Count == 1 && view.FirstLayout.Bound && view.FirstLayout.Grid == Wide.Surface.Surface.Grid,
                $"the seed is bound to the first display's grid {Grid(Wide.Surface.Surface.Grid)}: {view.Layouts.Count} layout(s), {Grid(view.FirstLayout.Grid)}, bound {view.FirstLayout.Bound}");
            Expect(!Later.FirstLayout.Bound, "the view no display shows is still a design");
            Locked("the seed");
            await PicturesAsync("seed", Wide).ConfigureAwait(true);
        }

        /// <summary>[S-19601] [S-19609] A second display of the same key: one layout, an edit on one on the other at once.</summary>
        private async Task OneKeyAsync()
        {
            Say("two displays of one key: 2560x1440 at 100 % and 3840x2160 at 150 % (the taskbar left, a dock at the foot)");
            var before = Snap();
            Host.ShowView(UhdId, ViewId);
            await AddAsync("uhd", UhdMonitor(), 1.5, hundred: false).ConfigureAwait(true);
            Expect(Uhd.Surface.Surface.Grid == Wide.Surface.Surface.Grid, $"one key: {Grid(Uhd.Surface.Surface.Grid)} and {Grid(Wide.Surface.Surface.Grid)}");
            Expect(ReferenceEquals(Shown(Uhd), Shown(Wide)) && View.Layouts.Contains(Shown(Uhd)), "both show the one saved layout");
            Expect(before.Views == Snap().Views, "showing the view on the second display of that size stored nothing");
            Locked("shown on the second display of that size");

            // An edit on one is on the other at once.
            var clock = Ids["clockA"];
            var from = Box(View.FirstLayout, clock);
            before = Snap();
            await MoveAsync(Uhd, clock, 33.4, 21.7, "clockA moved on the 150 % display").ConfigureAwait(true);
            var to = Box(View.FirstLayout, clock);
            Expect(to != from, $"clockA moved on the 150 % display: {Cells(from)} -> {Cells(to)}");
            StoredExactly("the move", before, [(ViewId, Wide.Surface.Surface.Grid)], [clock]);
            Expect(Near(Painted(Wide, clock), Expected(Wide, clock)), $"the 100 % display paints clockA at its new box at once: {Dips(Painted(Wide, clock))}");
            Locked("an edit on one display of the key");
            await PicturesAsync("one-key", Wide, Uhd).ConfigureAwait(true);
        }

        /// <summary>[S-19603] The view shown on two other sizes: each a preview, nothing stored.</summary>
        private async Task PreviewAsync()
        {
            Say("the view shown on two other sizes: 1920x1080 at 125 % and 1366x768 at 100 %");
            var before = Snap();
            Host.ShowView(FhdId, ViewId);
            Host.ShowView(SmallId, ViewId);
            await AddAsync("fhd", FhdMonitor(), 1.25, hundred: true).ConfigureAwait(true);
            await AddAsync("small", SmallMonitor(), 1.0, hundred: true).ConfigureAwait(true);
            foreach (var display in new[] { Fhd, Small })
            {
                var shown = Shown(display);
                Expect(Host.HoldsPreviewForCheck(shown) && !View.Layouts.Contains(shown) && shown.Grid == display.Surface.Surface.Grid,
                    $"{display.Name} ({Grid(display.Surface.Surface.Grid)}) shows a preview, not stored");
            }

            Expect(before.Views == Snap().Views, "showing the view on two other sizes stored nothing");
            Locked("shown on two other sizes");
            await PicturesAsync("preview", Fhd, Small).ConfigureAwait(true);
        }

        /// <summary>[S-19604] [S-19612] The first edit on a preview stores exactly it with the edit; its undo takes it away.</summary>
        private async Task FirstEditAsync()
        {
            Say("the first edit on a preview (the 125 % display)");
            var preview = Shown(Fhd);
            var expected = Boxes(preview);
            var tasks = Ids["tasks"];
            var before = Snap();
            await MoveAsync(Fhd, tasks, -27.3, 18.9, "tasks moved on the preview").ConfigureAwait(true);
            var saved = View.Layouts.FirstOrDefault(l => l.Grid == Fhd.Surface.Surface.Grid);
            Expect(saved is not null && ReferenceEquals(Shown(Fhd), saved), $"the 125 % display shows the layout its first edit saved ({View.Layouts.Count} layouts)");
            if (saved is not null)
            {
                var now = Boxes(saved);
                var others = expected.Keys.Where(id => id != tasks).Where(id => !now.TryGetValue(id, out var box) || box != expected[id]).ToList();
                Expect(others.Count == 0 && now.Count == expected.Count && now[tasks] != expected[tasks],
                    $"stored exactly the preview plus the move: tasks {Cells(expected[tasks])} -> {Cells(now[tasks])}" + (others.Count == 0 ? string.Empty : $", other boxes changed: {Names(others)}"));
            }

            StoredExactly("the first edit", before, [(ViewId, Fhd.Surface.Surface.Grid)], [tasks], added: true);
            Locked("the first edit on the preview");

            Host.Undo();
            await ReadyAsync("the first edit undone").ConfigureAwait(true);
            var back = Shown(Fhd);
            Expect(!View.Layouts.Any(l => l.Grid == Fhd.Surface.Surface.Grid) && Host.HoldsPreviewForCheck(back) && Same(Boxes(back), expected),
                $"one undo removes that layout and the preview is back ({View.Layouts.Count} layout(s))");
            NothingStored("the undo", before);
            Locked("the first edit undone");

            Host.Redo();
            await ReadyAsync("the first edit redone").ConfigureAwait(true);
            Expect(View.Layouts.Any(l => l.Grid == Fhd.Surface.Surface.Grid), "redo stores it again");
            Locked("the first edit redone");
            await PicturesAsync("first-edit", Fhd).ConfigureAwait(true);
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The steps
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>[S-1584] [S-6609] [S-2445] [S-2460] [S-1970] [S-1972] The gestures, in edit mode on the wide display.</summary>
        private async Task GesturesAsync()
        {
            Say("gestures (edit mode, on the 100 % display of 2560x1440)");
            Host.SetEditMode(true);
            await ReadyAsync("edit mode").ConfigureAwait(true);
            var layout = Shown(Wide);

            var clockB = Ids["clockB"];
            await GestureAsync("a move", [clockB], () => MoveAsync(Wide, clockB, 47.6, -13.2, "a move")).ConfigureAwait(true);

            // Against the work area's foot (the taskbar): the edge brought 3 DIPs past the area's last line, inside the magnet.
            var tasks = Ids["tasks"];
            var area = Wide.Surface.Metrics.GridArea;
            var box = Box(layout, tasks);
            var down = ((area.Bottom - box.Bottom) * Wide.Surface.Metrics.Height) + 3.2;
            await GestureAsync("a move against the taskbar at the foot (the magnet)", [tasks], () => MoveAsync(Wide, tasks, 0, down, "against the foot")).ConfigureAwait(true);
            box = Box(layout, tasks);
            Expect(Math.Abs(box.Bottom - area.Bottom) < 1e-9, $"  the magnet put its foot on the area's last line: {box.Bottom * layout.Grid.Rows:0.###} (the line {area.Bottom * layout.Grid.Rows:0.###})");

            // Against the 150 % display's taskbar on its left: the edge brought 4 DIPs short of the layout's left.
            var clockA = Ids["clockA"];
            var left = Box(layout, clockA);
            var uhdArea = Uhd.Surface.Metrics.GridArea;
            var across = ((uhdArea.X - left.X) * Uhd.Surface.Metrics.Width) + 4.3;
            await GestureAsync("a move against the taskbar at the left (150 %, the magnet)", [clockA], () => MoveAsync(Uhd, clockA, across, 0, "against the left")).ConfigureAwait(true);
            left = Box(layout, clockA);
            Expect(Math.Abs(left.X - uhdArea.X) < 1e-9, $"  the magnet put its left on the area's first line: {left.X * layout.Grid.Cols:0.###} (the line {uhdArea.X * layout.Grid.Cols:0.###})");

            // And past the edge, hung over the taskbar ([S-6608]): the visible minimum kept, on the lines.
            await GestureAsync("a move over the edge at the foot", [tasks], () => MoveAsync(Wide, tasks, 0, 61.7, "over the foot")).ConfigureAwait(true);

            await GestureAsync("a grip resize", [tasks], async () =>
            {
                Host.Select(tasks);
                Wide.Surface.GripForCheck(Wide.Surface.CardFor(tasks)!, ResizeHandle.BottomRight, 37.3, -63.6);
                await ReadyAsync("a grip resize").ConfigureAwait(true);
            }).ConfigureAwait(true);

            await GestureAsync("a grip resize at the top left", [clockB], async () =>
            {
                Host.Select(clockB);
                Wide.Surface.GripForCheck(Wide.Surface.CardFor(clockB)!, ResizeHandle.TopLeft, -14.6, -21.1);
                await ReadyAsync("a grip resize at the top left").ConfigureAwait(true);
            }).ConfigureAwait(true);

            await GestureAsync("the selection's frame resizing a block of two", [clockA, clockB], async () =>
            {
                Host.SelectMany(ViewId, [clockA, clockB]);
                await ReadyAsync("two selected").ConfigureAwait(true);
                Expect(Wide.Surface.BlockResizeForCheck(ResizeHandle.BottomRight, new Point(0, 0), new Point(41.7, 26.3)), "  the frame stands round the two and takes the drag");
                await ReadyAsync("the block resized").ConfigureAwait(true);
            }).ConfigureAwait(true);

            await GestureAsync("a keyboard nudge", [tasks], async () =>
            {
                Host.Select(tasks);
                Expect(Wide.Surface.EditKeyForCheck(new EditKeyAction(EditCommand.Move, NudgeDirection.Up, NudgeStep.Cell)), "  the arrow is taken");
                Wide.Surface.KeysUpForCheck();
                await ReadyAsync("a nudge").ConfigureAwait(true);
            }).ConfigureAwait(true);

            await GestureAsync("a held-arrow run (moves, a far one, then a resize run of two)", [clockA, clockB], async () =>
            {
                Host.SelectMany(ViewId, [clockA, clockB]);
                var taken = true;
                for (var i = 0; i < 4; i++)
                {
                    taken &= Wide.Surface.EditKeyForCheck(new EditKeyAction(EditCommand.Move, NudgeDirection.Down, NudgeStep.Cell));
                }

                taken &= Wide.Surface.EditKeyForCheck(new EditKeyAction(EditCommand.Move, NudgeDirection.Right, NudgeStep.Far));
                Wide.Surface.KeysUpForCheck();
                for (var i = 0; i < 3; i++)
                {
                    taken &= Wide.Surface.EditKeyForCheck(new EditKeyAction(EditCommand.Resize, NudgeDirection.Right, NudgeStep.Cell));
                }

                Wide.Surface.KeysUpForCheck();
                Expect(taken, "  every arrow is taken");
                await ReadyAsync("a held-arrow run").ConfigureAwait(true);
            }).ConfigureAwait(true);

            Host.Select(null);
            await PicturesAsync("gestures", Wide, Uhd).ConfigureAwait(true);
        }

        /// <summary>A gesture: it moves what it names, stores on the layout its display shows alone, and the three assertions.</summary>
        private async Task GestureAsync(string what, IReadOnlyList<string> moves, Func<Task> gesture)
        {
            var before = Snap();
            var boxes = moves.ToDictionary(id => id, id => Box(Shown(Wide), id), StringComparer.Ordinal);
            await gesture().ConfigureAwait(true);
            var changed = moves.Where(id => Box(Shown(Wide), id) != boxes[id]).ToList();
            Expect(changed.Count == moves.Count, $"{what}: " + string.Join(", ", moves.Select(id => $"{_names.GetValueOrDefault(id, id)} {Cells(boxes[id])} -> {Cells(Box(Shown(Wide), id))}")));
            StoredExactly(what, before, [(ViewId, Wide.Surface.Surface.Grid)], moves, others: true);
            Locked(what);
        }

        /// <summary>[S-19606] A new widget, a ready-made group, a paste and a gallery drop: each on every layout, whole cells, in reach.</summary>
        private async Task PlacementAsync()
        {
            Say("placement on the 100 % display of 2560x1440 (two saved layouts, two previews)");
            await PlaceAsync("a new widget", () => Host.BeginPlacement(new WidgetPick(new WidgetId("clock"))), 0.52, 0.47).ConfigureAwait(true);
            await PlaceAsync("a ready-made group", () => Host.BeginPlacement(PlacementPayload.ForReadyMade(ReadyMadeGroups.Memory)), 0.30, 0.66).ConfigureAwait(true);
            await PlaceAsync("a paste", () =>
            {
                Host.Select(Ids["clockA"]);
                Host.CopySelected();
                Host.Paste();
            }, 0.81, 0.31).ConfigureAwait(true);
            await PlaceAsync("a gallery drop", () =>
            {
                // The gallery's cards stand on the display's own grid ([S-19341]): a drag off it is the placement of its payload.
                var gallery = ViewState.Create("gallery", Wide.Surface.Surface.Grid);
                var card = WidgetInstance.Create(new WidgetId("clock"), LayoutGrids.OnLines(new FracRect(0.2, 0.2, 0.07, 0.05), gallery.FirstLayout.Grid));
                ScratchViews.Place(gallery, card);
                var metrics = Wide.Surface.Metrics;
                if (PlacementPayload.ForGallery(gallery.FirstLayout, [card.Id], 0.23, 0.22, new SizeDip(metrics.Width, metrics.Height)) is { } payload)
                {
                    Host.BeginPlacement(payload);
                }
            }, 0.64, 0.63).ConfigureAwait(true);
            await PicturesAsync("placement", Wide, Fhd, Small).ConfigureAwait(true);
        }

        private async Task PlaceAsync(string what, Action begin, double x, double y)
        {
            var before = View.Widgets.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
            var layouts = View.Layouts.Count;
            begin();
            Expect(Host.Placing is not null, $"{what}: the placement session started");
            var landed = Host.CompletePlacement(Wide.Surface, x, y);
            await ReadyAsync(what).ConfigureAwait(true);
            var added = View.Widgets.Where(w => !before.Contains(w.Id)).Select(w => w.Id).ToList();
            foreach (var id in added)
            {
                _names.TryAdd(id, $"{what} ({View.FirstLayout.Find(id)?.Kind})");
            }

            Expect(landed && added.Count > 0 && View.Layouts.Count == layouts, $"{what}: {added.Count} widget(s) placed at {x:0.##},{y:0.##}, {View.Layouts.Count} layouts");
            var all = View.Layouts.Append(Shown(Small)).Distinct().ToList();
            var off = new List<string>();
            foreach (var layout in all)
            {
                foreach (var id in added)
                {
                    if (layout.Find(id) is not { } widget)
                    {
                        off.Add($"{Grid(layout.Grid)}: {Name(id)} missing");
                    }
                    else if (!InReach(widget.Rect, layout))
                    {
                        off.Add($"{Grid(layout.Grid)}: {Name(id)} out of reach at {Cells(widget.Rect, layout.Grid)}");
                    }
                }
            }

            Expect(off.Count == 0, $"{what}: on every layout ({string.Join(", ", all.Select(l => Grid(l.Grid) + (View.Layouts.Contains(l) ? string.Empty : " preview")))}), in reach" + Details(off));
            Locked(what);
        }

        /// <summary>[S-19607] A delete takes the widget off every layout; its undo brings it back on each at its box and place, redo again.</summary>
        private async Task DeletionAsync()
        {
            Say("deletion, its undo and redo");
            var id = Ids["clockB"];
            var boxes = View.Layouts.ToDictionary(l => l.Grid, l => (Box: Box(l, id), Index: Order(l).IndexOf(id)));
            var before = Snap();
            Host.Select(id);
            Host.DeleteSelected();
            await ReadyAsync("the delete").ConfigureAwait(true);
            Expect(View.Layouts.All(l => l.Find(id) is null) && View.Widgets.All(w => w.Id != id), $"the delete took clockB off every layout ({View.Layouts.Count})");
            Locked("the delete");

            Host.Undo();
            await ReadyAsync("the delete undone").ConfigureAwait(true);
            var off = View.Layouts.Where(l => !boxes.TryGetValue(l.Grid, out var was) || l.Find(id)?.Rect != was.Box || Order(l).IndexOf(id) != was.Index).Select(l => Grid(l.Grid)).ToList();
            Expect(off.Count == 0, "its undo put clockB back on each layout at its box and its place in the drawing order" + Details(off));
            NothingStored("the delete and its undo", before);
            Locked("the delete undone");

            Host.Redo();
            await ReadyAsync("the delete redone").ConfigureAwait(true);
            Expect(View.Layouts.All(l => l.Find(id) is null), "redo took it off every layout again");
            Locked("the delete redone");
            Host.Undo();
            await ReadyAsync("clockB back").ConfigureAwait(true);
        }

        /// <summary>[S-2447] [S-20069] [S-19605] A list at its least given the Regular density, whose least is taller: refitted on every layout; no preview saved by it, nor by a delete on a preview's display.</summary>
        private async Task RefitAsync()
        {
            Say("a refit, and a config change and a delete on a display showing a preview (the 1366x768 one)");
            var id = Ids["tasks"];
            var layouts = View.Layouts.Select(l => l.Grid).ToList();


            // [S-20044] A list has no rows to set: its density changes its sizing, and moves a card that stands at its least
            // (its head, one row and the add row, 90 DIPs; the Regular row's is 120).
            var compact = SizeFit.Of(View.FirstLayout.Find(id)!)!.Min.Height;
            Host.Mutate(_ =>
            {
                foreach (var card in View.Layouts.Select(l => (Card: l.Find(id)!, l.Grid)))
                {
                    card.Card.Rect = card.Card.Rect with { H = compact / ItemGrid.Default().Cell / card.Grid.Rows };
                }
            });
            await ReadyAsync("the list at its least").ConfigureAwait(true);
            var heights = View.Layouts.ToDictionary(l => l.Grid, l => Box(l, id).H);
            var widget = View.FirstLayout.Find(id)!;
            var config = widget.Config.Clone();
            ((IListDensity)config).Density = ItemDensity.Regular;
            Host.Land(null, [new Landing(id, Config: config)], UndoAction.Change);
            await ReadyAsync("the density changed").ConfigureAwait(true);
            var same = View.Layouts.Where(l => Math.Abs(Box(l, id).H - heights.GetValueOrDefault(l.Grid)) < 1e-9).Select(l => Grid(l.Grid)).ToList();
            Expect(same.Count == 0, $"the Regular density: tasks refitted on every layout ({string.Join(", ", View.Layouts.Select(l => $"{Grid(l.Grid)} {Cells(Box(l, id), l.Grid)}"))})" + Details(same, "not refitted"));
            Expect(View.Layouts.Select(l => l.Grid).SequenceEqual(layouts) && Host.HoldsPreviewForCheck(Shown(Small)), "the config change saved no layout: the 1366x768 display still shows a preview");
            Locked("the refit");

            var gone = Ids["iconC"];
            var before = Snap();
            Host.Select(gone);
            Expect(Small.Surface.EditKeyForCheck(new EditKeyAction(EditCommand.Delete)), "Delete pressed on the 1366x768 display");
            await ReadyAsync("a delete on the preview's display").ConfigureAwait(true);
            Expect(View.Layouts.Select(l => l.Grid).SequenceEqual(layouts) && View.Widgets.All(w => w.Id != gone) && Host.HoldsPreviewForCheck(Shown(Small)),
                "a delete on a display showing a preview saved no layout and took the widget off all");
            Locked("a delete on a display showing a preview");
            Host.Undo();
            await ReadyAsync("the delete undone").ConfigureAwait(true);
            NothingStored("a delete on the preview's display and its undo", before);
            Locked("the delete on the preview's display undone");
            Host.Select(null);
            Host.SetEditMode(false);
            await ReadyAsync("edit mode left").ConfigureAwait(true);
        }

        /// <summary>[S-19610] The desktop: drops, arrivals, sort, auto arrange, a fence made, moved, rolled, an icon in and out.</summary>
        private async Task DesktopAsync()
        {
            Say("the desktop (locked, on the 100 % display of 2560x1440)");
            var metrics = Wide.Surface.Metrics;
            var point = new Point(metrics.Origin.X + (metrics.Width * 0.917), metrics.Origin.Y + (metrics.Height * 0.793));
            var dropped = await ArriveAsync("an icon dropped at a point", "Drop", Wide, point).ConfigureAwait(true);
            if (dropped is not null)
            {
                var box = Box(Shown(Wide), dropped);
                var at = new Point((point.X - metrics.Origin.X) / metrics.Width, (point.Y - metrics.Origin.Y) / metrics.Height);
                Expect(box.X <= at.X + 1e-9 && at.X <= box.Right + 1e-9 && box.Y <= at.Y + 1e-9 && at.Y <= box.Bottom + 1e-9,
                    $"  it lands at the drop: its box {Cells(box, Shown(Wide).Grid)} holds the point ({at.X * Shown(Wide).Grid.Cols:0.#}, {at.Y * Shown(Wide).Grid.Rows:0.#} cells)");
            }

            var arrived = await ArriveAsync("an arrival without a point", "Arrive", null, null).ConfigureAwait(true);

            var before = Snap();
            await StepAsync("sort by name", () => Host.SortForCheck(Wide.Surface, DesktopSortBy.Name)).ConfigureAwait(true);
            StoredExactly("sort by name", before, [(ViewId, Wide.Surface.Surface.Grid)], [], others: true);

            // [S-19604] Auto arrange packs every layout the displays show: a preview it packs is saved by it.
            before = Snap();
            await StepAsync("auto arrange", Host.AutoArrangeDesktopIcons).ConfigureAwait(true);
            StoredExactly("auto arrange", before, [.. Displays.Select(d => (ViewId, d.Surface.Surface.Grid)).Distinct()], [], added: true, others: true);

            var fences = View.Widgets.Where(w => w.Config is IHoldsDesktopItems).Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
            await StepAsync("a fence made", () => Host.CreateFenceForCheck(Wide.Surface, new FracRect(0.703, 0.512, 0.131, 0.207))).ConfigureAwait(true);
            var fence = View.Widgets.FirstOrDefault(w => w.Config is IHoldsDesktopItems && !fences.Contains(w.Id))?.Id;
            Expect(fence is not null && View.Layouts.All(l => l.Find(fence) is not null), "  the fence is on every layout");
            if (fence is null)
            {
                return;
            }

            _names[fence] = "the new fence";
            await StepAsync("the fence moved", () => MoveAsync(Wide, fence, -36.4, 27.9, "the fence moved")).ConfigureAwait(true);
            await StepAsync("the fence rolled up", () => Host.RollUp(fence, rolledUp: true)).ConfigureAwait(true);
            await StepAsync("the fence let down", () => Host.RollUp(fence, rolledUp: false)).ConfigureAwait(true);

            if (arrived is { } icon)
            {
                var layout = Shown(Wide);
                var f = Box(layout, fence);
                var i = Box(layout, icon);
                var into = (((f.X + (f.W / 2)) - (i.X + (i.W / 2))) * metrics.Width, ((f.Y + (f.H * 0.6)) - (i.Y + (i.H / 2))) * metrics.Height);
                await StepAsync("an icon moved into the fence", () => MoveAsync(Wide, icon, into.Item1, into.Item2, "into the fence")).ConfigureAwait(true);
                Expect(Host.FenceIconsOf(Shown(Wide), fence).Contains(icon), "  the icon is the fence's");
                f = Box(Shown(Wide), fence);
                i = Box(Shown(Wide), icon);
                var outOf = ((f.Right - i.X) * metrics.Width) + 63.3;
                await StepAsync("the icon moved out of it", () => MoveAsync(Wide, icon, outOf, 0, "out of the fence")).ConfigureAwait(true);
                Expect(!Host.FenceIconsOf(Shown(Wide), fence).Contains(icon), "  the icon is free again");
            }

            await PicturesAsync("desktop", Wide, Fhd, Small).ConfigureAwait(true);
        }

        /// <summary>[S-5520] [S-5591] A desktop item read: dropped at <paramref name="point"/> on <paramref name="on"/>, or arrived by itself.</summary>
        private async Task<string?> ArriveAsync(string what, string tag, Display? on, Point? point)
        {
            var name = $"Layouts Check {tag}.lnk";
            var item = new DesktopItem(Path.Combine(DesktopDir, name), $"Layouts Check {tag}", DesktopItemKind.Shortcut);
            var before = View.Widgets.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
            var layouts = View.Layouts.Count;
            var snap = Snap();
            var onPreview = on is not null && Host.HoldsPreviewForCheck(Shown(on));
            if (on is not null && point is { } at)
            {
                Host.ExpectDeskDrop(on.Surface, at, [name]);
            }

            _items.Add(item);
            Host.ListDesktopForCheck([.. _items]);
            await ReadyAsync(what).ConfigureAwait(true);
            var added = View.Widgets.Where(w => !before.Contains(w.Id)).Select(w => w.Id).ToList();
            Expect(added.Count == 1 && View.Layouts.Count >= layouts && View.Layouts.All(l => l.Find(added[0]) is not null),
                $"{what}: {added.Count} icon(s), on every layout ({View.Layouts.Count})");
            // A drop on a display showing a preview saves it: the scenario says what it stored.
            if (!onPreview)
            {
                StoredExactly(what, snap, [], [], arrivals: true);
            }
            Locked(what);
            if (added.Count != 1)
            {
                return null;
            }

            _names[added[0]] = $"icon {tag}";
            return added[0];
        }

        /// <summary>A step that stores what it does by its own rules: the three assertions after it.</summary>
        private async Task StepAsync(string what, Action step)
        {
            step();
            await ReadyAsync(what).ConfigureAwait(true);
            Say($"  {what}");
            Locked(what);
        }

        private async Task StepAsync(string what, Func<Task> step)
        {
            await step().ConfigureAwait(true);
            Say($"  {what}");
            Locked(what);
        }

        /// <summary>[S-874] The drawing order: a widget brought to the front writes its display's layout alone.</summary>
        private async Task OrderAsync()
        {
            Say("drawing order");
            Host.SetEditMode(true);
            var id = Ids["clockA"];
            var before = Snap();
            var was = Order(Shown(Wide)).IndexOf(id);
            Host.Select(id);
            Host.ZOrderSelected(front: true);
            await ReadyAsync("brought to the front").ConfigureAwait(true);
            var order = Order(Shown(Wide));
            Expect(order[^1] == id, $"clockA brought to the front: {was} -> {order.IndexOf(id)} of {order.Count}");
            StoredExactly("the drawing order", before, [(ViewId, Wide.Surface.Surface.Grid)], [], others: true);
            Locked("the drawing order");
            Host.Select(null);
            Host.SetEditMode(false);
            await ReadyAsync("edit mode left").ConfigureAwait(true);
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The display changes
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>[S-19608] A display that changes its resolution and back: nothing stored, the old size shows the old layout exactly.</summary>
        private async Task ResolutionAsync()
        {
            Say("a display changes its resolution and back (the 125 % one: 1920x1080, 1600x900, 1920x1080)");
            var saved = Shown(Fhd);
            var boxes = Boxes(saved);
            var before = Snap();
            Fhd.Surface.UpdateMonitor(FhdMonitor(1600, 900));
            await SettleAsync("made 1600x900").ConfigureAwait(true);
            var then = Shown(Fhd);
            Expect(Host.HoldsPreviewForCheck(then) && then.Grid == Fhd.Surface.Surface.Grid, $"made 1600x900 it shows a preview of {Grid(then.Grid)}");
            NothingStored("made 1600x900", before);
            Locked("made 1600x900");
            await PicturesAsync("resolution", Fhd).ConfigureAwait(true);

            Fhd.Surface.UpdateMonitor(FhdMonitor());
            await SettleAsync("back at 1920x1080").ConfigureAwait(true);
            Expect(ReferenceEquals(Shown(Fhd), saved) && Same(Boxes(saved), boxes), "back at 1920x1080 it shows its layout exactly as stored");
            NothingStored("back at 1920x1080", before);
            Locked("back at 1920x1080");
        }

        /// <summary>[S-19608] A display that changes its scale (100 % to 125 %) and back: nothing stored, the old preview again.</summary>
        private async Task ScaleAsync()
        {
            Say("a display changes its scale and back (the 1366x768 one: 100 %, 125 %, 100 %)");
            var shown = Shown(Small);
            var boxes = Boxes(shown);
            var before = Snap();
            Small.SetScale(1.25);
            await SettleAsync("at 125 %").ConfigureAwait(true);
            var then = Shown(Small);
            Expect(Host.HoldsPreviewForCheck(then) && then.Grid == Small.Surface.Surface.Grid && then.Grid != shown.Grid,
                $"at 125 % it shows a preview of {Grid(then.Grid)} (was {Grid(shown.Grid)})");
            NothingStored("at 125 %", before);
            Locked("at 125 %");
            await PicturesAsync("scale", Small).ConfigureAwait(true);

            Small.SetScale(1.0);
            await SettleAsync("back at 100 %").ConfigureAwait(true);
            Expect(Shown(Small).Grid == shown.Grid && Same(Boxes(Shown(Small)), boxes), $"back at 100 % it shows the layout it showed ({Grid(shown.Grid)}), every box as it was");
            NothingStored("back at 100 %", before);
            Locked("back at 100 %");
        }

        /// <summary>[S-19608] A display goes away and comes back: nothing stored.</summary>
        private async Task GoneAsync()
        {
            Say("a display goes away and comes back (the 150 % one)");
            var before = Snap();
            var gone = Uhd;
            Desk.Remove(gone.Surface);
            Displays.Remove(gone);
            await SettleAsync("the 150 % display gone").ConfigureAwait(true);
            NothingStored("the 150 % display gone", before);
            Locked("the 150 % display gone");
            await AddAsync("uhd", UhdMonitor(), 1.5, hundred: false).ConfigureAwait(true);
            Expect(ReferenceEquals(Shown(Uhd), Shown(Wide)), "back, it shows the layout of its size again");
            NothingStored("the 150 % display back", before);
            Locked("the 150 % display back");
        }

        /// <summary>[S-19613] A ready-made view first shown later is bound then, to the display that first shows it.</summary>
        private async Task SeedLaterAsync()
        {
            Say("a ready-made view first shown later (on the 1366x768 display)");
            var before = Snap();
            Host.ShowView(SmallId, LaterId);
            await SettleAsync("the later view shown").ConfigureAwait(true);
            var later = Later;
            Expect(later.Layouts.Count == 1 && later.FirstLayout.Bound && later.FirstLayout.Grid == Small.Surface.Surface.Grid,
                $"bound then, to that display's grid {Grid(Small.Surface.Surface.Grid)}: {later.Layouts.Count} layout(s), {Grid(later.FirstLayout.Grid)}");
            StoredExactly("the later view's first show", before, [(LaterId, Small.Surface.Surface.Grid)], [], others: true, bound: true);
            Locked("the later view bound");
            await PicturesAsync("seed-later", Small).ConfigureAwait(true);
            before = Snap();
            Host.ShowView(SmallId, ViewId);
            await SettleAsync("the view back").ConfigureAwait(true);
            Expect(before.Views == Snap().Views, "showing the view again stored nothing in the views");
            Expect(later.Layouts.Count == 1 && later.FirstLayout.Grid == Small.Surface.Surface.Grid, "the later view stays bound once");
            Locked("the view back on the 1366x768 display");
        }

        /// <summary>[S-19604] [S-19610] A drop at a point on a display showing a preview: stored exactly that layout, the icon at the drop.</summary>
        private async Task DropOnPreviewAsync()
        {
            Say("a drop at a point on a display showing a preview (the 1366x768 one at 125 %: Auto arrange saved its 100 % layout)");
            Small.SetScale(1.25);
            await SettleAsync("at 125 %").ConfigureAwait(true);
            var preview = Shown(Small);
            Expect(Host.HoldsPreviewForCheck(preview), "the 1366x768 display shows a preview");
            var boxes = Boxes(preview);
            var before = Snap();
            var metrics = Small.Surface.Metrics;
            var point = new Point(metrics.Origin.X + (metrics.Width * 0.123), metrics.Origin.Y + (metrics.Height * 0.781));
            var icon = await ArriveAsync("an icon dropped at a point on the preview", "Preview Drop", Small, point).ConfigureAwait(true);
            var saved = View.Layouts.FirstOrDefault(l => l.Grid == Small.Surface.Surface.Grid);
            Expect(saved is not null && ReferenceEquals(Shown(Small), saved), $"the drop saved the 1366x768 display's layout ({View.Layouts.Count} layouts)");
            if (saved is not null && icon is not null)
            {
                var now = Boxes(saved);
                var off = boxes.Where(pair => !now.TryGetValue(pair.Key, out var box) || box != pair.Value).Select(pair => pair.Key).ToList();
                Expect(off.Count == 0 && now.Count == boxes.Count + 1, "stored exactly the preview plus the icon" + Details(off.ConvertAll(Name), "moved"));
                var box = now[icon];
                var at = ((point.X - metrics.Origin.X) / metrics.Width, (point.Y - metrics.Origin.Y) / metrics.Height);
                Expect(box.X <= at.Item1 + 1e-9 && at.Item1 <= box.Right + 1e-9 && box.Y <= at.Item2 + 1e-9 && at.Item2 <= box.Bottom + 1e-9,
                    $"  the icon at the drop: its box {Cells(box, saved.Grid)} holds the point ({at.Item1 * saved.Grid.Cols:0.#}, {at.Item2 * saved.Grid.Rows:0.#} cells)");
                StoredExactly("the drop on the preview", before, [(ViewId, Small.Surface.Surface.Grid)], [icon], added: true, arrivals: true);
            }

            Locked("the drop on the preview");
            await PicturesAsync("drop-on-preview", Small).ConfigureAwait(true);
            Small.SetScale(1.0);
            await SettleAsync("back at 100 %").ConfigureAwait(true);
            Locked("back at 100 %");
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The three assertions
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// [S-19620] [S-19622] [S-19602] The three assertions after a step: painted on the grid lines' pixels, stored as
        /// whole cells and read back the same, no preview stored.
        /// </summary>
        private void Locked(string step)
        {
            Painted(step);
            Stored(step);
            Previews(step);
        }

        /// <summary>[S-19622] Every card on every stand-in at the pixels of its box's lines in the layout that display shows.</summary>
        private void Painted(string step)
        {
            var off = new List<string>();
            var counts = new List<string>();
            foreach (var display in Displays)
            {
                var surface = display.Surface;
                var wanted = display.Scale;
                if (Math.Abs(surface.BandScale - wanted) > 1e-9)
                {
                    off.Add($"{display.Name} renders at {surface.BandScale:0.##}, not {wanted:0.##}");
                }

                var layout = Shown(display);
                var metrics = surface.Metrics;
                if (GridGeometry.GridDims(metrics) != layout.Grid)
                {
                    off.Add($"{display.Name}: the display's grid {Grid(GridGeometry.GridDims(metrics))} shows a layout of {Grid(layout.Grid)}");
                }

                var hidden = Host.FenceHidden(layout, metrics);
                var n = 0;
                foreach (var widget in layout.Widgets)
                {
                    if (surface.CardFor(widget.Id) is not { } card)
                    {
                        if (!hidden.Contains(widget.Id))
                        {
                            off.Add($"{display.Name}: {Name(widget.Id)} has no card");
                        }

                        continue;
                    }

                    if (card.Visibility != Visibility.Visible)
                    {
                        continue;
                    }

                    n++;
                    var painted = Painted(card);
                    var expected = Expected(display, widget, layout);
                    if (!Near(painted, expected))
                    {
                        off.Add($"{display.Name}: {Name(widget.Id)} painted at {Dips(painted)}, its lines' pixels {Dips(expected)} ({Cells(FenceCells.Standing(widget, layout.Grid), layout.Grid)} of {Grid(layout.Grid)})");
                    }
                }

                counts.Add($"{display.Name} {n}");
            }

            Expect(off.Count == 0, $"{step}: painted on the grid lines' pixels ({string.Join(", ", counts)} cards)" + Details(off));
        }

        /// <summary>[S-19620] Every box of every layout of every view whole cells; invariants clean; written and read back the same; a clean log.</summary>
        private void Stored(string step)
        {
            var off = new List<string>();
            foreach (var view in Host.State.Views)
            {
                foreach (var layout in view.Layouts)
                {
                    foreach (var widget in layout.Widgets)
                    {
                        if (!LayoutGrids.Cells(widget.Rect, layout.Grid).Whole)
                        {
                            var w = layout.Grid.Cols * GridGeometry.CellDip;
                            var h = layout.Grid.Rows * GridGeometry.CellDip;
                            off.Add($"view '{view.Name}' {Grid(layout.Grid)}: {Name(widget.Id)} at {widget.Rect.X * w:0.###},{widget.Rect.Y * h:0.###} {widget.Rect.W * w:0.###}x{widget.Rect.H * h:0.###} DIPs, not whole cells");
                        }
                    }
                }

                off.AddRange(view.CheckInvariants().Select(p => $"view '{view.Name}': {p}"));
            }

            var json = Json();
            var read = StateDocument.Parse(json);
            if (read.State is not { } state)
            {
                off.Add($"the written state does not read: {read.Problem}");
            }
            else
            {
                off.AddRange(read.Repairs.Select(r => $"read repaired: {r}"));
                if (JsonSerializer.Serialize(state, StateJson.AppState) != json)
                {
                    off.Add("the state read back is not the state written");
                }
            }

            off.AddRange(_logged.Select(l => $"logged: {l}"));
            _logged.Clear();
            Expect(off.Count == 0, $"{step}: stored as whole cells, read back the same" + Details(off));
        }

        /// <summary>[S-19602] No preview in the state, nor in the written file.</summary>
        private void Previews(string step)
        {
            var off = new List<string>();
            foreach (var view in Host.State.Views)
            {
                off.AddRange(view.Layouts.Where(Host.HoldsPreviewForCheck).Select(l => $"view '{view.Name}' holds the preview {Grid(l.Grid)}"));
            }

            var file = JsonNode.Parse(Json())!["views"]!.AsArray();
            foreach (var display in Displays)
            {
                var view = Host.State.ViewForMonitor(display.Surface.Monitor.Id);
                var shown = Shown(display);
                if (!Host.HoldsPreviewForCheck(shown))
                {
                    continue;
                }

                var written = file.FirstOrDefault(v => (string?)v?["id"] == view.Id)?["layouts"]?.AsArray() ?? new JsonArray();
                if (written.Any(l => (int?)l?["grid"]?["columns"] == shown.Grid.Cols && (int?)l?["grid"]?["rows"] == shown.Grid.Rows))
                {
                    off.Add($"the file holds {display.Name}'s preview {Grid(shown.Grid)} of view '{view.Name}'");
                }

                if (view.Layouts.Contains(shown))
                {
                    off.Add($"view '{view.Name}' holds {display.Name}'s preview");
                }
            }

            Expect(off.Count == 0, $"{step}: no preview stored" + Details(off));
            Overlaps(step);
        }

        /// <summary>[S-19603] No two cards of a preview a display shows overlap that did not in its source (<see cref="LayoutPreviews.Source"/>).</summary>
        private void Overlaps(string step)
        {
            var off = new List<string>();
            var seen = new HashSet<ViewLayout>(ReferenceEqualityComparer.Instance);
            foreach (var display in Displays)
            {
                var shown = Shown(display);
                if (!Host.HoldsPreviewForCheck(shown) || !seen.Add(shown))
                {
                    continue;
                }

                var source = LayoutPreviews.Source(shown.View, shown.Grid);
                off.AddRange(NewOverlaps(shown, source, $"{display.Name}'s preview {Grid(shown.Grid)} of {Grid(source.Grid)}"));
            }

            if (seen.Count > 0)
            {
                Expect(off.Count == 0, $"{step}: no new overlap in the {seen.Count} preview(s) shown" + Details(off));
            }
        }

        /// <summary>
        /// [S-19603] The card pairs of <paramref name="laid"/> that overlap where they did not in <paramref name="source"/>, the
        /// layout the fit made it from (each card in the box it stands in, <see cref="FenceCells.Standing"/>): a preview and a
        /// remade layout are the same fit, so both are held to it.
        /// </summary>
        private List<string> NewOverlaps(ViewLayout laid, ViewLayout source, string what)
        {
            var off = new List<string>();
            var cards = laid.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
            for (var i = 0; i < cards.Count; i++)
            {
                for (var j = i + 1; j < cards.Count; j++)
                {
                    if (source.Find(cards[i].Id) is not { } a || source.Find(cards[j].Id) is not { } b)
                    {
                        continue;
                    }

                    var (now1, now2) = (FenceCells.Standing(cards[i], laid.Grid), FenceCells.Standing(cards[j], laid.Grid));
                    var (was1, was2) = (FenceCells.Standing(a, source.Grid), FenceCells.Standing(b, source.Grid));
                    if (Lattice.Overlaps(now1, now2) && !Lattice.Overlaps(was1, was2))
                    {
                        off.Add($"{what}: {Name(cards[i].Id)} {Cells(now1, laid.Grid)} and {Name(cards[j].Id)} {Cells(now2, laid.Grid)} overlap (apart in the source: {Cells(was1, source.Grid)}, {Cells(was2, source.Grid)})");
                    }
                }
            }

            return off;
        }

        // ---------------------------------------------------------------------------------------------------------------
        // "Nothing stored" and "stored exactly this"
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>The state as written, and each view's layouts by grid (bound, the drawing order, the boxes in cells).</summary>
        private sealed record Snapshot(string State, string Views, Dictionary<(string View, GridSpace Grid), (bool Bound, string Order, Dictionary<string, CellBox> Boxes)> Layouts);

        private Snapshot Snap()
        {
            var json = Json();
            var layouts = new Dictionary<(string, GridSpace), (bool, string, Dictionary<string, CellBox>)>();
            foreach (var view in Host.State.Views)
            {
                foreach (var layout in view.Layouts)
                {
                    layouts[(view.Id, layout.Grid)] = (layout.Bound, string.Join(",", Order(layout)), layout.Widgets.ToDictionary(w => w.Id, w => LayoutGrids.Cells(w.Rect, layout.Grid).Box, StringComparer.Ordinal));
                }
            }

            return new(json, JsonNode.Parse(json)!["views"]!.ToJsonString(), layouts);
        }

        /// <summary>[S-19608] Nothing stored: the written state byte for byte what it was.</summary>
        private void NothingStored(string what, Snapshot before)
        {
            var now = Snap();
            Expect(now.State == before.State, $"{what}: nothing stored (the written state byte for byte what it was)" + Details(Diff(before, now)));
        }

        /// <summary>
        /// Stored exactly this: only the layouts <paramref name="changed"/> differ (added where <paramref name="added"/>), and in
        /// them only the boxes of <paramref name="widgets"/> (any box and the order with <paramref name="others"/>; with
        /// <paramref name="bound"/> a view's design gives way to its bound layout); <paramref name="arrivals"/>: a desktop item
        /// read, whose new icon every other layout of every view showing all icons gains (a box where there was none).
        /// </summary>
        private void StoredExactly(string what, Snapshot before, IReadOnlyList<(string View, GridSpace Grid)> changed, IReadOnlyList<string> widgets, bool added = false, bool others = false, bool bound = false, bool arrivals = false)
        {
            var now = Snap();
            var off = new List<string>();
            foreach (var key in before.Layouts.Keys.Union(now.Layouts.Keys))
            {
                var mine = changed.Contains(key);
                var had = before.Layouts.TryGetValue(key, out var was);
                var has = now.Layouts.TryGetValue(key, out var be);
                if (!had || !has)
                {
                    if (!(mine && added && has) && !(mine && bound) && !(bound && !has && changed.Any(c => c.View == key.View)))
                    {
                        off.Add($"layout {Grid(key.Grid)} of '{key.View}' {(has ? "added" : "removed")}");
                    }

                    continue;
                }

                foreach (var id in was.Boxes.Keys.Union(be.Boxes.Keys))
                {
                    var a = was.Boxes.TryGetValue(id, out var x) ? x : (CellBox?)null;
                    var b = be.Boxes.TryGetValue(id, out var y) ? y : (CellBox?)null;
                    if (a == b || (arrivals && a is null) || (mine && (others || widgets.Contains(id))))
                    {
                        continue;
                    }

                    off.Add($"{Grid(key.Grid)}: {Name(id)} {Show(a)} -> {Show(b)}");
                }

                if (was.Order != be.Order && !(mine && others) && !(arrivals && be.Order.StartsWith(was.Order, StringComparison.Ordinal)))
                {
                    off.Add($"{Grid(key.Grid)}: the drawing order");
                }

                if (was.Bound != be.Bound && !(mine && bound))
                {
                    off.Add($"{Grid(key.Grid)}: bound {was.Bound} -> {be.Bound}");
                }
            }

            var desc = string.Join(", ", changed.Select(c => $"'{Host.State.FindView(c.View)?.Name}' {Grid(c.Grid)}"));
            Expect(off.Count == 0, $"{what}: stored exactly {desc}{(widgets.Count > 0 ? $" ({string.Join(", ", widgets.Select(Name))})" : string.Empty)}, nothing else" + Details(off));
        }

        private static string Show(CellBox? box) => box is { } b ? $"{b.X},{b.Y} {b.W}x{b.H}" : "none";

        private List<string> Diff(Snapshot before, Snapshot now)
        {
            var lines = new List<string>();
            foreach (var key in before.Layouts.Keys.Union(now.Layouts.Keys))
            {
                if (!before.Layouts.TryGetValue(key, out var was) || !now.Layouts.TryGetValue(key, out var be))
                {
                    lines.Add($"layout {Grid(key.Grid)} of '{Host.State.FindView(key.View)?.Name}' {(before.Layouts.ContainsKey(key) ? "removed" : "added")}");
                    continue;
                }

                foreach (var id in was.Boxes.Keys.Union(be.Boxes.Keys))
                {
                    var a = was.Boxes.TryGetValue(id, out var x) ? x : (CellBox?)null;
                    var b = be.Boxes.TryGetValue(id, out var y) ? y : (CellBox?)null;
                    if (a != b)
                    {
                        lines.Add($"{Grid(key.Grid)}: {Name(id)} {Show(a)} -> {Show(b)}");
                    }
                }
            }

            if (lines.Count == 0 && before.State != now.State)
            {
                lines.Add(before.Views == now.Views ? "outside the views" : "in the views, not their boxes");
            }

            return lines;
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The stand-ins and the host's steps
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>A stand-in added and shown, at <paramref name="scale"/>: its window at 100 % or at the PC's own, else laid out at it.</summary>
        private async Task AddAsync(string name, MonitorTarget monitor, double scale, bool hundred)
        {
            var surface = hundred ? Desk.AddAtHundred(monitor) : Desk.Add(monitor);
            Desk.Show(surface);
            await Desk.ReadyAsync($"the {name} display", surface, looks: false).ConfigureAwait(true);
            var own = surface.BandScale;
            if (Math.Abs(own - scale) > 1e-9)
            {
                surface.SetScaleForCheck(scale);
            }

            Displays.Add(new Display(name, surface, scale));
            await SettleAsync($"the {name} display shown").ConfigureAwait(true);
            var metrics = surface.Metrics;
            Say($"  {name}: {monitor.Bounds.Width}x{monitor.Bounds.Height} at {scale * 100:0} % ({metrics.Display.Width:0.##}x{metrics.Display.Height:0.##} DIPs, a grid of {Grid(surface.Surface.Grid)}), "
                + (Math.Abs(own - scale) > 1e-9 ? $"its window at {own * 100:0} %, laid out at {scale * 100:0} %" : "its window at that scale"));
        }

        /// <summary>The host settled as after a display pass, then every surface at rest.</summary>
        private async Task SettleAsync(string what)
        {
            await Desk.ReadyAsync(what, looks: false).ConfigureAwait(true);
            Host.SettleSurfaces();
            await Desk.ReadyAsync($"{what}, settled", looks: false).ConfigureAwait(true);
        }

        private Task ReadyAsync(string what) => Desk.ReadyAsync(what, looks: false);

        /// <summary>[S-1584] A drag of <paramref name="id"/>'s card by (<paramref name="dx"/>, <paramref name="dy"/>) DIPs on <paramref name="on"/>, let go.</summary>
        private async Task MoveAsync(Display on, string id, double dx, double dy, string what)
        {
            var surface = on.Surface;
            if (surface.CardFor(id) is not { } card)
            {
                Expect(false, $"{what}: {Name(id)} has no card on {on.Name}");
                return;
            }

            var metrics = surface.Metrics;
            surface.BeginMove(card);
            surface.PreviewMove(card, dx / metrics.Width, dy / metrics.Height);
            surface.FlushMove();
            surface.CommitMove(card);
            await ReadyAsync(what).ConfigureAwait(true);
        }

        private async Task PicturesAsync(string scenario, params Display[] displays)
        {
            foreach (var display in displays)
            {
                await Desk.ReadyAsync($"{scenario}: {display.Name}", display.Surface).ConfigureAwait(true);
                await DisplaysCheck.Picture(display.Surface, Path.Combine(_outDir, $"layouts-{scenario}-{display.Name}.png")).ConfigureAwait(true);
            }
        }

        // ---------------------------------------------------------------------------------------------------------------
        // Small helpers
        // ---------------------------------------------------------------------------------------------------------------

        private ViewLayout Shown(Display display) => Host.ShownLayout(Host.State.ViewForMonitor(display.Surface.Monitor.Id), display.Surface.Surface);

        private static FracRect Box(ViewLayout layout, string id) => layout.Find(id)?.Rect ?? default;

        private static Dictionary<string, FracRect> Boxes(ViewLayout layout) => layout.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);

        private static bool Same(Dictionary<string, FracRect> a, Dictionary<string, FracRect> b)
            => a.Count == b.Count && a.All(pair => b.TryGetValue(pair.Key, out var other) && other == pair.Value);

        private static List<string> Order(ViewLayout layout) => [.. layout.Widgets.Select(w => w.Id)];

        private string Json() => JsonSerializer.Serialize(Host.State, StateJson.AppState);

        /// <summary>A card's painted box, the surface's DIPs.</summary>
        private static DipRect Painted(WidgetCard card) => new(Canvas.GetLeft(card), Canvas.GetTop(card), card.Width, card.Height);

        private DipRect Painted(Display display, string id) => display.Surface.CardFor(id) is { } card ? Painted(card) : default;

        private DipRect Expected(Display display, string id) => Shown(display).Find(id) is { } widget ? Expected(display, widget, Shown(display)) : default;

        /// <summary>[S-19622] Where <paramref name="widget"/>'s box (as it stands, [S-13012]) is painted: each edge its line's pixel.</summary>
        private static DipRect Expected(Display display, WidgetInstance widget, ViewLayout layout)
        {
            var metrics = display.Surface.Metrics;
            var scale = display.Surface.BandScale;
            var (cells, _) = LayoutGrids.Cells(FenceCells.Standing(widget, layout.Grid), layout.Grid);
            var left = GridGeometry.LinePixel(cells.X, true, metrics, scale);
            var top = GridGeometry.LinePixel(cells.Y, false, metrics, scale);
            var right = GridGeometry.LinePixel(cells.X + cells.W, true, metrics, scale);
            var bottom = GridGeometry.LinePixel(cells.Y + cells.H, false, metrics, scale);
            return new DipRect(metrics.Origin.X + left, metrics.Origin.Y + top, right - left, bottom - top);
        }

        /// <summary>
        /// The same pixels: within a thousandth of a DIP (a card's width and height are XAML's single-precision floats; a
        /// device pixel is at least 0.4 DIP at any scale up to 250 %).
        /// </summary>
        private static bool Near(DipRect a, DipRect b)
            => Math.Abs(a.X - b.X) < 1e-3 && Math.Abs(a.Y - b.Y) < 1e-3 && Math.Abs(a.Width - b.Width) < 1e-3 && Math.Abs(a.Height - b.Height) < 1e-3;

        private static string Dips(DipRect r) => $"{r.X:0.###},{r.Y:0.###} {r.Width:0.###}x{r.Height:0.###}";

        /// <summary>[S-6608] In reach on its layout's screen: at least the visible minimum (or all of it, when smaller) on each axis.</summary>
        private static bool InReach(FracRect box, ViewLayout layout)
        {
            var w = layout.Grid.Cols * GridGeometry.CellDip;
            var h = layout.Grid.Rows * GridGeometry.CellDip;
            var across = (Math.Min(box.Right, 1) - Math.Max(box.X, 0)) * w;
            var down = (Math.Min(box.Bottom, 1) - Math.Max(box.Y, 0)) * h;
            return across >= Math.Min(GridGeometry.MinVisibleDip, box.W * w) - 1e-6 && down >= Math.Min(GridGeometry.MinVisibleDip, box.H * h) - 1e-6;
        }

        private string Name(string id) => _names.TryGetValue(id, out var name) ? name : View.FirstLayout.Find(id)?.Kind.ToString() ?? id;

        private string Names(IEnumerable<string> ids) => string.Join(", ", ids.Select(Name));

        private static string Grid(GridSpace grid) => $"{grid.Cols}x{grid.Rows}";

        private static string Cells(FracRect box, GridSpace grid)
            => $"{box.X * grid.Cols:0.###},{box.Y * grid.Rows:0.###} {box.W * grid.Cols:0.###}x{box.H * grid.Rows:0.###}";

        private string Cells(FracRect box) => Cells(box, View.FirstLayout.Grid);

        private static string Details(List<string> off, string label = "")
            => off.Count == 0 ? string.Empty : $": {(label.Length > 0 ? label + " " : string.Empty)}{string.Join("; ", off.Take(6))}{(off.Count > 6 ? $"; and {off.Count - 6} more" : string.Empty)}";

        private void Say(string line) => _report.Say(line);

        private void Expect(bool ok, string what) => _report.Expect(ok, what);
    }
}
#endif
