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
            ["-", Str.Shell_Place_UseDevice.Text(), Str.Shell_Place_Location.Text(), "-", Str.Online_Source.Format(("name", "Open-Meteo"))],
            lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));
        foreach (var style in Enum.GetValues<ForecastStyle>())
        {
            var menu = Build(new WeatherForecastConfig { Style = style });
            Assert.DoesNotContain(menu.StyleLines.Concat(menu.Lines), l => l.Text == "Days shown");
        }
    }

    [Fact]
    public void S21216_no_style_has_a_line_of_its_own_on_the_layout_tab()
        => Assert.All(Enum.GetValues<ForecastStyle>(), style => Assert.Empty(Build(new WeatherForecastConfig { Style = style }).StyleLines));
}
