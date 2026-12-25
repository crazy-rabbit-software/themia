using System.Text.Json;
using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Readings.Tests;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-22650]..[S-22655] The screen time's six styles: what its title bar says and its graph draws.</summary>
public sealed class ScreenTimeTests
{
    /// <summary>A history whose last days are these, each half of them by the app a and a quarter by b.</summary>
    private sealed class History(params long[] seconds) : IScreenTimeSource
    {
        public LocalDay Today { get; } = new(new DateOnly(2026, 12, 23));

        public ScreenTimePreferences Preferences { get; init; } = new();

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public ScreenTimeDay Day(string? date)
        {
            var day = date is not null && LocalDay.TryParse(date, out var asked) ? asked : Today;
            var at = seconds.Length - 1 - day.DaysUntil(Today);
            var all = at >= 0 && at < seconds.Length ? seconds[at] : 0;
            return new ScreenTimeDay(day.Key, all, all == 0 ? [] : [new ScreenTimeApp("a", "A", all / 2, null), new ScreenTimeApp("b", "B", all / 4, null), new ScreenTimeApp("c", "C", all / 4, null)], 0);
        }

        public IReadOnlyList<ScreenTimeDay> Range(int days) => [.. Enumerable.Range(0, days).Select(i => Day(Today.AddDays(i - days + 1).Key))];

        public void SetPreferences(ScreenTimePreferences preferences) => throw new NotSupportedException();
    }

    private const long Hour = 3600;

    private static readonly History Even = new([.. Enumerable.Repeat(4 * Hour, 59), 2 * Hour]);

    private static MeterFacts Facts(ScreenTimeStyle style, string? pinned = null, string? focus = null, IScreenTimeSource? source = null)
        => ScreenTimeFacts.Of(source ?? Even, style, pinned, focus);

    private static List<MeterFill> Bars(MeterFacts facts, double width = 276, double height = 80) => [.. ((MeterMarks)facts.Picture!).Lay(width, height).OfType<MeterFill>()];

    [Fact]
    public void S22651_the_title_bar_says_the_days_time_in_every_style()
        => Assert.All(Enum.GetValues<ScreenTimeStyle>(), style => Assert.Equal(("Screen time", "2h"), (Facts(style).Title, Facts(style).Figure.Value)));

    [Fact]
    public void S22652_seven_bars_from_nothing_up_today_the_bright_one()
    {
        var bars = Bars(Facts(ScreenTimeStyle.Days));
        Assert.Equal(7, bars.Count);
        Assert.Equal([80, 80, 80, 80, 80, 80, 40], bars.Select(b => b.Box.Height));
        Assert.Equal((1, 6), (bars[^1].Strength, bars.Count(b => b.Strength == MeterMarkLayout.Quiet)));
        Assert.Equal((0, 276), (bars[0].Box.X, bars[^1].Box.X + bars[^1].Box.Width));
    }

    [Fact]
    public void S22652_a_chosen_day_is_said_and_bright_and_a_day_without_use_keeps_a_foot()
    {
        var facts = Facts(ScreenTimeStyle.Days, "2026-12-21", source: new History(5 * Hour, 0, 3 * Hour, 4 * Hour, 2 * Hour));
        Assert.Equal("3h", facts.Figure.Value);
        var bars = Bars(facts);
        Assert.Equal(4, bars.FindIndex(b => b is { Strength: 1, Role: ColourRole.Accent }));
        Assert.Equal(3, bars.Count(b => b.Role == ColourRole.Track && b.Box.Height == FamilyShape.Stroke));
    }

    [Theory]
    [InlineData(ScreenTimeStyle.Bar)]
    [InlineData(ScreenTimeStyle.Gauge)]
    public void S22653_the_bar_and_the_gauge_are_coloured_past_what_is_usual(ScreenTimeStyle style)
    {
        var facts = Facts(style);
        Assert.Null(facts.Picture);
        Assert.Equal(ScreenTimeFacts.UsualAt / 2, facts.Share!.Value, 6);
        Assert.Equal((ScreenTimeFacts.UsualAt, ColourRole.Caution), (facts.Regions[^1].From, facts.Regions[^1].Role!.Value));

        // Nothing to call usual yet: a plain bar over half a day.
        var young = Facts(style, source: new History(3 * Hour));
        Assert.Empty(young.Regions);
        Assert.Equal(0.25, young.Share!.Value, 6);
    }

    [Fact]
    public void S22653_the_line_stands_at_what_is_usual_and_belongs_to_the_scale()
    {
        var low = Bars(Facts(ScreenTimeStyle.Usual, source: new History([.. Enumerable.Repeat(8 * Hour, 40), .. Enumerable.Repeat(2 * Hour, 7)])));
        var line = low[^1];
        Assert.Equal((276, ColourRole.TextPrimary), (line.Box.Width, line.Role));
        Assert.All(low.Take(7), bar => Assert.True(bar.Box.Y > line.Box.Y));
        Assert.Equal(8, Bars(Facts(ScreenTimeStyle.Usual)).Count);
    }

    [Theory]
    [InlineData(276, 30)]
    [InlineData(126, 14)]
    public void S22654_thirty_days_and_fourteen_on_a_small_card(double width, int count) => Assert.Equal(count, Bars(Facts(ScreenTimeStyle.Month), width).Count);

    [Fact]
    public void S22655_a_day_is_split_by_app_the_busiest_at_the_foot_each_in_its_own_colour()
    {
        Dictionary<string, string> known = new() { ["a"] = "#0000AA", ["b"] = "#0000BB", ["c"] = "#0000CC" };
        var parts = Bars(ScreenTimeFacts.Of(Even, ScreenTimeStyle.Apps, null, null, _ => known));
        Assert.Equal(80, parts[0].Box.Y + parts[0].Box.Height);
        Assert.Equal(["#0000AA", "#0000BB", "#0000CC", "#0000AA"], parts.Take(4).Select(p => p.Colour));
        Assert.True(parts[0].Box.Height > parts[1].Box.Height);

        // What is left of a day beside its three apps is grey.
        var rest = Bars(Facts(ScreenTimeStyle.Apps, source: new SampleScreenTime()));
        Assert.Equal(7, rest.Count(p => p is { Role: ColourRole.Track, Colour: null }));
    }

    [Fact]
    public void S11503_a_followed_app_takes_the_totals_place_and_a_hidden_or_unknown_one_does_not()
    {
        var followed = Facts(ScreenTimeStyle.Days, focus: "a");
        Assert.Equal(("A", "1h"), (followed.Title, followed.Figure.Value));
        Assert.Equal("Screen time", Facts(ScreenTimeStyle.Days, focus: "gone").Title);
        Assert.Equal("Screen time", Facts(ScreenTimeStyle.Days, focus: "a", source: new History(2 * Hour) { Preferences = ScreenTimePreferences.From(["a"]) }).Title);
    }

    [Fact]
    public void S11501_nothing_recorded_or_used_says_why()
    {
        var off = ScreenTimeFacts.Of(null, ScreenTimeStyle.Days, null, null);
        Assert.True(off.Bare && off.Contexts.Count > 0);
        Assert.True(Facts(ScreenTimeStyle.Gauge, source: new History(0)).Bare);
    }

    [Fact]
    public void S22650_every_style_stands_whole_at_every_size()
    {
        foreach (var style in new[] { ScreenTimeStyle.Days, ScreenTimeStyle.Usual, ScreenTimeStyle.Month, ScreenTimeStyle.Apps })
        {
            PictureWalk.Every(Facts(style, source: new SampleScreenTime()), $"{style}", over: style == ScreenTimeStyle.Usual);
        }
    }

    [Fact]
    public void S22650_the_style_is_stored_by_name_and_copied()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(new ScreenTimeConfig { Style = ScreenTimeStyle.Usual }, StateJson.WidgetConfig);
        Assert.Contains("\"usual\"", json, StringComparison.OrdinalIgnoreCase);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal((ScreenTimeStyle.Usual, ScreenTimeStyle.Days), (((ScreenTimeConfig)back.Clone()).Style, new ScreenTimeConfig().Style));
    }

    [Fact]
    public void S11502_its_page_has_the_shared_hidden_apps_and_no_period()
    {
        var menu = new WidgetMenuLines(() => { });
        ScreenTimeMenu.Lines(menu, new ScreenTimeConfig(), new SampleScreenTime());
        Assert.Contains(menu.Lines, l => l.Text == Str.Screentime_Cfg_Hidden.Text());
        Assert.DoesNotContain(menu.Lines, l => l.Text == Str.Screentime_Cfg_Period.Text());
    }
}
