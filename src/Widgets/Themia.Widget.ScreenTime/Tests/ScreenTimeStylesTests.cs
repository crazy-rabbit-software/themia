using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>
/// [S-17410] Screen time is one widget whose styles are its faces (the total, the apps, the bars), each on one item base or
/// the one chart, each sized and set as its face says.
/// </summary>
public sealed class ScreenTimeStylesTests
{
    private static readonly WidgetId Kind = new("screenTime");

    private static WidgetDescriptor Descriptor => new ScreenTimeModule().Descriptor;

    [Fact]
    public void S17410_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Bars, Period = ScreenTimePeriod.Month };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimeStyle.Bars, ScreenTimePeriod.Month, Kind), (copy.Style, copy.Period, back.Kind));
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Equal("bars", (string)node["style"]!);

        // [S-17410] The app list is its own kind (WR-85): no rows, lines or figures here.
        Assert.Null(node["rows"]);
        Assert.Null(node["lines"]);
        Assert.Null(node["hiddenParts"]);
    }

    [Theory]
    [InlineData("calendar")]
    [InlineData("donut")]
    [InlineData("apps")]
    public void S17410_a_retired_face_is_repaired_to_the_total(string stored)
    {
        // The calendar and the ring were neither a base nor the one chart (WR-25, WR-75): gone; [S-6004] repairs the name.
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize($$"""{ "kind": "screenTime", "style": "{{stored}}" }""", StateJson.WidgetConfig));
        Assert.NotNull(WidgetStyles.Repair(back));
        Assert.Equal(ScreenTimeStyle.Reading, back.Style);
        Assert.Equal(["reading", "bars"], ((IStyled)back).Styles.Select(s => s.Name));
    }

    /// <summary>The stated least and natural boxes (the descriptor relaxes the most, [S-12411]).</summary>
    private static (SizeDip Min, SizeDip Natural) Box(WidgetSizing sizing) => (sizing.Min, sizing.Natural);

    [Fact]
    public void S17410_each_face_is_sized_by_its_base_or_the_chart()
    {
        var day = new ScreenTimeConfig { Period = ScreenTimePeriod.Day };
        Assert.Equal(Box(ScreenTimeReading.Sizing(ScreenTimePeriod.Day)), Box(Descriptor.Sizing(day)));

        Assert.Equal(Box(ScreenTimeBars.Sizing()), Box(Descriptor.Sizing(new ScreenTimeConfig { Style = ScreenTimeStyle.Bars, Period = ScreenTimePeriod.Month })));
    }

    [Fact]
    public void S17410_no_face_offers_rows_lines_or_figures_the_app_list_is_its_own_kind()
    {
        foreach (var style in Enum.GetValues<ScreenTimeStyle>())
        {
            var menu = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(menu, new ScreenTimeConfig { Style = style });
            var texts = menu.Lines.Concat(menu.StyleLines).SelectMany(l => l.Children is { } under ? [l, .. under] : (IEnumerable<Themia.Core.Settings.SettingsLine>)[l]).Select(l => l.Text).ToList();
            Assert.DoesNotContain(Str.Kit_Rows.Text(), texts);
            Assert.DoesNotContain(Str.Kit_Lines.Text(), texts);
            Assert.Equal(Str.Screentime_Cfg_Period.Text(), texts[0]);
            Assert.False(((IDrawsItems)new ScreenTimeConfig { Style = style }).DrawsItems);
        }
    }
}
