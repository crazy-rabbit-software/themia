using Themia.Sdk.Bases.Head;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>
/// [S-3350] [S-11510] The apps are row items on the item base: the card holds what it reaches, each item one fixed size, its figures
/// under its name as far as they are on.
/// </summary>
public sealed class ScreenTimeAppsTests
{
    private static WidgetDescriptor Kind => new ScreenTimeAppsModule().Descriptor;

    private static double Row(ScreenTimeAppsConfig config) => ItemBases.Size(ItemBase.Row, ScreenTimeAppItems.Shape(config), ItemGrid.Default()).Height;

    [Fact]
    public void S11510_S20013_a_new_card_is_five_row_items_300_wide()
    {
        var config = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week };
        var sizing = ScreenTimeAppItems.Sizing(config, ScreenTimeAppsModule.DayLine(config.Period));
        Assert.Equal(60, Row(config));
        Assert.Equal(new SizeDip(300, 5 * 60), sizing.Natural);
        Assert.Equal(60, sizing.Min.Height);
        Assert.Empty(Kind.Sizing(config).Problems());

        // [S-20414] The head over them.
        Assert.Equal(HeadLayout.NaturalBand + sizing.Natural.Height, Kind.Sizing(config).Natural.Height);
        Assert.Equal(HeadLayout.NaturalBand + 60, Kind.Sizing(config).Min.Height);

        // A day stands its day's line over the items.
        var day = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Day };
        Assert.Equal(ScreenTimeAppsModule.DayLine(ScreenTimePeriod.Day) + (5 * Row(day)), ScreenTimeAppItems.Sizing(day, ScreenTimeAppsModule.DayLine(ScreenTimePeriod.Day)).Natural.Height);
    }

    [Fact]
    public void S20414_the_rolled_up_head_shows_the_five_busiest_apps()
    {
        var apps = Week().Apps;
        Assert.True(apps.Count > 5);
        Assert.Equal(apps.Take(5).Select(a => a.App), ScreenTimeAppItems.Overview(apps).Select(a => a.App));
        Assert.Empty(ScreenTimeAppItems.Overview([]));
    }

    [Fact]
    public void S20414_its_head_is_copied_and_repaired()
    {
        var config = new ScreenTimeAppsConfig { Head = new HeadConfig { Place = (HeadPlace)9, RollUp = true, Title = "Mine" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<ScreenTimeAppsConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, true, "Mine"), (copy.Head.Place, copy.Head.RollUp, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S11510_S14810_the_card_holds_whole_items_of_one_size()
    {
        var config = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week };
        var grid = ItemGrid.Default();
        Assert.Equal(5, ScreenTimeAppItems.Held(double.NaN, config, grid));
        Assert.Equal(2, ScreenTimeAppItems.Held(150, config, grid));
        Assert.Equal(3, ScreenTimeAppItems.Held(180, config, grid));
        Assert.Equal(1, ScreenTimeAppItems.Held(20, config, grid));

        // [S-20013] No most: a card of thirty items holds thirty, where the retired rows stopped at twenty.
        Assert.Equal(30, ScreenTimeAppItems.Held(30 * 60, config, grid));
    }

    [Fact]
    public void S20013_the_rows_are_the_cards_and_no_setting()
    {
        IKitRows rows = new ScreenTimeAppsConfig();
        Assert.Equal((5, false), (rows.Rows, rows.OffersLines));
        Assert.Empty(new ScreenTimeAppsConfig().Repair());
    }

    private static ScreenTimeData Week() => ScreenTimeData.Build(new SampleScreenTime(), ScreenTimePeriod.Week, null);

    private static Item First(ScreenTimeAppsConfig config)
    {
        var data = Week();
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        return ScreenTimeAppItems.Item(segment, data, config);
    }

    [Fact]
    public void S3357_share_of_total_says_the_apps_share_under_its_name()
    {
        // Owner, 2026-12-11: "share of total does not do anything" (it stood on a second line one line never showed).
        var data = Week();
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        var on = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week, HiddenParts = [ScreenTimeAppsPart.Average] };
        var item = ScreenTimeAppItems.Item(segment, data, on);

        Assert.Equal(ScreenTimeLook.Percent(segment.Seconds, data.Total), item.Subtitle);
        Assert.True(ScreenTimeAppItems.Shape(on).Subtitle);

        var off = new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week, HiddenParts = [ScreenTimeAppsPart.Average, ScreenTimeAppsPart.Percent] };
        Assert.Equal(string.Empty, ScreenTimeAppItems.Item(segment, data, off).Subtitle);
        Assert.False(ScreenTimeAppItems.Shape(off).Subtitle);
    }

    [Fact]
    public void S3357_a_window_adds_the_average_per_day_after_the_share()
    {
        var both = First(new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Week, HiddenParts = [] });
        var parts = both.Subtitle.Split(" · ");
        Assert.Equal(2, parts.Length);
        Assert.EndsWith("/day", parts[1], StringComparison.Ordinal);

        // A day has no average: its time would only repeat.
        var data = ScreenTimeData.Build(new SampleScreenTime(), ScreenTimePeriod.Day, null);
        var segment = ScreenTimeRules.Segments(data.Apps, data.Total, 5, "Other")[0];
        var day = ScreenTimeAppItems.Item(segment, data, new ScreenTimeAppsConfig { Period = ScreenTimePeriod.Day, HiddenParts = [ScreenTimeAppsPart.Percent] });
        Assert.Equal(string.Empty, day.Subtitle);
    }

    [Fact]
    public void S3350_an_item_leads_with_its_apps_icon_and_reads_its_time()
    {
        var data = Week();
        var segments = ScreenTimeRules.Segments(data.Apps, data.Total, 2, "Other");
        var app = ScreenTimeAppItems.Item(segments[0], data, new ScreenTimeAppsConfig());
        Assert.Equal((segments[0].Key, segments[0].Name), (app.Id, app.Title));
        Assert.Equal(segments[0].Path, app.Lead!.Key);
        Assert.Equal(ScreenTimeRules.FormatDuration(segments[0].Seconds), app.End!.Value);

        var other = ScreenTimeAppItems.Item(segments[^1], data, new ScreenTimeAppsConfig());
        Assert.True(segments[^1].IsOther);
        Assert.Null(other.Lead!.Key);
    }
}
