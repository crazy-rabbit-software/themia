using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Core.Model;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-3331] [S-11505] [S-15774] The days under the total (Graph below) on the one chart: a column per day, a focused app's days, an empty window kept.</summary>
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
        Assert.True(model.Rests);
        Assert.Equal(900, model.High);
        Assert.Equal([.. Enumerable.Range(0, 3).Select(i => ChartPlot.BarX(i, 3, 300))], model.Series.Select(s => s.X));
        Assert.Equal(new ChartEnds("Wed", "Fri"), model.Ends);
    }

    [Fact]
    public void S15774_an_empty_window_keeps_its_days_at_rest_the_item_says_why()
    {
        // WR-10: the days never go; with nothing recorded the total's item says why, nothing over the plot.
        var model = ScreenTimeBars.Chart([0, 0, 0], new ChartEnds("Wed", "Fri"), string.Empty, 300);
        Assert.Equal(3, model.Series.Count);
        Assert.True(model.Rests);
        Assert.Equal(1, model.High);
    }

    [Fact]
    public void S3331_a_week_names_its_ends_by_weekday_a_month_by_date()
    {
        Assert.Equal(LocaleFormat.WeekdayName(Locale.En, DayOfWeek.Friday, NameWidth.Short), ScreenTimeBars.End(Locale.En, "2026-12-11", 7));
        Assert.Equal(LocaleFormat.Date(Locale.En, new DateOnly(2026, 12, 11), DateStyle.MonthDayShort), ScreenTimeBars.End(Locale.En, "2026-12-11", 30));
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Week)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S11505_its_card_is_the_item_over_the_columns_the_items_widths(ScreenTimePeriod period)
    {
        var item = ScreenTimeReading.Sizing(period);
        var sizing = ScreenTimeBars.Sizing(item);
        Assert.Equal((item.Min.Width, item.Natural.Width, item.Max.Width), (sizing.Min.Width, sizing.Natural.Width, sizing.Max.Width));
        Assert.True(sizing.Min.Height > item.Natural.Height);
        Assert.True(sizing.Natural.Height >= item.Natural.Height + ScreenTimeBars.Columns);
        Assert.True(sizing.Max.Height > sizing.Natural.Height);
        Assert.Equal(StretchRoom.Picture, sizing.Room);
        Assert.Empty(sizing.Problems());
    }
}
