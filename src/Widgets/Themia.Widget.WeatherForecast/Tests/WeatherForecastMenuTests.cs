using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.WeatherForecast.Tests;

/// <summary>[S-6173] The forecast's options on its page.</summary>
public sealed class WeatherForecastMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(WeatherForecastConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        WeatherForecastMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S6173_S14410_appearance_then_the_location_behind_a_divider_and_no_days_line()
    {
        var lines = Build(new WeatherForecastConfig());

        // [S-14410] How many days is the card's: no line sets it.
        Assert.Equal(
            ["-", Str.Shell_Place_UseDevice.Text(), Str.Shell_Place_Location.Text()],
            lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));
        foreach (var style in Enum.GetValues<ForecastStyle>())
        {
            var menu = Build(new WeatherForecastConfig { Style = style });
            Assert.DoesNotContain(menu.StyleLines.Concat(menu.Lines), l => l.Text == "Days shown");
        }
    }

    [Fact]
    public void S19016_the_precipitation_is_a_detail_its_switch_in_the_details_card_turns_it_the_other_way_the_grid_offers_none()
    {
        var config = new WeatherForecastConfig();
        Assert.True(config.DrawsPrecipitation);
        var card = Build(config).StyleLines.Single(l => l.Text == Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details));
        card.Children!.Single(l => l.Text == WeatherForecastStr.WidgetsC_Weather_Settings_ShowPrecipitation_Label.Text()).Action!();

        Assert.False(config.DrawsPrecipitation);
        Assert.Equal([ForecastDetail.Precipitation], config.HiddenDetails);

        // The grid's cells draw no rain: no card, and nothing drawn whatever is stored.
        var grid = new WeatherForecastConfig { Style = ForecastStyle.Grid };
        Assert.DoesNotContain(Build(grid).StyleLines, l => l.Text == Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details));
        Assert.False(grid.DrawsPrecipitation);
    }

    [Fact]
    public void S20021_the_layout_tab_holds_the_lines_of_the_kind_of_list_then_the_details()
    {
        string[] Layout(ForecastStyle style) => [.. Build(new WeatherForecastConfig { Style = style }).StyleLines.Select(l => l.Text)];
        var (parts, details) = (Str.Items_Parts.Text(), Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details));

        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), details], Layout(ForecastStyle.Table));
        Assert.Equal([Str.Kit_Density.Text(), parts, details], Layout(ForecastStyle.List));

        // A day is no icon with a name: its own column and cell, no item style or size.
        Assert.Equal([parts, details], Layout(ForecastStyle.RowList));
        Assert.Equal([parts], Layout(ForecastStyle.Grid));

        // The curve is no list: its detail alone.
        Assert.Equal([details], Layout(ForecastStyle.Curve));
    }

    [Fact]
    public void S20021_the_gap_stands_on_the_content_tab_where_the_days_take_one()
    {
        bool Gap(ForecastStyle style) => Build(new WeatherForecastConfig { Style = style }).Lines.Any(l => l.Text == Str.Items_Gap.Text());
        Assert.All([ForecastStyle.RowList, ForecastStyle.Grid, ForecastStyle.List], style => Assert.True(Gap(style)));
        Assert.All([ForecastStyle.Table, ForecastStyle.Curve], style => Assert.False(Gap(style)));
    }
}
