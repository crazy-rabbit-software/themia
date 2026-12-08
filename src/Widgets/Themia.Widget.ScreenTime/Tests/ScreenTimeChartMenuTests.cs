using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-3335] [S-3336] The chart's options on its page: a week or a month, then the shared lines ([S-3323]); bars or a calendar is its style.</summary>
public sealed class ScreenTimeChartMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(ScreenTimeConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ScreenTimeChartMenu.Lines(lines, config, null);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    [Fact]
    public void S3335_the_first_level_is_appearance_the_period_and_the_shared_lines()
    {
        var lines = Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Bars });

        Assert.Equal(Str.Screentime_Cfg_Period.Text(), lines.Lines[0].Text);
        Assert.True(Line(lines.Lines, Str.WidgetsC_ScreenTime_NotRecording.Text()).Note);
        Assert.Empty(lines.StyleLines);
    }

    [Fact]
    public void S3335_a_day_is_not_offered_and_reads_as_the_week()
    {
        var period = Line(Build(new ScreenTimeConfig { Style = ScreenTimeStyle.Bars, Period = ScreenTimePeriod.Day }).Lines, Str.Screentime_Cfg_Period.Text());

        Assert.Equal(
            [ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Week), ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Month)],
            period.Children!.Select(c => c.Text));
        Assert.True(period.Children![0].Checked);
    }

    [Fact]
    public void S3336_S17410_bars_or_the_calendar_is_the_style_and_no_line_of_its_own()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Bars };

        Assert.Equal(["reading", "apps", "bars", "calendar", "donut"], WidgetStyles.For(config.Kind).Select(s => s.Name));
        Assert.DoesNotContain(Build(config).Lines, l => l.Children?.Any(c => c.Text == ScreenTimeStr.Styles_ScreenTimeChart_Calendar.Text()) == true);

        Assert.True(WidgetStyles.Set(config, (int)ScreenTimeStyle.Calendar));
        Assert.Equal((ScreenTimeStyle.Calendar, ScreenTimeChartStyle.Calendar), (((ScreenTimeConfig)config.Clone()).Style, config.Chart));
    }

    [Fact]
    public void S3336_S17410_it_is_stored_as_its_name_and_an_unknown_one_is_repaired_to_the_total()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Calendar };
        Assert.Contains("\"style\": \"calendar\"", System.Text.Json.JsonSerializer.Serialize(config, ScreenTimeJsonContext.Default.ScreenTimeConfig));

        var read = System.Text.Json.JsonSerializer.Deserialize("{\"style\": \"heat\"}", ScreenTimeJsonContext.Default.ScreenTimeConfig)!;
        Assert.NotNull(WidgetStyles.Repair(read));
        Assert.Equal(ScreenTimeStyle.Reading, read.Style);
    }
}
