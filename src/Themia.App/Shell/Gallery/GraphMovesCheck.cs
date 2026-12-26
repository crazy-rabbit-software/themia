#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24120] Debug only: <c>Themia.exe --check graph-moves &lt;outDir&gt;</c>. Every widget that charts a reading of this PC, in each graph type, and
/// the desktop icons of the readings that have a course, at each icon size: real cards over a made-up PC whose readings change, read update by
/// update. After each one the drawn graph must be another in its older half too, not at its newest end alone. A graph and its steps go to
/// <c>&lt;kind&gt;-&lt;type&gt;-&lt;n&gt;.png</c>, PASS or FAIL.
/// </summary>
internal static class GraphMovesCheck
{
    private const string Scope = "graph-moves";
    private const int Updates = 5;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "graph-moves",
        "<outDir> [--kinds a,b]",
        "every graph of a reading of this PC, in the widgets and the desktop icons, over readings that change: each update moves the whole of it, PASS or FAIL [S-24120]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var report = new CheckReport(Scope, Path.Combine(outDir, "graphs.txt"));
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var page = new Canvas { Width = 900, Height = 500 };
            harness.MakeWindow("Themia graph check", new Grid { Children = { page } }).Show(900, 500);
            harness.UseServices(sampleMachine: true);
            var hub = new SystemHub(harness.Ticker, run.Dispatcher, new Moving());
            AppServices.System = hub;

            var only = run.Option("--kinds")?.Split(',');
            var host = harness.CardHost();
            foreach (var kind in ModuleCatalog.Widgets.Where(k => only?.Contains(k.Id.Value) != false))
            {
                var model = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
                if (model.Config is not (IReadsSystem reads and IGraphLook looks) || Charted(reads).Count == 0)
                {
                    continue;
                }

                foreach (var type in looks.ChartTypes)
                {
                    var one = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
                    ((IGraphLook)one.Config).Chart = type;
                    var box = SizeFit.Of(one).Fit(new SizeDip(300, 240));
                    var card = harness.Track(new WidgetCard(host, one) { Width = box.Width, Height = box.Height });
                    await StepAsync(page, card, hub, Charted((IReadsSystem)one.Config), $"{kind.Id.Value}-{type}", outDir, report).ConfigureAwait(true);
                }
            }

            var icons = new IconHost(harness.Ticker);
            foreach (var size in only is null || only.Contains("desktopItem") ? Enum.GetValues<DesktopIconSize>() : [])
            {
                var look = new DesktopLook(size, DesktopIconLayout.Below);
                foreach (var reading in new[] { DeskReading.Cpu, DeskReading.Gpu, DeskReading.Network, DeskReading.Ping })
                {
                    var kind = ModuleCatalog.Widgets.First(d => typeof(IDesktopItemConfig).IsAssignableFrom(d.ConfigType));
                    var icon = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
                    var thing = DeskThings.Of(Strings.Current, reading);
                    ((IDesktopItemConfig)icon.Config).Thing = thing;
                    ((IDesktopItemConfig)icon.Config).ViewLook = look;
                    var metrics = new ScreenMetrics(1920, 1080);
                    var (w, h) = DesktopGrid.IconSize(look.Cell, metrics);
                    var card = harness.Track(new WidgetCard(icons, icon) { Width = w * metrics.Width, Height = h * metrics.Height });
                    await StepAsync(page, card, hub, DeskThings.ReadingWants(thing).Series, $"icon-{size}-{reading}", outDir, report).ConfigureAwait(true);
                }
            }

        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The series a widget charts; a list with a graph for each adapter finds them itself, so the one of all adapters stands for them.</summary>
    private static IReadOnlyList<SeriesInterest> Charted(IReadsSystem config)
        => config.SystemWants(SamplePc.SystemRoot) is { Series.Count: 0 } wants ? [.. wants.Feeds.Where(f => f.Source == SystemSource.Network).Select(f => new SeriesInterest(f, string.Empty))] : config.SystemWants(SamplePc.SystemRoot).Series;

    /// <summary>Show <paramref name="card"/> alone and read its series update by update.</summary>
    private static async Task StepAsync(Canvas page, WidgetCard card, SystemHub hub, IReadOnlyList<SeriesInterest> series, string name, string outDir, CheckReport report)
    {
        page.Children.Clear();
        page.Children.Add(card);

        // Held here so an update can be asked for; the card's own watches are told as on the desktop.
        var watches = series.Select(s => hub.WatchSeries(s, static _ => { })).ToList();
        try
        {
            await RenderHarness.SettleAsync(page, name).ConfigureAwait(true);
            var graph = ListDrawCheck.All<FrameworkElement>(card).FirstOrDefault(e => e is MeterBarsView or ItemGraphView && e.Visibility == Visibility.Visible && e.ActualWidth > 0 && e.ActualHeight > 0);
            if (graph is Panel ground)
            {
                // A picture is as large as what is drawn: on a ground it is the graph's box each time.
                ground.Background = new SolidColorBrush(Microsoft.UI.Colors.Black);
                await RenderSettle.FramesAsync(2).ConfigureAwait(true);
            }

            var last = graph is null ? default : await PixelsAsync(graph).ConfigureAwait(true);
            if (graph is null)
            {
                report.Expect(false, $"{name}: draws no graph");
                return;
            }

            // A charge has a bar a minute: that is its update ([S-22604]).
            var reads = series[0].Key.Source == SystemSource.Battery ? MeterTiming.ChargeBarSeconds : 1;
            var still = new List<int>();
            for (var update = 1; update <= Updates; update++)
            {
                for (var i = 0; i < reads; i++)
                {
                    // One read a feed, however many of its series the card charts.
                    foreach (var watch in watches.DistinctBy(w => w.Interest.Key))
                    {
                        watch.Refresh();
                    }
                }

                await RenderSettle.FramesAsync(2).ConfigureAwait(true);
                var now = await PixelsAsync(graph).ConfigureAwait(true);
                if (!Moved(last, now))
                {
                    still.Add(update);
                }

                last = now;
                if (update <= 3)
                {
                    await RenderHarness.SaveAsync(card, Path.Combine(outDir, $"{name}-{update}.png"), Scope).ConfigureAwait(true);
                }
            }

            report.Expect(still.Count == 0, $"{name}: {Updates} updates, {(still.Count == 0 ? "each moved it" : "it stood still at " + string.Join(", ", still))}");
        }
        finally
        {
            foreach (var watch in watches)
            {
                watch.Dispose();
            }

            page.Children.Clear();
        }
    }

    /// <summary>
    /// Whether the older half of the picture is another: a graph whose last point alone changed is the same there. A line's stroke may reach a
    /// pixel past the box, so a picture may be a row taller: then it is another only if it is so from its top and from its foot.
    /// </summary>
    private static bool Moved((int Width, byte[] Pixels) before, (int Width, byte[] Pixels) now)
    {
        if (before.Width != now.Width)
        {
            throw new InvalidOperationException($"the graph's picture is {now.Width} wide after {before.Width}");
        }

        var (row, half) = (now.Width * 4, now.Width / 2 * 4);
        var rows = Math.Min(before.Pixels.Length, now.Pixels.Length) / row;
        bool Same(int from, int with) => Enumerable.Range(0, rows).All(y => now.Pixels.AsSpan(from + (y * row), half).SequenceEqual(before.Pixels.AsSpan(with + (y * row), half)));
        return !Same(0, 0) && !Same(now.Pixels.Length - (rows * row), before.Pixels.Length - (rows * row));
    }

    internal static async Task<(int Width, byte[] Pixels)> PixelsAsync(UIElement element)
    {
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(element);
        return (bitmap.PixelWidth, (await bitmap.GetPixelsAsync()).ToArray());
    }

    /// <summary>The icons' host: no preview's, so an icon reads its thing's feed.</summary>
    private sealed class IconHost(Ticker ticker) : PreviewCardHost(ticker), IWidgetCardHost
    {
        bool IWidgetCardHost.IsPreview => false;
    }

    /// <summary>The sample PC with readings that jump about: each read is another one of its hour.</summary>
    private sealed class Moving : SystemMachine
    {
        public override bool Live => false;

        public override DateTimeOffset Now => DateTimeOffset.Now;

        public override DateTimeOffset Started => Now.AddHours(-1);

        public override IReadOnlyList<NetworkAdapterEntry> Adapters() => SamplePc.Adapters;

        public override HubSource<T> Open<T>(SourceId<T> source, string target) => new Jumping<T>(SamplePc.Readings(source, target));
    }

    private sealed class Jumping<T>(IReadOnlyList<T> hour) : HubSource<T>
    {
        /// <summary>How far apart in the hour two reads are: far enough that a value that creeps is another one.</summary>
        private const int Apart = 61;

        private int _at = hour.Count > 1 ? hour.Count : 0;

        private T At(int read) => hour[(int)((long)read * Apart % hour.Count)];

        public override IReadOnlyList<T> Past { get; } = hour.Count > 1 ? [.. Enumerable.Range(0, hour.Count).Select(i => hour[(int)((long)i * Apart % hour.Count)])] : [];

        public override T Read() => At(_at++);
    }
}
#endif
