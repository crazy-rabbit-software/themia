using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.ScreenTime;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-3356] [S-11502] The widget's options, all on its page ([S-3719]): the period; on the Apps face its own under a divider
/// (its rows, then each figure its items say under their names, as <see cref="ScreenTimeConfig.Offers"/> says the face draws
/// it: the daily average only over a window, [S-6074]); then the hidden apps every screen-time widget shares ([S-3323]).
/// </summary>
internal static class ScreenTimeMenu
{
    public static void Lines(WidgetMenuLines menu, ScreenTimeConfig config, IScreenTimeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(ScreenTimeMenuLines.Period(menu, config.Period, value => config.Period = value));
        if (config.DrawsApps)
        {
            // The list's own: how many apps and the figures under each, apart from the period.
            menu.Lines.Add(SettingsLine.Separator);

            // [S-11510] Rows (the height follows).
            menu.Lines.AddRange(KitMenuLines.Rows(menu, config));
            if (config.Offers(ScreenTimeKeys.Average))
            {
                menu.Lines.Add(menu.Toggle(Glyphs.Hours, ScreenTimeStr.Screentime_Metric_Average.Text(), config.ShowAverage, on => config.ShowAverage = on));
            }

            menu.Lines.Add(menu.Toggle(Glyphs.ScreenTimeDonut, ScreenTimeStr.Screentime_Metric_Percent.Text(), config.ShowPercent, on => config.ShowPercent = on));
        }

        ScreenTimeMenuLines.AddShared(menu, source);
    }
}
