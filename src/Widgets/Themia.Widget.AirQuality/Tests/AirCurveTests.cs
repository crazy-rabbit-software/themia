using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>[S-21236] [S-21237] The curve's geometry and the band marks.</summary>
public sealed class AirCurveTests
{
    private static readonly DateTime Start = new(2026, 12, 23, 10, 0, 0);

    private static IReadOnlyList<AirPoint> Points(params double[] indexes) => [.. indexes.Select((v, i) => new AirPoint(Start.AddHours(i), v))];

    [Fact]
    public void S21236_the_line_runs_from_edge_to_edge_and_changes_colour_exactly_at_the_limit()
    {
        var curve = AirCurve.Of(AirQualityScale.European, Points(20, 30, 50, 30), 300, 100)!;

        Assert.Equal((0, 300), (curve.Line[0].X, curve.Line[^1].X));
        Assert.Equal([AirCurve.Course, ColourRole.Caution, AirCurve.Course], curve.Stretches.Select(s => s.Role));
        Assert.Equal(curve.Limit, curve.Stretches[1].Spots[0].Y, 6);
        Assert.Equal(curve.Limit, curve.Stretches[1].Spots[^1].Y, 6);
        for (var i = 1; i < curve.Stretches.Count; i++)
        {
            Assert.Equal(curve.Stretches[i - 1].Spots[^1], curve.Stretches[i].Spots[0]);
        }
    }

    [Fact]
    public void S21236_very_bad_air_crosses_both_edges_and_stays_in_the_plot()
    {
        var curve = AirCurve.Of(AirQualityScale.European, Points(20, 130, 0), 300, 100)!;

        Assert.Equal(
            [AirCurve.Course, ColourRole.Caution, ColourRole.Critical, ColourRole.Caution, AirCurve.Course],
            curve.Stretches.Select(s => s.Role));
        Assert.All(curve.Line, p => Assert.InRange(p.Y, 0, 100));
        Assert.All(curve.Stretches, s => Assert.True(s.Spots.Count >= 2));
    }

    [Fact]
    public void S21236_an_index_on_the_limit_is_still_fine()
        => Assert.Equal([AirCurve.Course], AirCurve.Of(AirQualityScale.European, Points(40, 40, 30, 40), 300, 100)!.Stretches.Select(s => s.Role));

    [Fact]
    public void S21236_a_missing_hour_leaves_its_room_and_midnights_stand_at_their_time()
    {
        AirPoint[] hours = [new(Start, 20), new(Start.AddHours(1), 20), new(Start.AddHours(20), 20)];
        var curve = AirCurve.Of(AirQualityScale.European, hours, 200, 60)!;

        Assert.Equal(10, curve.Line[1].X, 6);
        var midnight = Assert.Single(curve.Midnights);
        Assert.Equal(140, midnight.X, 6);
        Assert.Equal(DayOfWeek.Thursday, midnight.Day);
        Assert.Null(AirCurve.Of(AirQualityScale.European, Points(20), 200, 60));
        Assert.Null(AirCurve.Of(AirQualityScale.European, Points(20, 20), 200, 0));
    }

    [Fact]
    public void S21236_a_narrow_card_draws_fewer_hours()
    {
        var hours = Points([.. Enumerable.Repeat(25.0, 97)]);
        Assert.Equal(AirCurve.NarrowHours, AirCurve.Of(AirQualityScale.European, hours, 200, 60)!.Line.Count);
        Assert.Equal(AirCurve.WideHours, AirCurve.Of(AirQualityScale.European, hours, 300, 60)!.Line.Count);
    }

    [Fact]
    public void S21236_the_dot_at_now_lies_on_the_line_whole_inside_the_edge()
    {
        var wide = AirCurve.Of(AirQualityScale.European, Points(20, 30, 30), 200, 60)!;
        Assert.Equal(4, wide.Now.X, 6);
        Assert.Equal(wide.Line[0].Y + ((wide.Line[1].Y - wide.Line[0].Y) * 0.04), wide.Now.Y, 6);

        // Hours nearer than its half: the piece of the line it stands on, not the first.
        var close = AirCurve.Of(AirQualityScale.European, Points([.. Enumerable.Range(0, 64).Select(i => 20.0 + (i % 2 * 10))]), 100, 60)!;
        Assert.Equal(4, close.Now.X, 6);
        Assert.InRange(close.Now.Y, close.Line.Min(p => p.Y), close.Line.Max(p => p.Y));
    }

    [Fact]
    public void S21237_only_the_current_band_is_lit_in_its_colour_and_the_marks_fill_the_width()
    {
        foreach (var band in Enum.GetValues<AirBand>())
        {
            var marks = AirMarks.Of(band, 60);
            Assert.Equal(6, marks.Count);
            Assert.Equal(AirQualityRules.ArcRole(AirQualityRules.Tone(band)), marks[(int)band].Lit);
            Assert.Equal(1, marks.Count(m => m.Lit is not null));
            Assert.Equal(60, marks[^1].X + marks[^1].Width, 6);
        }
    }
}
