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
        var config = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Month, Rows = 8, HiddenParts = [Themia.Core.Model.ScreenTimePart.Average] };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        var copy = (ScreenTimeConfig)back.Clone();
        Assert.Equal((ScreenTimeStyle.Apps, ScreenTimePeriod.Month, 8, false, true, Kind),
            (copy.Style, copy.Period, copy.Rows, Themia.Sdk.Parts.PartRules.Shows(copy, Themia.Core.Model.ScreenTimePart.Average), Themia.Sdk.Parts.PartRules.Shows(copy, Themia.Core.Model.ScreenTimePart.Percent), back.Kind));
        Assert.Equal("apps", (string)System.Text.Json.Nodes.JsonNode.Parse(json)!["style"]!);
        Assert.Null(System.Text.Json.Nodes.JsonNode.Parse(json)!["lines"]);
    }

    [Theory]
    [InlineData("calendar")]
    [InlineData("donut")]
    public void S17410_a_retired_face_is_repaired_to_the_total(string stored)
    {
        // The calendar and the ring were neither a base nor the one chart (WR-25, WR-75): gone; [S-6004] repairs the name.
        var back = Assert.IsType<ScreenTimeConfig>(JsonSerializer.Deserialize($$"""{ "kind": "screenTime", "style": "{{stored}}" }""", StateJson.WidgetConfig));
        Assert.NotNull(WidgetStyles.Repair(back));
        Assert.Equal(ScreenTimeStyle.Reading, back.Style);
        Assert.Equal(["reading", "apps", "bars"], ((IStyled)back).Styles.Select(s => s.Name));
    }

    /// <summary>The stated least and natural boxes (the descriptor relaxes the most, [S-12411]).</summary>
    private static (SizeDip Min, SizeDip Natural) Box(WidgetSizing sizing) => (sizing.Min, sizing.Natural);

    [Fact]
    public void S17410_each_face_is_sized_by_its_base_or_the_chart()
    {
        var day = new ScreenTimeConfig { Period = ScreenTimePeriod.Day };
        Assert.Equal(Box(ScreenTimeReading.Sizing(ScreenTimePeriod.Day)), Box(Descriptor.Sizing(day)));

        var apps = new ScreenTimeConfig { Style = ScreenTimeStyle.Apps, Period = ScreenTimePeriod.Day, Rows = 7 };
        Assert.Equal(Box(ScreenTimeApps.Sizing(apps, ScreenTimeModule.DayLine(ScreenTimePeriod.Day))), Box(Descriptor.Sizing(apps)));

        Assert.Equal(Box(ScreenTimeBars.Sizing()), Box(Descriptor.Sizing(new ScreenTimeConfig { Style = ScreenTimeStyle.Bars, Period = ScreenTimePeriod.Month })));
    }

    [Fact]
    public void S17410_the_apps_rows_and_figures_are_offered_on_the_apps_face_alone()
    {
        Line(ScreenTimeStyle.Apps, Str.Kit_Rows.Text(), present: true);
        Line(ScreenTimeStyle.Apps, ScreenTimeStr.Screentime_Metric_Percent.Text(), present: true);
        Line(ScreenTimeStyle.Apps, Str.Kit_Lines.Text(), present: false);
        foreach (var style in new[] { ScreenTimeStyle.Reading, ScreenTimeStyle.Bars })
        {
            Line(style, Str.Kit_Rows.Text(), present: false);
            Line(style, ScreenTimeStr.Screentime_Metric_Percent.Text(), present: false);
            Line(style, ScreenTimeStr.Screentime_Metric_Average.Text(), present: false);
            Assert.False(new ScreenTimeConfig { Style = style }.Offers("listRows"));
            Assert.False(((IDrawsItems)new ScreenTimeConfig { Style = style }).DrawsItems);
        }

        Assert.True(new ScreenTimeConfig { Style = ScreenTimeStyle.Apps }.Offers("listRows"));
        Assert.True(new ScreenTimeConfig { Style = ScreenTimeStyle.Bars }.Offers("screenTimePeriod"));

        static void Line(ScreenTimeStyle style, string text, bool present)
        {
            var menu = new WidgetMenuLines(() => { });
            new ScreenTimeModule().MenuLines(menu, new ScreenTimeConfig { Style = style });
            // [S-19003] A part's switch stands in its group's card.
            Assert.Equal(present, menu.Lines.Concat(menu.StyleLines).SelectMany(l => l.Children is { } under ? [l, .. under] : (IEnumerable<Themia.Core.Settings.SettingsLine>)[l]).Any(l => l.Text == text));
        }
    }
}
