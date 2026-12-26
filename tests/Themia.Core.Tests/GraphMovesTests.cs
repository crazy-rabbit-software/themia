using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24120] Every update moves a live graph on by one step: what stood is one place further left, the new reading at the right edge.</summary>
public sealed class GraphMovesTests
{
    private const int Updates = 12;

    /// <summary>A reading that is never the one before it, nor any of the last hundred.</summary>
    private static double Load(int at) => 0.05 + (at * 37 % 101 / 112.0);

    /// <summary>The picture after each of some updates, each compared with the one before.</summary>
    private static void Moves(Func<int, ChartModel> after, Func<int, double> newest, string what)
    {
        var last = after(200);
        for (var at = 201; at < 200 + Updates; at++)
        {
            var now = after(at);
            Assert.True(last.Series.Count >= 5, $"{what}: {last.Series.Count} updates on it");
            Assert.Equal(last.Series.Select(s => s.X), now.Series.Select(s => s.X));
            Assert.Equal(last.Series.Skip(1).Select(s => s.Value), now.Series.SkipLast(1).Select(s => s.Value));
            Assert.Equal(last.Second.Skip(1).Select(s => s.Value), now.Second.SkipLast(1).Select(s => s.Value));
            Assert.Equal(newest(at), (now.Second.Count > 0 ? now.Second : now.Series)[^1].Value, 9);
            Assert.True(now.Series[^1].X - now.Series[^2].X >= MeterTiming.UpdateStep - 1e-9, $"{what}: a step of {now.Series[^1].X - now.Series[^2].X}");
            last = now;
        }
    }

    [Theory]
    [InlineData(DeskReading.Cpu)]
    [InlineData(DeskReading.Gpu)]
    [InlineData(DeskReading.Network)]
    [InlineData(DeskReading.Ping)]
    public void S24120_an_icons_course_moves_with_each_reading_at_every_size(DeskReading reading)
    {
        var slots = DeskThingTile.GraphSlots;
        var most = reading is DeskReading.Network ? 4e6 : reading is DeskReading.Ping ? 100 : 1;
        DeskThingFace Face(int added) => DeskThings.Reading(Locale.En, DeskThings.Of(Locale.En, reading), DeskThings.SampleRead(reading) with
        {
            Points = [.. Enumerable.Range(added - slots, slots).Select(i => new SeriesPoint(Load(i) * most, reading is DeskReading.Network ? 0 : double.NaN))],
            Added = added,
        });

        foreach (var side in new[] { 32.0, 48, 96 })
        {
            var width = DeskThingTile.Of(side, Face(200)).Plot!.Value.Width;
            Moves(added => ItemGraphs.Model(Assert.IsType<GraphTile>(Face(added).Shows).Course, width), added => Load(added - 1) * most, $"{reading} at {side}");
        }
    }

    [Theory]
    [InlineData(ChartType.Area)]
    [InlineData(ChartType.Line)]
    [InlineData(ChartType.Bars)]
    public void S24120_an_items_live_graph_moves_with_each_update_at_every_width_and_never_shows_more_than_its_span(ChartType type)
    {
        foreach (var width in new[] { 40.0, 90, 126, 239, 300, 900 })
        {
            foreach (var slots in new[] { 60, 3600 })
            {
                ChartModel Of(int added) => ItemGraphs.Model(new ItemGraph([.. Enumerable.Range(added - 200, 200).Select(Load)], Slots: slots, Added: added, Type: type) { Flush = true }, width);
                Moves(Of, added => Load(added - 1), $"{type} at {width}");
                Assert.InRange(Of(300).Series.Count, 2, slots);
            }
        }
    }

    [Fact]
    public void S24120_a_meters_bars_and_line_move_with_each_reading_at_every_width()
    {
        foreach (var two in new[] { false, true })
        {
            foreach (var width in new[] { 44.0, 90, 157, 300, 640 })
            {
                var (down, up) = (new MeterSpanTrack(MeterTiming.Automatic, 1), new MeterSpanTrack(MeterTiming.Automatic, 1));
                down.Take([.. Enumerable.Range(0, 200).Select(Load)], 200);
                up.Take([.. Enumerable.Range(0, 200).Select(i => Load(i + 50) / 4)], 200);
                MeterFacts Facts()
                {
                    var facts = new MeterFacts("Meter", new MeterWord("50", "%"));
                    return !two ? facts with { Plot = new MeterPlot(down.Read(), 1) }
                        : facts with { Directions = [new("Down", "down", 1, new MeterWord("1", " M")) { Plot = new MeterPlot(down.Read(), 1.3) }, new("Up", "up", 1, new MeterWord("1", " M")) { Plot = new MeterPlot(up.Read(), 1.3) }] };
                }

                double[] Bars() => [.. MeterBars.Of(Facts(), width, 400).Where(b => b.Tone == MeterTone.First).Select(b => b.Top)];
                double[] Line() => [.. MeterTraces.Of(Facts(), ChartType.Line, width, 400, smooth: false).Lines[0].Points.Select(p => Math.Round(p.Y, 6))];

                var (bars, line, live) = (Bars(), Line(), MeterBars.Live(Facts(), line: false, width)!.Value);
                for (var at = 200; at < 200 + Updates; at++)
                {
                    down.Take([Load(at)], at + 1);
                    up.Take([Load(at + 50) / 4], at + 1);
                    var (nowBars, nowLine, nowLive) = (Bars(), Line(), MeterBars.Live(Facts(), line: false, width)!.Value);
                    Assert.True(bars.Length >= 5);
                    Assert.Equal(bars.Skip(1), nowBars.SkipLast(1));
                    Assert.Equal(line.Skip(1), nowLine.SkipLast(1));
                    Assert.NotEqual(bars[^1], nowBars[^1]);
                    Assert.Equal(1, ChartGlide.Moved(live, nowLive));
                    (bars, line, live) = (nowBars, nowLine, nowLive);
                }
            }
        }
    }
}
