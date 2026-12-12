using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>
/// [S-17410] [S-19240] Screen time's styles say how its reading is shown, never what (owner, 2026-12-12, WR-85, WR-87): Disk's
/// looks (the number, the graph behind, the graph below), each its own sizing; the app list is a widget of its own.
/// </summary>
public sealed class ScreenTimeStylesTests
{
    private static readonly WidgetId Kind = new("screenTime");

    private static WidgetDescriptor Descriptor => new ScreenTimeModule().Descriptor;

    [Fact]
    public void S17410_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.GraphBelow, Period = ScreenTimePeriod.Month, Chart = ChartType.Bars };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimeStyle.GraphBelow, ScreenTimePeriod.Month, ChartType.Bars, Kind), (copy.Style, copy.Period, copy.Chart, back.Kind));
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Equal("graphBelow", (string)node["style"]!);

        // The app list is its own kind (WR-85): no rows, lines or figures here.
        Assert.Null(node["rows"]);
        Assert.Null(node["lines"]);
        Assert.Null(node["hiddenParts"]);
    }

    [Fact]
    public void S19240_the_styles_are_disks_by_their_words_glyphs_and_order()
    {
        // WR-87: "the screentime widget should have the same styles as the disk widget"; Disk's words, so the forty languages have them.
        var screenTime = ((IStyled)new ScreenTimeConfig()).Styles;
        var disk = ((IStyled)new DiskConfig()).Styles;
        Assert.Equal(disk.Select(s => (s.Name, s.Label.Text(), s.Glyph)), screenTime.Select(s => (s.Name, s.Label.Text(), s.Glyph)));
        Assert.Equal(["number", "graphBehind", "graphBelow"], screenTime.Select(s => s.Name));
        Assert.Equal(ScreenTimeStyle.Number, new ScreenTimeConfig().Style);
    }

    [Fact]
    public void S19240_it_is_a_graphed_reading_as_disk_its_chart_type_disks_default_offered_while_its_style_draws_the_graph()
    {
        Assert.IsAssignableFrom<GraphedReadingConfig>(new ScreenTimeConfig());
        Assert.Equal(new DiskConfig().Chart, new ScreenTimeConfig().Chart);
        Assert.Equal(((IChartLooks)new DiskConfig()).ChartTypes, ((IChartLooks)new ScreenTimeConfig()).ChartTypes);
        foreach (var style in Enum.GetValues<ScreenTimeStyle>())
        {
            var config = new ScreenTimeConfig { Style = style };
            Assert.Equal(style != ScreenTimeStyle.Number, config.DrawsGraph);
            Assert.Equal(style switch { ScreenTimeStyle.GraphBehind => ItemGraphAt.Behind, ScreenTimeStyle.GraphBelow => ItemGraphAt.Under, _ => (ItemGraphAt?)null }, config.GraphAt);

            var menu = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(menu, config);
            Assert.Equal(config.DrawsGraph, menu.StyleLines.Count > 0);
        }
    }

    [Theory]
    [InlineData("reading")]
    [InlineData("apps")]
    [InlineData("bars")]
    [InlineData("calendar")]
    [InlineData("donut")]
    [InlineData("gauge")]
    public void S17410_a_retired_style_is_repaired_to_the_number(string stored)
    {
        // The faces that picked what is shown are gone (WR-85; the apps are their own kind); [S-6004] repairs the name, loudly.
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize($$"""{ "kind": "screenTime", "style": "{{stored}}" }""", StateJson.WidgetConfig));
        Assert.NotNull(WidgetStyles.Repair(back));
        Assert.Equal(ScreenTimeStyle.Number, back.Style);
    }

    /// <summary>The stated least and natural boxes (the descriptor relaxes the most, [S-12411]).</summary>
    private static (SizeDip Min, SizeDip Natural) Box(WidgetSizing sizing) => (sizing.Min, sizing.Natural);

    [Fact]
    public void S19242_each_look_is_sized_as_a_readings_item_and_its_graph()
    {
        foreach (var period in Enum.GetValues<ScreenTimePeriod>())
        {
            var item = ScreenTimeReading.Sizing(period);
            Assert.Equal(Box(item), Box(Descriptor.Sizing(new ScreenTimeConfig { Period = period })));

            // Behind: the item's own box; below: the item over the readings' plot to the card's foot, as Disk's.
            Assert.Equal(Box(item), Box(Descriptor.Sizing(new ScreenTimeConfig { Style = ScreenTimeStyle.GraphBehind, Period = period })));
            var below = Descriptor.Sizing(new ScreenTimeConfig { Style = ScreenTimeStyle.GraphBelow, Period = period });
            Assert.Equal(Box(ItemGraphs.Sizing(item, ItemGraphAt.Under)), Box(below));
            Assert.Equal(item.Natural.Height + ItemGraphs.UnderNatural, below.Natural.Height);
            Assert.Equal(item.Natural.Width, below.Natural.Width);
        }
    }

    [Fact]
    public void S17410_no_look_offers_rows_lines_or_figures_the_app_list_is_its_own_kind()
    {
        foreach (var style in Enum.GetValues<ScreenTimeStyle>())
        {
            var menu = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(menu, new ScreenTimeConfig { Style = style });
            var texts = menu.Lines.Concat(menu.StyleLines).SelectMany(l => l.Children is { } under ? [l, .. under] : (IEnumerable<Themia.Core.Settings.SettingsLine>)[l]).Select(l => l.Text).ToList();
            Assert.DoesNotContain(Str.Kit_Rows.Text(), texts);
            Assert.DoesNotContain(Str.Kit_Lines.Text(), texts);
            Assert.Equal(Str.Screentime_Cfg_Period.Text(), texts[0]);
        }
    }
}
