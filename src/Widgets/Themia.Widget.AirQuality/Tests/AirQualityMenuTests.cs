using Themia.Core.Settings;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>[S-5108] The air quality widget's options on its page.</summary>
public sealed class AirQualityMenuTests
{
    private static WidgetMenuLines Build(AirQualityConfig config)
    {
        var lines = new WidgetMenuLines(() => { });
        AirQualityMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S5108_appearance_then_the_location_then_the_index_each_behind_a_divider()
    {
        var lines = Build(new AirQualityConfig());

        Assert.Equal(["-", Str.Shell_Place_UseDevice.Text(), Str.Shell_Place_Location.Text(), "-", AirQualityStr.Online_Air_Settings_Index_Label.Text(), "-", lines.Lines[^1].Text], lines.Lines.Select(l => l.IsSeparator ? "-" : l.Text));
    }

    [Fact]
    public void S5108_S20384_the_index_is_a_choice_and_the_source_is_credited_last()
    {
        var config = new AirQualityConfig { Scale = AirQualityScale.Auto };
        var lines = Build(config).Lines;
        var index = Assert.IsType<SettingsChoice>(lines.Single(l => l.Text == AirQualityStr.Online_Air_Settings_Index_Label.Text())).Options;

        Assert.Equal([true, false, false], index.Select(o => o.Holds));
        Assert.True(lines[^1].Note);
        Assert.Contains("CAMS", lines[^1].Text, StringComparison.Ordinal);

        index[2].Pick();
        Assert.Equal(AirQualityScale.Us, config.Scale);
    }
}
