#if DEBUG
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services.Files;
using Themia.App.Widgets;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25155] Debug only: <c>Themia.exe --check lasso-bench &lt;out.txt&gt; [--frames n] [--icons a,b,c]</c>: what a selection rectangle's
/// pointer moves cost on real surfaces off-screen (<see cref="StandInDesktop"/>, a detached store, files of the check's own). Icons in
/// rows and two fences on one display and across two; a path out over all of them and back, twice, at 2 and at 16 moves a frame (a mouse
/// of 125 Hz and of 1000 Hz on a 60 Hz display), then the same in edit mode. Each row: the UI thread's time per move (median, 95th percentile,
/// worst), its processor time per move, the layout a frame then takes, what a move allocates, the times the whole desktop was told to
/// draw again, the frames that came late, and what the press and the rectangle's first move took.
/// <para>
/// It fails on counts alone, never on a time: a whole repaint of the desktop while the rectangle moves, a move that touches nothing new
/// and allocates all the same, or an icon drawn otherwise than it is picked. The synthetic path enters where the pointer's event does; the way from the mouse to that event and from
/// the frame to the glass is not in it.
/// </para>
/// </summary>
internal static partial class LassoBench
{
    private const string Scope = "lasso-bench";
    private const string DisplayId = "lasso-bench-display";

    /// <summary>A frame that took longer than a 60 Hz one by more than the timer's jitter.</summary>
    private const double LateMs = 25;

    /// <summary>What a move that touches nothing new may allocate, in bytes: the pointer's own event args and no list, set or string of the desktop's.</summary>
    private const long StillBytes = 1024;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "lasso-bench",
        "<out.txt> [--frames n] [--icons a,b,c]",
        """
        what a selection rectangle's pointer moves cost on real surfaces with 10, 100 and 300 icons, on one display and across two, at
        2 and 16 moves a frame, and in edit mode; fails on a whole repaint or needless allocation per move, never on a time [S-25155]
        --frames n     the path's frames (90)
        --icons a,b,c  how many icons (10,100,300)
        """,
        run => RunAsync(
            run.PathArg(0),
            DragBench.Count(run, "--frames", 90),
            [.. (run.Option("--icons") ?? "10,100,300").Split(',').Select(n => int.TryParse(n, out var count) && count > 0 ? count : throw run.Usage($"--icons {n}: whole numbers of at least 1"))]));

    private static async Task<int> RunAsync(string outPath, int frames, IReadOnlyList<int> counts)
    {
        var report = new CheckReport(Scope, outPath);
        var folder = Path.Combine(Path.GetTempPath(), "themia-lasso-bench-files");
        try
        {
            _ = Directory.CreateDirectory(folder); // ignore: the folder's own facts
            report.Say("lasso-bench: wall ms per move med   p95   max | cpu us/move, rest of a frame | layout ms/frame med p95 | bytes/move | repaints | late frames | press ms, first move ms");
            foreach (var displays in new[] { 1, 2 })
            {
                foreach (var icons in counts)
                {
                    await SceneAsync(report, folder, icons, displays, frames).ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                report.Say($"lasso-bench: {folder} could not be removed: {ex.Message}");
            }
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>One desktop of <paramref name="icons"/> icons over <paramref name="displays"/> displays: the locked band at both rates, the edit lasso at the slower.</summary>
    private static async Task SceneAsync(CheckReport report, string folder, int icons, int displays, int frames)
    {
        var state = new AppState();
        var items = new List<DesktopItem>();
        for (var d = 0; d < displays; d++)
        {
            var view = ViewState.Create($"Lasso {d + 1}");
            state.Views.Add(view);
            state.ActiveViewId = state.Views[0].Id;
            state.ShowViewOn($"{DisplayId}-{d}", view.Id);
            foreach (var x in new[] { 0.05, 0.5 })
            {
                ScratchViews.Place(view, WidgetInstance.Create(new WidgetId("fence"), new FracRect(x, 0.82, 0.4, 0.12)));
            }

            var here = (icons / displays) + (d < icons % displays ? 1 : 0);
            for (var i = 0; i < here; i++)
            {
                var path = Path.Combine(folder, $"Item {d}-{i:000}.txt");
                await File.WriteAllTextAsync(path, string.Empty).ConfigureAwait(true);
                items.Add(new DesktopItem(path, Path.GetFileName(path), DesktopItemKind.File));
                var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.02 + (i % 20 * 0.048), 0.02 + (i / 20 * 0.052), 0.044, 0.048));
                ((IDesktopItemConfig)icon.Config).Item = path;
                ScratchViews.Place(view, icon);
            }
        }

        var desk = StandInDesktop.Create(Scope, state);
        var host = desk.Host;
        try
        {
            desk.UseCheckButton(static () => false);
            for (var d = 0; d < displays; d++)
            {
                _ = desk.Add(StandInDesktop.Display($"{DisplayId}-{d}", StandInDesktop.OffScreen(1920, 1080, left: d * 1920))); // ignore: kept by the stand-in
            }

            host.StartDeskForCheck(start: true);
            HostDesktopItems.Instance.AdoptForCheck(items);
            desk.Show();
            _ = await desk.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true); // ignore: said loudly itself

            var surface = desk.Surfaces[0];
            var name = $"{icons,3} icons, {displays} display{(displays > 1 ? "s" : " ")}";
            await PathAsync(report, desk, surface, displays, frames, 2, $"{name}, 125 Hz ").ConfigureAwait(true);
            await PathAsync(report, desk, surface, displays, frames, 16, $"{name}, 1000 Hz").ConfigureAwait(true);
            host.SetEditMode(true);
            _ = await desk.ReadyAsync("edit mode", looks: false).ConfigureAwait(true); // ignore: said loudly itself
            await PathAsync(report, desk, surface, 1, frames, 2, $"{name}, edit   ").ConfigureAwait(true);
        }
        finally
        {
            host.StartDeskForCheck(start: false);
            HostDesktopItems.Instance.AdoptForCheck([]);
            desk.Dispose();
        }
    }

    private static async Task PathAsync(CheckReport report, StandInDesktop desk, DesktopWindow surface, int displays, int frames, int events, string name)
    {
        var metrics = surface.Metrics;
        Point At(double t)
        {
            // Out to the far corner and back, twice: the icons come in and leave again, the corner eased as a hand's.
            var out1 = (1 - Math.Cos(4 * Math.PI * t)) / 2;
            return new Point(metrics.Width * (0.012 + (out1 * ((0.96 * displays) + 0.01))), metrics.Height * (0.012 + (out1 * 0.95)));
        }

        var repaints = 0;
        void Repainted() => repaints++;
        List<double> moves = new(frames * events), layouts = new(frames), gaps = new(frames);
        var (cycles, bytes, total) = (0UL, 0L, 0);

        var started = Stopwatch.GetTimestamp();
        surface.PressBandForCheck(new Point(metrics.Width * 0.005, metrics.Height * 0.005));
        var press = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        await NextFrameAsync().ConfigureAwait(true);

        started = Stopwatch.GetTimestamp();
        surface.BandToForCheck(At(0));
        var first = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        await NextFrameAsync().ConfigureAwait(true);

        HostDesktopItems.Instance.Changed += Repainted;
        try
        {
            var (last, whole) = (Stopwatch.GetTimestamp(), Cycles());
            for (var frame = 0; frame < frames; frame++)
            {
                for (var e = 1; e <= events; e++)
                {
                    var at = At((frame + ((double)e / events)) / frames);
                    var (beforeCycles, beforeBytes) = (Cycles(), GC.GetAllocatedBytesForCurrentThread());
                    started = Stopwatch.GetTimestamp();
                    surface.BandToForCheck(at);
                    moves.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                    cycles += Cycles() - beforeCycles;
                    bytes += GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
                    total++;
                }

                started = Stopwatch.GetTimestamp();
                foreach (var shown in desk.Surfaces)
                {
                    shown.DebugRoot.UpdateLayout();
                }

                layouts.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                await NextFrameAsync().ConfigureAwait(true);
                var now = Stopwatch.GetTimestamp();
                gaps.Add(Stopwatch.GetElapsedTime(last, now).TotalMilliseconds);
                last = now;
            }

            var (moved, rest) = (repaints, Cycles() - whole - cycles);

            // The pointer a hair further, touching nothing new.
            var still = At(0.25);
            surface.BandToForCheck(still);
            var before = GC.GetAllocatedBytesForCurrentThread();
            const int Stills = 50;
            for (var i = 1; i <= Stills; i++)
            {
                surface.BandToForCheck(new Point(still.X - (i * 0.01), still.Y - (i * 0.01)));
            }

            var idle = (GC.GetAllocatedBytesForCurrentThread() - before) / Stills;
            report.Say($"{name} {Of(moves, 0.5),8:0.000} {Of(moves, 0.95),8:0.000} {moves.Max(),8:0.000} | {cycles / (double)total / CyclesPerUs(),8:0.0} {rest / (double)frames / CyclesPerUs(),7:0} | {Of(layouts, 0.5),6:0.000} {Of(layouts, 0.95),6:0.000} | "
                + $"{bytes / total,8} (still {idle,6}) | {moved,5} | {gaps.Count(g => g > LateMs),3}/{frames} | {press:0.00}, {first:0.00}");
            if (!desk.Host.EditMode)
            {
                // Half way out some icons are in it and some are not: those picked are those that look it, on every display.
                surface.BandToForCheck(At(0.125));
                var cards = desk.Surfaces.SelectMany(s => s.Layout.Widgets.Where(w => w.Config is IDesktopItemConfig).Select(w => s.CardFor(w.Id)).OfType<WidgetCard>().Select(c => (Surface: s, Card: c))).ToList();
                var wrong = cards.Count(c => c.Surface.IsSelected(c.Card) != LooksPicked(c.Card));
                report.Expect(wrong == 0, $"{name}: {cards.Count(c => c.Surface.IsSelected(c.Card))} of {cards.Count} icons picked half way, {wrong} drawn otherwise than they are");
            }

            report.Expect(repaints == 0, $"{name}: the whole desktop told to draw again {repaints} times while the rectangle moved");
            report.Expect(idle <= StillBytes, $"{name}: a move that touches nothing new allocates {idle} bytes");
        }
        finally
        {
            HostDesktopItems.Instance.Changed -= Repainted;
            surface.EndBandForCheck();
        }

        await NextFrameAsync().ConfigureAwait(true);
    }

    /// <summary>Whether the icon under <paramref name="at"/> wears a highlight: its mark's fill is not clear.</summary>
    private static bool LooksPicked(DependencyObject at)
    {
        if (at is Panel panel && SelectionChrome.HearsForCheck(panel))
        {
            return panel.Children.OfType<Border>().FirstOrDefault(b => b.Child is null)?.Background is SolidColorBrush { Color.A: > 0 };
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            if (LooksPicked(VisualTreeHelper.GetChild(at, i)))
            {
                return true;
            }
        }

        return false;
    }

    private static double Of(List<double> values, double part) => values.Order().ElementAt(Math.Min(values.Count - 1, (int)(values.Count * part)));

    private static ulong Cycles()
    {
        // ignore: a counter Windows cannot read leaves zero, and the row says zero.
        _ = QueryThreadCycleTime(GetCurrentThread(), out var cycles);
        return cycles;
    }

    private static double _cyclesPerUs;
    private static int _spins;

    /// <summary>The cycle counter's rate: the fastest of a few short spins (one the machine preempted counts fewer).</summary>
    private static double CyclesPerUs()
    {
        for (; _spins < 5; _spins++)
        {
            var (from, started) = (Cycles(), Stopwatch.GetTimestamp());
            while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < 5)
            {
            }

            _cyclesPerUs = Math.Max(_cyclesPerUs, (Cycles() - from) / Stopwatch.GetElapsedTime(started).TotalMicroseconds);
        }

        return _cyclesPerUs;
    }

    private static Task NextFrameAsync()
    {
        var done = new TaskCompletionSource();
        void OnRendering(object? sender, object args)
        {
            CompositionTarget.Rendering -= OnRendering;
            done.TrySetResult();
        }

        CompositionTarget.Rendering += OnRendering;
        return done.Task;
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentThread();

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryThreadCycleTime(nint thread, out ulong cycles);
}
#endif
