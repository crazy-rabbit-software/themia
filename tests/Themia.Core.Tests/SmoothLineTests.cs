using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23520]..[S-23522] Smooth graphs: a line as a curve through its values, and every live history gliding.</summary>
public sealed class SmoothLineTests
{
    private const double Width = 296, Height = 60;

    private static double[] Walk(int count) => [.. Enumerable.Range(0, count).Select(i => 0.05 + (0.9 * (i * 37 % 101) / 101.0))];

    private static MeterFacts Load(int readings)
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take(Walk(readings), readings);
        return new MeterFacts("CPU", new MeterWord("31", "%")) { Plot = new MeterPlot(track.Read(), 1), Share = 0.31 };
    }

    [Fact]
    public void S23520_a_curve_goes_through_every_value_and_never_past_two_neighbours()
    {
        ChartPoint[] points = [.. Walk(60).Select((v, i) => new ChartPoint(i * 8, v * 50))];
        var pieces = SmoothLine.Between(points, smooth: true);
        Assert.Equal(points.Length - 1, pieces.Count);
        for (var i = 0; i < pieces.Count; i++)
        {
            var (a, b) = (points[i], points[i + 1]);
            Assert.Equal(b, pieces[i][^1]);
            Assert.True(pieces[i].Count > 1);
            var x = a.X;
            foreach (var p in pieces[i])
            {
                Assert.InRange(p.Y, Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y));
                Assert.True(p.X > x);
                x = p.X;
            }
        }
    }

    [Fact]
    public void S23520_a_curve_has_no_corner_at_a_value_and_a_level_stretch_stays_level()
    {
        ChartPoint[] peak = [new(0, 0), new(20, 10), new(40, 0)];
        var line = SmoothLine.Through(peak, smooth: true);
        var top = line.ToList().IndexOf(new ChartPoint(20, 10));
        var before = (line[top].Y - line[top - 1].Y) / (line[top].X - line[top - 1].X);
        Assert.True(before < 0.25, $"it comes to its high at a slope of {before}, the straight line's is 0.5");

        var step = SmoothLine.Through([new(0, 0), new(10, 0), new(20, 9), new(30, 9)], smooth: true);
        Assert.All(step.Where(p => p.X <= 10), p => Assert.Equal(0, p.Y));
        Assert.All(step.Where(p => p.X >= 20), p => Assert.Equal(9, p.Y));
    }

    [Fact]
    public void S23520_off_or_with_two_values_the_line_is_the_values()
    {
        ChartPoint[] points = [new(0, 0), new(10, 4), new(20, 1)];
        Assert.Same(points, SmoothLine.Through(points, smooth: false));
        Assert.Equal(2, SmoothLine.Through([new(0, 0), new(10, 4)], smooth: true).Count);
        Assert.Empty(SmoothLine.Between([new(0, 0)], smooth: true));

        // Two values at one place (a chart too narrow) are a step, never a division by nothing.
        Assert.All(SmoothLine.Through([new(0, 0), new(0, 4), new(5, 6)], smooth: true), p => Assert.True(double.IsFinite(p.Y)));
    }

    /// <summary>
    /// The owner, 2026-12-24: "smooth graphs toggle does not work". Failed first: the switch reached one chart only, the network
    /// adapters', and every meter's line was drawn the same with it on and off.
    /// </summary>
    [Theory]
    [InlineData(ChartType.Area)]
    [InlineData(ChartType.Line)]
    public void S23520_a_meters_line_and_a_forecasts_are_curves_with_the_switch_on(ChartType type)
    {
        var facts = Load(200);
        var straight = MeterTraces.Of(facts, type, Width, Height, smooth: false);
        var curve = MeterTraces.Of(facts, type, Width, Height, smooth: true);
        Assert.True(Points(curve) > 2 * Points(straight));
        Assert.Equal(straight.Washes.Count, curve.Washes.Count);

        // Through the same values, inside the same heights.
        var all = curve.Lines.SelectMany(l => l.Points).ToHashSet();
        Assert.All(straight.Lines.SelectMany(l => l.Points), p => Assert.Contains(all, c => Math.Abs(c.X - p.X) < 1e-6 && Math.Abs(c.Y - p.Y) < 1e-6));

        var hours = new MeterColumns([new(1), new(8), new(3), new(9, ColourRole.Caution), new(2)], 0, 10);
        Assert.True(Points(MeterTraces.Of(hours, type, 100, 50, smooth: true)) > 2 * Points(MeterTraces.Of(hours, type, 100, 50, smooth: false)));
        Assert.Contains(MeterTraces.Of(hours, type, 100, 50, smooth: true).Lines, l => l.Role == ColourRole.Caution);

        static int Points(MeterTrace trace) => trace.Lines.Sum(l => l.Points.Count);
    }

    [Fact]
    public void S23520_the_second_direction_stays_on_the_first()
    {
        MeterDirection Way(double[] values)
        {
            var track = new MeterSpanTrack(3600, 1);
            track.Take(values, values.Length);
            return new MeterDirection("Down", "↓", 0.5, new MeterWord("1", "MB/s")) { Plot = new MeterPlot(track.Read()) };
        }

        var facts = new MeterFacts("Network", new MeterWord("1", "MB/s")) { Directions = [Way(Walk(80)), Way([.. Walk(80).Reverse()])] };
        var trace = MeterTraces.Of(facts, ChartType.Area, Width, Height, smooth: true);
        Assert.Equal(2, trace.Lines.Count);
        var (first, second) = (trace.Lines[0].Points, trace.Lines[1].Points);
        Assert.All(second, p =>
        {
            var under = first.Where(q => Math.Abs(q.X - p.X) < 1e-6).Select(q => q.Y).DefaultIfEmpty(double.MaxValue).Min();
            Assert.True(p.Y <= under + 1e-6, $"at {p.X} the second is at {p.Y}, under the first at {under}");
        });
    }

    [Fact]
    public void S23522_a_meters_history_says_where_it_stands_so_it_can_glide()
    {
        // Failed first: no meter said how many readings it ever had, so nothing could tell a new one from a redraw.
        foreach (var line in new[] { false, true })
        {
            var before = MeterBars.Live(Load(200), line, Width);
            var now = MeterBars.Live(Load(201), line, Width);
            Assert.Equal(1, ChartGlide.Moved(before, now));
            Assert.Equal(0, ChartGlide.Moved(now, MeterBars.Live(Load(201), line, Width)));
        }

        Assert.Null(MeterBars.Live(Load(200) with { Level = true }, line: false, Width));
        Assert.Null(MeterBars.Live(new MeterFacts("Ping", new MeterWord("1", "ms")), line: false, Width));

        // A slow value moves on with its bar, not with every reading.
        var track = new MeterSpanTrack(300, 1, barSeconds: 60);
        track.Take(new double[61], 61);
        var kept = track.Read().Kept;
        Assert.Equal(track.Read().Readings.Count, kept);
        track.Take([0], 62);
        Assert.Equal(kept, track.Read().Kept);
    }

    [Fact]
    public void S23522_a_glide_starts_exactly_where_the_last_draw_stood()
    {
        const int Lead = 1;
        var step = MeterBars.Live(Load(200), line: false, Width)!.Value.Step;
        var before = MeterBars.Of(Load(200), Width, Height, Lead).OrderBy(b => b.X).ToList();
        var now = MeterBars.Of(Load(201), Width, Height, Lead).OrderBy(b => b.X).ToList();

        // The bar that left is drawn still, one slot before the field, and every bar moved by one slot to the DIP's last part.
        Assert.Equal(-step, now[0].X, 6);
        Assert.Equal(before.Count, now.Count);
        for (var i = 0; i < now.Count - 1; i++)
        {
            Assert.Equal(before[i + 1].X, now[i].X + step, 6);
            Assert.Equal(before[i + 1].Top, now[i].Top);
        }

        // At rest the bars stand on whole DIPs, none outside.
        Assert.All(MeterBars.Of(Load(201), Width, Height), b => Assert.True(b.X >= 0 && b.X == Math.Round(b.X)));

        var trace = MeterTraces.Of(Load(201), ChartType.Line, Width, Height, smooth: true, Lead);
        Assert.True(trace.Lines[0].Points[0].X < 0);
    }

    [Fact]
    public void S6334_the_glides_clock_starts_keeps_and_settles()
    {
        var clock = new GlideClock();
        ChartLive At(long slot) => new(slot, 8);
        Assert.Equal(GlideAct.Settle, clock.Step(At(10), 300, 1000).Act);
        Assert.Equal(GlideAct.Settle, clock.Step(At(11), 300, 2000).Act);

        var start = clock.Step(At(12), 300, 3000);
        Assert.Equal(new GlideStep(GlideAct.Start, 1, 8, TimeSpan.FromSeconds(1)), start);
        Assert.True(clock.Gliding);
        Assert.Equal(new GlideStep(GlideAct.Keep, 1), clock.Step(At(12), 300, 3500));
        Assert.Equal(GlideAct.Settle, clock.Step(At(12), 280, 3600).Act);
        Assert.Equal(GlideAct.Start, clock.Step(At(13), 280, 4000).Act);
        Assert.Equal(GlideAct.Settle, clock.Step(At(13), 280, 5100).Act);

        // The switch off, then on: the pace starts again.
        Assert.Equal(GlideAct.Settle, clock.Step(null, 280, 5200).Act);
        Assert.Equal(GlideAct.Settle, clock.Step(At(14), 280, 6000).Act);
        Assert.Equal(GlideAct.Settle, clock.Step(At(15), 280, 7000).Act);
        Assert.Equal(GlideAct.Start, clock.Step(At(16), 280, 8000).Act);
    }

    [Fact]
    public void S6334_the_debug_design_text_sets_the_switch()
    {
        var design = new DesignState();
        Assert.Empty(DesignText.Apply(design, "smoothGraphs=on"));
        Assert.True(design.SmoothGraphs);
    }
}
