using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-20950]..[S-20957] The hour of a meter: its parts, what it amounts to, its graph and its words.</summary>
public sealed class MeterSpanTests
{
    private static MeterSpanTrack Track(IEnumerable<double> values, int span = 3600, int period = 1)
    {
        var track = new MeterSpanTrack(span, period);
        double[] all = [.. values];
        track.Take(all, all.Length);
        return track;
    }

    [Fact]
    public void S20950_an_hour_is_120_parts_of_mean_and_peak_with_what_it_amounts_to()
    {
        var values = Enumerable.Repeat(0.2, 3600).ToArray();
        values[1800] = 0.8;
        var span = Track(values).Read();
        Assert.Equal(120, span.Means.Count);
        Assert.Equal(60, span.PeakPart);
        Assert.Equal(0.8, span.Peaks[60]);
        Assert.Equal((29 * 0.2 + 0.8) / 30, span.Means[60], 9);
        Assert.Equal((0.8, 0.2), (span.Highest, span.Lowest));
        Assert.Equal((3599 * 0.2 + 0.8) / 3600, span.Average, 9);
        Assert.Equal(span.Average * 3600, span.Moved, 6);
        Assert.Equal(TimeSpan.FromSeconds(1799), span.PeakAgo);
        Assert.Equal(TimeSpan.FromHours(1), span.Filled);
        Assert.False(span.PeakIsNow);
    }

    [Fact]
    public void S20950_a_start_fills_from_the_end_and_a_gap_stays_one()
    {
        var span = Track([.. Enumerable.Repeat(0.5, 60), double.NaN, .. Enumerable.Repeat(double.NaN, 59), .. Enumerable.Repeat(0.1, 60)]).Read();
        Assert.Equal(116, span.Means.Count(double.IsNaN));
        Assert.True(double.IsNaN(span.Means[0]));
        Assert.Equal(0.1, span.Means[^1], 9);
        Assert.True(double.IsNaN(span.Means[^3]));
        Assert.Equal(TimeSpan.FromMinutes(3), span.Filled);
        Assert.Equal(0.3, span.Average, 9);
    }

    [Fact]
    public void S20950_readings_come_in_one_by_one_as_they_would_at_once()
    {
        double[] values = [.. Enumerable.Range(0, 5000).Select(i => Math.Abs(Math.Sin(i / 90.0)))];
        var track = new MeterSpanTrack(900, 1);
        track.Take(values[..1000], 1000);
        for (var i = 1000; i < values.Length; i++)
        {
            // The feed hands on what it has: one it had already is skipped.
            track.Take(values[(i - 1)..(i + 1)], i + 1);
        }

        var (one, whole) = (track.Read(), Track(values, 900).Read());
        Assert.Equal(whole.Means, one.Means);
        Assert.Equal(whole.Peaks, one.Peaks);
        Assert.Equal(whole with { Means = one.Means, Peaks = one.Peaks }, one);

        // The series begun again (another drive): what was is gone.
        track.Take([0.4], 1);
        Assert.Equal(0.4, track.Read().Average);
        Assert.Equal(1, track.Added);
    }

    [Fact]
    public void S20950_a_rate_at_rest_says_for_how_long()
    {
        var span = Track([.. Enumerable.Repeat(9.0, 100), .. Enumerable.Repeat(0.0, 180)]).Read();
        Assert.Equal(TimeSpan.FromMinutes(3), span.Quiet);
        Assert.Equal("Quiet for 3m", MeterWords.Quiet(Locale.En, span)[0].Text);
        Assert.Empty(MeterWords.Quiet(Locale.En, Track([1, 2]).Read()));
        Assert.False(MeterSpan.Empty.HasReadings);
        Assert.False(Track([double.NaN, double.NaN]).Read().HasReadings);
    }

    [Theory]
    [InlineData(MeterWords.AtRest - 0.1, true)]
    [InlineData(MeterWords.AtRest, false)]
    public void S20957_what_is_written_as_nothing_is_at_rest(double rate, bool quiet)
    {
        var track = new MeterSpanTrack(3600, 1, MeterWords.AtRest);
        track.Take([5e6, rate, rate], 3);
        Assert.Equal(quiet, track.Read().Quiet > TimeSpan.Zero);
        Assert.Equal(quiet, MeterWords.Rate(Locale.En, rate) == "0 MB/s");
    }

    [Theory]
    [InlineData(0.0, "0 MB/s")]
    [InlineData(200.0, "0 MB/s")]
    [InlineData(286.0 * 1024, "286 KB/s")]
    [InlineData(999.0 * 1024, "999 KB/s")]
    [InlineData(999.6 * 1024, "1.0 MB/s")]
    [InlineData(1000.0 * 1024, "1.0 MB/s")]
    [InlineData(3.4 * 1024 * 1024, "3.4 MB/s")]
    [InlineData(9.97 * 1024 * 1024, "10 MB/s")]
    [InlineData(13.2 * 1024 * 1024, "13 MB/s")]
    [InlineData(1010.0 * 1024 * 1024, "1.0 GB/s")]
    [InlineData(double.NaN, "0 MB/s")]
    public void S20957_a_rate_never_has_four_digits(double rate, string said) => Assert.Equal(said, MeterWords.Rate(Locale.En, rate));

    [Fact]
    public void S20957_no_rate_is_wider_than_its_held_form_nor_has_four_digits()
    {
        for (var rate = 1.0; rate < 1e13; rate *= 1.013)
        {
            var said = MeterWords.Rate(Locale.En, rate);
            Assert.InRange(said.Count(char.IsDigit), 1, 3);
        }
    }

    [Fact]
    public void S20957_an_amount_keeps_a_decimal_from_a_gigabyte_and_a_rate_has_shorter_units()
    {
        const double Mega = 1024 * 1024;
        Assert.Equal("11.3 GB", MeterWords.Amount(Locale.En, 11.3 * 1024 * Mega));
        Assert.Equal("320 MB", MeterWords.Amount(Locale.En, 320 * Mega));
        Assert.Equal("4.1 GB", MeterWords.Amount(Locale.En, 4.1 * 1024 * Mega));
        Assert.Equal("0 MB", MeterWords.Amount(Locale.En, 0));
        Assert.Equal(new MeterWord("286", " KB/s", " K", "0.3", "888", " MB/s"), MeterWords.RateFigure(Locale.En, 286 * 1024));
        Assert.Equal(new MeterWord("13", " MB/s", " M", "13", "888", " MB/s"), MeterWords.RateFigure(Locale.En, 13 * Mega));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S20956_a_length_and_a_clock_time_are_the_apps_own(Locale locale)
    {
        var filling = Track(Enumerable.Repeat(0.3, 720)).Read();
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(12)), MeterWords.Legend(locale, filling), StringComparison.Ordinal);
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(12)), MeterWords.During(locale, filling, "x")[0].Text, StringComparison.Ordinal);
        var quiet = Track([9, .. Enumerable.Repeat(0.0, 180)]).Read();
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(3)), MeterWords.Quiet(locale, quiet)[0].Text, StringComparison.Ordinal);
        var now = new DateTimeOffset(2026, 12, 23, 16, 40, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23)));
        var peaked = filling with { PeakPart = 60, PeakAgo = TimeSpan.FromMinutes(30) };
        Assert.Contains(LocaleFormat.Time(locale, new TimeOnly(16, 10)), MeterWords.PeakAt(locale, peaked, now).Text, StringComparison.Ordinal);
        Assert.Contains(Formatting.BytesOf(locale, 3e9, 9e9).Whole, MeterWords.Of(locale, 3e9, 9e9), StringComparison.Ordinal);
    }

    [Fact]
    public void S20956_the_words_say_the_span_there_is()
    {
        var full = Track(Enumerable.Repeat(0.3, 3600)).Read();
        Assert.Equal("Last hour", MeterWords.Legend(Locale.En, full));
        Assert.Equal(["Peak 74% in the last hour", "Peak 74% in 1h", "Peak 74%"], MeterWords.During(Locale.En, full, MeterWords.Peak(Locale.En, "74%", "100%")).Select(w => w.Text));
        Assert.Equal([(true, false), (true, false), (true, false), (false, true)], MeterWords.During(Locale.En, full, "11.3 GB read", "11.3 GB").Select(w => (w.Span, w.Timeless)));
        Assert.True(MeterWords.During(Locale.En, full, MeterWords.Peak(Locale.En, "74%", "100%"))[^1] is { Timeless: true, OfGraph: true });
        Assert.Equal(("11.3 GB in 1h", "88.8 GB in 1h"), (MeterWords.In(Locale.En, full, new("11.3 GB", "88.8 GB")).Text, MeterWords.In(Locale.En, full, new("11.3 GB", "88.8 GB")).Held));
        Assert.Equal("11.3 GB in 1h", MeterWords.During(Locale.En, full, "11.3 GB read", "11.3 GB")[2].Text);
        Assert.Equal("Peak 100% in the last hour", MeterWords.During(Locale.En, full, MeterWords.Peak(Locale.En, "74%", "100%"))[0].Held);

        var filling = Track(Enumerable.Repeat(0.3, 720)).Read();
        Assert.Equal("Last 12m", MeterWords.Legend(Locale.En, filling));
        var minute = full with { Seconds = 60, Filled = TimeSpan.FromSeconds(60) };
        Assert.Equal("Peak 61% in the last minute", MeterWords.During(Locale.En, minute, "Peak 61%")[0].Text);
        Assert.Equal("Peak 61% in 1m", MeterWords.During(Locale.En, minute, "Peak 61%")[1].Text);
        Assert.Equal("Last minute", MeterWords.Legend(Locale.En, minute));
        Assert.Equal("Peak 61% in the last 12m", MeterWords.During(Locale.En, filling, "Peak 61%")[0].Text);
        Assert.Equal("Peak 61% in 12m", MeterWords.During(Locale.En, filling, "Peak 61%")[1].Text);
        Assert.Equal("Last 15m", MeterWords.Legend(Locale.En, Track(Enumerable.Repeat(0.3, 3600), 900).Read()));

        var now = new DateTimeOffset(2026, 12, 23, 10, 40, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23)));
        var peaked = full with { PeakPart = 60, PeakAgo = TimeSpan.FromMinutes(30) };
        Assert.Equal($"Peak 74% at {LocaleFormat.Time(Locale.En, new TimeOnly(10, 10))}", MeterWords.LegendEnds(Locale.En, peaked, "Peak 74%", now)[0].Text);
        Assert.Equal(MeterWords.LegendEnds(Locale.En, peaked, "Peak 74%", now)[0].Held, MeterWords.LegendEnds(Locale.En, full with { PeakPart = 119 }, "Peak 74%", now)[0].Held);
        Assert.Equal(("4", "%", "888"), (MeterWords.ShareFigure(Locale.En, 0.04).Value, MeterWords.ShareFigure(Locale.En, 0.04).Unit, MeterWords.ShareFigure(Locale.En, 0.04).Held));
        Assert.Equal("Peak 74% now", MeterWords.LegendEnds(Locale.En, full with { PeakPart = 119 }, "Peak 74%", now)[0].Text);
        Assert.Equal(["Down, peak 8.9 MB/s in the last hour", "Down, peak 8.9 MB/s in 1h", "Down, peak 8.9 MB/s", "Down"], MeterWords.Direction(Locale.En, full, "Down", "8.9 MB/s", MeterWords.RateHeld(Locale.En)).Select(w => w.Text));
    }

    [Fact]
    public void S20951_the_graph_joins_parts_stays_in_its_box_and_marks_the_peak()
    {
        var values = Enumerable.Repeat(0.2, 3600).ToArray();
        values[1800] = 0.8;
        var plot = new MeterPlot(Track(values).Read(), 1);
        foreach (var (width, height) in new[] { (300.0, 36.0), (60, 28), (20, 60), (800, 300) })
        {
            var curve = MeterPlots.Curve(plot, width, height);
            var line = Assert.Single(curve.Line);
            Assert.True(line.Count == 2 || line[1].X - line[0].X >= Math.Min(MeterPlots.LineStep, width / 119) - 1e-9, $"{width}: {line[1].X - line[0].X}");
            Assert.All(line.Concat(curve.Wash[0]), p => Assert.True(p.X >= 0 && p.X <= width && p.Y >= MeterPlots.Air && p.Y <= height - MeterPlots.Air));
            Assert.Equal((0.0, width), (line[0].X, Math.Round(line[^1].X, 9)));
            Assert.InRange(curve.Peak!.Value.X, width * 0.4, width * 0.6);
            Assert.Equal(curve.Wash[0].Min(p => p.Y), curve.Peak.Value.Y, 6);
        }

        Assert.Empty(MeterPlots.Curve(new MeterPlot(MeterSpan.Empty), 300, 60).Line);
    }

    [Fact]
    public void S20951_the_first_reading_is_a_column_of_one_width_with_its_line()
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([5.0], 1);
        foreach (var width in new[] { 60.0, 150, 300, 800 })
        {
            var curve = MeterPlots.Curve(new MeterPlot(track.Read()), width, 40);
            var (line, wash) = (Assert.Single(curve.Line), Assert.Single(curve.Wash));
            Assert.Equal((wash[0].X, wash[^1].X), (line[0].X, line[^1].X));
            Assert.Equal((width - MeterPlots.LineStep, width), (Math.Round(line[0].X, 6), Math.Round(line[^1].X, 6)));
        }
    }

    [Fact]
    public void S20951_a_rates_graph_reaches_its_own_peak_and_a_gap_splits_it()
    {
        var plot = new MeterPlot(Track([.. Enumerable.Repeat(5.0, 1200), .. Enumerable.Repeat(double.NaN, 1200), .. Enumerable.Repeat(50.0, 1200)]).Read());
        var curve = MeterPlots.Curve(plot, 300, 60);
        Assert.Equal(2, curve.Line.Count);
        Assert.Equal(MeterPlots.Air, curve.Line[1][0].Y, 6);
    }

    [Fact]
    public void S20957_a_part_of_a_whole_says_its_unit_once_and_a_sentence_keeps_its_figure()
    {
        const double gb = 1L << 30;
        Assert.Equal("21 of 37 GB", MeterWords.Of(Locale.En, 21 * gb, 37 * gb));
        Assert.Equal("0.50 of 8 GB", MeterWords.Of(Locale.En, gb / 2, 8 * gb));
        Assert.Equal(new MeterWord("15", " GB free"), MeterWord.In("15 GB free", "15 GB"));
        Assert.Equal(new MeterWord("Free: 15 GB"), MeterWord.In("Free: 15 GB", "15 GB"));
    }

    [Fact]
    public void S20966_the_way_ahead_starts_where_the_past_ends_with_or_without_one()
    {
        var plot = new MeterPlot(Track(Enumerable.Repeat(0.6, 3600)).Read(), 1) { Ahead = new MeterAhead(0.25, 0.6, 0) };
        var curve = MeterPlots.Curve(plot, 400, 104);
        Assert.Equal((100.0, 42.0), (Math.Round(curve.Line[0][^1].X, 6), Math.Round(curve.Line[0][^1].Y, 6)));
        Assert.Equal((new Themia.Sdk.Kit.ChartPoint(100, 42), new Themia.Sdk.Kit.ChartPoint(400, 102)), curve.Ahead!.Value);
        Assert.Null(curve.Peak);

        var alone = MeterPlots.Curve(plot with { Span = MeterSpan.Empty, Ahead = new MeterAhead(0, 1, 1) }, 400, 104);
        Assert.Empty(alone.Line);
        Assert.Equal((MeterPlots.NowMark, MeterPlots.NowMark), (alone.Ahead!.Value.Now.X, alone.Ahead.Value.Now.Y));
    }

    [Theory]
    [InlineData(MeterPressure.Normal, true, ColourRole.TextPrimary)]
    [InlineData(MeterPressure.Elevated, true, ColourRole.Caution)]
    [InlineData(MeterPressure.Critical, true, ColourRole.Critical)]
    [InlineData(MeterPressure.Critical, false, ColourRole.TextSecondary)]
    public void S20955_the_figure_takes_the_pressures_colour(MeterPressure pressure, bool available, ColourRole role)
        => Assert.Equal(role, MeterWarning.Figure(pressure, available));

    [Fact]
    public void S20964_programs_have_names_people_know_and_hold_their_places_until_read()
    {
        Assert.Equal(("Windows services (74)", "Services (74)"), MeterPrograms.Names(Locale.En, "svchost", null, 74));
        Assert.Equal(("Desktop Window Manager", "Desktop"), MeterPrograms.Names(Locale.En, "dwm.exe", "x", 1));
        Assert.Equal(("Memory Compression", "Compressed"), MeterPrograms.Names(Locale.En, "Memory Compression", null, 1));
        Assert.Equal(("Windows Explorer", "Explorer"), MeterPrograms.Names(Locale.En, "explorer", "Windows Explorer", 1));
        Assert.Equal(("spoolsv", null), MeterPrograms.Names(Locale.En, "spoolsv", "Microsoft® Windows® Operating System", 1));
        Assert.Equal(MeterPrograms.Most, MeterPrograms.Rows(Locale.En, null, ProcessSort.Cpu).Count);
    }

    private static readonly SeriesPoint Lost = new(0, Missed: true), Asleep = new(double.NaN), Answer = new(12);

    private static (MeterSpan Span, IReadOnlyList<bool> Missed) Probed(params SeriesPoint[] points)
    {
        var track = new MeterSpanTrack(3600, 5);
        double[] values = [.. points.Select(p => p.Answer ?? double.NaN)];
        track.Take(values, points.Length);
        var span = track.Read();
        return (span, span.Missed(points, points.Length));
    }

    private static IEnumerable<SeriesPoint> Of(SeriesPoint point, int count) => Enumerable.Repeat(point, count);

    [Fact]
    public void S21387_a_part_is_missed_where_it_was_asked_and_nothing_answered()
    {
        // Six probes a part: answered, one lost among answers, all lost, asleep, asked in vain once.
        var (span, missed) = Probed([.. Of(Answer, 6), Lost, .. Of(Answer, 5), .. Of(Lost, 6), .. Of(Asleep, 6), Lost]);
        Assert.Equal(6, span.PartReadings);
        Assert.Equal([false, false, true, false, true], missed.TakeLast(5));
        Assert.DoesNotContain(true, missed.SkipLast(5));

        // The newest points alone, of a series that had more: the same parts.
        SeriesPoint[] all = [.. Of(Answer, 720), .. Of(Lost, 12)];
        var held = Probed(all);
        Assert.Equal(held.Missed, held.Span.Missed([.. all.TakeLast(720)], all.Length));
        Assert.Equal(2, held.Missed.Count(m => m));
    }

    [Fact]
    public void S21387_the_stretch_stands_over_the_gap_it_leaves_in_the_line()
    {
        var (span, missed) = Probed([.. Of(Answer, 360), .. Of(Lost, 60), .. Of(Answer, 264), .. Of(Lost, 36)]);
        var curve = MeterPlots.Curve(new MeterPlot(span) { Missed = missed }, 1190, 60);
        Assert.Equal([(590.0, 700.0), (1130.0, 1190.0)], curve.Missed.Select(m => (Math.Round(m.From), Math.Round(m.To))));
        Assert.Empty(MeterPlots.Curve(new MeterPlot(span), 1190, 60).Missed);
        for (var width = 20; width <= 800; width += 13)
        {
            Assert.All(MeterPlots.Curve(new MeterPlot(span) { Missed = missed }, width, 40).Missed, m => Assert.True(m.From >= 0 && m.To <= width && m.To > m.From));
        }
    }

    [Fact]
    public void S21387_a_host_that_never_answered_is_the_line_at_the_foot_alone()
    {
        var (span, missed) = Probed([.. Of(Lost, 720)]);
        var curve = MeterPlots.Curve(new MeterPlot(span) { Missed = missed }, 300, 60);
        Assert.Empty(curve.Line);
        Assert.Equal([(0.0, 300.0)], curve.Missed);
    }
}
