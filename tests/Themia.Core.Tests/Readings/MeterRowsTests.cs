using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-24834] [S-24835] The processors' own graphs and the metrics the user adds under a meter's graph.</summary>
public sealed class MeterRowsTests
{
    private static MeterPlot Plot(double value = 0.4)
    {
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        track.Take([.. Enumerable.Repeat(value, 600)], 600);
        return new MeterPlot(track.Read(), 1);
    }

    private static MeterFacts Load(int rows) => new("CPU", new MeterWord("31", "%", Held: "888"))
    {
        Share = 0.31,
        Plot = Plot(),
        Rows = [.. Enumerable.Range(0, rows).Select(i => new MeterRow([$"Logical processors {i}", $"CPUs {i}"], [new MeterWording("4.87 GHz", "8.88 GHz")]))],
    };

    private static double Ruler(string text, MeterStep step) => text.Length * MeterSteps.Of(step).FontSize * 0.55;

    private static readonly double[] Widths = [20, 60, 90, 120, 160, 200, 300, 440, 800], Heights = [20, 40, 60, 80, 100, 130, 200, 400];

    [Fact]
    public void S24835_added_metrics_stand_whole_under_the_graph_and_never_on_it_at_any_size()
    {
        var drawn = 0;
        foreach (var style in new[] { MeterStyle.Bars, MeterStyle.Gauge, MeterStyle.Bar })
        {
            foreach (var width in Widths)
            {
                foreach (var height in Heights)
                {
                    foreach (var bar in height >= 60 && width >= 100 ? new[] { 0.0, 32.0 } : [0.0])
                    {
                        foreach (var count in new[] { 1, 4, 9 })
                        {
                            var room = new MeterRoom(width, height, bar, Named: bar > 0, Style: style);
                            var facts = Load(count);
                            var rows = MeterRows.Of(facts, room, Ruler);
                            if (rows.Lines == 0)
                            {
                                continue;
                            }

                            var texts = MeterLayout.Fit(facts, room, Ruler).Parts.OfType<MeterText>().ToList();
                            drawn += texts.Count;
                            var under = rows.Under(room);
                            var foot = under.Height - bar - MeterLayout.Edge(under).End;
                            Assert.True(foot - MeterLayout.Edge(under).End >= FamilySpace.S4, $"{style} {width}x{height}: the graph has {foot} left");
                            Assert.All(texts, t =>
                            {
                                Assert.False(t.Cut, $"{style} {width}x{height}: a metric is cut");
                                Assert.True(t.Box.Y >= foot + FamilySpace.S2 && t.Box.Y + t.Box.Height <= height - bar, $"{style} {width}x{height}: a metric at {t.Box}");
                                Assert.True(t.Box.X >= 0 && t.Box.X + t.Box.Width <= width, $"{style} {width}x{height}: a metric at {t.Box}");
                            });
                            foreach (var line in texts.GroupBy(static t => t.Box.Y))
                            {
                                var across = line.OrderBy(static t => t.Box.X).ToList();
                                Assert.All(across.Zip(across.Skip(1)), p => Assert.True(p.First.Box.X + p.First.Box.Width <= p.Second.Box.X, $"{width}x{height}: {p.First.Box} on {p.Second.Box}"));
                            }
                        }
                    }
                }
            }
        }

        Assert.True(drawn > 0);
    }

    [Fact]
    public void S24835_a_metric_with_no_whole_name_stands_not_at_all_and_all_say_theirs_in_one_length()
    {
        var facts = Load(0) with
        {
            Rows = [new(["Received since start", "Data received"], ["6.9 GB"]), new(["Sent since start", "Data sent"], ["638 MB"]), new(["Local address", "Local IP"], ["192.168.100.142"])],
        };
        string[] Said(double width) => [.. MeterLayout.Fit(facts, new MeterRoom(width, 200, 32), Ruler).Parts.OfType<MeterText>().Select(static t => string.Concat(t.Runs.Select(static r => r.Text)))];
        Assert.Equal(["Received since start", "6.9 GB", "Sent since start", "638 MB", "Local address", "192.168.100.142"], Said(230));
        Assert.Equal(["Data received", "6.9 GB", "Data sent", "638 MB", "Local IP", "192.168.100.142"], Said(190));
        Assert.Equal(["Data received", "6.9 GB", "Data sent", "638 MB"], Said(165));
    }

    [Fact]
    public void S24835_a_new_card_has_room_for_every_metric_picked_and_without_one_is_as_it_was()
    {
        foreach (var style in new[] { MeterStyle.Bars, MeterStyle.Gauge, MeterStyle.Bar })
        {
            Assert.Equal(MeterLayout.NaturalIn(style).Natural, MeterRows.Natural(MeterLayout.NaturalIn(style), 0).Natural);
            foreach (var count in new[] { 1, 3, 9 })
            {
                var size = MeterRows.Natural(MeterLayout.NaturalIn(style), count).Natural;
                var rows = MeterRows.Of(count, Load(count), new MeterRoom(size.Width, size.Height + 32, 32, Style: style));
                Assert.True(rows.Lines * rows.Columns >= count, $"{style}: {rows} of {count} in {size}");
            }
        }

        Assert.Equal(default, MeterRows.Of(0, Load(0), new MeterRoom(300, 130, 32)));
    }

    /// <summary>[S-24887] A card without a graph: its metrics from the top, whole and inside it, at any size; without one, its reading.</summary>
    [Fact]
    public void S24887_without_a_graph_the_metrics_are_the_card_and_it_is_never_without_a_reading()
    {
        foreach (var width in Widths)
        {
            foreach (var height in Heights)
            {
                foreach (var count in new[] { 0, 1, 4, 9 })
                {
                    var facts = Load(count) with { Own = [new(["Utilization"], ["31%"])] };
                    var room = new MeterRoom(width, height, 0, Named: false, Style: MeterStyle.Values);
                    var fit = MeterLayout.Fit(facts, room, Ruler);
                    Assert.True(fit.Parts.OfType<MeterText>().Any(), $"{width}x{height}, {count}: nothing said");
                    Assert.All(fit.Parts.OfType<MeterText>(), t => Assert.True(t.Box.Y >= 0 && t.Box.Y + t.Box.Height <= height + 0.01 && t.Box.X + t.Box.Width <= width + 0.01, $"{width}x{height}, {count}: {t.Box}"));
                }
            }
        }

        string[] Said(MeterFacts facts) => [.. MeterLayout.Fit(facts, new MeterRoom(300, 200, 32, Style: MeterStyle.Values), Ruler).Parts.OfType<MeterText>().Select(static t => string.Concat(t.Runs.Select(static r => r.Text)))];
        Assert.Equal(["Utilization", "31%"], Said(Load(0) with { Own = [new(["Utilization"], ["31%"])] }));
        Assert.Equal(["Speed", "4.6 GHz"], Said(Load(0) with { Own = [new(["Utilization"], ["31%"])], Rows = [new(["Speed"], ["4.6 GHz"])] }));
    }

    /// <summary>[S-24887] A small card without a graph says the busier of two directions with its mark, not the kind's figure, which two directions have none of.</summary>
    [Fact]
    public void S24887_a_small_card_without_a_graph_says_the_busier_of_two_directions()
    {
        static MeterDirection Way(string mark, double now, string value) => new(mark, mark, now, new MeterWord(value, "MB/s"));
        var disk = new MeterFacts("Disk", new MeterWord("--")) { Directions = [Way("R", 1, "1.0"), Way("W", 9, "9.0")] };
        foreach (var (width, height) in new[] { (60.0, 60.0), (80, 40), (60, 160), (50, 50), (40, 40) })
        {
            var said = string.Concat(MeterLayout.Fit(disk, new MeterRoom(width, height, 0, Style: MeterStyle.Values), Ruler).Parts.OfType<MeterText>().SelectMany(static t => t.Runs).Select(static r => r.Text));
            Assert.Contains("9.0", said, StringComparison.Ordinal);
            Assert.DoesNotContain("--", said, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S24835_a_metric_says_its_own_cards_figure_and_two_dashes_without_one()
    {
        var card = new FactCard(["CPU temperature", "Temp"], [FactFigure.Read("52 \u00B0C")]) { ShortFigure = "52\u00B0" };
        var row = MeterRow.Of("Temperature", card);
        Assert.Equal(["Temperature", "Temp"], row.Names);
        Assert.Equal(["52 \u00B0C", "52\u00B0"], row.Figures.Select(static f => f.Text));
        Assert.Equal("--", Assert.Single(MeterRow.Of("Temperature", null).Figures).Text);
        Assert.Equal("--", Assert.Single(MeterRow.Of("Temperature", FactCard.Unread(["Temperature"], [], "Not reported")).Figures).Text);
    }

    [Fact]
    public void S24834_the_grid_has_no_hole_where_a_full_one_has_room()
        => Assert.All(new[] { 4, 6, 8, 12, 16, 20, 24, 32 }, count => Assert.Equal(count,
            CoreGrid.Of(count, 276, 78) is { Count: > 0 } cells ? cells.Select(static c => c.X).Distinct().Count() * cells.Select(static c => c.Y).Distinct().Count() : count));

    [Theory]
    [InlineData(4)]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(64)]
    public void S24834_every_processor_has_a_graph_of_its_own_in_a_cell_of_one_size(int count)
    {
        var cells = CoreGrid.Of(count, 576, 300);
        Assert.Equal(count, cells.Count);
        Assert.Equal(count, cells.Select(static c => (c.X, c.Y)).Distinct().Count());
        Assert.All(cells, c =>
        {
            Assert.True(c is { X: >= 0, Y: >= 0, Width: >= CoreGrid.LeastWidth, Height: >= CoreGrid.LeastHeight } && c.X + c.Width <= 576 && c.Y + c.Height <= 300, $"{c}");
            Assert.Equal((cells[0].Width, cells[0].Height), (c.Width, c.Height));
        });

        var facts = new MeterFacts("CPU", new MeterWord("40", "%")) { Cores = [.. Enumerable.Repeat(0.4, count)], CoreCourses = [.. Enumerable.Range(0, count).Select(static _ => Plot())] };
        var bars = MeterBars.Of(facts, 576, 300);
        Assert.Equal(cells.Select(static c => c.Y + c.Height).Distinct().Order(), bars.Where(b => !bars.Any(o => o.X == b.X && o.Top == b.Bottom)).Select(static b => b.Bottom).Distinct().Order());
        Assert.Equal(count, MeterTraces.Of(facts, ChartType.Line, 576, 300, smooth: false).Lines.Count);
    }

    /// <summary>
    /// Owner, 2027-01-01: "the small barcharts in the cpu widget when showing all cores are not designed pixel perfect, the spacing is not perfect."
    /// Every cell and every bar was rounded for itself, so beside one of 14 pixels stood one of 16.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2)]
    public void S24902_the_processors_bars_are_of_one_width_with_one_gap_on_whole_pixels(double scale)
    {
        foreach (var count in new[] { 4, 6, 8, 12, 16, 20, 24, 32, 64 })
        {
            foreach (var histories in new[] { true, false })
            {
                var facts = new MeterFacts("CPU", new MeterWord("40", "%"))
                {
                    Cores = [.. Enumerable.Repeat(0.4, count)],
                    CoreCourses = histories ? [.. Enumerable.Range(0, count).Select(static _ => Plot())] : [],
                };
                for (var (width, height) = (150.0, 50.0); width <= 700; (width, height) = (width + 7, height + 3))
                {
                    var at = $"{count} in {width} x {height} at {scale}, histories {histories}";
                    var bars = MeterBars.Of(facts, width, height, scale: scale).Select(b => (From: b.X * scale, To: (b.X + b.Width) * scale, Foot: b.Bottom * scale, Top: b.Top * scale)).ToList();
                    Assert.All(bars, b => Assert.All(new[] { b.From, b.To, b.Foot, b.Top }, edge => Assert.True(Math.Abs(edge - Math.Round(edge)) < 1e-6, $"{edge} is between two pixels: {at}")));
                    Assert.True(bars.Select(static b => Math.Round(b.To - b.From)).Distinct().Count() == 1, $"bars of several widths: {at}");

                    var rows = bars.GroupBy(static b => Math.Round(b.Foot)).OrderBy(static g => g.Key).Select(static g => g.OrderBy(static b => b.From).ToList()).ToList();
                    Assert.True(rows.Zip(rows.Skip(1), static (a, b) => Math.Round(b[0].Foot - a[0].Foot)).Distinct().Count() <= 1, $"rows unevenly apart: {at}");
                    var full = rows[0];
                    var gaps = full.Zip(full.Skip(1), static (a, b) => Math.Round(b.From - a.To)).ToList();

                    // Between the bars of a graph, and between the graphs.
                    Assert.True(gaps.Distinct().Count() <= 2, $"gaps of {string.Join(", ", gaps.Distinct())}: {at}");
                    var (left, right) = (full[0].From, Math.Floor((width * scale) + 0.001) - full[^1].To);
                    Assert.True(left >= 0 && Math.Abs(left - right) <= 1.001 && left <= width * scale / 10, $"{left} free on the left and {right} on the right: {at}");
                }
            }
        }
    }

    [Fact]
    public void S24834_where_the_histories_have_no_room_each_processor_has_its_load_now_in_every_graph_type()
    {
        var facts = new MeterFacts("CPU", new MeterWord("40", "%")) { Cores = [.. Enumerable.Repeat(0.4, 64)], CoreCourses = [.. Enumerable.Range(0, 64).Select(static _ => Plot())] };
        Assert.Empty(CoreGrid.Of(64, 200, 60));
        Assert.Equal(64, MeterBars.Of(facts, 200, 60).Select(static b => (b.X, b.Bottom)).Distinct().Count());

        // The view then draws the bars: a line has nothing to show.
        Assert.False(MeterTraces.Draws(facts, 200, 60));
    }
}
