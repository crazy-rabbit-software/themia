using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

public class FormattingTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(-5, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1.0 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1.0 MB")]
    [InlineData(1610612736, "1.5 GB")]
    public void Bytes_uses_binary_units_like_the_rest_of_windows(double bytes, string expected)
    {
        Assert.Equal(expected, Formatting.Bytes(bytes));
    }

    [Fact]
    public void Bytes_drops_the_decimal_once_it_stops_carrying_information()
    {
        // "931 GB" is useful; "931.0 GB" is noise.
        Assert.Equal("931 GB", Formatting.Bytes(931.4 * 1024 * 1024 * 1024));
        Assert.Equal("1.4 GB", Formatting.Bytes(1.44 * 1024 * 1024 * 1024));
    }

    [Theory]
    [InlineData(2.2, 8, "2.2", "8 GB")]
    [InlineData(2, 7.99, "2.0", "8 GB")]
    [InlineData(21.4, 36.5, "21", "37 GB")]
    [InlineData(9.97, 16, "10", "16 GB")]
    [InlineData(0.2, 16, "0.20", "16 GB")]
    [InlineData(0.21, 16, "0.21", "16 GB")]
    [InlineData(0.94, 16, "0.94", "16 GB")]
    [InlineData(0.96, 16, "1.0", "16 GB")]
    [InlineData(0.005, 16, "0.01", "16 GB")]
    [InlineData(0.001, 16, "0.0", "16 GB")]
    [InlineData(931, 931, "931", "931 GB")]
    [InlineData(0, 16, "0", "16 GB")]
    [InlineData(0.5, 5.5, "0.50", "5.5 GB")]
    [InlineData(512, 2048, "0.50", "2 TB")]
    public void S21385_a_part_of_a_whole_is_written_in_the_wholes_unit(double part, double whole, string figure, string total)
        => Assert.Equal((figure, total), Formatting.BytesOf(Locale.En, part * (1L << 30), whole * (1L << 30)));

    [Fact]
    public void Bytes_never_runs_out_of_units()
    {
        var huge = Formatting.Bytes(double.MaxValue / 2);

        Assert.EndsWith("PB", huge);
    }

    [Fact]
    public void Bytes_handles_non_finite_input_without_throwing()
    {
        Assert.Equal("0 B", Formatting.Bytes(double.NaN));
        Assert.Equal("0 B", Formatting.Bytes(double.NegativeInfinity));
    }

    [Theory]
    [InlineData(0, "0%")]
    [InlineData(0.5, "50%")]
    [InlineData(1, "100%")]
    [InlineData(2, "100%")]
    [InlineData(-1, "0%")]
    public void Percent_clamps_to_the_zero_to_one_range(double fraction, string expected)
    {
        Assert.Equal(expected, Formatting.Percent(fraction));
    }

    [Fact]
    public void Percent_never_rounds_a_busy_machine_down_to_zero()
    {
        // 0.001 load is not "nothing is happening".
        Assert.Equal("1%", Formatting.Percent(0.001));
    }

    [Fact]
    public void Percent_never_rounds_an_incomplete_value_up_to_one_hundred()
    {
        // A disk at 99.8% is not full, and saying "100%" would read as though it were.
        Assert.Equal("99%", Formatting.Percent(0.998));
    }

    [Fact]
    public void Percent_reports_non_finite_input_as_unknown_rather_than_zero()
    {
        Assert.Equal("--", Formatting.Percent(double.NaN));
    }

    [Theory]
    [InlineData(0, "--")]
    [InlineData(-60, "--")]
    [InlineData(90, "1m")]
    [InlineData(2100, "35m")]
    [InlineData(15600, "4h 20m")]
    [InlineData(7200, "2h")]
    [InlineData(1, "<1m")]
    [InlineData(59, "<1m")]
    [InlineData(60, "1m")]
    [InlineData(277200, "77h")]
    [InlineData(98100, "27h 15m")]
    [InlineData(9900, "2h 45m")]
    public void S22030_the_default_is_hours_and_minutes_and_never_days(int seconds, string expected)
    {
        Assert.Equal(expected, Formatting.Duration(TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(3, 5, 18, 7, 1, "3d", "3 T")]
    [InlineData(3, 5, 18, 7, 2, "3d 5h", "3 T 5 h")]
    [InlineData(3, 5, 18, 7, 3, "3d 5h 18m", "3 T 5 h 18 min")]
    [InlineData(3, 5, 18, 7, 4, "3d 5h 18m 7s", "3 T 5 h 18 min 7 s")]
    [InlineData(0, 20, 3, 9, 2, "20h 3m", "20 h 3 min")]
    [InlineData(0, 1, 2, 3, 3, "1h 2m 3s", "1 h 2 min 3 s")]
    [InlineData(0, 0, 12, 5, 2, "12m 5s", "12 min 5 s")]
    [InlineData(0, 0, 0, 45, 2, "45s", "45 s")]
    [InlineData(0, 2, 0, 9, 2, "2h", "2 h")]
    [InlineData(0, 2, 0, 9, 3, "2h 9s", "2 h 9 s")]
    [InlineData(3, 0, 18, 0, 2, "3d", "3 T")]
    [InlineData(3, 0, 18, 0, 3, "3d 18m", "3 T 18 min")]
    [InlineData(0, 0, 0, 0, 2, "0s", "0 s")]
    [InlineData(0, 0, -5, 0, 2, "--", "--")]
    public void S22030_a_length_is_its_largest_units_without_the_ones_of_none(int days, int hours, int minutes, int seconds, int parts, string english, string german)
    {
        var span = new TimeSpan(days, hours, minutes, seconds);
        Assert.Equal((english, german), (Formatting.Duration(Locale.En, span, parts), Formatting.Duration(Locale.De, span, parts)));
    }

    [Theory]
    [InlineData(3, 0, 18, 0, 3, "3d 0h 18m")]
    [InlineData(0, 0, 12, 0, 2, "12m 0s")]
    [InlineData(0, 1, 0, 0, 2, "1h 0m")]
    [InlineData(0, 0, 0, 5, 2, "5s")]
    public void S22030_a_ticking_figure_keeps_every_one_of_its_units(int days, int hours, int minutes, int seconds, int parts, string said)
        => Assert.Equal(said, Formatting.Duration(Locale.En, new TimeSpan(days, hours, minutes, seconds), parts, zeros: true));

    [Theory]
    [InlineData(Locale.Ja, "3日5時間", "3日", "2時間")]
    [InlineData(Locale.Pl, "3 d 5 godz.", "3 d", "2 godz.")]
    [InlineData(Locale.Id, "3h 5j", "3h", "2j")]
    [InlineData(Locale.Ar, "٣ ي ٥ س", "٣ ي", "٢ س")]
    public void S22030_a_language_keeps_its_units_and_its_spacing(Locale locale, string daysHours, string days, string hours)
        => Assert.Equal((daysHours, days, hours), (Formatting.Duration(locale, new TimeSpan(3, 5, 0, 0), 2), Formatting.Duration(locale, TimeSpan.FromDays(3), 2),
            Formatting.Duration(locale, TimeSpan.FromHours(2))));

    /// <summary>A unit alone and one beside another are written alike in every language: the joined ones are the language's own sentences for the pair.</summary>
    [Fact]
    public void S22030_joined_units_read_as_each_languages_own_pairs()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            Assert.Equal(Strings.Format(locale, Str.WidgetsB_Units_HoursMinutes, ("hours", 4), ("minutes", 20)), Formatting.Duration(locale, new TimeSpan(4, 20, 0)));
            Assert.Equal(Strings.Format(locale, Str.WidgetsB_Units_DaysHours, ("days", 3), ("hours", 5)), Formatting.Duration(locale, new TimeSpan(3, 5, 0, 0), 2));
        }
    }

    [Theory]
    [InlineData(Locale.En, "<1m", "40s")]
    [InlineData(Locale.De, "<1 min", "40 s")]
    [InlineData(Locale.Ja, "1分未満", "40秒")]
    public void S22030_some_of_less_than_a_minute_never_reads_as_none(Locale locale, string said, string inSeconds)
        => Assert.Equal((said, inSeconds), (Formatting.Duration(locale, TimeSpan.FromSeconds(40)), Formatting.Duration(locale, TimeSpan.FromSeconds(40), 2)));

    [Fact]
    public void S22030_a_length_has_one_unit_at_least()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Formatting.Duration(Locale.En, TimeSpan.FromHours(1), 0));

    // ---- relative timestamps ----------------------------------------------------------------

    private static readonly DateTimeOffset Now = new(2026, 9, 24, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "now")]
    [InlineData(30, "now")]
    [InlineData(4 * 60, "4m")]
    [InlineData(59 * 60, "59m")]
    [InlineData(3 * 3600, "3h")]
    [InlineData(23 * 3600, "23h")]
    public void Ago_counts_up_through_minutes_then_hours(int secondsAgo, string expected)
    {
        Assert.Equal(expected, Formatting.Ago(Locale.En, Now.AddSeconds(-secondsAgo), Now));
    }

    [Fact]
    public void Ago_uses_a_weekday_within_the_last_week()
    {
        // 24 Sep 2026 is a Thursday, so two days earlier is Tuesday.
        Assert.Equal("Tue", Formatting.Ago(Locale.En, Now.AddDays(-2), Now));
    }

    [Fact]
    public void Ago_falls_back_to_a_date_beyond_a_week()
    {
        Assert.Equal("Sep 1", Formatting.Ago(Locale.En, new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero), Now));
        Assert.Equal("1. Sept.", Formatting.Ago(Locale.De, new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero), Now));
    }

    [Fact]
    public void Ago_treats_a_future_timestamp_as_now_rather_than_a_negative_age()
    {
        // Clock skew between a mail provider and this machine is ordinary; "-3m" is not.
        Assert.Equal("now", Formatting.Ago(Locale.En, Now.AddMinutes(5), Now));
    }

    /// <summary>The compact ages in German: its own short units, never English letters.</summary>
    [Theory]
    [InlineData(4 * 60, "4 Min.")]
    [InlineData(3 * 3600, "3 Std.")]
    public void Ago_speaks_the_language(int secondsAgo, string expected)
        => Assert.Equal(expected, Formatting.Ago(Locale.De, Now.AddSeconds(-secondsAgo), Now));

    /// <summary>Sizes, rates, shares and durations carry the language's decimal mark and unit symbols.</summary>
    [Fact]
    public void Figures_follow_the_language()
    {
        var gb = 1.4 * 1024 * 1024 * 1024;
        Assert.Equal("1.4 GB", Formatting.Bytes(Locale.En, gb));
        Assert.Equal("1,4 GB", Formatting.Bytes(Locale.De, gb));
        Assert.Equal("1,4 Go", Formatting.Bytes(Locale.Fr, gb));
        Assert.Equal("0 B", Formatting.Bytes(Locale.En, 0));
        Assert.Equal("1,2 MB/s", Formatting.Rate(Locale.De, 1.2 * 1024 * 1024));
        Assert.Equal("42%", Formatting.Percent(Locale.En, 0.42));
        Assert.Equal("42\u00A0%", Formatting.Percent(Locale.De, 0.42));
        Assert.Equal("1,4 s", Formatting.Latency(Locale.De, 1400));
        Assert.Equal("4h 20m", Formatting.Duration(Locale.En, new TimeSpan(4, 20, 0)));
        Assert.Equal("4 h 20 min", Formatting.Duration(Locale.De, new TimeSpan(4, 20, 0)));
    }
}
