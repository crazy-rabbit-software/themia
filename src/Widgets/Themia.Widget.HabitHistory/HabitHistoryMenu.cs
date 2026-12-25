using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Themia.Widget.HabitHistory;
using Themia.Core.Habits;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-19226] The habit history's options, all on its page ([S-3719]), its style on the Layout tab as every kind's ([S-21170]):
/// the habit widgets' one list and cadence lines (<see cref="HabitMenuLines"/>), the lists the tracker's
/// too.
/// </summary>
internal static class HabitHistoryMenu
{
    /// <param name="pool">The habit lists on this PC, or null where the host has none to offer.</param>
    public static void Lines(WidgetMenuLines menu, HabitHistoryConfig config, IHabitLists? pool)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(HabitMenuLines.Lists(menu, config.ListId, id => config.ListId = id, pool));
        HabitMenuLines.Cadence(menu, config.Cadence, value => config.Period = value, minutes => config.CustomMinutes = minutes);
    }
}
