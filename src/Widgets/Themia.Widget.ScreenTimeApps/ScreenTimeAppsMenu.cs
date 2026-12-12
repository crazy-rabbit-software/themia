using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Parts;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3356] The app list's options, all on its page ([S-3719]): the period, under a divider its rows, each figure its items
/// say as its parts (the daily average only over a window, [S-6074]), then the hidden apps every screen-time widget shares
/// ([S-3323]).
/// </summary>
internal static class ScreenTimeAppsMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeAppsConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));

        // The list's own: how many apps, apart from the period.
        menu.Lines.Add(SettingsLine.Separator);

        // [S-11510] Rows (the height follows).
        menu.Lines.AddRange(KitMenuLines.Rows(menu, config));

        // [S-19003] Its parts, each app's figures: the average only over a window.
        PartLines.Add<ScreenTimeAppsPart, ScreenTimeAppsParts>(menu, config);

        ScreenTimeMenuLines.AddShared(menu, source);
    }
}
