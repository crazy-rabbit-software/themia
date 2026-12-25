using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3356] The app list's options, all on its page ([S-3719]): on the Content tab the period, then the hidden apps every
/// screen-time widget shares ([S-3323]). Its style is on the Style tab as every kind's ([S-22660]).
/// </summary>
internal static class ScreenTimeAppsMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeAppsConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));
        ScreenTimeMenuLines.AddShared(menu, source);
    }
}
