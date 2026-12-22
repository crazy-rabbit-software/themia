using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Parts;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3356] The app list's options, all on its page ([S-3719]): on the Content tab the period, then the hidden apps every
/// screen-time widget shares ([S-3323]); on the Layout tab ([S-20013]) each figure its items say as its parts (the daily
/// average only over a window, [S-6074]).
/// </summary>
internal static class ScreenTimeAppsMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeAppsConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));

        // [S-20013] The Layout tab: every list's lines (root [S-19927]; a list of one kind and one item face has none yet), then
        // its parts ([S-19003]), each app's figures: the average only over a window.
        ListLayoutLines.Add(menu, config);
        PartLines.Add<ScreenTimeAppsPart, ScreenTimeAppsParts>(menu, config);

        ScreenTimeMenuLines.AddShared(menu, source);
    }
}
