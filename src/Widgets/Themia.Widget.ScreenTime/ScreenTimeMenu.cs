using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-11502] The widget's options, all on its page ([S-3719]): the period, then the hidden apps every screen-time widget
/// shares ([S-3323]).
/// </summary>
internal static class ScreenTimeMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));
        ScreenTimeMenuLines.AddShared(menu, source);
    }
}
