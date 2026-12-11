using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-3331] [S-11505] [S-15774] The bars on the one chart: a column per day, a focused app's days, an empty window kept.</summary>
public sealed class ScreenTimeBarsTests
{
    private static ScreenTimeDay Day(string date, params (string App, long Seconds)[] apps)
        => new(date, apps.Sum(a => a.Seconds), [.. apps.Select(a => new ScreenTimeApp(a.App, a.App, a.Seconds, null))], 0);

    [Fact]
    public void S3331_each_day_its_total_hidden_apps_left_out()
    {
        ScreenTimeDay[] days = [Day("2026-12-09", ("code", 600), ("edge", 300)), Day("2026-12-10"), Day("2026-12-11", ("edge", 120))];
        Assert.Equal([900L, 0L, 120L], ScreenTimeBars.Values(days, new HashSet<string>(), null));
        Assert.Equal([600L, 0L, 0L], ScreenTimeBars.Values(days, new HashSet<string> { "edge" }, null));
    }

    [Fact]
    public void S3333_a_focused_app_shows_its_own_seconds_per_day()
        => Assert.Equal([300L, 0L, 120L], ScreenTimeBars.Values([Day("2026-12-09", ("code", 600), ("edge", 300)), Day("2026-12-10"), Day("2026-12-11", ("edge", 120))], new HashSet<string>(), "edge"));

    [Fact]
    public void S11505_one_column_per_day_on_the_one_chart_scaled_to_the_busiest()
    {
        var model = ScreenTimeBars.Chart([900, 0, 120], new ChartEnds("Wed", "Fri"), string.Empty, 300);
        Assert.Equal(ChartType.Bars, model.Type);
        Assert.True(model.Tracks);
        Assert.Equal(900, model.High);
        Assert.Equal([50d, 150d, 250d], model.Series.Select(s => s.X));
        Assert.Equal(new ChartEnds("Wed", "Fri"), model.Ends);
    }

    [Fact]
    public void S15774_an_empty_window_keeps_its_tracks_and_says_why()
    {
        var model = ScreenTimeBars.Chart([0, 0, 0], new ChartEnds("Wed", "Fri"), "Screen time is recorded while Themia runs", 300);
        Assert.Equal(3, model.Series.Count);
        Assert.Equal(1, model.High);
        Assert.Equal("Screen time is recorded while Themia runs", model.Caption);
    }

    [Fact]
    public void S3331_a_week_names_its_ends_by_weekday_a_month_by_date()
    {
        Assert.Equal(LocaleFormat.WeekdayName(Locale.En, DayOfWeek.Friday, NameWidth.Short), ScreenTimeBars.End(Locale.En, "2026-12-11", 7));
        Assert.Equal(LocaleFormat.Date(Locale.En, new DateOnly(2026, 12, 11), DateStyle.MonthDayShort), ScreenTimeBars.End(Locale.En, "2026-12-11", 30));
    }

    [Fact]
    public void S11505_its_card_is_the_plot_200_to_520_wide()
    {
        var sizing = ScreenTimeBars.Sizing();
        Assert.Equal(300, sizing.Natural.Width);
        Assert.Equal(200, sizing.Min.Width);
        Assert.True(sizing.Min.Height < sizing.Natural.Height);
        Assert.Empty(sizing.Problems());
    }
}
