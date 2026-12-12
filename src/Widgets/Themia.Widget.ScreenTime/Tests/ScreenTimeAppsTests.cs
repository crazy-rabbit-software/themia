using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>
/// [S-3350] [S-11510] The apps are row items on the item base: the list states its rows, each item one fixed size, its figures
/// under its name as far as they are on.
/// </summary>
public sealed class ScreenTimeAppsTests
{
    private static WidgetDescriptor Kind => new ScreenTimeModule().Descriptor;

    private static double Row(ScreenTimeConfig config) => ItemBases.Size(ItemBase.Row, ScreenTimeApps.Shape(config), ItemGrid.Default()).Height;

    [Fact]
    public void S11510_five_row_items_300_wide_the_height_following_the_rows()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week };
        var sizing = ScreenTimeApps.Sizing(config, ScreenTimeModule.DayLine(config.Period));
        Assert.Equal(60, Row(config));
        Assert.Equal(new SizeDip(300, 5 * 60), sizing.Natural);
        Assert.Equal(60, sizing.Min.Height);
        Assert.Empty(Kind.Sizing(config).Problems());

        // A day stands its day's line over the items.
        var day = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, Rows = 12 };
        Assert.Equal(ScreenTimeModule.DayLine(ScreenTimePeriod.Day) + (12 * Row(day)), ScreenTimeApps.Sizing(day, ScreenTimeModule.DayLine(ScreenTimePeriod.Day)).Natural.Height);
    }

    [Fact]
    public void S11510_S14810_the_card_holds_whole_items_of_one_size()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week, Rows = 5 };
        var grid = ItemGrid.Default();
        Assert.Equal(5, ScreenTimeApps.Held(double.NaN, config, grid));
        Assert.Equal(2, ScreenTimeApps.Held(150, config, grid));
        Assert.Equal(3, ScreenTimeApps.Held(180, config, grid));
        Assert.Equal(1, ScreenTimeApps.Held(20, config, grid));
    }

    [Fact]
    public void S11510_rows_out_of_range_are_repaired()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, Rows = 40 };
        Assert.Single(config.Repair());
        Assert.Equal(20, config.Rows);
    }

    private static ScreenTimeData Week() => ScreenTimeData.Build(new SampleScreenTime(), ScreenTimePeriod.Week, null);

    private static Item First(ScreenTimeConfig config)
    {
        var data = Week();
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        return ScreenTimeApps.Item(segment, data, config);
    }

    [Fact]
    public void S3357_share_of_total_says_the_apps_share_under_its_name()
    {
        // Owner, 2026-12-11: "share of total does not do anything" (it stood on a second line one line never showed).
        var data = Week();
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        var on = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week, HiddenParts = [Themia.Core.Model.ScreenTimePart.Average] };
        var item = ScreenTimeApps.Item(segment, data, on);

        Assert.Equal(ScreenTimeLook.Percent(segment.Seconds, data.Total), item.Subtitle);
        Assert.True(ScreenTimeApps.Shape(on).Subtitle);

        var off = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week, HiddenParts = [Themia.Core.Model.ScreenTimePart.Average, Themia.Core.Model.ScreenTimePart.Percent] };
        Assert.Equal(string.Empty, ScreenTimeApps.Item(segment, data, off).Subtitle);
        Assert.False(ScreenTimeApps.Shape(off).Subtitle);
    }

    [Fact]
    public void S3357_a_window_adds_the_average_per_day_after_the_share()
    {
        var both = First(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Week, HiddenParts = [] });
        var parts = both.Subtitle.Split(" · ");
        Assert.Equal(2, parts.Length);
        Assert.EndsWith("/day", parts[1], StringComparison.Ordinal);

        // A day has no average: its time would only repeat.
        var data = ScreenTimeData.Build(new SampleScreenTime(), ScreenTimePeriod.Day, null);
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        var day = ScreenTimeApps.Item(segment, data, new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, HiddenParts = [Themia.Core.Model.ScreenTimePart.Percent] });
        Assert.Equal(string.Empty, day.Subtitle);
    }

    [Fact]
    public void S3350_an_item_leads_with_its_apps_icon_and_reads_its_time()
    {
        var data = Week();
        var segments = ScreenTimeRules.Segments(data.Apps, data.Total, 2, "Other");
        var app = ScreenTimeApps.Item(segments[0], data, new ScreenTimeConfig { Style = ScreenTimeStyle.Apps });
        Assert.Equal((segments[0].Key, segments[0].Name), (app.Id, app.Title));
        Assert.Equal(segments[0].Path, app.Lead!.Key);
        Assert.Equal(ScreenTimeRules.FormatDuration(segments[0].Seconds), app.End!.Value);

        var other = ScreenTimeApps.Item(segments[^1], data, new ScreenTimeConfig { Style = ScreenTimeStyle.Apps });
        Assert.True(segments[^1].IsOther);
        Assert.Null(other.Lead!.Key);
    }
}
