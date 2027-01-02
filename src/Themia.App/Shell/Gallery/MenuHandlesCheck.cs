#if DEBUG
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25166] Debug only: <c>Themia.exe --check menu-handles &lt;out.txt&gt; [--times n]</c>. One menu opened and closed again and again as a right-click
/// opens it, in a popup window of its own: the windows and the handles of Windows' own this process holds, before, on the way and after.
/// What one more menu leaves for good would grow for as long as Themia runs. PASS or FAIL.
/// </summary>
internal static partial class MenuHandlesCheck
{
    private const string Scope = "menu-handles";

    /// <summary>What may be left after all of them: what Windows keeps once, not for each menu.</summary>
    private const int Allowed = 40;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt> [--times n]",
        "a menu with a bar, one with a search box and one without opened and closed 200 times each: the windows and handles left behind; PASS or FAIL [S-25166]",
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var report = new CheckReport(Scope, run.PathArg(0));
        var times = int.TryParse(run.Option("--times"), out var asked) && asked > 0 ? asked : 200;
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutAppThemeInForce();
            var root = new Grid { Background = new SolidColorBrush(Microsoft.UI.Colors.Gray) };
            harness.MakeWindow("Themia menu handles check", root).Show(600, 600);
            await RenderHarness.SettleAsync(root, Scope).ConfigureAwait(true);

            static void Nothing()
            {
            }

            ItemMenuEntry[] list = [new(Glyphs.Open, "Open", Nothing), new(Glyphs.Folder, "Show", Nothing)];
            ItemMenuEntry[] bar = [new(Glyphs.Copy, "Copy", Nothing, Quick: QuickCommand.Copy), new(Glyphs.Settings, "Settings", Nothing, Quick: QuickCommand.Settings), .. list];
            (string, Action)[] menus =
            [
                ("a menu with a bar", () => _ = ItemMenu.ShowAt(root, new Point(40, 40), bar)),
                ("a menu with a search box", () => _ = ItemMenu.OpenSearched(root, bar, _ => [true, true, true, true], static _ => 2, static _ => { }, null, new Point(40, 40))),
                ("a menu without a bar", () => _ = ItemMenu.ShowAt(root, new Point(40, 40), list)),
            ];
            foreach (var (name, open) in menus)
            {
                // What Windows makes once, for the first ones.
                await OpenAsync(root, open, 20).ConfigureAwait(true);
                var before = await HeldAsync().ConfigureAwait(true);
                report.Say($"     {name}, after 20: {before}");
                for (var done = 0; done < times; done += 50)
                {
                    await OpenAsync(root, open, Math.Min(50, times - done)).ConfigureAwait(true);
                    report.Say($"     {name}, {Math.Min(times, done + 50)} more, nothing collected: {Count()}");
                }

                var after = await HeldAsync().ConfigureAwait(true);
                report.Expect(_opened == times + 20, $"{name}: {_opened} of {times + 20} came on screen");
                _opened = 0;
                report.Expect(after.User - before.User <= Allowed && after.Windows - before.Windows <= Allowed, $"{name} {times} times: {after}, {(after.User - before.User) / (double)times:0.00} a menu left");
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>How many came on screen: one that never opened leaves nothing either.</summary>
    private static int _opened;

    private static async Task OpenAsync(Grid root, Action open, int times)
    {
        for (var i = 0; i < times; i++)
        {
            open();
            for (var frame = 0; frame < 60 && VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot).Count == 0; frame++)
            {
                await RenderSettle.FramesAsync(1).ConfigureAwait(true);
            }

            _opened += VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot).Count > 0 ? 1 : 0;
            await RenderSettle.FramesAsync(2).ConfigureAwait(true);
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot))
            {
                popup.IsOpen = false;
            }

            _ = await RenderSettle.PopupsClosedAsync(root.XamlRoot, Scope).ConfigureAwait(true);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
        }
    }

    /// <summary>What is held once everything let go is collected: what stays is left for good.</summary>
    private static async Task<Held> HeldAsync()
    {
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await RenderSettle.FramesAsync(5).ConfigureAwait(true);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
        }

        return Count();
    }

    private static unsafe Held Count()
    {
        _names.Clear();
        _ = EnumThreadWindows(GetCurrentThreadId(), (nint)(delegate* unmanaged<nint, nint, int>)&OnWindow, 0); // ignore: none is an answer too
        return new Held(
            (int)GetGuiResources(-1, 1),
            (int)GetGuiResources(-1, 0),
            System.Diagnostics.Process.GetCurrentProcess().HandleCount,
            _names.Count,
            string.Join(", ", _names.GroupBy(static n => n).OrderByDescending(static g => g.Count()).Take(6).Select(static g => $"{g.Key} {g.Count()}")));
    }

    private sealed record Held(int User, int Gdi, int All, int Windows, string Which)
    {
        public override string ToString() => $"user {User}, gdi {Gdi}, handles {All}, windows {Windows} ({Which})";
    }

    private static readonly List<string> _names = [];

    [UnmanagedCallersOnly]
    private static unsafe int OnWindow(nint window, nint context)
    {
        try
        {
            var name = stackalloc char[128];
            _names.Add(new string(name, 0, Win32.GetClassName(window, name, 128)));
        }
        catch (Exception ex)
        {
            Themia.Core.Diagnostics.Log.Warn(Scope, "a window could not be counted", ex);
        }

        return 1;
    }

    /// <summary>The USER (1) or GDI (0) objects of a process; -1 is this one.</summary>
    [LibraryImport("user32.dll")]
    private static partial uint GetGuiResources(nint process, uint which);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumThreadWindows(uint thread, nint callback, nint context);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();
}
#endif
