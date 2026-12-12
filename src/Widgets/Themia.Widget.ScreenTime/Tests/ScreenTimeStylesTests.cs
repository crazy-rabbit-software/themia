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
/// [S-17410] Screen time's styles say how its reading is shown, never what (owner, 2026-12-12, WR-85): CPU's looks (the number,
/// the graph below), each its own sizing; the app list is a widget of its own.
/// </summary>
public sealed class ScreenTimeStylesTests
{
    private static readonly WidgetId Kind = new("screenTime");

    private static WidgetDescriptor Descriptor => new ScreenTimeModule().Descriptor;

    [Fact]
    public void S17410_every_setting_is_stored_read_back_and_kept_by_clone()
    {
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.GraphBelow, Period = ScreenTimePeriod.Month };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimeStyle.GraphBelow, ScreenTimePeriod.Month, Kind), (copy.Style, copy.Period, back.Kind));
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Equal("graphBelow", (string)node["style"]!);

        // The app list is its own kind (WR-85): no rows, lines or figures here.
        Assert.Null(node["rows"]);
        Assert.Null(node["lines"]);
        Assert.Null(node["hiddenParts"]);
    }

    [Fact]
    public void S17410_the_styles_are_cpus_looks_by_their_words_and_glyphs()
    {
        // WR-85: a look each, never what is shown; CPU's words, so the forty languages have them.
        var screenTime = ((IStyled)new ScreenTimeConfig()).Styles;
        Assert.Equal(["number", "graphBelow"], screenTime.Select(s => s.Name));
        var cpu = ((IStyled)new CpuConfig()).Styles.ToDictionary(s => s.Name);
        Assert.All(screenTime, look => Assert.Equal((cpu[look.Name].Label.Text(), cpu[look.Name].Glyph), (look.Label.Text(), look.Glyph)));
        Assert.Equal(ScreenTimeStyle.Number, new ScreenTimeConfig().Style);
    }

    [Theory]
    [InlineData("reading")]
    [InlineData("apps")]
    [InlineData("bars")]
    [InlineData("calendar")]
    [InlineData("donut")]
    [InlineData("graphBehind")]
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
    public void S17410_each_look_is_sized_by_the_item_and_its_days()
    {
        foreach (var period in Enum.GetValues<ScreenTimePeriod>())
        {
            var item = ScreenTimeReading.Sizing(period);
            Assert.Equal(Box(item), Box(Descriptor.Sizing(new ScreenTimeConfig { Period = period })));

            // Below: the item over the one chart to the card's foot ([S-11505]).
            var below = new ScreenTimeConfig { Style = ScreenTimeStyle.GraphBelow, Period = period };
            Assert.Equal(Box(ScreenTimeBars.Sizing(item)), Box(Descriptor.Sizing(below)));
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
