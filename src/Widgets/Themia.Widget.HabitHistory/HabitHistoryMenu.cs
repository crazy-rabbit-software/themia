using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitHistory;
using Themia.Core.Habits;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-19226] The habit history's options, all on its page ([S-3719]): A grid per habit, and with it the Rows of habits a new
/// card shows; then the habit widgets' one list and cadence lines (<see cref="HabitMenuLines"/>), the lists the tracker's
/// too.
/// </summary>
internal static class HabitHistoryMenu
{
    /// <param name="pool">The habit lists on this PC, or null where the host has none to offer.</param>
    public static void Lines(WidgetMenuLines menu, HabitHistoryConfig config, IHabitLists? pool)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // [S-19222] A grid per habit under its name, or one for the list.
        menu.Lines.Add(menu.Toggle(null, HabitHistoryStr.HabitHistory_PerHabit.Text(), config.PerHabit, on => config.PerHabit = on));

        // [S-19222] The habits' grids a new card shows (the height follows); the list's one grid is one height.
        if (config.PerHabit)
        {
            menu.Lines.Add(KitMenuLines.Count(menu, null, Str.Kit_Rows.Text(), HabitHeatmap.ClampRows(config.Rows), HabitHeatmap.MinRows, HabitHeatmap.MaxRows, 1, v => config.Rows = v));
        }

        menu.Lines.Add(HabitMenuLines.Lists(menu, config.ListId, id => config.ListId = id, pool));
        HabitMenuLines.Cadence(menu, config.Cadence, value => config.Period = value, minutes => config.CustomMinutes = minutes);
    }
}
