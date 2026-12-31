#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24224] Debug only: <c>Themia.exe --check spans &lt;outDir&gt;</c>. Every widget of the catalogue whose graph is of a time its user sets, in every style
/// that draws the graph, every graph type, with its title bar and without, small to wide, on its card and transparent: real cards on their samples. Each
/// time offered must draw another graph, and the same time twice the same one. The cards of the widest box go to <c>&lt;kind&gt;-&lt;style&gt;-&lt;type&gt;-&lt;time&gt;.png</c>, PASS or FAIL.
/// </summary>
internal static class SpansCheck
{
    private const string Scope = "spans";

    private static readonly SizeDip[] Boxes = [new(110, 80), new(200, 110), new(300, 130), new(620, 200)];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "spans",
        "<outDir> [--kinds a,b]",
        "every graph of a time the user sets, in every look and size: each time offered draws another graph, PASS or FAIL [S-24224]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var report = new CheckReport(Scope, Path.Combine(outDir, "spans.txt"));
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var page = new Canvas { Width = 900, Height = 400 };
            harness.MakeWindow("Themia span check", new Grid { Children = { page } }).Show(900, 400);
            harness.UseServices(sampleMachine: true);
            var only = run.Option("--kinds")?.Split(',');
            foreach (var kind in ModuleCatalog.Widgets.Where(k => only?.Contains(k.Id.Value) != false))
            {
                foreach (var (look, styled) in Looks(kind))
                {
                    await LookAsync(page, harness, kind, look, styled, outDir, report).ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The kind's looks that offer a time: each style that draws its graph, in each type of it.</summary>
    private static IEnumerable<(string Name, Action<WidgetConfig> Put)> Looks(WidgetDescriptor kind)
    {
        var styles = kind.CreateDefault() is MeterConfig ? Enum.GetValues<MeterStyle>().Select(s => (s.ToString(), (Action<WidgetConfig>)(c => ((MeterConfig)c).Style = s))) : [("graph", static _ => { })];
        foreach (var (name, put) in styles)
        {
            var config = kind.CreateDefault();
            put(config);
            if (config is not IGraphLook graph || Times(config).Count == 0)
            {
                continue;
            }

            foreach (var type in graph.ChartTypes)
            {
                yield return ($"{name}-{type}", c =>
                {
                    put(c);
                    ((IGraphLook)c).Chart = type;
                });
            }
        }
    }

    /// <summary>The times its menu offers now, and what choosing one does.</summary>
    private static List<(string Name, Action<WidgetConfig> Put)> Times(WidgetConfig config)
        => SharedSettings.TimeSpan.Holds(config) ? [.. ((config as MeterConfig)?.Spans ?? MeterTiming.SpanChoices).Prepend(MeterTiming.Automatic).Select(s => ($"{s}s", (Action<WidgetConfig>)(c => ((ITimeSpan)c).TimeSpanSeconds = s)))]
            : SharedSettings.MetricSpan.Holds(config) && config is IMetricSpan { Kind.Hours: { } hours } ? [.. hours.Choices.Select(h => ($"{h}h", (Action<WidgetConfig>)(c => ((IMetricSpan)c).Span = h)))]
            : [];

    private static async Task LookAsync(Canvas page, RenderHarness harness, WidgetDescriptor kind, string look, Action<WidgetConfig> styled, string outDir, CheckReport report)
    {
        var said = new List<string>();
        var drawn = 0;
        foreach (var asked in Boxes)
        {
            foreach (var head in kind.CreateDefault() is IHeaded ? new[] { HeadPlace.Top, HeadPlace.Hidden } : [HeadPlace.Top])
            {
                foreach (var ground in asked == Boxes[^2] ? new[] { WidgetGround.Card, WidgetGround.Transparent } : [WidgetGround.Card])
                {
                    var first = kind.CreateDefault();
                    styled(first);
                    var times = Times(first);
                    var pictures = new List<(string Name, int Width, byte[] Pixels)>();

                    // The first twice: what differs between the two is not the time's.
                    foreach (var (name, put) in times.Prepend(times[0]))
                    {
                        var model = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
                        styled(model.Config);
                        put(model.Config);
                        if (model.Config is IHeaded headed)
                        {
                            headed.Head.Place = head;
                        }

                        model.Background = WidgetGrounds.On(ground, harness.Design.Background, model.Background);
                        var box = SizeFit.Of(model).Fit(asked);
                        var card = new WidgetCard(harness.CardHost(), model) { Width = box.Width, Height = box.Height };
                        page.Children.Clear();
                        page.Children.Add(card);
                        await SampleCards.ShowAsync([card], static () => false, Scope).ConfigureAwait(true);
                        await RenderHarness.SettleAsync(page, $"{kind.Id.Value} {look} {name}").ConfigureAwait(true);
                        if (await GraphAsync(card).ConfigureAwait(true) is { } graph)
                        {
                            pictures.Add((name, graph.Width, graph.Pixels));
                        }

                        if (asked == Boxes[^1] && head == HeadPlace.Top)
                        {
                            await RenderHarness.SaveAsync(card, Path.Combine(outDir, $"{kind.Id.Value}-{look}-{name}.png"), Scope).ConfigureAwait(true);
                        }
                    }

                    var where = $"{asked.Width}x{asked.Height} bar {head} {ground}";
                    if (pictures.Count == 0)
                    {
                        // A card too low for its graph says its figure alone, whatever the time.
                        continue;
                    }

                    drawn++;

                    // A curve's edge is smoothed a little differently from picture to picture, a pixel here and there: that is no other graph.
                    bool Same(int a, int b) => pictures[a].Width == pictures[b].Width && pictures[a].Pixels.Length == pictures[b].Pixels.Length
                        && pictures[a].Pixels.Zip(pictures[b].Pixels).Count(static p => Math.Abs(p.First - p.Second) > 8) * 1000L <= pictures[a].Pixels.Length;
                    if (pictures.Count != times.Count + 1)
                    {
                        said.Add($"{where}: a graph for {pictures.Count - 1} of {times.Count} times");
                    }
                    else if (!Same(0, 1))
                    {
                        said.Add($"{where}: the same time draws two graphs");
                    }

                    for (var a = 1; a < pictures.Count; a++)
                    {
                        for (var b = a + 1; b < pictures.Count; b++)
                        {
                            if (Same(a, b))
                            {
                                said.Add($"{where}: {pictures[a].Name} and {pictures[b].Name} are one graph");
                            }
                        }
                    }
                }
            }
        }

        page.Children.Clear();
        report.Expect(said.Count == 0 && drawn > 0, $"{kind.Id.Value} {look}: {(drawn == 0 ? "draws no graph" : said.Count == 0 ? $"every time another graph in {drawn} cards" : string.Join("; ", said))}");
    }

    /// <summary>The drawn graph: of the views that can draw one the largest that does; a card has some that stand empty.</summary>
    private static async Task<(int Width, byte[] Pixels)?> GraphAsync(WidgetCard card)
    {
        foreach (var view in ListDrawCheck.All<FrameworkElement>(card).Where(static e => e is MeterBarsView or BarView or MeterTraceView && e.Visibility == Visibility.Visible && e.ActualWidth > 0 && e.ActualHeight > 0)
            .OrderByDescending(static e => e.ActualWidth * e.ActualHeight).ToList())
        {
            var picture = await GraphMovesCheck.PixelsAsync(view).ConfigureAwait(true);
            if (picture.Pixels.AsSpan().ContainsAnyExcept((byte)0))
            {
                return picture;
            }
        }

        return null;
    }
}
#endif
