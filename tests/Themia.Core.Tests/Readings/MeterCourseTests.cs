using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-24221] What a meter's graph draws of a chosen time: the whole of it, in steps where its updates have no room each.</summary>
public sealed class MeterCourseTests
{
    private static double Load(int at) => (0.45 + (0.25 * Math.Sin(at / 140.0))) + (at * 37 % 101 / 500.0);

    private static MeterPlot Plot(int span, int added, double? top = 1)
    {
        var track = new MeterSpanTrack(span, 1);
        double[] values = [.. Enumerable.Range(0, added).Select(Load)];

        // As they come: a track is handed its series piece by piece, and holds more of it than a hub's hour.
        for (var at = 0; at < added; at += 600)
        {
            track.Take(values.AsSpan(at, Math.Min(600, added - at)), Math.Min(added, at + 600));
        }

        return new MeterPlot(track.Read(), top);
    }

    private static MeterFacts Facts(int span, int added) => new("CPU", new MeterWord("40", " %")) { Plot = Plot(span, added) };

    [Fact]
    public void S24221_each_time_draws_another_graph_at_every_width_in_every_type()
    {
        // The regression: every span drew the newest updates that have room, so none of them changed the graph.
        var facts = MeterTiming.SpanChoices.Prepend(MeterTiming.Automatic).Select(s => Facts(s, 5000)).ToList();
        for (var width = 40; width <= 460; width += 7)
        {
            foreach (var type in new[] { ChartType.Bars, ChartType.Area, ChartType.Line })
            {
                var drawn = facts.Select(f => type == ChartType.Bars
                    ? string.Join(';', MeterBars.Of(f, width, 90).Select(b => $"{b.X} {b.Top}"))
                    : string.Join(';', MeterTraces.Of(f, type, width, 90, true).Lines.SelectMany(l => l.Points))).ToList();

                // A card with room for just that many updates draws one span's graph by itself.
                var times = MeterTiming.SpanChoices.Contains(MeterBars.Updates(width)) ? facts.Count - 1 : facts.Count;
                Assert.True(drawn.Distinct().Count() == times && drawn.Skip(1).Distinct().Count() == facts.Count - 1, $"{type} at {width}: {drawn.Distinct().Count()} graphs of {facts.Count} times");
            }
        }
    }

    [Fact]
    public void S24221_the_steps_hold_the_whole_time_a_share_s_mean_and_a_rate_s_highest()
    {
        foreach (var span in MeterTiming.SpanChoices)
        {
            foreach (var width in new[] { 60.0, 120, 300, 800 })
            {
                var share = MeterCourse.Of([Plot(span, 7200)], width);
                var rate = MeterCourse.Of([Plot(span, 7200, top: null)], width);
                Assert.InRange(share.Slots, 2, MeterBars.Updates(width));
                Assert.True(share.Known >= share.Slots);
                var size = (int)Math.Ceiling((double)span / MeterBars.Updates(width));
                for (var slot = 0; slot * size < span; slot++)
                {
                    // Whole steps, counted from the first update: the one under way is left out.
                    var newest = (7200 / size * size) - (slot * size);
                    var read = Enumerable.Range(newest - size, size).Select(Load).ToList();
                    Assert.True(Math.Abs(read.Average() - share.Value(0, slot)) < 1e-9, $"{span} at {width}, slot {slot} of {share.Slots}: {read.Average()} is {share.Value(0, slot)}");
                    Assert.Equal(read.Max(), rate.Value(0, slot), 9);
                }
            }
        }
    }

    [Fact]
    public void S24221_a_step_stands_once_it_is_over_and_pushes_the_rest_on_as_it_is()
    {
        foreach (var span in MeterTiming.SpanChoices)
        {
            var last = MeterCourse.Of([Plot(span, 9000)], 200);
            var moves = 0;
            for (var added = 9001; added <= 9000 + 400; added++)
            {
                var now = MeterCourse.Of([Plot(span, added)], 200);
                var by = (int)(now.Last - last.Last);
                Assert.InRange(by, 0, 1);
                Assert.Equal(last.Slots, now.Slots);
                Assert.Equal(Enumerable.Range(0, 10).Select(i => last.Value(0, i)), Enumerable.Range(by, 10).Select(i => now.Value(0, i)));
                (last, moves) = (now, moves + by);
            }

            var size = (int)Math.Ceiling((double)span / MeterBars.Updates(200));
            Assert.InRange(moves, 400 / size, (400 / size) + 1);
        }
    }

    [Fact]
    public void S24221_a_time_just_begun_draws_what_there_is_and_automatic_a_bar_an_update()
    {
        Assert.Equal((1, Load(0)), (MeterCourse.Of([Plot(3600, 1)], 200).Known, MeterCourse.Of([Plot(3600, 1)], 200).Value(0, 0)));
        Assert.Equal(0, MeterCourse.Of([null], 200).Known);

        var automatic = MeterCourse.Of([Plot(MeterTiming.Automatic, 500)], 200);
        Assert.Equal((MeterBars.Updates(200), 500L, Load(499), Load(498)), (automatic.Slots, automatic.Last, automatic.Value(0, 0), automatic.Value(0, 1)));
    }
}
