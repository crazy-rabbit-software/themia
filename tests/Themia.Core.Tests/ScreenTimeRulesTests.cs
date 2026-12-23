using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

public sealed class ScreenTimeRulesTests
{
    private static ScreenTimeApp App(string key, long seconds, string? path = null) => new(key, key.ToUpperInvariant(), seconds, path);

    private static ScreenTimeDay Day(string date, params ScreenTimeApp[] apps)
        => new(date, apps.Sum(a => a.Seconds), apps, 0);

    private static readonly HashSet<string> None = [];

    // ---- [S-452] durations, top apps, segments --------------------------------------------------

    [Theory]
    [InlineData((3 * 3600) + (24 * 60), "3h 24m")]
    [InlineData(3600, "1h 0m")]
    [InlineData((10 * 3600) + (59 * 60) + 59, "10h 59m")]
    [InlineData(60, "1m")]
    [InlineData((59 * 60) + 59, "59m")]
    [InlineData(59, "<1m")]
    [InlineData(0, "<1m")]
    [InlineData(-5, "<1m")]
    public void S452_durations(double seconds, string expected) => Assert.Equal(expected, ScreenTimeRules.FormatDuration(seconds));

    [Fact]
    public void S452_top_sorts_busiest_first_and_caps()
    {
        var apps = new[] { App("chrome", 5000), App("code", 9000), App("discord", 1200), App("terminal", 300) };

        Assert.Equal(["code", "chrome"], ScreenTimeRules.Top(apps, 2).Select(a => a.App));
        Assert.Empty(ScreenTimeRules.Top(apps, 0));
        Assert.Empty(ScreenTimeRules.Top(apps, -3));
        Assert.Equal(4, ScreenTimeRules.Top(apps, 99).Count);
    }

    [Theory]
    [InlineData(12, 12, 12)]  // room for all: all named, no "Other"
    [InlineData(10, 12, 9)]   // ten rows for twelve apps: nine named, the tenth is "Other"
    [InlineData(1, 12, 1)]    // [S-20798] one row: the busiest app, never "Other" alone
    [InlineData(0, 12, 0)]
    [InlineData(4, 2, 2)]
    public void S3351_a_short_list_leaves_its_last_row_to_other(int rows, int apps, int named)
    {
        Assert.Equal(named, ScreenTimeRules.ListNamed(rows, apps));
    }

    [Fact]
    public void S452_segments_are_shares_with_cumulative_offsets()
    {
        var segments = ScreenTimeRules.Segments([App("a", 60), App("b", 30), App("c", 10)], 100, 5, "Other");

        Assert.Equal(["a", "b", "c"], segments.Select(s => s.Key));
        Assert.Equal([0.6, 0.3, 0.1], segments.Select(s => s.Fraction));
        Assert.Equal([0, 0.6, 0.9], segments.Select(s => s.Start));
        Assert.DoesNotContain(segments, s => s.IsOther);
    }

    [Fact]
    public void S452_apps_beyond_the_cap_fold_into_one_other_wedge()
    {
        var segments = ScreenTimeRules.Segments([App("a", 60), App("b", 30), App("c", 8), App("d", 2)], 100, 2, "Other");

        Assert.Equal(["a", "b", ScreenTimeRules.OtherKey], segments.Select(s => s.Key));
        var other = segments[2];
        Assert.True(other.IsOther);
        Assert.Equal("Other", other.Name);
        Assert.Equal(10, other.Seconds);
        Assert.Equal(0.1, other.Fraction, 6);
        Assert.Equal(0.9, other.Start, 6);
    }

    [Fact]
    public void S452_no_ring_without_a_total_and_no_negative_remainder()
    {
        Assert.Empty(ScreenTimeRules.Segments([App("a", 0)], 0, 5, "Other"));

        var over = ScreenTimeRules.Segments([App("a", 120)], 100, 5, "Other");
        Assert.Single(over);
        Assert.Equal(1, over[0].Fraction);
    }

    // ---- [S-455] hidden apps ----------------------------------------------------------------------

    [Fact]
    public void S455_hiding_an_app_rebases_the_total_and_the_ring()
    {
        var apps = new[] { App("code", 100), App("chrome", 60), App("explorer", 20) };
        var shown = ScreenTimeRules.Visible(apps, new HashSet<string> { "explorer" });

        Assert.Equal(180, ScreenTimeRules.Sum(apps));
        Assert.Equal(160, ScreenTimeRules.Sum(shown));
        Assert.Equal(0, ScreenTimeRules.Sum([App("x", -5)]));

        var segments = ScreenTimeRules.Segments(shown, ScreenTimeRules.Sum(shown), 5, "Other");
        Assert.Equal(["code", "chrome"], segments.Select(s => s.Key));
        Assert.Equal(100.0 / 160, segments[0].Fraction, 6);
    }

    // ---- [S-3321] [S-3330] period and style -----------------------------------------------------------

    [Fact]
    public void S3330_the_chart_draws_a_week_or_a_month()
    {
        Assert.Equal(ScreenTimePeriod.Week, ScreenTimeRules.ChartPeriod(ScreenTimePeriod.Day));
        Assert.Equal(ScreenTimePeriod.Week, ScreenTimeRules.ChartPeriod(ScreenTimePeriod.Week));
        Assert.Equal(ScreenTimePeriod.Month, ScreenTimeRules.ChartPeriod(ScreenTimePeriod.Month));
        Assert.Equal(ScreenTimePeriod.Week, ScreenTimeRules.ChartPeriod((ScreenTimePeriod)42));
    }

    [Fact]
    public void S3321_an_unknown_period_reads_as_a_day()
        => Assert.Equal(ScreenTimePeriod.Day, ScreenTimeRules.ClampPeriod((ScreenTimePeriod)42));

    [Fact]
    public void S451_windows_are_seven_and_thirty_days()
    {
        Assert.Equal(1, ScreenTimeRules.RangeLength(ScreenTimePeriod.Day));
        Assert.Equal(7, ScreenTimeRules.RangeLength(ScreenTimePeriod.Week));
        Assert.Equal(30, ScreenTimeRules.RangeLength(ScreenTimePeriod.Month));
    }

    // ---- [S-456] window drawings ---------------------------------------------------------------------

    private static readonly ScreenTimeDay[] Window =
    [
        Day("2026-07-01", App("code", 3600), App("chrome", 1800)),
        Day("2026-07-02", App("chrome", 600)),
        Day("2026-07-03", App("code", 1200), App("spotify", 300)),
    ];

    [Fact]
    public void S456_day_totals_rebase_without_hidden_apps_and_keep_zero_days()
    {
        var all = ScreenTimeRules.DayTotals(Window, None);
        Assert.Equal([5400L, 600L, 1500L], all.Select(d => d.Seconds));
        Assert.Equal(5400, ScreenTimeRules.Busiest(all));

        var noCode = ScreenTimeRules.DayTotals(Window, new HashSet<string> { "code" });
        Assert.Equal([1800L, 600L, 300L], noCode.Select(d => d.Seconds));
        Assert.Equal(0, ScreenTimeRules.Busiest([]));
    }

    [Fact]
    public void S456_aggregate_sums_apps_across_the_window_busiest_first()
    {
        var apps = ScreenTimeRules.Aggregate(Window, None);
        Assert.Equal(["code", "chrome", "spotify"], apps.Select(a => a.App));
        Assert.Equal([4800L, 2400L, 300L], apps.Select(a => a.Seconds));
        Assert.Equal(["chrome", "spotify"], ScreenTimeRules.Aggregate(Window, new HashSet<string> { "code" }).Select(a => a.App));
    }

    [Fact]
    public void S456_aggregate_keeps_the_first_known_path()
    {
        var apps = ScreenTimeRules.Aggregate(
            [Day("d1", App("code", 10)), Day("d2", App("code", 20, "C:/code.exe"))],
            None);

        Assert.Equal("C:/code.exe", apps.Single().Path);
        Assert.Equal(30, apps.Single().Seconds);
    }

    // ---- [S-453] averages, shares, switches -------------------------------------------------------

    [Fact]
    public void S453_the_average_divides_by_the_window_length()
    {
        Assert.Equal(3600, ScreenTimeRules.DailyAverage(7 * 3600, 7));
        Assert.Equal(3600.0 / 7, ScreenTimeRules.DailyAverage(3600, 7), 6);
        Assert.Equal(0, ScreenTimeRules.DailyAverage(3600, 0));
        Assert.Equal(0, ScreenTimeRules.DailyAverage(-60, 7));

        var perApp = new[] { 4800.0, 2400, 300 }.Sum(s => ScreenTimeRules.DailyAverage(s, 3));
        Assert.Equal(ScreenTimeRules.DailyAverage(7500, 3), perApp, 6);
    }

    [Fact]
    public void S453_share_is_clamped_and_zero_without_a_total()
    {
        Assert.Equal(0.5, ScreenTimeRules.Share(3600, 7200));
        Assert.Equal(1, ScreenTimeRules.Share(9000, 7200));
        Assert.Equal(0, ScreenTimeRules.Share(3600, 0));
        Assert.Equal(0, ScreenTimeRules.Share(-60, 7200));
    }

    // ---- [S-3322] [S-455] the hidden apps -------------------------------------------------------------

    [Fact]
    public void S3322_preferences_drop_entries_without_a_key()
    {
        var preferences = ScreenTimePreferences.From(["a", string.Empty, " ", " b ", "a"]);

        Assert.Equal(["a", "b"], preferences.Hidden.Order());
        Assert.True(ScreenTimePreferences.From(null).IsEmpty);
    }

    [Fact]
    public void S3322_a_copy_is_its_own()
    {
        var original = ScreenTimePreferences.From(["a"]);
        var copy = original.Copy();
        copy.Hidden.Add("b");

        Assert.Equal(["a"], original.Hidden);
        Assert.Equal(["a", "b"], copy.Hidden.Order());
    }

    [Fact]
    public void S455_the_hidden_apps_list_every_known_app_by_name_ticked_while_shown()
    {
        ScreenTimeApp[] known = [new("msedge", "Microsoft Edge", 300, null), new("code", "Visual Studio Code", 900, null), new("ax", "Arc", 10, null)];
        var list = ScreenTimeRules.ShownApps(known, new HashSet<string> { "msedge" });

        Assert.Equal(["Arc", "Microsoft Edge", "Visual Studio Code"], list.Select(a => a.Name));
        Assert.Equal([true, false, true], list.Select(a => a.Shown));
    }

    [Fact]
    public void S455_a_hidden_app_the_history_no_longer_knows_stays_on_the_list_to_be_shown_again()
    {
        var list = ScreenTimeRules.ShownApps([new("code", "Visual Studio Code", 900, null)], new HashSet<string> { "spotify" });

        var gone = Assert.Single(list, a => a.App == "spotify");
        Assert.False(gone.Shown);
        Assert.Equal(AppNames.Prettify("spotify"), gone.Name);
        Assert.Equal(2, list.Count);
    }

    // ---- [S-3310] [S-3312] the linked focus -------------------------------------------------------------

    [Fact]
    public void S3310_the_hover_wins_over_the_selection()
    {
        Assert.Equal("code", ScreenTimeRules.Focus("code", "chrome"));
        Assert.Equal("chrome", ScreenTimeRules.Focus(null, "chrome"));
        Assert.Null(ScreenTimeRules.Focus(null, null));
    }

    [Fact]
    public void S3312_an_app_folded_into_other_lights_other()
    {
        ScreenTimeApp[] apps = [App("code", 100), App("chrome", 60), App("slack", 20)];
        var parts = ScreenTimeRules.Segments(apps, 180, 1, "Other");

        Assert.Equal("code", ScreenTimeRules.FocusPart("code", parts, apps));
        Assert.Equal(ScreenTimeRules.OtherKey, ScreenTimeRules.FocusPart("slack", parts, apps));
        Assert.Equal(ScreenTimeRules.OtherKey, ScreenTimeRules.FocusPart(ScreenTimeRules.OtherKey, parts, apps));
        Assert.Null(ScreenTimeRules.FocusPart(null, parts, apps));

        // Hidden, or not used in this period: nothing lights, not even Other.
        Assert.Null(ScreenTimeRules.FocusPart("spotify", parts, apps));
        var all = ScreenTimeRules.Segments([App("code", 100)], 100, 7, "Other");
        Assert.Null(ScreenTimeRules.FocusPart("slack", all, [App("code", 100)]));
    }

    // ---- [S-454] the day navigation --------------------------------------------------------------

    [Fact]
    public void S454_a_pinned_day_is_described_against_today()
    {
        var today = new LocalDay(new DateOnly(2026, 7, 2));

        Assert.Equal(ScreenTimeDayKind.Today, ScreenTimeRules.Describe(null, today));
        Assert.Equal(ScreenTimeDayKind.Yesterday, ScreenTimeRules.Describe("2026-07-01", today));
        Assert.Equal(ScreenTimeDayKind.Date, ScreenTimeRules.Describe("2026-06-30", today));
        Assert.Equal(ScreenTimeDayKind.Today, ScreenTimeRules.Describe("2026-07-02", today));
        Assert.Equal(ScreenTimeDayKind.Today, ScreenTimeRules.Describe("garbage", today));

        // After midnight a pinned "yesterday" becomes a plain date.
        Assert.Equal(ScreenTimeDayKind.Date, ScreenTimeRules.Describe("2026-07-01", today.AddDays(1)));
    }

    [Fact]
    public void S454_the_navigation_reaches_ninety_calendar_days()
        => Assert.Equal(89, ScreenTimeRules.MaxHistoryOffset);

    [Fact]
    public void S454_stepping_pins_a_date_and_returning_to_today_unpins()
    {
        var today = new LocalDay(new DateOnly(2026, 7, 2));

        Assert.Equal("2026-07-01", ScreenTimeRules.Step(null, today, -1));
        Assert.Equal("2026-06-30", ScreenTimeRules.Step("2026-07-01", today, -1));
        Assert.Null(ScreenTimeRules.Step("2026-07-01", today, 1));

        // Never past today, never further back than the window.
        Assert.Null(ScreenTimeRules.Step(null, today, 5));
        Assert.Equal(today.AddDays(-89).Key, ScreenTimeRules.Step(today.AddDays(-89).Key, today, -1));
        Assert.False(ScreenTimeRules.CanGoBack(today.AddDays(-89).Key, today));
        Assert.True(ScreenTimeRules.CanGoBack(today.AddDays(-88).Key, today));
        Assert.True(ScreenTimeRules.CanGoBack(null, today));
    }

    [Fact]
    public void S454_a_pinned_date_survives_midnight()
    {
        // Pinned to the 1st on the 2nd; at midnight today becomes the 3rd and the pin stays the 1st.
        var pinned = ScreenTimeRules.Step(null, new LocalDay(new DateOnly(2026, 7, 2)), -1);
        Assert.Equal("2026-07-01", pinned);
        Assert.Equal("2026-06-30", ScreenTimeRules.Step(pinned, new LocalDay(new DateOnly(2026, 7, 3)), -1));
    }

    [Fact]
    public void S1210_durations_are_worded_per_language()
    {
        Assert.Equal("3 h 24 min", ScreenTimeRules.FormatDuration(Locale.De, (3 * 3600) + (24 * 60)));
        Assert.Equal("<1m", ScreenTimeRules.FormatDuration(Locale.En, 5));
    }

    [Fact]
    public void S454_labels()
    {
        var today = new LocalDay(new DateOnly(2026, 7, 2));

        Assert.Equal("Today", ScreenTimeRules.DayLabel(null, today));
        Assert.Equal("Yesterday", ScreenTimeRules.DayLabel("2026-07-01", today));
        Assert.Equal("Tue, Jun 30", ScreenTimeRules.DayLabel(Locale.En, "2026-06-30", today));
        Assert.Equal("Gestern", ScreenTimeRules.DayLabel(Locale.De, "2026-07-01", today));
        Assert.Equal("Last 7 days", ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Week));
        Assert.Equal("Last 30 days", ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Month));
    }

    [Fact]
    public void S12803_a_day_has_its_line_and_arrows_a_window_no_line_naming_it()
    {
        // [S-12834] The day line is a tool line: its band of whole cells under the card's inset (28 on the default grid).
        Assert.Equal(LineRules.NaturalBand, ScreenTimeRules.DayLine(ScreenTimePeriod.Day));
        Assert.Equal(28, LineRules.NaturalBand);
        Assert.Equal(0, ScreenTimeRules.DayLine(ScreenTimePeriod.Week));
        Assert.Equal(0, ScreenTimeRules.DayLine(ScreenTimePeriod.Month));
    }
}
