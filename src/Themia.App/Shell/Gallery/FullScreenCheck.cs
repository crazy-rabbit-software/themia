#if DEBUG
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23644] Debug only: <c>Themia.exe --check full-screen &lt;out.txt&gt;</c>, on a desktop of its own
/// (<c>scripts/own-desktop.py</c>; anywhere else it refuses). A real host and its surfaces on two stand-in displays, the switch
/// turned on and off as the General page does, and another program's windows (this program started once more with
/// <c>--window</c>) that go full screen, leave it, minimise, close and end over them: which displays pause, that each change is
/// heard by its event with nothing else asked, that a running pomodoro counts on, and that everything is back at the end.
/// </summary>
internal static partial class FullScreenCheck
{
    private const string Scope = "full-screen-check";
    private const string LeftId = "full-screen-left";
    private const string RightId = "full-screen-right";

    /// <summary>How long an event may take to arrive: a ceiling, waited out only by a step that fails.</summary>
    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(4);

    /// <summary>How long nothing may happen where nothing should.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(400);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "full-screen",
        "<out.txt> [--window]",
        """
        the pause during full-screen apps on a real host and two stand-in displays, with windows of another process going full
        screen, minimised, closed and ended; only on a desktop of its own, through scripts/own-desktop.py; PASS or FAIL [S-23644]
        --window   the other program of the check: it makes the windows it is told to
        """,
        run => run.Has("--window") ? OtherProgram.RunAsync() : RunAsync(run.PathArg(0)));

    private static async Task<int> RunAsync(string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        if (!OnOwnDesktop())
        {
            report.Fail("this check puts windows over whole displays: run it through scripts/own-desktop.py");
            return await report.FinishAsync().ConfigureAwait(true);
        }

        StandInDesktop? desk = null;
        Other? other = null;
        try
        {
            var state = AppState.CreateDefault();
            state.Views[0].RemoveAll(_ => true);
            var rightView = ViewState.Create("Right");
            state.Views.Add(rightView);
            var pomodoro = WidgetInstance.Create(new WidgetId("pomodoro"), new FracRect(0.05, 0.05, 0.2, 0.2));
            ScratchViews.Place(state.Views[0], pomodoro);
            ScratchViews.Place(state.Views[0], WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.5, 0.5, 0.2, 0.2)));
            ScratchViews.Place(rightView, WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.5, 0.5, 0.2, 0.2)));
            state.ShowViewOn(LeftId, state.Views[0].Id);
            state.ShowViewOn(RightId, rightView.Id);

            var leftBounds = StandInDesktop.OffScreen(1600, 900);
            var rightBounds = StandInDesktop.OffScreen(1280, 720, left: 1600);
            desk = StandInDesktop.Create(Scope, state);
            var host = desk.Host;
            var left = desk.Add(StandInDesktop.Display(LeftId, leftBounds));
            var right = desk.Add(StandInDesktop.Display(RightId, rightBounds));
            desk.Show();
            await desk.ReadyAsync("both displays", looks: false).ConfigureAwait(true);

            other = Other.Start(outPath);

            // [S-24261] The sign a paused display shows; none, and its window hidden, unless a step says otherwise.
            async Task Expect(bool leftPaused, bool rightPaused, string what, PauseSign leftSign = PauseSign.None, PauseSign rightSign = PauseSign.None)
            {
                var watch = Stopwatch.StartNew();
                while ((left.IsSuspended != leftPaused || right.IsSuspended != rightPaused || left.PauseSign != leftSign || right.PauseSign != rightSign) && watch.Elapsed < Ceiling)
                {
                    await Task.Delay(10).ConfigureAwait(true);
                }

                var after = watch.ElapsedMilliseconds;
                await Task.Delay(Quiet).ConfigureAwait(true);
                report.Expect(
                    left.IsSuspended == leftPaused && right.IsSuspended == rightPaused
                        && left.PauseSign == leftSign && right.PauseSign == rightSign
                        && Win32.IsWindowVisible(left.Hwnd) == (!leftPaused || leftSign != PauseSign.None)
                        && Win32.IsWindowVisible(right.Hwnd) == (!rightPaused || rightSign != PauseSign.None),
                    $"{what}: left {Say(left)}, right {Say(right)} (after {after} ms)");
                static string Say(DesktopWindow w) => w.IsSuspended ? w.PauseSign == PauseSign.None ? "paused" : $"paused and says so ({w.PauseSign})" : "running";
            }

            // The switch, over a video already full screen, both ways.
            await other.DoAsync($"show a {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(false, false, "the switch off, an app full screen on the left").ConfigureAwait(true);
            host.Mutate(s => s.Preferences.GameModeSuspend = true, relayout: false);
            await Expect(true, false, "switched on").ConfigureAwait(true);
            report.Expect(host.State.Preferences.GameModeSuspend, "the switch is stored");
            report.Expect(host.Suspended, "the General page says Paused now");
            host.Mutate(s => s.Preferences.GameModeSuspend = false, relayout: false);
            await Expect(false, false, "switched off").ConfigureAwait(true);
            host.Mutate(s => s.Preferences.GameModeSuspend = true, relayout: false);
            await Expect(true, false, "switched on again").ConfigureAwait(true);

            // Another window: over the video, and on the other display.
            await other.DoAsync($"show b {Rect(Inner(rightBounds))}").ConfigureAwait(true);
            await Expect(true, false, "an app used on the right").ConfigureAwait(true);
            await other.DoAsync($"move b {Rect(Inner(leftBounds))}").ConfigureAwait(true);
            await Expect(true, false, "a window over the full-screen app").ConfigureAwait(true);
            await other.DoAsync("close b").ConfigureAwait(true);
            await Expect(true, false, "that window closed").ConfigureAwait(true);

            // Every way out and in.
            await other.DoAsync("minimise a").ConfigureAwait(true);
            await Expect(false, false, "minimised").ConfigureAwait(true);
            await other.DoAsync("restore a").ConfigureAwait(true);
            await Expect(true, false, "restored").ConfigureAwait(true);
            await other.DoAsync($"move a {Rect(Inner(leftBounds))}").ConfigureAwait(true);
            await Expect(false, false, "left full screen where it stands").ConfigureAwait(true);
            await other.DoAsync($"move a {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(true, false, "went full screen where it stands").ConfigureAwait(true);
            await other.DoAsync($"move a {Rect(rightBounds)}").ConfigureAwait(true);
            await Expect(false, true, "moved to the right display").ConfigureAwait(true);
            await other.DoAsync($"quiet c {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(true, true, "a second one shown on the left without the foreground").ConfigureAwait(true);
            await other.DoAsync("hide c").ConfigureAwait(true);
            await Expect(false, true, "the second hidden").ConfigureAwait(true);
            await other.DoAsync("close a").ConfigureAwait(true);
            await Expect(false, false, "the first closed").ConfigureAwait(true);

            // What covers a display and is no full-screen app.
            await other.DoAsync($"maximised d {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(false, false, "a maximised window over the whole display").ConfigureAwait(true);
            await other.DoAsync("close d").ConfigureAwait(true);
            await other.DoAsync($"overlay e {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(false, false, "a click-through overlay").ConfigureAwait(true);
            await other.DoAsync("close e").ConfigureAwait(true);

            // [S-24261] Where a paused display can be seen it says so: through an app one sees through, and while presenting.
            await other.DoAsync($"layered h {Rect(leftBounds)} 120").ConfigureAwait(true);
            await Expect(true, false, "a full-screen app one sees through", PauseSign.FullScreen).ConfigureAwait(true);
            await PauseShot(left, "full-screen").ConfigureAwait(true);
            await other.DoAsync("close h").ConfigureAwait(true);
            await Expect(false, false, "it closed").ConfigureAwait(true);
            report.Expect(left.CardCountForCheck == 2 && left.DebugRoot is Panel { IsHitTestVisible: true }, "the sign is gone and the widgets are back");
            host.PresentingForCheck = true;
            await Expect(true, true, "presenting", PauseSign.Presenting, PauseSign.Presenting).ConfigureAwait(true);
            await PauseShot(right, "presenting").ConfigureAwait(true);
            report.Expect(right.CardCountForCheck == 0 && host.Ticker.SubscriptionCount == 0, "nothing of the widgets runs on behind it");
            await other.DoAsync($"show a {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(true, true, "the slide show opened on the left", PauseSign.None, PauseSign.Presenting).ConfigureAwait(true);
            await other.DoAsync("close a").ConfigureAwait(true);
            await Expect(true, true, "it ended, still presenting", PauseSign.Presenting, PauseSign.Presenting).ConfigureAwait(true);
            host.PresentingForCheck = false;
            await Expect(false, false, "presenting ended").ConfigureAwait(true);

            async Task PauseShot(DesktopWindow window, string why)
            {
                await desk.ReadyAsync("the sign", looks: false).ConfigureAwait(true);
                await RenderHarness.SaveAsync((Panel)window.DebugRoot, $"{outPath}.paused-{why}.png", Scope).ConfigureAwait(true);
            }

            // Show Desktop: the desktop window raised over the app, then down again.
            await other.DoAsync($"show a {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(true, false, "full screen again").ConfigureAwait(true);
            await other.DoAsync($"desktop w {Rect(leftBounds)}").ConfigureAwait(true);
            await Expect(false, false, "the desktop raised over it").ConfigureAwait(true);
            await other.DoAsync("close w").ConfigureAwait(true);
            await Expect(true, false, "the desktop down again").ConfigureAwait(true);
            await other.DoAsync("close a").ConfigureAwait(true);
            await Expect(false, false, "closed").ConfigureAwait(true);

            // [S-23641] A running timer counts on where every display is paused; everything else is taken down.
            var clocks = left.CardCountForCheck;
            report.Expect(clocks == 2, $"the left display has its {clocks} widgets back");
            var card = left.CardFor(pomodoro.Id);
            var keys = card?.View as IWidgetKeys;
            report.Expect(keys?.HandleKey(WidgetKey.Space) == true && card!.KeepsTime, "a pomodoro is started");
            await other.DoAsync($"show a {Rect(leftBounds)}").ConfigureAwait(true);
            await other.DoAsync($"show b {Rect(rightBounds)}").ConfigureAwait(true);
            await Expect(true, true, "both displays covered").ConfigureAwait(true);
            report.Expect(left.CardCountForCheck == 1 && ReferenceEquals(left.CardFor(pomodoro.Id), card), "only the running pomodoro is kept");
            report.Expect(right.CardCountForCheck == 0, "nothing is kept on the right");
            report.Expect(host.Ticker.SubscriptionCount == 1, $"one subscription on the ticker: {host.Ticker.SubscriptionCount}");
            var fired = 0;
            using (host.Ticker.Subscribe(TimeSpan.FromSeconds(1), () => fired++))
            {
                await Task.Delay(TimeSpan.FromSeconds(2.5)).ConfigureAwait(true);
            }

            report.Expect(fired >= 3, $"the ticker runs on for it: {fired} ticks in 2.5 s");
            await other.DoAsync("close b").ConfigureAwait(true);
            await other.DoAsync("close a").ConfigureAwait(true);
            await Expect(false, false, "both gone").ConfigureAwait(true);
            report.Expect(ReferenceEquals(left.CardFor(pomodoro.Id), card) && card!.KeepsTime, "the pomodoro is the same one, still running");
            keys!.HandleKey(WidgetKey.Space);

            // With no timer running the ticker rests too, and wakes.
            await other.DoAsync($"show a {Rect(leftBounds with { Right = rightBounds.Right })}").ConfigureAwait(true);
            await Expect(true, true, "one window over both displays").ConfigureAwait(true);
            fired = 0;
            using (host.Ticker.Subscribe(TimeSpan.FromSeconds(1), () => fired++))
            {
                await Task.Delay(TimeSpan.FromSeconds(1.5)).ConfigureAwait(true);
                report.Expect(fired == 1, $"the ticker rests: only the first call, {fired}");

                // The program ends without closing anything, as in a crash.
                other.Kill();
                await Expect(false, false, "the program ended").ConfigureAwait(true);
                report.Expect(fired >= 2, "the ticker woke and called at once");
            }

            // Edit mode, and its surface over the display, is no full-screen app; an app going full screen ends it.
            other.Dispose();
            other = Other.Start(outPath);
            host.SetEditMode(true);
            await Expect(false, false, "edit mode").ConfigureAwait(true);
            await other.DoAsync($"show a {Rect(rightBounds)}").ConfigureAwait(true);
            await Expect(false, true, "an app full screen on the right during edit mode").ConfigureAwait(true);
            report.Expect(!host.EditMode, "edit mode ended with it");
            host.SetEditMode(true);
            await Expect(false, true, "edit mode entered again on the left").ConfigureAwait(true);
            host.SetEditMode(false);
            other.Kill();
            await Expect(false, false, "all back").ConfigureAwait(true);
            report.Expect(left.CardCountForCheck == 2 && right.CardCountForCheck == 1, "every widget is there again");

            // [S-23906] The switch off: what covers the widgets keeps them from being drawn, and nothing else does.
            host.Mutate(s => s.Preferences.GameModeSuspend = false, relayout: false);
            other.Dispose();
            other = Other.Start(outPath);
            var work = left.Monitor.WorkArea;
            var drawn = 0;
            using var sighted = host.Ticker.CatchFaults(static _ => { }, left.Sight);
            using var second = host.Ticker.Subscribe(TimeSpan.FromSeconds(1), () => drawn++);

            async Task Sees(bool seen, string what)
            {
                var watch = Stopwatch.StartNew();
                while ((left.Sight.Look() != seen || !right.Sight.Look()) && watch.Elapsed < TimeSpan.FromSeconds(7))
                {
                    await Task.Delay(50).ConfigureAwait(true);
                }

                var after = watch.ElapsedMilliseconds;
                await Task.Delay(Quiet).ConfigureAwait(true);
                var from = drawn;
                await Task.Delay(TimeSpan.FromSeconds(1.2)).ConfigureAwait(true);
                report.Expect(left.Sight.Look() == seen && right.Sight.Look() && drawn > from == seen, $"{what}: the left display {(left.Sight.Seen ? "in sight" : "covered")}, {drawn - from} draws in 1.2 s (after {after} ms)");
            }

            await Sees(true, "nothing over the widgets").ConfigureAwait(true);
            await other.DoAsync($"maximised d {Rect(work)}").ConfigureAwait(true);
            await Sees(false, "a maximised window").ConfigureAwait(true);
            await other.DoAsync($"move d {Rect(Inner(leftBounds))}").ConfigureAwait(true);
            await Sees(true, "made smaller where it stands").ConfigureAwait(true);
            await other.DoAsync($"move d {Rect(work)}").ConfigureAwait(true);
            await Sees(false, "made as large again").ConfigureAwait(true);
            await other.DoAsync("minimise d").ConfigureAwait(true);
            await Sees(true, "minimised").ConfigureAwait(true);
            await other.DoAsync("close d").ConfigureAwait(true);
            await other.DoAsync($"overlay e {Rect(leftBounds)}").ConfigureAwait(true);
            await Sees(true, "an overlay one sees through").ConfigureAwait(true);
            await other.DoAsync("close e").ConfigureAwait(true);
            await other.DoAsync($"layered f {Rect(work)} 255").ConfigureAwait(true);
            await Sees(false, "a layered window that is opaque, as a browser's is").ConfigureAwait(true);
            await other.DoAsync("close f").ConfigureAwait(true);
            await other.DoAsync($"layered g {Rect(work)} 200").ConfigureAwait(true);
            await Sees(true, "a translucent window").ConfigureAwait(true);
            await other.DoAsync("close g").ConfigureAwait(true);

            // [S-23908] Nobody at the PC, and back.
            host.AwayForCheck(true);
            var atRest = drawn;
            await Task.Delay(TimeSpan.FromSeconds(2.2)).ConfigureAwait(true);
            report.Expect(drawn == atRest && !left.Sight.Look(), $"locked: {drawn - atRest} draws in 2.2 s");
            host.AwayForCheck(false);
            report.Expect(drawn > atRest, "unlocked: drawn at once");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            other?.Dispose();
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>An ordinary window's place on a display.</summary>
    private static Win32.Rect Inner(Win32.Rect display)
        => new() { Left = display.Left + 100, Top = display.Top + 100, Right = display.Left + 700, Bottom = display.Top + 500 };

    private static string Rect(Win32.Rect r) => string.Create(CultureInfo.InvariantCulture, $"{r.Left} {r.Top} {r.Right - r.Left} {r.Bottom - r.Top}");

    /// <summary>Whether this thread's windows are on the desktop <c>scripts/own-desktop.py</c> made, by its name.</summary>
    internal static bool OnOwnDesktop() => DesktopName().StartsWith("ThemiaCheck", StringComparison.Ordinal);

    private static unsafe string DesktopName()
    {
        const int uoiName = 2;
        Span<char> name = stackalloc char[128];
        fixed (char* at = name)
        {
            return GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), uoiName, at, (uint)(name.Length * sizeof(char)), out _)
                ? new string(at)
                : string.Empty;
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll")]
    private static partial nint GetThreadDesktop(uint threadId);

    /// <summary>What Explorer calls for its desktop window; only a desktop with no shell takes it, so never the user's.</summary>
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetShellWindow(nint hwnd);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetUserObjectInformationW(nint handle, int index, void* info, uint length, out uint needed);

    /// <summary>The other program, driven line by line over its input; each line is answered once it is done.</summary>
    internal sealed class Other : IDisposable
    {
        private readonly Process _process;

        private Other(Process process) => _process = process;

        public static Other Start(string outPath)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
            foreach (var argument in new[] { "--check", "full-screen", outPath + ".other", "--window" })
            {
                start.ArgumentList.Add(argument);
            }

            return new Other(Process.Start(start) ?? throw new InvalidOperationException("the check's other program did not start"));
        }

        public async Task DoAsync(string line)
        {
            await _process.StandardInput.WriteLineAsync(line).ConfigureAwait(true);
            await _process.StandardInput.FlushAsync().ConfigureAwait(true);

            // The app's own lines may stand between: only the answer counts.
            while (await _process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(true) is { } said)
            {
                if (said == "done " + line)
                {
                    return;
                }
            }

            throw new InvalidOperationException($"the check's other program ended at '{line}'");
        }

        public void Kill()
        {
            if (!_process.HasExited)
            {
                _process.Kill();
                _process.WaitForExit();
            }
        }

        public void Dispose()
        {
            Kill();
            _process.Dispose();
        }
    }

    /// <summary>The check's other program: plain windows, made and moved as its input says.</summary>
    private static class OtherProgram
    {
        private const uint WsOverlappedWindow = 0x00CF0000;
        private const uint WsMaximize = 0x01000000;
        private const uint WsExLayered = 0x00080000;
        private const int SwMinimise = 6;
        private const int SwRestore = 9;
        private const int SwHide = 0;
        private const int SwShow = 5;

        private static readonly Dictionary<string, nint> Windows = [];

        public static async Task<int> RunAsync()
        {
            if (!OnOwnDesktop())
            {
                Log.Error(Scope, "the check's other program covers whole displays: only on a desktop of its own");
                return 1;
            }

            OffDesktop.Leave();
            Register("ThemiaCheckApp");

            // The desktop layer by its class, on this check's own desktop alone.
            Register("WorkerW");
            Register("Progman");
            Register("Shell_TrayWnd");
            while (await Task.Run(Console.In.ReadLine).ConfigureAwait(true) is { } line)
            {
                var words = line.Split(' ');
                Do(words[0], words[1], [.. words.Skip(2).Select(w => int.Parse(w, CultureInfo.InvariantCulture))]);
                Console.WriteLine("done " + line);
                await Console.Out.FlushAsync().ConfigureAwait(true);
            }

            return 0;
        }

        private static void Do(string what, string name, int[] at)
        {
            switch (what)
            {
                case "show":
                    Front(Create(name, "ThemiaCheckApp", Win32.WsPopup, 0, at));
                    break;
                case "quiet":
                    Win32.ShowWindow(Create(name, "ThemiaCheckApp", Win32.WsPopup, 0, at), Win32.SwShowNoActivate);
                    break;
                case "overlay":
                    Win32.ShowWindow(Create(name, "ThemiaCheckApp", Win32.WsPopup, Win32.WsExTransparent | WsExLayered | Win32.WsExTopmost, at), Win32.SwShowNoActivate);
                    break;
                case "layered":
                    var layered = Create(name, "ThemiaCheckApp", Win32.WsPopup, WsExLayered, at);
                    if (!Win32.SetLayeredWindowAttributes(layered, 0, (byte)at[4], 2))
                    {
                        throw new InvalidOperationException($"SetLayeredWindowAttributes failed (win32 {Marshal.GetLastWin32Error()})");
                    }

                    Front(layered);
                    break;
                case "desktop":
                    Front(Create(name, "WorkerW", Win32.WsPopup, 0, at));
                    break;
                case "shell":
                    // [S-24685] What Explorer does at its start: its desktop window, registered as the shell's.
                    var shell = Create(name, "Progman", Win32.WsPopup, 0, at);
                    Win32.ShowWindow(shell, Win32.SwShowNoActivate);
                    if (!SetShellWindow(shell))
                    {
                        throw new InvalidOperationException($"SetShellWindow failed (win32 {Marshal.GetLastWin32Error()})");
                    }

                    break;
                case "taskbar":
                    // [S-25087] As the shell's own: over everything, at a display's edge.
                    Win32.ShowWindow(Create(name, "Shell_TrayWnd", Win32.WsPopup, Win32.WsExTopmost, at), Win32.SwShowNoActivate);
                    break;
                case "namesake":
                    // [S-24685] A window of the desktop's class that is not the desktop, over everything, shown or not (its fifth number).
                    var namesake = Create(name, "Progman", Win32.WsPopup, 0, at);
                    if (at[4] != 0)
                    {
                        Win32.ShowWindow(namesake, Win32.SwShowNoActivate);
                    }

                    Order(namesake, 0);
                    break;
                case "topmost":
                    Order(Windows[name], Win32.HwndTopmost);
                    break;
                case "bottom":
                    Order(Windows[name], Win32.HwndNoTopmost);
                    Order(Windows[name], Win32.HwndBottom);
                    break;
                case "front":
                    Win32.SetForegroundWindow(Windows[name]);
                    break;
                case "maximised":
                    // Its size is this display's own, not the PC's: put there while it stays maximised.
                    var window = Create(name, "ThemiaCheckApp", WsOverlappedWindow | WsMaximize, 0, at);
                    Front(window);
                    Place(window, at);
                    break;
                case "move":
                    Place(Windows[name], at);
                    break;
                case "minimise":
                    Win32.ShowWindow(Windows[name], SwMinimise);
                    break;
                case "restore":
                    Win32.ShowWindow(Windows[name], SwRestore);
                    break;
                case "hide":
                    Win32.ShowWindow(Windows[name], SwHide);
                    break;
                case "close":
                    Windows.Remove(name, out var closed);
                    Win32.DestroyWindow(closed);
                    break;
                default:
                    throw new InvalidOperationException($"no window step '{what}'");
            }
        }

        private static nint Create(string name, string className, uint style, uint exStyle, int[] at)
        {
            var hwnd = Win32.CreateWindowEx(exStyle, className, "Themia check " + name, style, at[0], at[1], at[2], at[3], 0, 0, Win32.GetModuleHandle(null), 0);
            return Windows[name] = hwnd != 0 ? hwnd : throw new InvalidOperationException($"no window (win32 {Marshal.GetLastWin32Error()})");
        }

        private static void Front(nint hwnd)
        {
            Win32.ShowWindow(hwnd, SwShow);
            Win32.SetForegroundWindow(hwnd);
        }

        private static void Order(nint hwnd, nint after)
        {
            if (!Win32.SetWindowPos(hwnd, after, 0, 0, 0, 0, Win32.SwpNoActivate | Win32.SwpNoMove | Win32.SwpNoSize))
            {
                throw new InvalidOperationException($"the window did not move in the z-order (win32 {Marshal.GetLastWin32Error()})");
            }
        }

        private static void Place(nint hwnd, int[] at)
            => Win32.SetWindowPos(hwnd, 0, at[0], at[1], at[2], at[3], Win32.SwpNoActivate | Win32.SwpNoZOrder);

        private static unsafe void Register(string className)
        {
            fixed (char* name = className)
            {
                var wc = new Win32.WndClassEx
                {
                    Size = (uint)sizeof(Win32.WndClassEx),
                    WndProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&WndProc,
                    Instance = Win32.GetModuleHandle(null),
                    ClassName = (nint)name,
                };
                if (Win32.RegisterClassEx(ref wc) == 0)
                {
                    throw new InvalidOperationException($"RegisterClassEx failed for {className} (win32 {Marshal.GetLastWin32Error()})");
                }
            }
        }

        [UnmanagedCallersOnly]
        private static nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam) => Win32.DefWindowProc(hwnd, msg, wParam, lParam);
    }
}
#endif
