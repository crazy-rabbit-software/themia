using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-5127] The rain widget's options, all on its page ([S-3719]): Appearance and the title bar's (the host's), the weather family's location
/// search ([S-2840], [S-3722]), the data's credit. Rain has nothing else to choose. It has no settings page.
/// </summary>
internal static class RainNextHourMenu
{
    public static void Lines(WidgetMenuLines menu, RainNextHourConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.AddRange(WeatherPlaceRows.Lines(menu, config));
        menu.Lines.AddRange(WeatherPlaceRows.Credit(config));
        ChartMenuLines.Add(menu, config);
    }
}
