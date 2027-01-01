#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Sdk.WinUI.Timers;
using Windows.Graphics;
using Windows.UI;
using Path = System.IO.Path;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24203] Debug only: <c>Themia.exe --check fill-fit &lt;out.txt&gt;</c>. Every bar, gauge and graph drawn off-screen on displays of 100, 125, 150 and 200 %, its track
/// in pure red and what is filled in pure blue on black, so each pixel says how much of it either covers. A fill must lie inside its track's own
/// shape at every share, begin and end where the track does, and stand on whole device pixels. PASS or FAIL.
/// </summary>
internal static class FillFitCheck
{
    private const string Scope = "fill-fit";

    /// <summary>How much of a pixel two drawings of one round edge may differ by: the rasteriser counts a pixel's cover in parts of about an eighth.</summary>
    private const double Slack = 0.15;

    /// <summary>The same where two colours meet in a gauge's corner, over the pixel in which both are drawn.</summary>
    private const double Seam = 0.3;

    /// <summary>How much of a pixel of a straight edge may be covered, or free, for it to stand on the pixels still.</summary>
    private const double Crisp = 0.1;

    private const double Apart = 12;

    private static readonly double[] Scales = [1, 1.25, 1.5, 2];

    private static readonly double[] Shares = [0, 0.005, 0.01, 0.02, 0.03, 0.05, 0.1, 0.5, 0.59, 0.99, 1];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "fill-fit",
        "<out.txt> [--scale 1,1.25,1.5,2] [--only name]",
        """
        every bar, gauge and graph at 0, 0.5, 1, 2, 3, 5, 10, 50, 59, 99 and 100 % at each display scale, measured on its pixels: no fill outside its track's
        shape, both ends on the track's, edges on whole device pixels, PASS or FAIL [S-24203]; one picture a subject and scale beside the text
        """,
        run => RunAsync(run, run.PathArg(0)));

    /// <summary>A bar or a gauge: made at a share in its box.</summary>
    /// <param name="Straight">Its edges lie along the pixels: they must be on whole ones.</param>
    /// <param name="Whole">Filled to 100 % its fill is the track's own shape.</param>
    private sealed record Bar(string Name, double Width, double Height, Func<double, FrameworkElement> Make, bool Straight = true, bool Whole = true, bool Upright = false);

    /// <summary>A graph over a field: its ink reaches both sides and stands on the foot.</summary>
    /// <param name="Columns">Rectangles, all of whose edges are on whole pixels; else a line or an area.</param>
    /// <param name="Even">[S-24902] Its columns are of one width with one gap; what does not divide is free at both sides alike.</param>
    private sealed record Graph(string Name, double Width, double Height, Func<FrameworkElement> Make, bool Columns, bool Foot = true, bool Rounded = false, bool Even = false);

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            Colours();
            var scales = run.Option("--scale") is { } asked ? [.. asked.Split(',').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture))] : Scales;
            var only = run.Option("--only");
            var window = harness.MakeWindow("Themia fill fit check", null);
            window.Show(new SizeInt32(200, 200));
            var pictures = Path.ChangeExtension(Path.GetFullPath(outPath), null);
            foreach (var scale in scales)
            {
                using var stage = await Stage.OpenAsync(window, scale).ConfigureAwait(true);
                foreach (var bar in Bars().Where(b => only is null || b.Name.Contains(only, StringComparison.Ordinal)))
                {
                    await JudgeAsync(report, stage, bar, pictures).ConfigureAwait(true);
                }

                foreach (var graph in Graphs().Where(g => only is null || g.Name.Contains(only, StringComparison.Ordinal)))
                {
                    await JudgeAsync(report, stage, graph, pictures).ConfigureAwait(true);
                }
            }

            if (scales.Length > 1 && only is null)
            {
                await MovedAsync(report, window).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The track in red, all that can be filled in blue: the family's brushes are shared and recoloured in place.</summary>
    private static void Colours()
    {
        var (red, blue) = (Color.FromArgb(255, 255, 0, 0), Color.FromArgb(255, 0, 0, 255));
        foreach (var role in Enum.GetValues<ColourRole>())
        {
            if (role != ColourRole.Clear && Family.Brush(role) is SolidColorBrush brush)
            {
                (brush.Color, brush.Opacity) = (role == ColourRole.Track ? red : blue, 1);
            }
        }
    }

    // ---- what is drawn ---------------------------------------------------------------------------------

    private static IEnumerable<Bar> Bars()
    {
        IReadOnlyList<GaugeSegment> regions = [new(0, 0.6), new(0.6, 0.85, ColourRole.Caution), new(0.85, 1, ColourRole.Critical)];
        foreach (var (width, height) in new[] { (255.0, 39.0), (120, 24), (77, 13), (60, 5), (20, 60) })
        {
            yield return new($"timer bar {width}x{height}", width, height, s => Timer(TimeBar.Of(s), width, height));
            yield return new($"meter bar {width}x{height}", width, height, s => Arch(new(new(0, 0, width, height), s, null, height, Math.Min(Math.Min(width, height) / 2, FamilySpace.S3), []) { Straight = true }));
            yield return new($"thick list bar {width}x{height}", width, height, s => List(s, 0, thick: true));
        }

        yield return new("timer sections 255x39", 255, 39, s => Timer(Sections(7, s), 255, 39));
        yield return new("timer sections 100x20", 100, 20, s => Timer(Sections(12, s), 100, 20));
        yield return new("meter bar in regions 255x39", 255, 39, s => Arch(new(new(0, 0, 255, 39), s, null, 39, FamilySpace.S3, regions) { Straight = true }));
        yield return new("meter bar of two 255x39", 255, 39, s => Arch(new(new(0, 0, 255, 39), s * 0.7, ColourRole.Accent, 39, FamilySpace.S3, []) { Straight = true, Then = s * 0.3 }));
        yield return new("meter bar upright 39x155", 39, 155, s => Arch(new(new(0, 0, 39, 155), s, null, 39, FamilySpace.S3, []) { Straight = true, Upright = true }), Upright: true);
        yield return new("seek bar 180x31", 180, 31, s => Shown(new SeekBar(1), b => b.Show(s, true, "seek")));
        yield return new("list bar 121x4", 121, FamilyShape.Track, s => List(s, 0, thick: false));
        yield return new("list bar 40x4", 40, FamilyShape.Track, s => List(s, 0, thick: false));
        yield return new("range bar 81x4", 81, FamilyShape.Track, s => s > 0 ? List(1, 1 - s, thick: false) : List(0, 0, thick: false), Whole: true);
        yield return new("list bar upright 4x61", FamilyShape.Track, 61, s => Shown(new ChartBar(vertical: true), b => b.Show(s)), Upright: true);
        yield return new("list bar in segments 121x4", 121, FamilyShape.Track, s => Shown(new ChartBar(), b => b.Segments([new(1, s, ColourRole.Accent), new(2, s, ColourRole.Caution), new(1, s, ColourRole.Accent)])));
        yield return new("running line 201x2", 201, RunningLine.Height, s => Shown(new RunningLineView(), l => l.Show(s)));
        yield return new("day strip 255x39", 255, 39, s => Strip(new([new(0, s, ColourRole.Sun)], null), 255, 39));
        foreach (var (width, height) in new[] { (255.0, 85.0), (120, 60), (43, 43) })
        {
            var band = MeterLayout.Band(new(0, 0, width, height));
            yield return new($"gauge {width}x{height}", width, height, s => Arch(band with { Share = s }), Straight: false);
            yield return new($"gauge in regions {width}x{height}", width, height, s => Arch(band with { Share = s, Regions = regions }), Straight: false);
            yield return new($"gauge of two {width}x{height}", width, height, s => Arch(band with { Share = s * 0.7, Role = ColourRole.Accent, Then = s * 0.3 }), Straight: false);
        }

        yield return new("allowance gauge 155x92", 155, 92, Allowance, Straight: false);
    }

    private static IEnumerable<Graph> Graphs()
    {
        double[] values = [.. Enumerable.Range(0, 200).Select(i => 0.05 + (0.9 * Math.Abs(Math.Sin(i / 7d))))];
        foreach (var (width, height) in new[] { (255.0, 61.0), (90, 33) })
        {
            foreach (var type in new[] { ChartType.Bars, ChartType.Area, ChartType.Line })
            {
                yield return new($"history {type} {width}x{height}", width, height, () => Shown(new MeterBarsView(), v => v.Show(History(values), type, bare: false, default)), type == ChartType.Bars, Foot: type != ChartType.Line);
                yield return new($"hours {type} {width}x{height}", width, height, () => Hours(values, type, width, height), type == ChartType.Bars, Foot: type != ChartType.Line);
                yield return new($"item graph {type} {width}x{height}", width, height, () => Shown(new ItemGraphView(ItemGraphAt.Under), v => v.Show(new ItemGraph([.. values.Take(24)], Type: type))), type == ChartType.Bars, Foot: type != ChartType.Line, Rounded: true);
            }

            foreach (var look in new[] { TrendLook.Bars, TrendLook.Area })
            {
                yield return new($"trend {look} {width}x{height}", width, height, () => Shown(new MeterTrendView(), v => v.Show(new MeterTrend([.. values.Take(60)], ColourRole.Accent, look), bare: false, dim: false, default, alone: false)), look == TrendLook.Bars);
            }

            yield return new($"processors {width}x{height}", width, height, () => Shown(new MeterBarsView(), v => v.Show(new MeterFacts("CPU", new MeterWord("50", "%")) { Cores = [.. values.Take(12)] }, ChartType.Bars, bare: false, default)), Columns: true, Even: true);
            yield return new($"laps {width}x{height}", width, height, () => Timer(new([.. values.Take(12).Select(v => new TimeBlock(1, v))]) { Columns = 12 }, width, height), Columns: true);

            // The panel's own box is rounded by the layout: one that is whole at every scale.
            var (across, tall) = (Cell(width), Cell(height));
            yield return new($"marks {across}x{tall}", across, tall, () => Marks(values, across, tall), Columns: true);
        }
    }

    private static MeterFacts History(double[] values)
    {
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        track.Take(values, values.Length);
        return new MeterFacts("CPU", new MeterWord("50", "%")) { Plot = new MeterPlot(track.Read(), 1), Share = 0.5 };
    }

    private static T Shown<T>(T part, Action<T> show)
    {
        show(part);
        return part;
    }

    private static ChartBar List(double to, double from, bool thick) => Shown(new ChartBar(), b =>
    {
        if (thick)
        {
            b.Thick();
        }

        b.Show(to, from);
    });

    private static TimeBarView Timer(TimeBar bar, double width, double height) => Shown(new TimeBarView(), v => v.Show(bar, width, height));

    /// <summary>A session's sections, all of it <paramref name="share"/> done.</summary>
    private static TimeBar Sections(int count, double share)
        => new([.. Enumerable.Range(0, count).Select(i => new TimeBlock(i % 2 == 0 ? 5 : 1, Math.Clamp((share * count) - i, 0, 1)))]);

    private static MeterArchView Arch(MeterArch arch) => Shown(new MeterArchView(), v => v.Show(arch));

    private static BarView Strip(MeterStrip strip, double width, double height) => Shown(new BarView(), v => v.Show(MeterPictures.Of(strip, width, height)));

    private static FrameworkElement Hours(double[] values, ChartType type, double width, double height)
    {
        var columns = new MeterColumns([.. values.Take(24).Select(v => new MeterColumn(v))], 0, 1);
        return type == ChartType.Bars
            ? Shown(new BarView(), v => v.Show(MeterPictures.Of(columns, width, height)))
            : Shown(new MeterTraceView(), v => v.Show(MeterTraces.Of(columns, type, width, height, smooth: false), bare: false, new(Apart, Apart, width, height)));
    }

    /// <summary>A kind's own picture, seven columns: a week.</summary>
    private static MeterMarksView Marks(double[] values, double width, double height) => Shown(new MeterMarksView(), v => v.Show(new MeterMarks((wide, high) =>
        [.. Enumerable.Range(0, 7).Select(i => (Tall: Math.Round(values[i + 1] * high), From: MeterPictures.From(i, 7, wide), Until: MeterPictures.Until(i, 7, wide)))
            .Select(c => new MeterFill(new(c.From, high - c.Tall, c.Until - c.From, c.Tall), ColourRole.Accent))]), default));

    /// <summary>The General page's gauge alone, without its words; the page's brushes are not the family's.</summary>
    private static FrameworkElement Allowance(double share)
    {
        var gauges = new UsageGauges([new SettingsGauge("Widgets", "3 of 10", share)]);
        gauges.Loaded += (_, _) =>
        {
            var lines = ListDrawCheck.All<Microsoft.UI.Xaml.Shapes.Path>(gauges).ToList();
            for (var i = 0; i < lines.Count; i++)
            {
                lines[i].Fill = Family.Brush(i == 0 ? ColourRole.Track : ColourRole.Accent);
            }

            foreach (var text in ListDrawCheck.All<TextBlock>(gauges))
            {
                text.Opacity = 0;
            }
        };
        return gauges;
    }

    // ---- what is measured ------------------------------------------------------------------------------

    private static async Task JudgeAsync(CheckReport report, Stage stage, Bar bar, string pictures)
    {
        const int Across = 6;
        var (pitchX, pitchY) = (Cell(bar.Width), Cell(bar.Height));
        var shots = await stage.ShotsAsync([.. Shares.Select((s, i) => (bar.Make(s), new GraphBox(Apart + (i % Across * pitchX), Apart + (i / Across * pitchY), bar.Width, bar.Height)))], Name(pictures, bar.Name, stage.Scale)).ConfigureAwait(true);
        var faults = new List<string>();
        var track = shots[0].Red;
        var (rows, columns) = (track.GetLength(0), track.GetLength(1));
        if (Sum(shots[0].Blue) > 0.5)
        {
            faults.Add("0 %: something is filled");
        }

        var least = 0.0;
        for (var i = 1; i < Shares.Length; i++)
        {
            var (fill, said) = (shots[i].Blue, FormattableString.Invariant($"{Shares[i] * 100:0.#} %"));
            var (out_, at) = (0.0, (X: 0, Y: 0));
            foreach (var (y, x) in Pixels(rows, columns))
            {
                if (fill[y, x] - track[y, x] > out_)
                {
                    (out_, at) = (fill[y, x] - track[y, x], (x, y));
                }
            }

            var slack = bar.Name.Contains("gauge of two", StringComparison.Ordinal) ? Seam : Slack;
            if (out_ > slack)
            {
                var count = Pixels(rows, columns).Count(p => fill[p.Y, p.X] - track[p.Y, p.X] > slack);
                faults.Add(FormattableString.Invariant($"{said}: {count} pixels outside the track, the worst {out_ * 100:0} % at {at.X},{at.Y}"));
            }

            var filled = Sum(fill);
            if (filled < 1.5)
            {
                faults.Add(FormattableString.Invariant($"{said}: nothing to see ({filled:0.0} pixels)"));
            }

            if (filled < least - 1)
            {
                faults.Add(FormattableString.Invariant($"{said}: less is filled than before ({filled:0} after {least:0})"));
            }

            least = filled;
            if (bar.Straight && bar.Name[0] != 'r' && Begins(track, fill, bar.Upright) is { } begin)
            {
                faults.Add($"{said}: {begin}");
            }

            if (Shares[i] >= 1 && bar.Whole && Pixels(rows, columns).Select(p => Math.Abs(fill[p.Y, p.X] - track[p.Y, p.X])).Max() is var off && off > slack)
            {
                faults.Add(FormattableString.Invariant($"{said}: not the track's own shape (off by {off * 100:0} %)"));
            }

            if (bar.Straight && Soft(fill, bar.Upright) is { } soft)
            {
                faults.Add($"{said}: the fill's {soft}");
            }
        }

        if (bar.Straight && Soft(track, bar.Upright) is { } edge)
        {
            faults.Add($"the track's {edge}");
        }

        if (shots.Max(Holes) is > 0 and var holes)
        {
            faults.Add($"{holes} pixels are left out of it");
        }

        report.Expect(faults.Count == 0, FormattableString.Invariant($"{bar.Name} at {stage.Scale * 100:0} %{(faults.Count == 0 ? string.Empty : ": " + string.Join("; ", faults))}"));
    }

    private static async Task JudgeAsync(CheckReport report, Stage stage, Graph graph, string pictures)
    {
        var shot = (await stage.ShotsAsync([(graph.Make(), new GraphBox(Apart, Apart, graph.Width, graph.Height))], Name(pictures, graph.Name, stage.Scale)).ConfigureAwait(true))[0].Blue;
        var faults = new List<string>();
        var (rows, columns) = (shot.GetLength(0), shot.GetLength(1));
        var full = Pixels(rows, columns).Max(p => shot[p.Y, p.X]);
        double At(int y, int x) => shot[y, x] / full;

        // The field in the picture: its box on the device's pixels.
        var (left, top) = (stage.Margin, stage.Margin);
        var (right, foot) = (left + Whole(graph.Width * stage.Scale), top + Whole(graph.Height * stage.Scale));
        if (Pixels(rows, columns).Count(p => At(p.Y, p.X) > Slack && (p.X < left || p.X >= right || p.Y < top || p.Y >= foot)) is > 0 and var beyond)
        {
            faults.Add($"{beyond} pixels outside its field");
        }

        double Column(int x) => Enumerable.Range(0, rows).Max(y => At(y, x));
        var (first, last) = (Column(left), Column(right - 1));
        if (graph.Even)
        {
            var inked = Enumerable.Range(left, right - left).Select(x => Column(x) > 0.5).ToList();
            var runs = new List<(bool Ink, int Length)>();
            foreach (var ink in inked)
            {
                if (runs.Count > 0 && runs[^1].Ink == ink)
                {
                    runs[^1] = (ink, runs[^1].Length + 1);
                }
                else
                {
                    runs.Add((ink, 1));
                }
            }

            var (before, after) = (inked.IndexOf(true), inked.Count - 1 - inked.LastIndexOf(true));
            var inner = runs.SkipWhile(static r => !r.Ink).Reverse().SkipWhile(static r => !r.Ink).ToList();
            if (before < 0 || Math.Abs(before - after) > 1 || inner.Distinct().Count() > 2)
            {
                faults.Add($"its columns are not even ({before} and {after} free at the sides, {string.Join(", ", inner.Distinct().Select(static r => $"{r.Length} {(r.Ink ? "wide" : "apart")}"))})");
            }
        }
        else if ((first < 0.2 || last < 0.2) && graph is not { Columns: true, Rounded: true })
        {
            faults.Add(FormattableString.Invariant($"it does not reach both sides ({first * 100:0} % and {last * 100:0} % of the outermost pixels)"));
        }

        if (graph.Foot)
        {
            var bare = Enumerable.Range(left, right - left).Count(x => Column(x) > 0.5 && At(foot - 1, x) < (graph.Rounded ? 0.02 : 0.1));
            if (bare > 0 && !graph.Rounded || bare > (right - left) / 2)
            {
                faults.Add($"{bare} columns of pixels do not stand on the foot");
            }

            // An area is a wash, weaker than the line that may touch its foot: what most of the row over the foot has is whole.
            var wash = Enumerable.Range(left, right - left).Select(x => At(foot - 2, x)).Where(v => v > 0).Order().ToList() is { Count: > 0 } row ? row[row.Count / 2] : 1;
            var soft = Enumerable.Range(left, right - left).Count(x => At(foot - 1, x) > 0 && At(foot - 1, x) < wash * 0.85 && At(foot - 2, x) >= wash * 0.95);
            if (!graph.Rounded && soft > 0)
            {
                faults.Add($"its foot is between two pixels in {soft} columns");
            }
        }

        if (graph.Columns && !graph.Rounded && Pixels(rows, columns).Count(p => At(p.Y, p.X) is > Crisp and < 1 - Crisp) is > 0 and var between)
        {
            faults.Add($"{between} pixels are half covered: edges between two pixels");
        }

        if (graph is { Columns: true, Rounded: true })
        {
            // Along each column's middle the foot is whole, wherever its round corners begin.
            var middles = Enumerable.Range(left, right - left).Where(x => At(foot - 1, x) > Slack).Count(x => At(foot - 1, x) is > 0.7);
            if (middles == 0)
            {
                faults.Add("no column stands on the foot");
            }
        }

        report.Expect(faults.Count == 0, FormattableString.Invariant($"{graph.Name} at {stage.Scale * 100:0} %{(faults.Count == 0 ? string.Empty : ": " + string.Join("; ", faults))}"));
    }

    /// <summary>A bar and a gauge standing on a display whose scale changes are drawn again for it.</summary>
    private static async Task MovedAsync(CheckReport report, OffscreenWindow window)
    {
        using var stage = await Stage.OpenAsync(window, 1).ConfigureAwait(true);
        var parts = new (FrameworkElement, GraphBox)[]
        {
            (Timer(TimeBar.Of(0.5), 77, 13), new(Apart, Apart, 77, 13)),
            (Arch(MeterLayout.Band(new(0, 0, 77, 51)) with { Share = 1 }), new(Apart, 40, 77, 51)),
        };
        await stage.ShotsAsync(parts, null).ConfigureAwait(true);
        await stage.RescaleAsync(1.5).ConfigureAwait(true);
        var shots = await stage.ShotsAsync(parts, null).ConfigureAwait(true);
        var soft = Soft(shots[0].Blue, upright: false) ?? Soft(shots[0].Red, upright: false);
        report.Expect(soft is null, $"a bar whose display goes from 100 to 150 %{(soft is null ? string.Empty : $": its {soft}")}");
        var leg = Enumerable.Range(0, shots[1].Blue.GetLength(1)).Select(x => shots[1].Blue[shots[1].Blue.GetLength(0) * 2 / 3, x]).Count(v => v is > Crisp and < 1 - Crisp);
        report.Expect(leg == 0, $"a gauge whose display goes from 100 to 150 %{(leg == 0 ? string.Empty : $": {leg} half pixels across its legs")}");
    }

    /// <summary>In every line across the bar with two pixels of fill or more, what is filled begins on the track's own first pixel and covers as much of it.</summary>
    private static string? Begins(double[,] track, double[,] fill, bool upright)
    {
        var (lines, length) = upright ? (track.GetLength(1), track.GetLength(0)) : (track.GetLength(0), track.GetLength(1));
        double At(double[,] of, int line, int along) => upright ? of[length - 1 - along, line] : of[line, along];
        for (var line = 0; line < lines; line++)
        {
            if (Enumerable.Range(0, length).Sum(a => At(fill, line, a)) < 2.5)
            {
                continue;
            }

            var first = Enumerable.Range(0, length).First(a => At(track, line, a) > 0.01);
            if (Math.Abs(At(track, line, first) - At(fill, line, first)) > Slack)
            {
                return FormattableString.Invariant($"it does not begin where the track does (line {line}, pixel {first}: {At(fill, line, first) * 100:0} % of {At(track, line, first) * 100:0} %)");
            }
        }

        return null;
    }

    /// <summary>Whether an edge of a straight shape lies between two pixels: along its two middle lines every pixel is covered or free.</summary>
    private static string? Soft(double[,] of, bool upright)
    {
        var (rows, columns) = (of.GetLength(0), of.GetLength(1));
        double[] Row(int y) => [.. Enumerable.Range(0, columns).Select(x => of[y, x])];
        double[] Column(int x) => [.. Enumerable.Range(0, rows).Select(y => of[y, x])];
        var along = upright ? Column(columns / 2) : Row(rows / 2);

        // Across, where the shape is widest: a round end is soft of itself.
        var across = upright ? Enumerable.Range(0, rows).Select(Row).MaxBy(l => l.Sum())! : Enumerable.Range(0, columns).Select(Column).MaxBy(l => l.Sum())!;

        // The middle line of a thin round end bends away within a pixel already.
        var bend = Math.Max(Crisp, 0.6 / Math.Max(1, across.Sum()));
        bool Between(double v) => v > bend && v < 1 - bend;

        // A thin fill's lens touches its thickness in one point alone: judged from two lines of the whole thickness on.
        var thick = Math.Max(1, across.Sum());
        var run = along.SkipWhile(v => v <= 0).TakeWhile(v => v > 0).Count();
        return run >= thick / 2 && along.Any(Between) ? "ends lie between two pixels"
            : run > thick && across.Any(Between) ? "sides lie between two pixels"
            : null;
    }

    /// <summary>The pixels of a bar that nothing covers though three of their four neighbours are covered: a gap between two regions has two such at most.</summary>
    private static int Holes(Shot shot)
    {
        double At(int y, int x) => shot.Red[y, x] + shot.Blue[y, x];
        return Pixels(shot.Red.GetLength(0) - 2, shot.Red.GetLength(1) - 2).Count(p => (X: p.X + 1, Y: p.Y + 1) is var (x, y)
            && At(y, x) + 0.5 < new[] { At(y - 1, x), At(y + 1, x), At(y, x - 1), At(y, x + 1) }.Order().ElementAt(1));
    }

    private static IEnumerable<(int Y, int X)> Pixels(int rows, int columns) => Enumerable.Range(0, rows).SelectMany(y => Enumerable.Range(0, columns).Select(x => (y, x)));

    private static double Sum(double[,] of) => of.Cast<double>().Sum();

    /// <summary>What a box takes with what is free beside it: whole pixels at every scale.</summary>
    private static double Cell(double length) => Math.Ceiling((length + Apart) / 4) * 4;

    private static int Whole(double pixels) => (int)Math.Floor(pixels + 0.5 + 1e-6);

    private static string Name(string folder, string name, double scale) => Path.Combine(folder, FormattableString.Invariant($"{name.Replace(' ', '-')}-{scale * 100:0}.png"));

    /// <summary>How much of each pixel the track and what is filled cover, 0..1, a few pixels round the box with it.</summary>
    private readonly record struct Shot(double[,] Red, double[,] Blue);

    /// <summary>A page as on a display of a scale of its own, off the screen.</summary>
    private sealed class Stage : IDisposable
    {
        private readonly DesktopWindowXamlSource _island = new();
        private readonly Canvas _page = new() { Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private readonly Grid _root = new();

        public double Scale { get; private set; }

        /// <summary>The pixels round a box in its picture.</summary>
        public int Margin => 4;

        public static async Task<Stage> OpenAsync(OffscreenWindow window, double scale)
        {
            var stage = new Stage();
            stage._island.Initialize(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(window.Hwnd));
            stage._root.Children.Add(stage._page);
            stage._island.SiteBridge.OverrideScale = (float)scale;
            stage._island.SiteBridge.MoveAndResize(new RectInt32(0, 0, 4000, 1200));
            stage._island.Content = stage._root;
            stage._island.SiteBridge.Show();
            await stage.ScaledAsync(scale).ConfigureAwait(true);
            return stage;
        }

        public async Task RescaleAsync(double scale)
        {
            _island.SiteBridge.OverrideScale = (float)scale;
            await ScaledAsync(scale).ConfigureAwait(true);
        }

        private async Task ScaledAsync(double scale)
        {
            while (_root.XamlRoot?.RasterizationScale != scale)
            {
                await Task.Delay(16).ConfigureAwait(true);
            }

            Scale = scale;
        }

        /// <summary>Stand the parts on the page, draw it once and cut out each one's pixels.</summary>
        public async Task<IReadOnlyList<Shot>> ShotsAsync(IReadOnlyList<(FrameworkElement Part, GraphBox Box)> parts, string? picture)
        {
            foreach (var place in _page.Children.OfType<Grid>())
            {
                place.Children.Clear();
            }

            _page.Children.Clear();
            (_page.Width, _page.Height) = (parts.Max(p => p.Box.X + p.Box.Width) + Apart, parts.Max(p => p.Box.Y + p.Box.Height) + Apart);
            foreach (var (part, box) in parts)
            {
                // A part of a size of its own keeps it; every other fills its box, as a panel arranges it.
                var place = new Grid { Width = box.Width, Height = box.Height, Children = { part } };
                Canvas.SetLeft(place, box.X);
                Canvas.SetTop(place, box.Y);
                _page.Children.Add(place);
            }

            _root.UpdateLayout();
            await RenderSettle.FramesAsync(2).ConfigureAwait(true);
            _root.UpdateLayout();
            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(_page);
            var pixels = (await bitmap.GetPixelsAsync()).ToArray();
            if (picture is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(picture)!);
                await PngFile.EncodeAsync(picture, bitmap.PixelWidth, bitmap.PixelHeight, pixels).ConfigureAwait(true);
            }

            var shots = new List<Shot>();
            foreach (var (_, box) in parts)
            {
                var (left, top) = (Whole(box.X * Scale) - Margin, Whole(box.Y * Scale) - Margin);
                var (columns, rows) = (Whole(box.Width * Scale) + (2 * Margin), Whole(box.Height * Scale) + (2 * Margin));
                var (red, blue) = (new double[rows, columns], new double[rows, columns]);
                foreach (var (y, x) in Pixels(rows, columns))
                {
                    var at = (((top + y) * bitmap.PixelWidth) + left + x) * 4;
                    (blue[y, x], red[y, x]) = (pixels[at] / 255.0, pixels[at + 2] / 255.0);
                }

                shots.Add(new(red, blue));
            }

            return shots;
        }

        public void Dispose() => _island.Dispose();
    }
}
#endif
