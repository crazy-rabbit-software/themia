#if DEBUG
using System.Diagnostics;
using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25085]..[S-25089] Debug only: <c>Themia.exe --check peek &lt;out.txt&gt;</c>, on a desktop of its own
/// (<c>scripts/own-desktop.py</c>; anywhere else it refuses). The real host, its surfaces on two displays and the real z-order
/// controller, beside another program's windows and a stand-in for Explorer: the desktop is called up over them and put back in every
/// way there is. Meanwhile no window is moved or minimised; after each the surfaces are behind every window again, none always on top.
/// No key is registered and none is pressed: the check says when one is down.
/// </summary>
internal static class PeekCheck
{
    private const string Scope = "peek-check";
    private const string App = "100 100 1200 500";
    private const string Whole = "0 0 1600 1000";

    /// <summary>How long a change may take to be heard and answered: a ceiling, waited out only by a step that fails.</summary>
    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(3);

    /// <summary>How long it must then stay so.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(250);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "peek",
        "<out.txt> [--theme light|dark]",
        """
        the desktop called up over another program's windows and put back by the key, Escape, a click, another window, the lock screen
        and the rest, with the time to its first frame; only on a desktop of its own, through scripts/own-desktop.py; PASS or FAIL
        [S-25085]
        """,
        run => RunAsync(run.PathArg(0), run.Option("--theme") is "light"));

    private static async Task<int> RunAsync(string outPath, bool light)
    {
        var report = new CheckReport(Scope, outPath);
        if (!FullScreenCheck.OnOwnDesktop())
        {
            report.Fail("this check raises the widgets over every window: run it through scripts/own-desktop.py");
            return await report.FinishAsync().ConfigureAwait(true);
        }

        StandInDesktop? desk = null;
        FullScreenCheck.Other? explorer = null;
        FullScreenCheck.Other? other = null;
        try
        {
            var state = AppState.CreateDefault();
            state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
            state.Views[0].RemoveAll(_ => true);
            foreach (var (kind, x) in new[] { ("clock", 0.1), ("notes", 0.4), ("pomodoro", 0.7) })
            {
                ScratchViews.Place(state.Views[0], WidgetInstance.Create(new WidgetId(kind), new FracRect(x, 0.2, 0.2, 0.4)));
            }

            // Two programs: whatever Explorer's process shows is the shell's.
            explorer = FullScreenCheck.Other.Start(outPath);
            await explorer.DoAsync($"shell explorer {Whole}").ConfigureAwait(true);
            other = FullScreenCheck.Other.Start(outPath + ".app");

            DesktopZOrder.TakePartForCheck();
            DesktopZOrder.Start(DispatcherQueue.GetForCurrentThread());
            desk = StandInDesktop.Create(Scope, state);
            var host = desk.Host;
            desk.Add(StandInDesktop.Display("peek-left", new Win32.Rect { Left = 0, Top = 0, Right = 800, Bottom = 700 }));
            var right = StandInDesktop.Display("peek-right", new Win32.Rect { Left = 800, Top = 0, Right = 1600, Bottom = 700 });
            var second = desk.Add(right);
            desk.Show();
            await desk.ReadyAsync("both displays", looks: false).ConfigureAwait(true);

            var keyDown = false;
            host.PeekKeyForCheck = () => keyDown;
            host.StartPeekForCheck();

            static nint Find(string name) => Win32.FindWindow("ThemiaCheckApp", "Themia check " + name);
            static bool Topmost(nint hwnd) => ((uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlExStyle) & Win32.WsExTopmost) != 0;
            static bool Above(nint upper, nint lower)
            {
                var at = Win32.GetWindow(lower, Win32.GwHwndPrev);
                while (at != 0 && at != upper)
                {
                    at = Win32.GetWindow(at, Win32.GwHwndPrev);
                }

                return at != 0;
            }

            // The shown windows of this process's own over one.
            static int Menus(nint above)
            {
                var count = 0;
                for (var at = Win32.GetWindow(above, Win32.GwHwndPrev); at != 0; at = Win32.GetWindow(at, Win32.GwHwndPrev))
                {
                    // ignore: the thread is not wanted.
                    _ = Win32.GetWindowThreadProcessId(at, out var process);
                    count += process == (uint)Environment.ProcessId && Win32.IsWindowVisible(at) && Win32.GetWindowRect(at, out var r) && r.Right > r.Left && !ShellSignals.IsCloaked(at) ? 1 : 0;
                }

                return count;
            }

            async Task Settled(Func<string?> wrong, string what, string right)
            {
                var until = Environment.TickCount64 + (long)Ceiling.TotalMilliseconds;
                while (wrong() is not null && Environment.TickCount64 < until)
                {
                    await Task.Delay(10).ConfigureAwait(true);
                }

                await Task.Delay(Quiet).ConfigureAwait(true);
                report.Expect(wrong() is null, $"{what}: {wrong() ?? right}");
            }

            Task Over(string what, params string[] windows) => Settled(
                () => !host.Peeking ? "the desktop is not up"
                    : desk.Surfaces.FirstOrDefault(s => !Topmost(s.Hwnd) || !s.PeekGroundForCheck) is { } low ? $"{low.Monitor.Id} is not up"
                    : windows.FirstOrDefault(w => desk.Surfaces.Any(s => !Above(s.Hwnd, Find(w)))) is { } cover ? $"{cover} is over a surface"
                    : null,
                what,
                "every surface is over the windows");

            Task Back(string what, string? front, params string[] windows) => Settled(
                () => host.Peeking ? "the desktop is still up"
                    : desk.Surfaces.FirstOrDefault(s => Topmost(s.Hwnd)) is { } top ? $"{top.Monitor.Id} is still always on top"
                    : desk.Surfaces.FirstOrDefault(s => s.PeekGroundForCheck) is { } dim ? $"{dim.Monitor.Id} still has its ground"
                    : windows.FirstOrDefault(w => desk.Surfaces.Any(s => !Above(Find(w), s.Hwnd))) is { } under ? $"{under} is under a surface"
                    : front is not null && host.FrontForCheck != Find(front) ? $"{front} has not the keyboard: {ShellSignals.Describe(host.FrontForCheck ?? 0)}"
                    : null,
                what,
                front is null ? "every surface is behind the windows" : $"every surface is behind the windows, and {front} has the keyboard");

            // Such a desktop has no window in front: the check says which one is, and what the real one would tell of it.
            void Front(nint window)
            {
                host.FrontForCheck = window;
                DesktopZOrder.Refresh();
            }

            void Press()
            {
                host.PressPeekKeyForCheck();
                if (host.Peeking)
                {
                    Front(desk.Surfaces[0].Hwnd);
                }
            }

            async Task PressAsync(int heldMs = 30)
            {
                keyDown = true;
                Press();
                await Task.Delay(heldMs).ConfigureAwait(true);
                keyDown = false;
            }

            static string Place(nint hwnd) => Win32.GetWindowRect(hwnd, out var r) ? string.Create(CultureInfo.InvariantCulture, $"{r.Left} {r.Top} {r.Right} {r.Bottom}{(Win32.IsIconic(hwnd) ? " minimised" : "")}") : "gone";

            // The key, and the key again.
            await other.DoAsync($"show app {App}").ConfigureAwait(true);
            Front(Find("app"));
            await Back("an app opened", "app", "app").ConfigureAwait(true);
            var place = Place(Find("app"));
            await PressAsync().ConfigureAwait(true);
            await Over("the key", "app").ConfigureAwait(true);
            await RenderHarness.SaveAsync((Panel)desk.Surfaces[0].DebugRoot, outPath + ".png", Scope).ConfigureAwait(true);
            report.Expect(Place(Find("app")) == place, $"the app is where it was ({place}), now {Place(Find("app"))}");
            await PressAsync().ConfigureAwait(true);
            await Back("the key again", "app", "app").ConfigureAwait(true);
            report.Expect(Place(Find("app")) == place, "the app is where it was");

            // How long until it is drawn: on this desktop, in a Debug build.
            var times = new List<double>();
            for (var i = 0; i < 12; i++)
            {
                var drawn = new TaskCompletionSource<long>();
                void Rendered(object? sender, RenderedEventArgs e) => drawn.TrySetResult(Stopwatch.GetTimestamp());
                var from = Stopwatch.GetTimestamp();
                CompositionTarget.Rendered += Rendered;
                host.BeginPeek(byKey: true);
                times.Add(Stopwatch.GetElapsedTime(from, await drawn.Task.WaitAsync(Ceiling).ConfigureAwait(true)).TotalMilliseconds);
                CompositionTarget.Rendered -= Rendered;
                Front(desk.Surfaces[0].Hwnd);
                await Task.Delay(60).ConfigureAwait(true);
                host.EndPeek(PeekEnd.Key);
                await Task.Delay(60).ConfigureAwait(true);
            }

            times.Sort();
            report.Expect(times[^2] < 100, string.Create(CultureInfo.InvariantCulture, $"from the key to the first frame: median {times[6]:0.0} ms, longest {times[^1]:0.0} ms of {times.Count}"));
            await Back("called up and put back twelve times", "app", "app").ConfigureAwait(true);

            // Held: only as long as it is held, and the release is looked at, never waited for.
            keyDown = true;
            Press();
            await Task.Delay(700).ConfigureAwait(true);
            report.Expect(host.Peeking, "the key held for 0.7 s: still up");
            keyDown = false;
            await Back("the key let go", "app", "app").ConfigureAwait(true);

            // Escape, and a click beside the widgets.
            foreach (var why in new[] { PeekEnd.Escape, PeekEnd.Beside, PeekEnd.Menu })
            {
                await PressAsync().ConfigureAwait(true);
                await Over($"up, for {why}", "app").ConfigureAwait(true);
                host.EndPeek(why);
                await Back($"{why}", "app", "app").ConfigureAwait(true);
            }

            // Over a window that is itself always on top, which is over the desktop again after.
            await other.DoAsync("show high 300 200 400 300").ConfigureAwait(true);
            Front(Find("high"));
            await other.DoAsync("topmost high").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Over("over a window always on top", "app", "high").ConfigureAwait(true);
            await other.DoAsync("topmost high").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Back("under it again", "high", "app", "high").ConfigureAwait(true);
            report.Expect(Topmost(Find("high")), "that window is still always on top");
            await other.DoAsync("close high").ConfigureAwait(true);
            Front(Find("app"));

            // A taskbar that hides itself, a sliver in the work area, stays over the surface.
            await explorer.DoAsync("taskbar bar 0 650 1600 40").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Over("with a taskbar that hides itself", "app").ConfigureAwait(true);
            var bar = Win32.FindWindow("Shell_TrayWnd", "Themia check bar");
            report.Expect(bar != 0 && desk.Surfaces.All(s => Above(bar, s.Hwnd)), "the taskbar is over the surfaces");
            Front(bar);
            await Task.Delay(Quiet).ConfigureAwait(true);
            report.Expect(host.Peeking, "the taskbar clicked: still up");
            Front(Find("app"));
            await Back("an app chosen on the taskbar", "app", "app").ConfigureAwait(true);
            await explorer.DoAsync("close bar").ConfigureAwait(true);

            // Another window comes: it has the keyboard, and the desktop is behind it.
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            await other.DoAsync("show new 200 150 500 300").ConfigureAwait(true);
            Front(Find("new"));
            await Back("another window opened", "new", "app", "new").ConfigureAwait(true);

            // Opened from it: back at once, before the window comes, and nothing else is brought to the front.
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app", "new").ConfigureAwait(true);
            ShellLauncher.SayOpened();
            await Back("something was opened", null, "app", "new").ConfigureAwait(true);
            await other.DoAsync("close new").ConfigureAwait(true);
            Front(Find("app"));

            // A menu opened meanwhile is over its surface, so over the windows; afterwards nothing of it stays on top.
            foreach (var time in new[] { "a menu", "the next menu" })
            {
                await PressAsync().ConfigureAwait(true);
                await Over($"up, for {time}", "app").ConfigureAwait(true);
                var opened = desk.Surfaces[0].OpenMenuAt(new Windows.Foundation.Point(200, 150), host.DesktopMenuLines(desk.Surfaces[0], new Windows.Foundation.Point(200, 150)));
                await Settled(() => opened && Menus(above: desk.Surfaces[0].Hwnd) > 0 ? null : "no menu over the surface", time, "it is over the surface").ConfigureAwait(true);
                host.EndPeek(PeekEnd.Key);
                await Back($"{time} open as it is put back", "app", "app").ConfigureAwait(true);
                await Settled(() => Menus(above: Find("app")) == 0 ? null : "a menu is still over the app", time, "gone from over the app").ConfigureAwait(true);
            }

            // So is a page or a tool bar that stays open: it goes down with its surface, and is closed by who opened it.
            await PressAsync().ConfigureAwait(true);
            await Over("up, for a page that stays", "app").ConfigureAwait(true);
            var page = new Popup { Child = new Border { Width = 300, Height = 200 }, XamlRoot = desk.Surfaces[0].DebugRoot.XamlRoot, ShouldConstrainToRootBounds = false, HorizontalOffset = 200, VerticalOffset = 200, IsOpen = true };
            await Settled(() => Menus(above: desk.Surfaces[0].Hwnd) > 0 ? null : "no page over the surface", "a page that stays", "it is over the surface").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Back("put back with that page open", "app", "app").ConfigureAwait(true);
            report.Expect(Menus(above: Find("app")) == 0 && Menus(above: desk.Surfaces[0].Hwnd) > 0, "the page is behind the app and over its surface");
            page.IsOpen = false;

            // The lock screen; edit mode; the desktop Windows shows.
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            host.LockEndsPeekForCheck();
            await Back("locked", "app", "app").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            host.SetEditMode(true);
            await Back("edit mode", null, "app").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            report.Expect(!host.Peeking, "the key in edit mode: nothing");
            host.SetEditMode(false);
            Front(Find("app"));
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            Front(Win32.FindWindow("Progman", "Themia check explorer"));
            await Back("Windows' own desktop in front", null, "app").ConfigureAwait(true);
            Front(Find("app"));

            // The window before is minimised meanwhile: it stays so.
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            await other.DoAsync("minimise app").ConfigureAwait(true);
            if (host.Peeking)
            {
                await PressAsync().ConfigureAwait(true);
            }

            await Back("the app minimised meanwhile", null).ConfigureAwait(true);
            report.Expect(Win32.IsIconic(Find("app")), "the app stays minimised");
            await other.DoAsync("restore app").ConfigureAwait(true);
            Front(Find("app"));

            // A display goes while it is up, and comes back.
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            desk.Remove(second);
            await Over("a display went", "app").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Back("put back with one display", "app", "app").ConfigureAwait(true);
            second = desk.Add(right);
            desk.Show(second);
            await desk.ReadyAsync("the display back", second, looks: false).ConfigureAwait(true);
            await Back("the display came back", "app", "app").ConfigureAwait(true);

            // [S-24969] What a double-click hid is shown while the desktop is up, and hidden again after.
            host.DesktopDoubleClicked(second);
            report.Expect(host.HidesEverything(second), "everything is hidden on a display");
            await PressAsync().ConfigureAwait(true);
            await Over("up", "app").ConfigureAwait(true);
            report.Expect(!host.HidesEverything(second), "it is shown while the desktop is up");
            await PressAsync().ConfigureAwait(true);
            await Back("put back", "app", "app").ConfigureAwait(true);
            report.Expect(host.HidesEverything(second), "and hidden again");

            host.DesktopDoubleClicked(second);

            // [S-25021] What faded is whole while the desktop is up, and its time starts again after.
            bool All(double seen) => desk.Surfaces.All(s => s.ShownCards.All(c => Math.Abs(c.Opacity - seen) < 0.02));
            host.Mutate(s => (s.Design.FadeUnused, s.Design.FadeAfterSeconds) = (true, DesignNumbers.FadeAfter.Min));
            await Task.Delay(TimeSpan.FromSeconds(DesignNumbers.FadeAfter.Min + 1.5)).ConfigureAwait(true);
            report.Expect(All(host.State.Design.FadeStrength), "the widgets nobody uses are faded");
            await PressAsync().ConfigureAwait(true);
            report.Expect(All(1), "called up, all are whole at once");
            await Over("up, over faded widgets", "app").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Back("put back", "app", "app").ConfigureAwait(true);
            report.Expect(All(1) && desk.Surfaces.All(s => s.FadeDueForCheck), "put back, their time starts again");
            host.Mutate(s => s.Design.FadeUnused = false);

            // Another view while it is up: by a view key, which the desktop has then; it stays up. Windows gives no window of such a desktop the keyboard: the surface takes it as said.
            desk.UseCheckButton(static () => false);
            await PressAsync().ConfigureAwait(true);
            await Over("up, for another view", "app").ConfigureAwait(true);
            var (on, shown) = (host.DesktopKeysSurface, host.DesktopKeysSurface?.CurrentViewId);
            var switched = on is not null && host.SwitchByKey(on, new ViewKey(0, 1));
            report.Expect(switched && on!.CurrentViewId != shown && ReferenceEquals(host.DesktopKeysSurface, on), $"a view key shows the next view ({on?.Monitor.Id ?? "no surface has the keys"}, {switched}), the keys still on the desktop ({host.DesktopKeysSurface?.Monitor.Id})");
            await Over("another view shown", "app").ConfigureAwait(true);
            await PressAsync().ConfigureAwait(true);
            await Back("put back with that view", "app", "app").ConfigureAwait(true);
            desk.UseCheckButton(null);

            // Closed while it is up: no window of ours is left.
            await PressAsync().ConfigureAwait(true);
            await Over("up, and Themia ends", "app").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
            DesktopZOrder.Stop();
            other?.Dispose();
            explorer?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
