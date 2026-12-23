using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>[S-3331] [S-3333] [S-15774] [S-19241] The window's days as the item's graph: a sample per day, a focused app's days, an empty window kept.</summary>
public sealed class ScreenTimeDaysTests
{
    private static ScreenTimeDay Day(string date, params (string App, long Seconds)[] apps)
        => new(date, apps.Sum(a => a.Seconds), [.. apps.Select(a => new ScreenTimeApp(a.App, a.App, a.Seconds, null))], 0);

    [Fact]
    public void S3331_each_day_its_total_hidden_apps_left_out()
    {
        ScreenTimeDay[] days = [Day("2026-12-09", ("code", 600), ("edge", 300)), Day("2026-12-10"), Day("2026-12-11", ("edge", 120))];
        Assert.Equal([900L, 0L, 120L], ScreenTimeDays.Values(days, new HashSet<string>(), null));
        Assert.Equal([600L, 0L, 0L], ScreenTimeDays.Values(days, new HashSet<string> { "edge" }, null));
    }

    [Fact]
    public void S3333_a_focused_app_shows_its_own_seconds_per_day()
        => Assert.Equal([300L, 0L, 120L], ScreenTimeDays.Values([Day("2026-12-09", ("code", 600), ("edge", 300)), Day("2026-12-10"), Day("2026-12-11", ("edge", 120))], new HashSet<string>(), "edge"));

    [Theory]
    [InlineData(ChartType.Area)]
    [InlineData(ChartType.Line)]
    [InlineData(ChartType.Bars)]
    public void S19241_one_sample_per_day_the_window_its_slots_from_nothing_to_the_busiest(ChartType type)
    {
        var graph = ScreenTimeDays.Graph([900, 0, 120, 60, 30, 0, 300], type);
        Assert.Equal([900d, 0, 120, 60, 30, 0, 300], graph.Values);
        Assert.Equal((7, 0d, ItemGraphScale.Peak, type, ColourRole.Accent), (graph.Slots, graph.Low, graph.Scale, graph.Type, graph.Role));
        Assert.Null(graph.Second);

        // The readings' one model draws it: every day a sample, the busiest at the top.
        var model = ItemGraphs.Model(graph, 300);
        Assert.Equal(7, model.Series.Count);
        Assert.Equal(900, model.High);
        Assert.Equal(type, model.Type);
    }

    [Fact]
    public void S15774_with_no_recording_the_days_are_drawn_disabled()
    {
        Assert.Equal(ColourRole.TextDisabled, ScreenTimeDays.Graph([0, 0, 0], ChartType.Area, recorded: false).Role);
        Assert.Equal(ColourRole.Accent, ScreenTimeDays.Graph([0, 0, 0], ChartType.Area).Role);
    }

    [Fact]
    public void S15774_an_empty_window_keeps_its_days_on_the_baseline_the_item_says_why()
    {
        // WR-10: the graph never goes; with nothing recorded the total's item says why, the days lie at nothing.
        var model = ItemGraphs.Model(ScreenTimeDays.Graph([0, 0, 0, 0, 0, 0, 0], ChartType.Area), 300);
        Assert.Equal(7, model.Series.Count);
        Assert.All(model.Series, s => Assert.Equal(0, s.Value));
        Assert.Equal(1, model.High);
    }
}
