using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.RainNextHour.Tests;

/// <summary>[S-5127] The rain widget's options on its page: Appearance, the weather family's location search.</summary>
public sealed class RainNextHourMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(RainNextHourConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        RainNextHourMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S5127_the_first_level_is_appearance_and_the_location()
    {
        var lines = Build(new RainNextHourConfig());

        Assert.Equal(Str.Chart_Type.Text(), Assert.Single(lines.StyleLines).Text); // [S-22966]
        Assert.Collection(lines.Lines,
            use => Assert.Equal(Str.Shell_Place_UseDevice.Text(), use.Text),
            location => Assert.Equal(Str.Shell_Place_Location.Text(), location.Text),
            divider => Assert.True(divider.IsSeparator),
            credit => Assert.Equal(Str.Online_Source.Format(("name", "Open-Meteo")), credit.Text)); // root [S-20393]
    }

    [Fact]
    public void S5127_the_location_line_names_the_city()
    {
        var config = new RainNextHourConfig { Latitude = 47.37, Longitude = 8.54, LocationName = "Zürich, Switzerland" };

        Assert.Equal("Zürich", Build(config).Lines.First(l => l.Search is not null).Search!.Value);
    }
}
