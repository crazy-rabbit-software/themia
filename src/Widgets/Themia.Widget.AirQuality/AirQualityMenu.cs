using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Themia.Widget.AirQuality;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-5108] The air quality widget's options, all on its page ([S-3719]): Appearance
/// ([S-3723]), the location's search ([S-3722]) with the location-name switch after it, and the
/// index ([S-20384]), and last the credit of its data (root [S-20393]). It has no settings page.
/// </summary>
internal static class AirQualityMenu
{
    public static void Lines(WidgetMenuLines menu, AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // The look (Style, Appearance), then behind a divider each: the place; the index it is read on.
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.AddRange(WeatherPlaceRows.Lines(menu, config));
        menu.Lines.Add(SettingsLine.Separator);

        (AirQualityScale, string)[] scales =
        [
            (AirQualityScale.Auto, AirQualityStr.Online_Air_Settings_Index_Auto.Text()),
            (AirQualityScale.European, AirQualityStr.Online_Air_Settings_Index_European.Text()),
            (AirQualityScale.Us, AirQualityStr.Online_Air_Settings_Index_Us.Text()),
        ];

        menu.Lines.Add(menu.Choice(AirQualityModule.Glyph, AirQualityStr.Online_Air_Settings_Index_Label.Text(), scales, config.Scale, value => config.Scale = value));
        menu.Lines.AddRange(WeatherPlaceRows.Credit(config));
    }
}
