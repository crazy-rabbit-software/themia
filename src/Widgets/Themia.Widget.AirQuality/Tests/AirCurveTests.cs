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
    public void S21236_the_line_runs_from_the_dot_to_the_edge_and_changes_colour_exactly_at_the_limit()
    {
        var curve = AirCurve.Of(AirQualityScale.European, Points(20, 30, 50, 30), 300, 100)!;

        Assert.Equal((AirCurve.DotReach, 300), (curve.Line[0].X, curve.Line[^1].X));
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

        Assert.Equal(4 + (196 / 20.0), curve.Line[1].X, 6);
        var midnight = Assert.Single(curve.Midnights);
        Assert.Equal(4 + (196 * 14 / 20.0), midnight.X, 6);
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
    public void S21236_nothing_of_the_course_stands_before_the_dot_at_now()
    {
        var curve = AirCurve.Of(AirQualityScale.European, Points(20, 30, 50, 30), 200, 60)!;
        Assert.Equal(new ChartPoint(4, curve.Line[0].Y), curve.Now);
        Assert.All(curve.Stretches.SelectMany(s => s.Spots), p => Assert.InRange(p.X, curve.Now.X, 200));
    }

    [Fact]
    public void S21236_the_limits_word_stands_where_the_curve_leaves_it_room_over_the_hairline_or_under_it()
    {
        static (AnswerAnchor Side, double Top)? At(double height, params double[] hours) => AirCurve.Of(AirQualityScale.European, Points(hours), 300, height)!.WordAt(12, 60);
        static double Limit(double height, params double[] hours) => AirCurve.Of(AirQualityScale.European, Points(hours), 300, height)!.Limit;

        Assert.Equal((AnswerAnchor.Start, Limit(100, 25, 25, 25, 25) - 17), At(100, 25, 25, 25, 25));
        Assert.Equal(AnswerAnchor.End, At(100, 60, 25, 25, 25)!.Value.Side);

        // Bad air is over the limit at both ends: the word is under the line.
        Assert.Equal((AnswerAnchor.Start, Limit(100, 130, 130, 130, 130) + 1), At(100, 130, 130, 130, 130));

        // No room over it, none under it.
        Assert.Null(At(30, 25, 25, 25, 25));
        Assert.Null(At(30, 130, 130, 130, 130));
    }

    [Fact]
    public void S21236_every_tick_has_its_days_name()
    {
        var hours = Points([.. Enumerable.Repeat(25.0, 97)]);
        for (var width = 100; width <= 800; width += 7)
        {
            var (labels, ticks) = AirCurve.Of(AirQualityScale.European, hours, width, 60)!.Axis("Now", day => day.ToString()[..3], (text, _) => text.Words.Length * 7, 12);
            Assert.Equal(labels.Where(l => !l.Now).Select(l => Math.Round(l.At - 4, 6)), ticks.Select(x => Math.Round(x, 6)));
            Assert.NotEmpty(ticks);
        }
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
