using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-11501] [S-21150] [S-21151] The screen-time card's words, its page and its stored config.</summary>
public sealed class ScreenTimeShownTests
{
    /// <summary>A history of a few days that end today.</summary>
    private sealed class History(params long[] seconds) : IScreenTimeSource
    {
        public LocalDay Today { get; } = new(new DateOnly(2026, 12, 23));

        public ScreenTimePreferences Preferences { get; } = new();

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public ScreenTimeDay Day(string? date)
        {
            var day = date is not null && LocalDay.TryParse(date, out var asked) ? asked : Today;
            var at = seconds.Length - 1 - day.DaysUntil(Today);
            return at >= 0 && at < seconds.Length && seconds[at] > 0
                ? new ScreenTimeDay(day.Key, seconds[at], [new ScreenTimeApp("a", "A", seconds[at], null)], 0)
                : new ScreenTimeDay(day.Key, 0, [], 0);
        }

        public IReadOnlyList<ScreenTimeDay> Range(int days) => [.. Enumerable.Range(0, days).Select(i => Day(Today.AddDays(i - days + 1).Key))];

        public void SetPreferences(ScreenTimePreferences preferences) => throw new NotSupportedException();
    }

    [Fact]
    public void S11501_a_day_is_set_against_what_is_usual_a_window_against_its_average()
    {
        var day = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, null, null);
        Assert.Equal(("Today", "Usually 4h 44m", "Today, usually 4h 44m", true), (day.Period, day.Compare, day.Phrase, day.Steps));
        Assert.Equal(["23h 8m in 7 days", "Week before 24h 58m"], day.Facts.Select(f => f.Words));

        var week = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Week, null, null);
        Assert.Equal(("7 days", "23h 8m", "3h 18m a day", false), (week.Period, week.Figures[0], week.Compare, week.Steps));
        Assert.True(week.Days!.Across);

        var month = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Month, null, null);
        Assert.Equal(["30 days before 107h 16m"], month.Facts.Select(f => f.Words));
        Assert.Equal((30, null), (month.Days!.Bars.Count, month.Month));
    }

    [Fact]
    public void S11501_a_chosen_day_is_the_bright_bar_and_ends_the_week_once_it_is_older_than_it()
    {
        var monday = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, "2026-12-21", null);
        Assert.Equal((4, "Mon"), (monday.Days!.Hot, monday.ShortPeriod));
        var old = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, "2026-12-01", null);
        Assert.Equal((6, "Tue"), (old.Days!.Hot, old.Days.Bars[6].Day));
    }

    [Fact]
    public void S11503_a_followed_app_stands_in_the_totals_place_with_its_own_days()
    {
        var app = ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, null, "code");
        Assert.Equal(("Visual Studio Code", "code", null), (app.Name, app.App!.Key, app.Month));
        Assert.Equal(app.App.Time, app.Days!.Bars[6].Time);

        // One the period does not know follows nothing.
        Assert.Null(ScreenTimeShown.Of(FaceChecks.Sample(), ScreenTimePeriod.Day, null, "gone").App);
    }

    [Fact]
    public void S21152_a_first_day_has_no_usual_and_no_week_before()
    {
        var first = ScreenTimeShown.Of(new History(1800), ScreenTimePeriod.Day, null, null);
        Assert.Equal((null, "Today"), (first.Compare, first.Phrase));
        Assert.Null(first.Days!.Level);
        Assert.Equal(["30m in 7 days"], first.Facts.Select(f => f.Words));

        // No use yet on a day that has a past: "0m", and the bars stay.
        var none = ScreenTimeShown.Of(new History(7200, 3600, 0), ScreenTimePeriod.Day, null, null);
        Assert.Equal(("0m", "Usually 1h 30m"), (none.Figures[0], none.Compare));
        Assert.Equal(7, none.Days!.Bars.Count);
    }

    [Fact]
    public void S21150_a_new_one_reads_the_day_and_every_setting_is_stored_and_copied()
    {
        Assert.Equal(ScreenTimePeriod.Day, new ScreenTimeConfig().Period);
        var config = new ScreenTimeConfig { Period = ScreenTimePeriod.Month, Head = new HeadConfig { Place = HeadPlace.Bottom, Title = "Mine" } };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimePeriod.Month, HeadPlace.Bottom, "Mine"), (copy.Period, copy.Head.Place, copy.Head.Title));
        Assert.NotSame(back.Head, copy.Head);
        Assert.DoesNotContain("\"style\"", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("number")]
    [InlineData("graphBehind")]
    [InlineData("graphBelow")]
    public void S21151_a_stored_style_loads_as_the_one_design_and_the_log_says_so(string style)
    {
        var widget = WidgetInstance.Create(new WidgetId("screenTime"), new FracRect(0.1, 0.1, 0.2, 0.2));
        widget.Id = "w";
        var view = ViewState.Create("v");
        view.Id = "v";
        view.Add(widget);
        var root = JsonNode.Parse(JsonSerializer.Serialize(new AppState { Views = [view], ActiveViewId = view.Id }, StateJson.AppState))!;
        var stored = root["views"]![0]!["widgets"]![0]!["config"]!.AsObject();
        (stored["style"], stored["chart"], stored["period"]) = (style, "Bars", "Week");

        var read = StateDocument.Parse(root.ToJsonString());
        var config = Assert.IsType<ScreenTimeConfig>(Assert.Single(read.State!.Views[0].Widgets).Config);
        Assert.Equal(ScreenTimePeriod.Week, config.Period);
        Assert.Contains(read.Repairs, r => r.Contains("unknown config key 'style'", StringComparison.Ordinal));
        Assert.DoesNotContain(style, JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig), StringComparison.Ordinal);
    }

    [Fact]
    public void S11502_its_page_is_the_period_then_the_shared_lines_with_no_style_and_no_graph()
    {
        var lines = new WidgetMenuLines(() => { });
        new ScreenTimeModule().MenuLines(lines, new ScreenTimeConfig());
        Assert.Equal(Str.Screentime_Cfg_Period.Text(), lines.Lines[0].Text);
        Assert.Equal(3, lines.Lines[0].Children!.Count);
        Assert.Contains(lines.Lines, l => l.Text == Str.WidgetsC_ScreenTime_NotRecording.Text() && l.Note);
        Assert.Empty(lines.StyleLines);
        Assert.IsNotAssignableFrom<IStyled>(new ScreenTimeConfig());
    }

    [Fact]
    public void S21145_a_new_card_is_300_by_130_its_title_bar_counted()
    {
        var sizing = new ScreenTimeModule().Descriptor.Sizing(new ScreenTimeConfig());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Empty(sizing.Problems());
        Assert.Equal(100, new ScreenTimeModule().Descriptor.Sizing(new ScreenTimeConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural.Height);
    }

    [Fact]
    public void S21149_a_share_reads_as_the_languages_percent()
    {
        Assert.Equal(LocaleFormat.Percent(Locale.En, 37), ScreenTimeLook.Percent(Locale.En, 2220, 6000));
        Assert.Equal("37%", ScreenTimeLook.Percent(Locale.En, 2220, 6000));
        Assert.Equal(LocaleFormat.Percent(Locale.De, 37), ScreenTimeLook.Percent(Locale.De, 2220, 6000));
        Assert.Equal("37\u00A0%", ScreenTimeLook.Percent(Locale.De, 2220, 6000));
    }
}
