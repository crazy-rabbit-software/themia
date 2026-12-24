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
    [InlineData(3600, "1h")]
    [InlineData((10 * 3600) + (59 * 60) + 59, "10h 59m")]
    [InlineData(60, "1m")]
    [InlineData((59 * 60) + 59, "59m")]
    [InlineData(0, "0m")]
    [InlineData(-5, "0m")]
    public void S452_durations(double seconds, string expected) => Assert.Equal(expected, ScreenTimeRules.Length(seconds));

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

    // ---- [S-455] hidden apps ----------------------------------------------------------------------

    [Fact]
    public void S455_hiding_an_app_rebases_the_total_and_the_shares()
    {
        var apps = new[] { App("code", 100), App("chrome", 60), App("explorer", 20) };
        var shown = ScreenTimeRules.Visible(apps, new HashSet<string> { "explorer" });

        Assert.Equal(180, ScreenTimeRules.Sum(apps));
        Assert.Equal(160, ScreenTimeRules.Sum(shown));
        Assert.Equal(0, ScreenTimeRules.Sum([App("x", -5)]));

        Assert.Equal(100.0 / 160, ScreenTimeRules.Share(100, ScreenTimeRules.Sum(shown)), 6);
    }

    // ---- [S-3321] period -----------------------------------------------------------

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

    private static readonly LocalDay Wednesday = new(new DateOnly(2026, 12, 23));

    /// <summary>Days that end today, oldest first, each one app's minutes; a negative one has no record.</summary>
    private static List<ScreenTimeDay> Days(params int[] minutes)
        => [.. minutes.Select((m, i) => new ScreenTimeDay(Wednesday.AddDays(i - minutes.Length + 1).Key, Math.Max(0, m) * 60, m < 0 ? [] : [App("a", m * 60)], 0))];

    [Fact]
    public void S21140_usual_is_the_same_weekday_of_the_last_four_weeks()
    {
        var range = Days([.. Enumerable.Range(0, ScreenTimeRules.UsualRange(0)).Select(i => i % 7 == 0 ? 60 + (i / 7 * 10) : 500)]);
        Assert.Equal(29, range.Count);

        // 60, 70, 80 and 90 minutes; today itself, a morning that has only begun, never counts.
        Assert.Equal(75 * 60, ScreenTimeRules.Usual(range, Wednesday, None));
        Assert.Equal(0, ScreenTimeRules.Usual(range, Wednesday, None, "b"));
        Assert.Equal(0, ScreenTimeRules.Usual(range, Wednesday, new HashSet<string> { "a" }));
    }

    [Fact]
    public void S21140_with_fewer_than_two_such_weekdays_every_finished_day_counts()
    {
        // A week and a day: one Wednesday before today.
        Assert.Equal(40 * 60, ScreenTimeRules.Usual(Days(100, 30, 30, 30, 30, 30, 30, 5), Wednesday, None));

        // A day nothing was recorded on is no day of no use.
        Assert.Equal(60 * 60, ScreenTimeRules.Usual(Days(30, -1, 90, 5), Wednesday, None));
    }

    [Fact]
    public void S21140_a_first_day_has_no_usual()
    {
        Assert.Null(ScreenTimeRules.Usual(Days(30), Wednesday, None));
        Assert.Null(ScreenTimeRules.Usual(Days(-1, -1, 30), Wednesday, None));
        Assert.Null(ScreenTimeRules.Usual([], Wednesday, None));
    }

    [Fact]
    public void S21140_a_day_stepped_back_to_is_set_against_the_other_days()
    {
        // Yesterday's own 200 minutes are no part of what is usual for it, nor is today.
        Assert.Equal(30 * 60, ScreenTimeRules.Usual(Days(20, 40, 200, 5), Wednesday.AddDays(-1), None));
    }

    [Fact]
    public void S21141_the_week_before_is_the_seven_days_before_those_shown_or_nothing()
    {
        Assert.Equal(7 * 10 * 60, ScreenTimeRules.Before(Days([.. Enumerable.Repeat(10, 7), .. Enumerable.Repeat(99, 7)]), 7, None));
        Assert.Equal(20 * 60, ScreenTimeRules.Before(Days([10, 10, .. Enumerable.Repeat(99, 7)]), 7, None));
        Assert.Null(ScreenTimeRules.Before(Days([.. Enumerable.Repeat(99, 7)]), 7, None));
        Assert.Null(ScreenTimeRules.Before(Days([-1, -1, .. Enumerable.Repeat(99, 7)]), 7, None));
    }

    [Theory]
    [InlineData(0, 6, 29)]
    [InlineData(2, 4, 29)]
    [InlineData(6, 0, 29)]
    [InlineData(7, 6, 22)]
    [InlineData(20, 6, 9)]
    public void S21142_the_window_ends_today_while_it_holds_the_day(int back, int hot, int lastMinutes)
    {
        var window = ScreenTimeRules.Window(Days([.. Enumerable.Range(0, 30)]), 7, back);
        Assert.Equal((7, hot, lastMinutes * 60L), (window.Days.Count, window.Hot, window.Days[^1].TotalSeconds));
    }

    [Theory]
    [InlineData(0, "0m")]
    [InlineData(20, "<1m")]
    [InlineData(44 * 60, "44m")]
    [InlineData(3599, "59m")]
    [InlineData(3600, "1h")]
    [InlineData((4 * 3600) + (29 * 60), "4h")]
    [InlineData((4 * 3600) + (30 * 60), "5h")]
    [InlineData(86340, "24h")]
    public void S21143_a_short_time_is_whole_hours_or_minutes(double seconds, string expected) => Assert.Equal(expected, ScreenTimeRules.ShortLength(seconds));
}
