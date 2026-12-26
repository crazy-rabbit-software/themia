#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23580]..[S-23592] Debug only: <c>Themia.exe --check editmode &lt;outDir&gt;</c>. A real host and surface off-screen: edit mode
/// entered and left, drawn at steps of its change; a widget, two widgets moved, one resized, two resized, one being placed,
/// each with what stays on the screen; and the clicks that open and close a widget's settings. A PNG each and
/// <c>editmode.txt</c> (PASS or FAIL).
/// </summary>
internal static partial class EditModeCheck
{
    private const string Scope = "editmode-check";
    private const string DisplayId = "editmode-check";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "editmode",
        "<outDir> [--theme light|dark] [--still]",
        """
        edit mode through a real host and surface: coming and going at steps of its change, what a move, a resize and a placement
        leave on the screen, and the clicks that open and close a widget's settings, PASS or FAIL [S-23580] [S-23590];
        --still: the same with the animations off [S-24264]
        """,
        run => RunAsync(run.PathArg(0), run.Option("--theme") is "light", run.Has("--still")));

    private static async Task<int> RunAsync(string outDir, bool light, bool still)
    {
        Directory.CreateDirectory(outDir);
        var tag = (light ? "light" : "dark") + (still ? "-still" : string.Empty);
        var report = new CheckReport(Scope, Path.Combine(outDir, $"editmode-{tag}.txt"));
        Log.AddSink(static record =>
        {
            if (record.Level >= LogLevel.Warn)
            {
                Console.WriteLine(LogFormat.Record(record));
            }
        });

        StandInDesktop? desk = null;
        try
        {
            var state = AppState.CreateDefault();
            var view = state.Views[0];
            view.RemoveAll(_ => true);
            state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
            state.Design.Animations = !still;
            DesignApplier.Apply(state.Design);
            state.ShowViewOn(DisplayId, view.Id);

            desk = StandInDesktop.Create(Scope, state);
            var stand = desk;
            var host = desk.Host;
            var surface = desk.Add(StandInDesktop.Display(DisplayId, StandInDesktop.OffScreen(1920, 1080)));
            state.ShowViewOn(DisplayId + "-2", state.Views[1].Id);
            var other = desk.Add(StandInDesktop.Display(DisplayId + "-2", StandInDesktop.OffScreen(1920, 1080, left: -2000)));
            desk.UseCheckButton(static () => false);
            desk.Show(other);
            desk.Show(surface);
            await stand.ReadyAsync("the surface").ConfigureAwait(true);

            WidgetInstance Clock(double x, double y) => WidgetInstance.Create(new WidgetId("clock"), new FracRect(x, y, 0.14, 0.16));
            var (a, b, c) = (Clock(0.12, 0.3), Clock(0.42, 0.3), Clock(0.72, 0.55));
            host.Mutate(s => { foreach (var it in new[] { a, b, c }) { ScratchViews.Place(s.Views[0], it); } }, undo: null);
            await stand.ReadyAsync("the widgets").ConfigureAwait(true);
            WidgetCard Card(WidgetInstance it) => surface.CardFor(it.Id) ?? throw new InvalidOperationException("a widget has no card");

            var root = (Panel)surface.DebugRoot;
            root.Background = Wall(light);
            async Task Shot(string name) => await RenderHarness.SaveAsync(root, Path.Combine(outDir, $"{name}-{tag}.png"), Scope).ConfigureAwait(true);
            async Task Rest(string name)
            {
                await stand.ReadyAsync(name).ConfigureAwait(true);
                await Shot(name).ConfigureAwait(true);
            }

            async Task Steps(string name)
            {
                if (!SystemMotion.AnimationsEnabled)
                {
                    report.Expect(!surface.ChromeForCheck.Runs, $"[S-24264] {name}: the animations are off: at once");
                    return;
                }

                report.Expect(surface.ChromeForCheck.Runs, $"{name}: on its way");
                foreach (var ms in new[] { 0, 40, 80, 130 })
                {
                    surface.ChromeAtForCheck(ms);
                    await Shot($"{name}-{ms:000}").ConfigureAwait(true);
                }

                surface.FinishChromeForCheck();
            }

            EditChromeLook Look() => surface.ChromeForCheck.Look;
            var held = EditChrome.Wanted(editing: true, holds: true);

            // Coming, a click on its way, and what stands.
            host.SetEditMode(true);
            await Steps("enter").ConfigureAwait(true);
            await Rest("edit").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole, "edit mode stands whole");

            // The clicks.
            surface.ClickForCheck(Card(a));
            report.Expect(host.Selection.Ids.Contains(a.Id) && !surface.SelectionPageOpen, "the first click selects and opens nothing");
            await Rest("selected").ConfigureAwait(true);
            surface.ClickForCheck(Card(a));
            report.Expect(surface.SelectionPageOpen, "a click on it again opens its settings");
            var flips = new List<bool>();
            for (var click = 0; click < 5; click++)
            {
                surface.ClickForCheck(Card(a));
                flips.Add(surface.SelectionPageOpen);
            }

            report.Expect(flips.SequenceEqual([false, true, false, true, false]) && host.Selection.Ids.Contains(a.Id), $"[S-23753] five more clicks at once, each closes or opens them (open: {string.Join(", ", flips)})");
            surface.ClickForCheck(Card(a), dx: 4, dy: 3);
            report.Expect(surface.SelectionPageOpen, "[S-23754] a click with an unsteady hand opens them");
            surface.ClickForCheck(Card(a), handle: ResizeHandle.Right);
            report.Expect(!surface.SelectionPageOpen, "[S-23754] a click on its edge closes them");
            var before = Card(a).LiveRect;
            surface.ClickForCheck(Card(a), dy: 20);
            report.Expect(!surface.SelectionPageOpen && Card(a).LiveRect != before, "a move opens nothing");
            surface.ClickForCheck(Card(a));
            report.Expect(surface.SelectionPageOpen, "and the click after it does");
            await Rest("settings").ConfigureAwait(true);
            surface.ClickForCheck(Card(b));
            report.Expect(host.Selection.Ids.Contains(b.Id) && !surface.SelectionPageOpen, "a click on another widget selects it and closes them");
            surface.ClickForCheck(Card(b));
            report.Expect(surface.SelectionPageOpen, "and again opens that one's");

            // [S-24182] The right button, on a clock and on a fence.
            var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.42, 0.62, 0.2, 0.2));
            host.Mutate(s => ScratchViews.Place(s.Views[0], fence), undo: null);
            await stand.ReadyAsync("the fence").ConfigureAwait(true);
            foreach (var (what, it) in new[] { ("a widget", a), ("a fence", fence) })
            {
                var menus = 0;
                bool Clicked()
                {
                    menus = 0;
                    ItemMenu.Reader = _ => menus++;
                    try
                    {
                        return surface.RightClickForCheck(Card(it));
                    }
                    finally
                    {
                        ItemMenu.Reader = null;
                    }
                }

                host.Select(null);
                report.Expect(Clicked() && menus == 1 && host.Selection.Ids.SequenceEqual([it.Id]), $"[S-24182] a right-click on {what} selects it and opens its menu");
                report.Expect(Clicked() && menus == 1 && host.Selection.Ids.SequenceEqual([it.Id]), $"[S-24182] a right-click on {what} selected keeps it so and opens its menu");
                host.SelectMany(host.State.Views[0].Id, [b.Id, it.Id]);
                report.Expect(Clicked() && menus == 1 && host.Selection.Count == 2, $"[S-24182] a right-click on {what} selected with another keeps both and opens the menu");
            }

            // [S-24183] The Appearance page, and the Appearance tab of a widget's settings.
            var bare = EditChrome.Wanted(editing: true, holds: false, judgesLook: true);
            host.SelectMany(host.State.Views[0].Id, [a.Id, b.Id]);
            surface.OpenPage(Core.Settings.SettingsPageId.Appearance, []);
            await Rest("appearance").ConfigureAwait(true);
            report.Expect(Look() == bare && other.ChromeForCheck.Look == bare, "[S-24183] the Appearance page: no grid, no lines, no marks, on either display");
            surface.PressEmptyForCheck(new Point(20, root.ActualHeight * 0.7));
            await stand.ReadyAsync("the page closed").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole && other.ChromeForCheck.Look == EditChromeLook.Whole, "[S-24183] closed: everything is back");
            host.Select(fence.Id);
            surface.ClickForCheck(Card(fence));
            await stand.ReadyAsync("the fence's settings").ConfigureAwait(true);
            report.Expect(surface.SelectionPageOpen && Look() == EditChromeLook.Whole, "[S-24183] a widget's settings on their first tab: all of it");
            surface.OpenPageViewForCheck!.DebugTab("appearance");
            await Rest("appearance-tab").ConfigureAwait(true);
            report.Expect(Look() == bare, "[S-24183] on their Appearance tab: none of it");
            surface.BeginMove(Card(fence));
            surface.PreviewMove(Card(fence), 0.02, 0);
            await Rest("appearance-moving").ConfigureAwait(true);
            report.Expect(Look() == held && Card(fence).MarksStrengthForCheck >= 1, "[S-24183] moved meanwhile, it shows what a move shows");
            surface.CancelMove(Card(fence));
            surface.PressEnded(Card(fence));
            await stand.ReadyAsync("given up with the tab open").ConfigureAwait(true);
            report.Expect(Look() == bare && surface.SelectionPageOpen, "[S-24183] and none of it after");
            surface.OpenPageViewForCheck!.DebugTab("style");
            await stand.ReadyAsync("another tab").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole, "[S-24183] another tab: everything is back");
            surface.ClickForCheck(Card(fence));
            host.Mutate(s => s.Views[0].RemoveAll(w => w.Id == fence.Id), undo: null);
            host.Select(b.Id);
            await stand.ReadyAsync("the fence gone").ConfigureAwait(true);
            surface.ClickForCheck(Card(b));

            // [S-23751] The galleries close on a press outside them, which does what it does elsewhere.
            var outside = new Point(root.ActualWidth * 0.02, root.ActualHeight * 0.7);
            foreach (var (name, open) in new (string, Action)[]
            {
                ("the widget gallery", surface.OpenWidgetGallery),
                ("the icon gallery", () => surface.OpenIconGallery()),
            })
            {
                async Task Opened()
                {
                    open();
                    await stand.ReadyAsync(name).ConfigureAwait(true);
                }

                await Opened().ConfigureAwait(true);
                surface.PressGalleryForCheck();
                report.Expect(surface.DebugGallery is not null, $"{name}: a press on it leaves it open");
                surface.PressEmptyForCheck(outside);
                report.Expect(surface.DebugGallery is null, $"{name}: a click on empty desktop closes it");
                await Opened().ConfigureAwait(true);
                host.Select(null);
                surface.ClickForCheck(Card(a));
                report.Expect(surface.DebugGallery is null && !surface.SelectionPageOpen && host.Selection.Ids.Contains(a.Id), $"{name}: a click on a widget selects it and closes it");
                await Opened().ConfigureAwait(true);
                surface.ClickForCheck(Card(a));
                report.Expect(surface.DebugGallery is null && surface.SelectionPageOpen, $"{name}: a click on the selected widget opens its settings in its place");
                await Opened().ConfigureAwait(true);
                other.PressEmptyForCheck(outside);
                report.Expect(surface.DebugGallery is null, $"{name}: a click on the other display closes it");
            }

            // [S-23752] What is dragged to Add icon, or lassoed for it, leaves it open.
            surface.OpenIconGallery();
            await stand.ReadyAsync("Add icon").ConfigureAwait(true);
            surface.PressEmptyForCheck(outside, dx: 60);
            report.Expect(surface.DebugGallery is not null, "Add icon: a lasso leaves it open");
            surface.ClickForCheck(Card(c), dy: 40);
            report.Expect(surface.DebugGallery is not null, "Add icon: a drag on the desktop leaves it open");
            surface.PressEmptyForCheck(outside);
            host.Select(b.Id);
            surface.ClickForCheck(Card(b));
            await stand.ReadyAsync("the galleries closed").ConfigureAwait(true);

            // Moved with its settings open.
            surface.BeginMove(Card(b));
            surface.PreviewMove(Card(b), 0, 0.15);
            await Steps("move").ConfigureAwait(true);
            await Rest("moving").ConfigureAwait(true);
            report.Expect(Look() == held, "a move leaves the centre lines and its own marks");
            surface.PreviewMove(Card(b), Card(a).LiveRect.X - Card(b).LiveRect.X, Card(a).LiveRect.Y - Card(b).LiveRect.Y);
            await Rest("moving-near").ConfigureAwait(true);
            report.Expect(Card(a).MarksStrengthForCheck > 0.9, "a widget the moved one comes near shows its corners [S-23588]");
            surface.PreviewMove(Card(b), 0, 0.15);
            surface.CommitMove(Card(b));
            surface.PressEnded(Card(b));
            await Steps("dropped").ConfigureAwait(true);
            await Rest("moved").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole && surface.SelectionPageOpen, "dropped: everything is back, its settings still open");

            // Given up.
            surface.BeginMove(Card(b));
            surface.PreviewMove(Card(b), 0.1, 0);
            surface.CancelMove(Card(b));
            surface.PressEnded(Card(b));
            await stand.ReadyAsync("given up").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole, "given up: everything is back");

            // One resized.
            surface.HoldGripForCheck(Card(b), ResizeHandle.BottomRight, 90, 60);
            await Rest("resizing").ConfigureAwait(true);
            report.Expect(Look() == held, "a resize leaves the same");
            surface.OnGeometryCommitted(Card(b));
            surface.PressEnded(Card(b));
            await stand.ReadyAsync("resized").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole, "resized: everything is back");
            await FenceSizing(stand, surface, report, Shot).ConfigureAwait(true);

            // Two at once.
            host.SelectMany(host.State.Views[0].Id, [a.Id, b.Id]);
            await Rest("two").ConfigureAwait(true);
            surface.BeginMove(Card(a));
            surface.PreviewMove(Card(a), 0.05, 0.05);
            await Rest("moving-two").ConfigureAwait(true);
            surface.CancelMove(Card(a));
            surface.PressEnded(Card(a));
            await stand.ReadyAsync("two given up").ConfigureAwait(true);
            surface.ClickForCheck(Card(a));
            report.Expect(host.Selection.Count == 1 && !surface.SelectionPageOpen, "a click on one of several narrows to it alone");

            // One placed.
            host.BeginPlacement(new WidgetPick(new WidgetId("clock")));
            var at = new Point(root.ActualWidth * 0.3, root.ActualHeight * 0.7);
            _ = surface.MovePlacementForCheck(at); // ignore: read once it is worked out
            await Rest("placing").ConfigureAwait(true);
            report.Expect(Look() == held, "a placement leaves the same");
            host.CancelPlacement();
            await stand.ReadyAsync("placement given up").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.Whole, "placement given up: everything is back");

            // Left with settings open, turned round half way, left for good.
            surface.ClickForCheck(Card(a));
            surface.ClickForCheck(Card(a));
            host.SetEditMode(false);
            if (SystemMotion.AnimationsEnabled)
            {
                surface.ChromeAtForCheck(60);
                var half = Look();
                await Shot("leave-settings").ConfigureAwait(true);
                host.SetEditMode(true);
                report.Expect(Look() == half && half.Bar is > 0 and < 1, "entered again half way: it goes on from there");
                await stand.ReadyAsync("entered again").ConfigureAwait(true);
                report.Expect(Look() == EditChromeLook.Whole, "and stands whole");
                host.SetEditMode(false);
            }

            await Steps("leave").ConfigureAwait(true);
            await Rest("left").ConfigureAwait(true);
            report.Expect(Look() == EditChromeLook.None, "left: nothing of it is drawn");

            await Corners(stand, surface, other, report, Shot).ConfigureAwait(true);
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
    /// [S-24268] A fence of icons resized by its grip, its right and foot in and its left out, held at every step: its icons stand in
    /// the box it is drawn in, a List's rows as wide as it, nothing is written, and letting go moves none of them.
    /// </summary>
    private static async Task FenceSizing(StandInDesktop stand, DesktopWindow surface, CheckReport report, Func<string, Task> shot)
    {
        var host = stand.Host;
        foreach (var style in new[] { ItemStyle.Grid, ItemStyle.List, ItemStyle.RowList })
        {
            var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.3, 0.1, 0.26, 0.45));
            var held = (IHoldsDesktopItems)fence.Config;
            held.Style = style;
            var icons = Enumerable.Range(1, 9).Select(i =>
            {
                var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.3, 0.1, 0.05, 0.08));
                ((IDesktopItemConfig)icon.Config).Item = $@"C:\Users\sample\Desktop\File {i}.txt";
                held.Items.Add(((IDesktopItemConfig)icon.Config).Item);
                return icon;
            }).ToList();
            host.Mutate(s => { foreach (var it in icons.Prepend(fence)) { ScratchViews.Place(s.Views[0], it); } }, undo: null);
            await stand.ReadyAsync($"the {style} fence").ConfigureAwait(true);
            host.Select(fence.Id);

            var card = surface.CardFor(fence.Id)!;
            List<(string Id, FracRect Rect, bool Shown)> Stands()
                => [.. icons.Select(i => surface.CardFor(i.Id)!).Select(c => (c.Model.Id, c.LiveRect, c.Visibility == Visibility.Visible))];
            var stored = icons.ConvertAll(i => surface.CardFor(i.Id)!.Model.Rect);
            var opened = Stands();
            var steps = 0;
            foreach (var (handle, dx, dy) in new[] { (ResizeHandle.BottomRight, -60d, -50d), (ResizeHandle.BottomRight, -110d, -130d), (ResizeHandle.Left, -90d, 0d) })
            {
                surface.HoldGripForCheck(card, handle, dx, dy);
                await stand.ReadyAsync($"the {style} fence held").ConfigureAwait(true);
                var box = card.LiveRect;
                var now = Stands().Where(s => s.Shown).ToList();
                const double off = 1e-6;
                report.Expect(now.Count > 0 && now.TrueForAll(s => s.Rect.X >= box.X - off && s.Rect.Right <= box.Right + off && s.Rect.Bottom <= box.Bottom + off),
                    $"[S-24268] {style}, step {++steps}: its {now.Count} icons stand in the box it is drawn in");
                if (style == ItemStyle.List)
                {
                    report.Expect(now.TrueForAll(s => Math.Abs(s.Rect.W - now[0].Rect.W) < off && s.Rect.W > box.W * 0.8), $"[S-24268] {style}, step {steps}: its rows are as wide as it");
                }

                await shot($"fence-{style.ToString().ToLowerInvariant()}-{steps}").ConfigureAwait(true);
            }

            report.Expect(!Stands().SequenceEqual(opened) && icons.ConvertAll(i => surface.CardFor(i.Id)!.Model.Rect).SequenceEqual(stored), $"[S-24268] {style}: they followed, and nothing is written while it is held");
            var last = Stands();
            surface.OnGeometryCommitted(card);
            surface.PressEnded(card);
            var landed = Stands();
            report.Expect(landed.Zip(last).All(p => p.First.Shown == p.Second.Shown && (!p.First.Shown || Lattice.Same(p.First.Rect, p.Second.Rect))), $"[S-24268] {style}: letting go moves none of them");
            await stand.ReadyAsync($"the {style} fence let go").ConfigureAwait(true);
            report.Expect(Stands().Where(s => s.Shown).All(s => Lattice.Same(s.Rect, surface.CardFor(s.Id)!.Model.Rect)), $"[S-24268] {style}: and they stand where they are stored");
            host.Mutate(s => s.Views[0].RemoveAll(w => w.Id == fence.Id || icons.Exists(i => i.Id == w.Id)), undo: null);
            await stand.ReadyAsync($"the {style} fence gone").ConfigureAwait(true);
        }
    }

    /// <summary>A stand-in wallpaper: a render fixture, not a design colour.</summary>
    private static SolidColorBrush Wall(bool light)
        => new(light ? Windows.UI.Color.FromArgb(255, 196, 212, 226) : Windows.UI.Color.FromArgb(255, 38, 58, 88));
}
#endif
