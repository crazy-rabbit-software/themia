#if DEBUG
using Microsoft.UI.Xaml;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25035] [S-25039] [S-25040] Debug only: <c>--check switch 1 &lt;out.txt&gt; --hold</c>. On a real host with two displays side by
/// side, off-screen: what is held at a side edge goes on to another view with the display, lands there as one undo step, goes back
/// with Escape and goes round to where it began; the edge beside the other display is none. [S-25109] Where that view has its icon grid on, the
/// cell outlined is the one it lands in, and over a fence, here or on the other display, none is. The wait is skipped, not waited for.
/// </summary>
internal static class HoldOnCheck
{
    private const string Scope = "hold-on-check";

    public static async Task<int> RunAsync(string? outPath)
    {
        var report = new CheckReport(Scope, outPath);
        StandInDesktop? desk = null;
        try
        {
            List<ViewState> views = [ViewState.Create("Home"), ViewState.Create("Work"), ViewState.Create("Music")];
            var clock = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.40, 0.40, 0.15, 0.15));
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.60, 0.20, 0.05, 0.09));
            var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.60, 0.50, 0.25, 0.30));
            ((IDesktopItemConfig)icon.Config).Item = @"C:\Sample\Held.txt";
            views[0].AddRange([clock, icon]);
            views[1].AddRange([WidgetInstance.Create(new WidgetId("notes"), new FracRect(0.05, 0.05, 0.2, 0.2)), fence]);
            views[2].AddRange([WidgetInstance.Create(new WidgetId("weatherNow"), new FracRect(0.05, 0.05, 0.2, 0.2))]);
            var state = new AppState { Views = views, ActiveViewId = views[0].Id };
            var (left, right) = (Scope + "-left", Scope + "-right");
            state.ShowViewOn(left, views[0].Id);
            state.ShowViewOn(right, views[0].Id);
            desk = StandInDesktop.Create(Scope + Environment.ProcessId, state);
            var (stand, host) = (desk, desk.Host);
            desk.UseCheckButton(static () => false);
            _ = desk.Add(StandInDesktop.Display(left, StandInDesktop.OffScreen(1920, 1080)));
            _ = desk.Add(StandInDesktop.Display(right, StandInDesktop.OffScreen(1920, 1080, 1920)));
            desk.Show();
            await stand.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true);
            host.StartHistoryForCheck();
            AppHost.EdgeStillForCheck = true;
            var surface = desk.Surfaces[0];

            string Shown(int display = 0) => stand.Surfaces[display].Layout.View.Name;
            string On(string id) => string.Join("+", host.State.Views.Where(v => v.Find(id) is not null).Select(v => v.Name));
            Task Ready(string what) => stand.ReadyAsync(what, looks: false);
            Point press = default;
            WidgetCard held = null!;
            void Hold(string id)
            {
                held = surface.CardFor(id)!;
                press = held.TransformToVisual((UIElement)held.Parent).TransformPoint(new Point(held.ActualWidth / 2, held.ActualHeight / 2));
                surface.BeginMove(held, press);
            }

            // In pixels of the stand-in display, whatever scale the PC draws it at.
            void To(double x, double y)
            {
                (x, y) = (x / surface.BandScale, y / surface.BandScale);
                surface.PreviewMove(held, (x - press.X) / surface.Metrics.Width, (y - press.Y) / surface.Metrics.Height);
                surface.FlushMove();
            }

            async Task<bool> OnAsync()
            {
                var waited = host.EdgeWaitedForCheck();
                await Ready("the view that came").ConfigureAwait(true);
                return waited;
            }

            // A widget in edit mode, round the left edge to the last view.
            host.SetEditMode(true);
            await Ready("edit mode").ConfigureAwait(true);
            var steps = host.UndoStepsForCheck;
            Hold(clock.Id);
            To(900, 500);
            To(1915, 500);
            report.Expect(!host.EdgeWaitedForCheck(), "the edge beside the other display is the way there, no view's");
            To(900, 500);
            To(4, 500);
            report.Expect(await OnAsync().ConfigureAwait(true) && Shown() == "Music" && Shown(1) == "Home",
                $"held at the left edge the display shows {Shown()}, the other one still {Shown(1)}");
            var card = surface.ShownCards.Contains(held);
            report.Expect(surface.Moves && surface.HoldsFromAway && !card && held is { Opacity: 0, Parent: not null } && surface.Aimed,
                $"the widget is still held {surface.Moves}, no card of that view {!card}, and its ghost stands there {surface.Aimed}");
            report.Expect(On(clock.Id) == "Home" && host.UndoStepsForCheck == steps, $"nothing is stored yet: it is on {On(clock.Id)}");
            To(1000, 600);
            if (outPath is not null)
            {
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".held.png"), Scope).ConfigureAwait(true);
            }

            surface.CommitMove(held);
            await Ready("let go").ConfigureAwait(true);
            var at = surface.CardFor(clock.Id)?.LiveRect;
            report.Expect(On(clock.Id) == "Music" && Shown() == "Music" && at is { } box && Math.Abs(box.X + (box.W / 2) - (1000.0 / 1920)) < 0.02,
                $"let go it is on {On(clock.Id)} at {at}, the display on {Shown()}");
            report.Expect(host.UndoStepsForCheck == steps + 1 && held.Parent is null && !host.HoldsWidgets && !surface.Aimed, $"one undo step ({steps} before, {host.UndoStepsForCheck} now), and nothing of the drag is left");
            host.Undo();
            await Ready("undone").ConfigureAwait(true);
            report.Expect(On(clock.Id) == "Home", $"one undo brings it back to {On(clock.Id)}");

            // Given up.
            host.ShowView(left, views[0].Id);
            await Ready("the first view").ConfigureAwait(true);
            steps = host.UndoStepsForCheck;
            Hold(clock.Id);
            To(900, 500);
            To(4, 500);
            _ = await OnAsync().ConfigureAwait(true);
            _ = await OnAsync().ConfigureAwait(true);
            var two = Shown();
            DeskSelectCheck.PressKey(surface, Windows.System.VirtualKey.Escape);
            await Ready("Escape").ConfigureAwait(true);
            await Ready("the view it began on").ConfigureAwait(true);
            report.Expect(two == "Work" && Shown() == "Home" && On(clock.Id) == "Home" && !host.HoldsWidgets && host.UndoStepsForCheck == steps && surface.CardFor(clock.Id) is { Opacity: 1 },
                $"held on it went to {two}; Escape: the display shows {Shown()}, the widget is on {On(clock.Id)}, held {host.HoldsWidgets}");

            // All the way round: an ordinary move again.
            Hold(clock.Id);
            To(900, 500);
            To(4, 500);
            for (var i = 0; i < 3; i++)
            {
                _ = await OnAsync().ConfigureAwait(true);
            }

            var round = (Shown(), surface.HoldsFromAway, surface.ShownCards.Contains(held), held.Opacity);
            To(700, 300);
            surface.CommitMove(held);
            await Ready("let go at home").ConfigureAwait(true);
            report.Expect(round is ("Home", false, true, 1) && On(clock.Id) == "Home" && host.UndoStepsForCheck == steps + 1 && surface.CardFor(clock.Id) is { Opacity: 1 } there && there.LiveRect.X < 0.35,
                $"round to where it began: {round}; let go it is on {On(clock.Id)} at {surface.CardFor(clock.Id)?.LiveRect}");

            // An icon on the locked desktop, into a fence of the next view.
            host.SetEditMode(false);
            await Ready("edit mode off").ConfigureAwait(true);
            host.ShowView(right, views[1].Id);
            await Ready("the other display on Work").ConfigureAwait(true);
            steps = host.UndoStepsForCheck;
            Hold(icon.Id);
            To(900, 300);
            To(4, 300);
            _ = await OnAsync().ConfigureAwait(true);
            _ = await OnAsync().ConfigureAwait(true);
            To((0.60 + 0.12) * 1920, (0.50 + 0.15) * 1032);
            surface.CommitMove(held);
            await Ready("the icon let go").ConfigureAwait(true);
            var holds = Themia.Core.Desktop.DesktopFences.FenceAt(surface.Layout, icon.Id) is not null;
            report.Expect(Shown() == "Work" && On(icon.Id) == "Work" && holds && host.UndoStepsForCheck == steps + 1, $"an icon held on to {Shown()} and let go over a fence: on {On(icon.Id)}, in the fence {holds}");
            host.Undo();
            await Ready("the icon undone").ConfigureAwait(true);
            report.Expect(On(icon.Id) == "Home", $"one undo brings it back to {On(icon.Id)}");

            // [S-25109] The same onto a view with its icon grid on: its cell outlined, none over a fence, which takes the icon.
            host.SetIconGrid(views[1].Id, true);
            await Ready("the icon grid on").ConfigureAwait(true);
            var (fenceX, fenceY) = ((0.60 + 0.12) * 1920, (0.50 + 0.15) * 1032);
            async Task HoldOnToAsync(int edges, string view)
            {
                host.ShowView(left, views[0].Id);
                await Ready("the first view again").ConfigureAwait(true);
                Hold(icon.Id);
                To(900, 300);
                To(4, 300);
                for (var i = 0; i < edges; i++)
                {
                    _ = await OnAsync().ConfigureAwait(true);
                }

                report.Expect(Shown() == view, $"held on, the display shows {Shown()}");
            }

            CellBox Cell(FracRect rect) => GridBoxes.Cells(rect, surface.Layout.Grid).Box;
            bool InFence(int display) => Themia.Core.Desktop.DesktopFences.FenceAt(stand.Surfaces[display].Layout, icon.Id) is not null;

            await HoldOnToAsync(2, "Work").ConfigureAwait(true);
            To(fenceX, fenceY);
            var over = surface.IconCellsForCheck.Count;
            To(700, 420);
            var outlined = surface.IconCellsForCheck;
            if (outPath is not null)
            {
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".grid.png"), Scope).ConfigureAwait(true);
            }

            surface.CommitMove(held);
            await Ready("the icon let go over a cell").ConfigureAwait(true);
            var stands = surface.CardFor(icon.Id)?.Model.Rect;
            report.Expect(over == 0 && outlined is [var one] && stands is { } lies && Cell(one) == Cell(lies) && On(icon.Id) == "Work",
                $"[S-25109] over a fence {over} cells are outlined, beside it {string.Join(" ", outlined.Select(Cell))}, and let go it stands in {(stands is { } s ? Cell(s) : null)}");
            host.Undo();

            await HoldOnToAsync(2, "Work").ConfigureAwait(true);
            To(fenceX, fenceY);
            surface.CommitMove(held);
            await Ready("the icon let go over the fence").ConfigureAwait(true);
            report.Expect(On(icon.Id) == "Work" && InFence(0) && surface.IconCellsForCheck.Count == 0, $"[S-25108] let go over the fence it is in it {InFence(0)}, on {On(icon.Id)}");
            host.Undo();

            await HoldOnToAsync(1, "Music").ConfigureAwait(true);
            To(1920 + 700, 420);
            var (beside, here) = (stand.Surfaces[1].IconCellsForCheck.Count, surface.IconCellsForCheck.Count);
            To(1920 + fenceX, fenceY);
            over = stand.Surfaces[1].IconCellsForCheck.Count;
            surface.CommitMove(held);
            await Ready("the icon let go on the other display's fence").ConfigureAwait(true);
            report.Expect((beside, here, over) is (1, 0, 0) && On(icon.Id) == "Work" && InFence(1),
                $"[S-25109] on the other display {beside} cell is outlined beside its fence ({here} on this one) and {over} over it; let go there it is in the fence {InFence(1)}, on {On(icon.Id)}");
            host.Undo();
            await Ready("the last undone").ConfigureAwait(true);
            report.Expect(On(icon.Id) == "Home", $"one undo brings it back to {On(icon.Id)}");
            host.ShowView(left, views[1].Id);
            await Ready("the next view again").ConfigureAwait(true);

            // The keys: they stay where they are, view after view.
            var alone = DesktopZOrder.MayTakeForeground(surface.Hwnd, surface.Monitor.Bounds);
            report.Expect(alone, "no other program's window lies over the stand-in display, which would get no keys then ([S-34f]): run this by scripts/own-desktop.py");
            host.DesktopTakeKeys(surface);
            var seen = new List<string>();
            foreach (var key in new ViewKey[] { new(3, 0), new(0, 1), new(0, -1), new(2, 0) })
            {
                var done = host.SwitchByKey(surface, key);
                await Ready("the view asked for by key").ConfigureAwait(true);
                seen.Add(done && ReferenceEquals(host.DesktopKeysSurface, surface) ? Shown() : "lost");
            }

            report.Expect(seen.SequenceEqual(["Music", "Home", "Music", "Work"]) && !host.SwitchByKey(surface, new ViewKey(7, 0)), $"Ctrl+3, Alt+Right, Alt+Left, Ctrl+2: {string.Join(", ", seen)}; the keys stay on the display, and there is no seventh view");

            // [S-25035] Faster than the views come, and with the widget or the icon that has the keys going with its view.
            var fast = new List<string>();
            foreach (var key in new ViewKey[] { new(0, 1), new(0, 1), new(1, 0), new(3, 0), new(0, -1) })
            {
                _ = host.SwitchByKey(surface, key); // ignore: what it shows is looked at
                fast.Add(ReferenceEquals(host.DesktopKeysSurface ?? host.KeyboardSurface, surface) ? Shown() : "lost");
            }

            await Ready("the last of five").ConfigureAwait(true);
            report.Expect(fast.SequenceEqual(["Music", "Home", "Home", "Music", "Work"]) && Shown() == "Work", $"[S-25035] five view keys at once: {string.Join(", ", fast)}, at the end {Shown()}");
            foreach (var (view, id) in new[] { (1, fence.Id), (0, icon.Id) })
            {
                host.ShowView(left, views[view].Id);
                await Ready("the view of what has the keys").ConfigureAwait(true);
                surface.KeyboardPress(surface.CardFor(id)!);
                await Ready("the press").ConfigureAwait(true);
                var had = ReferenceEquals(host.KeyboardSurface ?? host.DesktopKeysSurface, surface);
                var gone = host.SwitchByKey(surface, new ViewKey(3, 0));
                await Ready("the view without it").ConfigureAwait(true);
                var on = host.SwitchByKey(surface, new ViewKey(0, 1));
                await Ready("the view after that").ConfigureAwait(true);
                report.Expect(had && gone && on && Shown() == "Home" && ReferenceEquals(host.KeyboardSurface ?? host.DesktopKeysSurface, surface), $"[S-25035] the keys were on {id} ({had}), which went with its view: the next view key shows {Shown()}, the keys are on the display still");
            }

            // [S-25060] [S-25035] A frame of two tabs: Ctrl+Tab is its own, Alt+Right the display's.
            host.ShowView(left, views[1].Id);
            await Ready("the view with the frame").ConfigureAwait(true);
            host.Fences.AddTab(fence.Id);
            await Ready("a second tab").ConfigureAwait(true);
            string Tabs(ViewState view) => view.Find(fence.Id) is { Config: IHoldsDesktopItems frame } ? $"{frame.Tabs.Count + 1} tabs, {frame.TabAt} shown" : "none";
            surface.KeyboardPress(surface.CardFor(fence.Id)!);
            var first = Tabs(views[1]);
            var tabbed = host.Key(WidgetKey.NextTab, false, fence.Id);
            await Ready("the other tab").ConfigureAwait(true);
            report.Expect(tabbed && first == "2 tabs, 1 shown" && Tabs(views[1]) == "2 tabs, 0 shown" && Shown() == "Work", $"[S-25060] Ctrl+Tab shows the other tab ({first}, then {Tabs(views[1])}), the view stays: {Shown()}");
            _ = host.SwitchByKey(surface, new ViewKey(0, 1)); // ignore: what it shows is looked at
            await Ready("the next view").ConfigureAwait(true);
            report.Expect(Tabs(views[1]) == "2 tabs, 0 shown" && Shown() == "Music", $"[S-25035] Alt+Right shows the next view ({Shown()}), the tab stays");

            // [S-25039] The frame held at the edge goes to the next view with its tabs; [S-25081] one on every view is that one fence wherever it lands.
            async Task HoldFrameAsync(string to)
            {
                host.ShowView(left, views[1].Id);
                host.SetEditMode(true);
                await Ready("edit mode on the frame's view").ConfigureAwait(true);
                steps = host.UndoStepsForCheck;
                Hold(fence.Id);
                To(900, 500);
                To(4, 500);
                _ = await OnAsync().ConfigureAwait(true);
                report.Expect(Shown() == to, $"the frame held at the edge, the display shows {Shown()}");
                To(700, 500);
                surface.CommitMove(held);
                await Ready("the frame let go").ConfigureAwait(true);
            }

            await HoldFrameAsync("Home").ConfigureAwait(true);
            report.Expect(On(fence.Id) == "Home" && Tabs(views[0]) == "2 tabs, 0 shown" && host.UndoStepsForCheck == steps + 1, $"[S-25039] let go it is on {On(fence.Id)} with {Tabs(views[0])}, in one step");
            host.Undo();
            await Ready("the frame undone").ConfigureAwait(true);
            report.Expect(On(fence.Id) == "Work" && Tabs(views[1]) == "2 tabs, 0 shown", $"undone it is back on {On(fence.Id)} with {Tabs(views[1])}");

            host.Fences.ShowOnEveryView(fence.Id, true);
            await Ready("on every view").ConfigureAwait(true);
            List<WidgetInstance> Frames() => [.. host.State.Views.SelectMany(v => v.Arrangement.Widgets).Where(w => w.Config is IHoldsDesktopItems)];
            report.Expect(Frames().Count == 3, $"[S-25075] switched on it is on every view ({Frames().Count} of 3)");
            await HoldFrameAsync("Home").ConfigureAwait(true);
            var boxes = Frames().ConvertAll(w => w.Rect);
            report.Expect(boxes.Count == 3 && boxes.Distinct().Count() == 1 && Frames().TrueForAll(w => ((IHoldsDesktopItems)w.Config).Tabs.Count == 1) && !host.HoldsWidgets,
                $"[S-25081] held on to another view it is there once as on every one, at one place, with its tabs ({boxes.Count} of 3, {boxes.Distinct().Count()} places)");
            host.SetEditMode(false);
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
}
#endif
