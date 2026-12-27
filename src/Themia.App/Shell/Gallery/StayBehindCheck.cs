#if DEBUG
using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24685] Debug only: <c>Themia.exe --check stay-behind &lt;out.txt&gt;</c>, on a desktop of its own
/// (<c>scripts/own-desktop.py</c>; anywhere else it refuses). The real host, its surfaces on two displays and the real z-order
/// controller, beside another program's windows: a desktop window as Explorer's, an app over it and windows that only bear the
/// desktop's class. The PC wakes, a display goes and comes, Explorer restarts, the desktop is shown meanwhile: after each the app is
/// over every surface, and no surface is topmost.
/// </summary>
internal static class StayBehindCheck
{
    private const string Scope = "stay-behind-check";
    private const string App = "0 0 1200 700";
    private const string Whole = "0 0 1600 1000";

    /// <summary>How long a change may take to be heard and answered: a ceiling, waited out only by a step that fails.</summary>
    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(3);

    /// <summary>How long it must then stay so.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(300);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "stay-behind",
        "<out.txt>",
        """
        the widgets stay behind an app's window while the PC wakes, a display goes and comes, Explorer restarts and the desktop is
        shown; only on a desktop of its own, through scripts/own-desktop.py; PASS or FAIL [S-24685]
        """,
        run => RunAsync(run.PathArg(0)));

    private static async Task<int> RunAsync(string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        if (!FullScreenCheck.OnOwnDesktop())
        {
            report.Fail("this check makes a desktop window and covers it: run it through scripts/own-desktop.py");
            return await report.FinishAsync().ConfigureAwait(true);
        }

        StandInDesktop? desk = null;
        FullScreenCheck.Other? other = null;
        try
        {
            var state = AppState.CreateDefault();
            state.Views[0].RemoveAll(_ => true);
            ScratchViews.Place(state.Views[0], WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.2, 0.2, 0.2, 0.2)));

            other = FullScreenCheck.Other.Start(outPath);
            await other.DoAsync($"shell explorer {Whole}").ConfigureAwait(true);

            DesktopZOrder.TakePartForCheck();
            DesktopZOrder.Start(DispatcherQueue.GetForCurrentThread());

            desk = StandInDesktop.Create(Scope, state);
            var left = StandInDesktop.Display("stay-left", new Win32.Rect { Left = 0, Top = 0, Right = 800, Bottom = 700 });
            var right = StandInDesktop.Display("stay-right", new Win32.Rect { Left = 800, Top = 0, Right = 1600, Bottom = 700 });
            desk.Add(left);
            var second = desk.Add(right);
            desk.Show();
            await desk.ReadyAsync("both displays", looks: false).ConfigureAwait(true);

            async Task Behind(string what)
            {
                var app = Win32.FindWindow("ThemiaCheckApp", "Themia check app");
                var until = Environment.TickCount64 + (long)Ceiling.TotalMilliseconds;
                while (Wrong(app) is not null && Environment.TickCount64 < until)
                {
                    await Task.Delay(10).ConfigureAwait(true);
                }

                await Task.Delay(Quiet).ConfigureAwait(true);
                var wrong = Wrong(app);
                report.Expect(wrong is null, $"{what}: {wrong ?? "every surface is behind the app"}");
            }

            string? Wrong(nint app)
            {
                foreach (var surface in desk.Surfaces)
                {
                    if (((uint)Win32.GetWindowLongPtr(surface.Hwnd, Win32.GwlExStyle) & Win32.WsExTopmost) != 0)
                    {
                        return $"{surface.Monitor.Id} is topmost";
                    }

                    var above = Win32.GetWindow(surface.Hwnd, Win32.GwHwndPrev);
                    while (above != 0 && above != app)
                    {
                        above = Win32.GetWindow(above, Win32.GwHwndPrev);
                    }

                    if (app == 0 || above != app)
                    {
                        return $"{surface.Monitor.Id} is over the app";
                    }
                }

                return null;
            }

            async Task BackAsync()
            {
                desk.Remove(second);
                await Task.Delay(Quiet).ConfigureAwait(true);
                second = desk.Add(right);
                desk.Show(second);
                await desk.ReadyAsync("the display back", second, looks: false).ConfigureAwait(true);
            }

            await other.DoAsync($"show app {App}").ConfigureAwait(true);
            await Behind("an app opened").ConfigureAwait(true);
            DesktopZOrder.Refresh();
            await Behind("the PC woke").ConfigureAwait(true);
            await BackAsync().ConfigureAwait(true);
            await Behind("a display went and came").ConfigureAwait(true);

            // A window of another program that bears the desktop's class, over everything: hidden, then shown.
            foreach (var shown in new[] { 0, 1 })
            {
                var how = shown == 0 ? "a hidden" : "a shown";
                await other.DoAsync($"namesake stranger 1300 800 200 100 {shown}").ConfigureAwait(true);
                DesktopZOrder.Refresh();
                await Behind($"{how} window of the desktop's class over the app, the PC woke").ConfigureAwait(true);
                await BackAsync().ConfigureAwait(true);
                await Behind($"{how} window of the desktop's class over the app, a display went and came").ConfigureAwait(true);
                await other.DoAsync("close stranger").ConfigureAwait(true);
                DesktopZOrder.Refresh();
                await Behind("that window gone").ConfigureAwait(true);
            }

            // Asleep with the desktop shown; the app is back after waking, with no window given the foreground.
            await other.DoAsync("minimise app").ConfigureAwait(true);
            await other.DoAsync("front explorer").ConfigureAwait(true);
            await other.DoAsync("topmost explorer").ConfigureAwait(true);
            await Task.Delay(Quiet).ConfigureAwait(true);
            await BackAsync().ConfigureAwait(true);
            await other.DoAsync("bottom explorer").ConfigureAwait(true);
            await other.DoAsync("restore app").ConfigureAwait(true);
            await Behind("the desktop shown over the sleep, the app back").ConfigureAwait(true);

            // Every display covered at that moment: the controller rested, and catches up.
            await other.DoAsync("minimise app").ConfigureAwait(true);
            await other.DoAsync("front explorer").ConfigureAwait(true);
            await Task.Delay(Quiet).ConfigureAwait(true);
            DesktopZOrder.Stop();
            await other.DoAsync("restore app").ConfigureAwait(true);
            DesktopZOrder.Start(DispatcherQueue.GetForCurrentThread());
            await Behind("the controller rested while the app came back").ConfigureAwait(true);

            // Explorer ends and starts again.
            await other.DoAsync("close explorer").ConfigureAwait(true);
            DesktopZOrder.Refresh();
            await Behind("Explorer ended").ConfigureAwait(true);
            await BackAsync().ConfigureAwait(true);
            await Behind("a display went and came without Explorer").ConfigureAwait(true);
            await other.DoAsync($"shell explorer {Whole}").ConfigureAwait(true);
            DesktopZOrder.Refresh();
            await Behind("Explorer started again").ConfigureAwait(true);

            // Edit mode's surface can be activated: that raises it no more than a click on a widget does.
            desk.Host.SetEditMode(true);
            Win32.SetForegroundWindow(second.Hwnd);
            await Behind("a surface in front in edit mode").ConfigureAwait(true);
            desk.Host.SetEditMode(false);
            await Behind("edit mode over").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            DesktopZOrder.Stop();
            other?.Dispose();
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
