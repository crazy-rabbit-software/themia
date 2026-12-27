#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23900]..[S-23903] Debug only: <c>Themia.exe --check resources &lt;out.txt&gt; [--part rest|edit|move|switch|gallery|cpu]</c>. What Themia
/// costs while it runs in the background: a real host with a surface on each of two stand-in displays of 3840x2160, a full
/// desktop on each, the wallpaper behind them. The memory by owner and the graphics memory, at rest and after edit mode, view
/// switches and the gallery; the processor time and the wake-ups of every thread over a minute in which nobody touches it.
/// Nothing is collected by force before a figure is judged: what is measured is what the app would hold.
/// </summary>
internal static class ResourceCheck
{
    private const string Scope = "resource-check";
    private const string LeftId = "resource-check-left";
    private const string RightId = "resource-check-right";
    private const double Mb = 1024.0 * 1024.0;

    /// <summary>
    /// [S-23903] What each part may hold in private memory (MB): at rest, and half a minute after what it does. Measured on the published
    /// build and a tenth or so over that; a figure over its budget is a leak or a new cost to find, not a number to raise.
    /// </summary>
    private static readonly Dictionary<string, int> MemoryBudgets = new() { ["rest"] = 235, ["edit"] = 245, ["move"] = 245, ["switch"] = 270, ["gallery"] = 300 };

    /// <summary>
    /// [S-24302] The graphics memory's budgets, MB counted as this process's own: what a page or a grid leaves with the graphics
    /// card stays for as long as Themia runs, and no figure of the process shows it. A run has up to 64 MB
    /// more than the next: whether Windows gave the two surfaces a third buffer.
    /// </summary>
    private static readonly Dictionary<string, int> GraphicsBudgets = new() { ["rest"] = 280, ["edit"] = 340, ["move"] = 320, ["switch"] = 370, ["gallery"] = 390 };

    /// <summary>[S-23903] The processor's budgets: milliseconds a minute and wake-ups a second (about 125 of those are the graphics driver's own), for a build published with <c>-p:Optimize=true</c>.</summary>
    private static readonly Dictionary<string, (int Ms, int Wakes)> CpuBudgets = new() { ["in sight"] = (2400, 300), ["covered by a window"] = (1600, 260), ["nobody at the PC"] = (300, 180) };

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "resources",
        "<out.txt> [--part rest|edit|move|switch|gallery|cpu] [--seconds n] [--times n] [--widgets a,b|all|none] [--icons n] [--wallpaper <picture>|none] [--glass] [--smooth] [--covered|--away] [--detail]",
        """
        what Themia costs in the background, on two stand-in displays of 3840x2160 with a full desktop each: memory by owner and
        graphics memory, processor time and wake-ups by thread; PASS or FAIL against its budgets [S-23900]
        --part rest|edit|move|switch|gallery|cpu   memory at rest; after edit mode; after a widget is moved; after ten view switches; after the widget gallery; the processor at rest
        --seconds n            how long the processor is watched (60)
        --times n              how often the widget gallery is opened and closed (1): what stays once, or every time
        --widgets a,b|all|none these kinds alone on the left display, the right one empty: what one kind costs; all: every kind there is,
                               over both displays; no budget then
        --icons n              how many desktop icons a display has (40)
        --wallpaper <picture>  the picture behind the cards (Windows' own); none: no frost
        --glass                Liquid glass cards; --smooth: Smooth graphs on; no budget with either
        --covered              a window over both displays; --away: the session locked
        --detail               every thread that worked, and the largest allocations
        """,
        RunAsync);

    /// <summary>Every kind but the desktop's own icons, which stand on every desktop here.</summary>
    private static IReadOnlyList<string> Every => _every ??= [.. ModuleCatalog.Widgets.Select(k => k.Id.Value).Where(id => id != "desktopItem")];

    /// <summary>Made when asked: the command is listed before the modules are.</summary>
    private static IReadOnlyList<string>? _every;

    /// <summary>Whether this is the published build: one that runs from its assemblies has them beside it.</summary>
    private static bool Published => !File.Exists(Path.Combine(AppContext.BaseDirectory, "Themia.dll"));

    private sealed record Options(string Part, int Seconds, int Times, IReadOnlyList<string>? Widgets, int Icons, string? Wallpaper, bool Detail, string? Unseen, bool Judged);

    private static async Task<int> RunAsync(RenderRun run)
    {
        static int Whole(RenderRun run, string option, int fallback)
            => run.Option(option) is not { } given ? fallback
                : int.TryParse(given, out var value) && value >= 0 ? value
                : throw run.Usage($"{option} {given}: a whole number");
        var wallpaper = run.Option("--wallpaper") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Wallpaper\Windows\img0.jpg");
        var options = new Options(
            run.Option("--part") ?? "rest",
            Whole(run, "--seconds", 60),
            Whole(run, "--times", 1),
            run.Option("--widgets") is not { } named ? null : named == "none" ? [] : named == "all" ? Every : named.Split(','),
            Whole(run, "--icons", 40),
            wallpaper == "none" || !File.Exists(wallpaper) ? null : wallpaper,
            run.Has("--detail"),
            run.Has("--covered") ? "--covered" : run.Has("--away") ? "--away" : null,
            Published && !run.Has("--smooth") && !run.Has("--glass") && run.Option("--widgets") is null && run.Option("--icons") is null && run.Option("--wallpaper") is null);

        var report = new CheckReport(Scope, run.PathArg(0));
        StandInDesktop? desk = null;
        IDisposable? picture = null;
        try
        {
            var left = Desktop("Left", other: false, options);
            var right = options.Widgets is null || ReferenceEquals(options.Widgets, Every) ? Desktop("Right", other: true, options) : ViewState.Create("Right");
            var second = Desktop("Second", other: true, options);
            var state = new AppState { Views = [left, right, second], ActiveViewId = left.Id };
            state.Design.SmoothGraphs = run.Has("--smooth");
            state.Design.Material = run.Has("--glass") ? CardMaterial.LiquidGlass : CardMaterial.Solid;
            state.ShowViewOn(LeftId, left.Id);
            state.ShowViewOn(RightId, right.Id);

            MemoryPriority.Lower();
            desk = StandInDesktop.Create(Scope, state);
            picture = options.Wallpaper is { } path ? RenderWallpaper.Use(path, new ScreenMetrics(3840, 2160)) : null;

            // [S-23900] Never what the user has open in front of where the stand-in displays are: a full-screen app there would measure [S-23906].
            desk.Host.CoveredForCheck = false;
            var surface = desk.Add(StandInDesktop.Display(LeftId, StandInDesktop.OffScreen(3840, 2160)));
            desk.Add(StandInDesktop.Display(RightId, StandInDesktop.OffScreen(3840, 2160, left: 3900)));
            desk.UseCheckButton(static () => false);
            desk.Show();

            // [S-23901] A desktop that moves every second never looks settled: at rest and loaded is enough.
            await desk.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true);

            RenderSettle.Rest();

            // a timing, not a wait: what the start loads (icons, first readings) is in and let go.
            await Task.Delay(8000).ConfigureAwait(true);
            report.Say($"{left.Design.Widgets.Count} and {right.Design.Widgets.Count} widgets, wallpaper {(options.Wallpaper is null ? "none" : "on")}, {ProcessThreads.CyclesPerMs / 1000:0} MHz");
            Say(report, "at rest", options, "rest");
            if (!options.Judged)
            {
                report.Say("no budget: they are the published build's, on the check's own desktop");
            }

            switch (options.Part)
            {
                case "rest":
                    break;
                case "edit":
                    for (var i = 1; i <= 3; i++)
                    {
                        desk.Host.SetEditMode(true);
                        await Task.Delay(1500).ConfigureAwait(true);
                        if (i == 1)
                        {
                            Say(report, "in edit mode", options);
                        }

                        desk.Host.SetEditMode(false);
                        await Task.Delay(1500).ConfigureAwait(true);
                    }

                    await SettledAsync(report, "after edit mode, three times", options, "edit").ConfigureAwait(true);
                    break;
                case "move":
                    // [S-24302] The grid round where a move lands, as a drag across the desktop shows it.
                    foreach (var display in desk.Surfaces)
                    {
                        var grid = ((Microsoft.UI.Xaml.Controls.Panel)display.DebugRoot).Children.OfType<LocalGridOverlay>().Single();
                        var scale = display.DebugRoot.XamlRoot?.RasterizationScale ?? 1;
                        for (var i = 0; i < 20; i++)
                        {
                            grid.Show(new FracRect(0.1 + (i * 0.03), 0.2 + (i * 0.02), 0.12, 0.15), display.Metrics.Local(), scale);
                            await Task.Delay(50).ConfigureAwait(true);
                        }

                        Say(report, "a widget held", options);
                        grid.Show(null, display.Metrics.Local(), scale);
                    }

                    await SettledAsync(report, "after moving a widget", options, "move").ConfigureAwait(true);
                    break;
                case "switch":
                    for (var i = 1; i <= 10; i++)
                    {
                        desk.Host.ShowView(LeftId, i % 2 == 1 ? second.Id : left.Id);
                        await Task.Delay(1500).ConfigureAwait(true);
                    }

                    await SettledAsync(report, "after ten view switches", options, "switch").ConfigureAwait(true);
                    break;
                case "gallery":
                    for (var i = 1; i <= options.Times; i++)
                    {
                        desk.Host.SetEditMode(true);
                        await Task.Delay(1000).ConfigureAwait(true);
                        surface.OpenWidgetGallery();
                        await Task.Delay(8000).ConfigureAwait(true);
                        Say(report, "the widget gallery open", options);
                        desk.Host.SetEditMode(false);
                        await SettledAsync(report, "after the widget gallery", options, "gallery").ConfigureAwait(true);
                    }

                    break;
                case "cpu":
                    desk.Host.CoveredForCheck = options.Unseen == "--covered";
                    desk.Host.AwayForCheck(options.Unseen == "--away");
                    await CpuAsync(report, options, options.Unseen switch { "--covered" => "covered by a window", "--away" => "nobody at the PC", _ => "in sight" }).ConfigureAwait(true);
                    break;
                default:
                    throw run.Usage($"--part {options.Part}: rest, edit, move, switch, gallery or cpu");
            }

            if (options.Detail)
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
                await Task.Delay(1000).ConfigureAwait(true);
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                await Task.Delay(3000).ConfigureAwait(true);
                Say(report, "with everything unused let go by force", options);
            }
        }
        catch (Exception ex) when (ex is not RenderUsageException)
        {
            report.Crash(ex);
        }
        finally
        {
            picture?.Dispose();
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>What is held a moment after, and half a minute later: what is let go only when the app rests is let go by then.</summary>
    private static async Task SettledAsync(CheckReport report, string what, Options options, string budget)
    {
        await Task.Delay(3000).ConfigureAwait(true);
        Say(report, what, options);
        await Task.Delay(30_000).ConfigureAwait(true);
        Say(report, $"{what}, 30 s later", options, budget);
    }

    private static void Say(CheckReport report, string what, Options options, string? budget = null)
    {
        using var process = Process.GetCurrentProcess();
        var shares = NativeHeaps.Read();
        var gc = GC.GetGCMemoryInfo(GCKind.Any);
        report.Say($"{what}: private {process.PrivateMemorySize64 / Mb:0} MB, working set {process.WorkingSet64 / Mb:0} MB, {process.Threads.Count} threads, {process.HandleCount} handles");
        report.Say($"    .NET heap {shares.Gc / Mb:0} MB committed ({GC.GetTotalMemory(false) / Mb:0.0} MB allocated; at the last collection {gc.HeapSizeBytes / Mb:0.0} heap, {gc.FragmentedBytes / Mb:0.0} free in it, {gc.TotalCommittedBytes / Mb:0.0} committed; collections {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)})");
        report.Say($"    native heaps {shares.Heaps / Mb:0} MB ({shares.HeapsInUse / Mb:0} in use), whole pixel buffers {shares.Pictures / Mb:0} MB in {shares.PictureBlocks}, driver {shares.Driver / Mb:0} MB, stacks {shares.Stacks / Mb:0.0} MB, other {shares.Other / Mb:0} MB");
        var graphics = Graphics();
        report.Say($"    graphics memory {(graphics.Count == 0 ? "unknown" : string.Join(", ", graphics.Select(g => $"{g.Name} {g.Mb:0} MB")))}");
        if (options.Detail)
        {
            report.Say($"    largest (committed/reserved MB): {shares.Largest}");
            report.Say("    threads: " + string.Join(", ", ProcessThreads.Between(ProcessThreads.Read(), ProcessThreads.Read()).GroupBy(w => w.Name).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key} x{g.Count()}")));
        }

        if (budget is not null && options.Judged)
        {
            report.Expect(process.PrivateMemorySize64 <= MemoryBudgets[budget] * Mb, $"{what}: {process.PrivateMemorySize64 / Mb:0} MB of {MemoryBudgets[budget]}");
            if (graphics.Count > 0)
            {
                report.Expect(graphics[0].Mb <= GraphicsBudgets[budget], $"{what}: {graphics[0].Mb:0} MB of graphics memory of {GraphicsBudgets[budget]}");
            }
        }
    }

    /// <summary>[S-23900] The graphics memory Windows counts for this process, as Task Manager shows it, the card's own first; empty where Windows does not count it.</summary>
    private static IReadOnlyList<(string Name, double Mb)> Graphics()
    {
        using var query = PdhQuery.Open(Scope);
        if (query is null)
        {
            return [];
        }

        (string Name, string Counter)[] counters = [("dedicated", "Dedicated Usage"), ("shared", "Shared Usage"), ("committed", "Total Committed"), ("local", "Local Usage")];
        var added = counters.Select(c => (c.Name, Counter: query.Add($@"\GPU Process Memory(*)\{c.Counter}"))).ToList();
        query.Collect();
        var mine = $"pid_{Environment.ProcessId}_";
        return [.. added.Select(c => (c.Name, c.Counter is { } counter ? query.Larges(counter).Where(i => i.Instance.StartsWith(mine, StringComparison.OrdinalIgnoreCase)).Sum(i => i.Value) / Mb : 0))];
    }

    /// <summary>[S-23901] The processor at rest: every thread's time and wake-ups, and the frames drawn.</summary>
    private static async Task CpuAsync(CheckReport report, Options options, string what)
    {
        var frames = 0;
        void OnRendered(object? sender, RenderedEventArgs args) => frames++;
        var before = ProcessThreads.Read();
        var collections = GC.CollectionCount(0);
        var allocated = GC.GetTotalAllocatedBytes();
        var clock = Stopwatch.StartNew();
        CompositionTarget.Rendered += OnRendered;

        // a timing, not a wait: the minute that is measured.
        await Task.Delay(options.Seconds * 1000).ConfigureAwait(true);
        CompositionTarget.Rendered -= OnRendered;
        var seconds = clock.Elapsed.TotalSeconds;
        var work = ProcessThreads.Between(before, ProcessThreads.Read());
        var perMinute = 60 / seconds;
        var ms = work.Sum(w => w.Ms) * perMinute;
        report.Say($"{what}, the processor over {seconds:0} s: {ms:0} ms a minute ({ms / 600:0.00} % of one core), {work.Sum(w => w.Wakes) / seconds:0} wake-ups a second, {work.Count(w => w.Wakes > 0)} of {work.Count} threads woke, {frames / seconds:0.0} frames a second, {(GC.GetTotalAllocatedBytes() - allocated) / Mb * perMinute:0.0} MB allocated and {(GC.CollectionCount(0) - collections) * perMinute:0.0} collections a minute");
        foreach (var w in work.Where(w => w.Wakes > 0).Take(options.Detail ? 100 : 8))
        {
            report.Say($"    {w.Ms * perMinute,7:0} ms a minute, {w.Wakes / seconds,6:0.0} wake-ups a second  {w.Name}");
        }

        if (options.Judged)
        {
            var (time, wakes) = CpuBudgets[what];
            report.Expect(ms <= time && work.Sum(w => w.Wakes) / seconds <= wakes, $"{what}: {ms:0} ms a minute of {time}, {work.Sum(w => w.Wakes) / seconds:0} wake-ups a second of {wakes}");
        }

        if (options.Detail)
        {
            report.Say("    asleep: " + string.Join(", ", work.Where(w => w.Wakes == 0).GroupBy(w => w.Name).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} x{g.Count()}")));
        }
    }

    /// <summary>A display's desktop: <see cref="SwitchTimes.Full"/>, or the kinds asked for alone.</summary>
    private static ViewState Desktop(string name, bool other, Options options)
    {
        var view = SwitchTimes.Full(name, other);
        if (options.Widgets is { } only)
        {
            view.RemoveAll(w => w.Kind.Value != "desktopItem");
            var at = 0;
            var (columns, wide, high) = ReferenceEquals(only, Every) ? (8, 0.09, 0.11) : (5, 0.15, 0.19);
            foreach (var kind in ReferenceEquals(only, Every) ? only.Where((_, i) => i % 2 == (other ? 1 : 0)) : only)
            {
                ScratchViews.Place(view, WidgetInstance.Create(new WidgetId(kind), new FracRect(0.24 + (at % columns * wide), 0.02 + (at / columns * high), wide - 0.01, high - 0.02)));
                at++;
            }
        }

        var icons = 0;
        view.RemoveAll(w => w.Kind.Value == "desktopItem" && ++icons > options.Icons);
        return view;
    }
}
#endif
