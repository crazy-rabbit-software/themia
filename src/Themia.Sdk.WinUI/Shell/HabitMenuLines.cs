using System.Globalization;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1429] The lines every habit widget's page ([S-3719]) has (the habit tracker's rows and the habit history's grid,
/// WR-85): which of the device's habit lists it shows (and the lists themselves), and how often its periods turn. The
/// lists are the host's one pool (<see cref="IHabitLists"/>, read through <see cref="SettingsHost.Habits"/>); the list and
/// the cadence are each widget's own.
/// </summary>
public static class HabitMenuLines
{
    private static (HabitPeriod, string)[] Periods() =>
    [
        (HabitPeriod.Hourly, Str.WidgetsB_Settings_Habits_EveryHour.Text()),
        (HabitPeriod.Daily, Str.WidgetsB_Settings_Habits_EveryDay.Text()),
        (HabitPeriod.Weekly, Str.WidgetsB_Settings_Habits_EveryWeek.Text()),
        (HabitPeriod.Monthly, Str.WidgetsB_Settings_Habits_EveryMonth.Text()),
        (HabitPeriod.Custom, Str.WidgetsB_Settings_Habits_CustomInterval.Text()),
    ];

    /// <summary>
    /// [S-1429] The habit lists on this PC: the one shown (<paramref name="listId"/>) with the dot (each list's habit count
    /// at its end), then Rename and Delete for that list and Add a list. A pool every habit widget shares, so renaming
    /// retitles each widget showing it, and deleting is always asked first. <paramref name="show"/> points the widget at a
    /// list; picking another saves.
    /// </summary>
    /// <param name="pool">The habit lists on this PC, or null where the host has none to offer.</param>
    public static SettingsLine Lists(WidgetMenuLines menu, string listId, Action<string> show, IHabitLists? pool)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(show);

        var title = Str.WidgetsB_Settings_Habits_List.Text();
        if (pool is null)
        {
            return WidgetMenuLines.Submenu(Glyphs.Checklist, title, [WidgetMenuLines.Note(Str.WidgetsB_Settings_Habits_ListsUnavailable.Text())]);
        }

        var lines = new List<SettingsLine>();
        if (pool.Problem is { } problem)
        {
            lines.Add(WidgetMenuLines.Note(problem));
        }

        foreach (var list in pool.Lists)
        {
            var id = list.Id;
            lines.Add(new SettingsRadio(Shown(list), Shown(list), id == listId, () =>
            {
                if (listId != id)
                {
                    show(id);
                    menu.Save();
                }
            }) { Value = Str.WidgetsB_Settings_Habits_HabitCount.Plural(list.Habits.Count) });
        }

        if (pool.Lists.Count == 0)
        {
            lines.Add(WidgetMenuLines.Note(Str.WidgetsB_Settings_Habits_NoLists.Text()));
        }

        lines.Add(SettingsLine.Separator);
        var current = pool.Find(listId);
        if (current is not null)
        {
            var currentId = current.Id;
            lines.Add(WidgetMenuLines.Ask(Glyphs.Rename, Str.Menu_Rename.Text(), new WidgetTextAsk(
                Str.Common_Rename.Text(),
                Str.WidgetsB_Settings_Habits_ListNamePlaceholder.Text(),
                Str.Common_Rename.Text(),
                _ => null,
                typed =>
                {
                    var name = typed.Trim();
                    if (name != current.Name)
                    {
                        pool.Rename(currentId, name);
                        menu.Save();
                    }
                },
                Initial: current.Name), disabled: !pool.Writable));
        }

        lines.Add(menu.Command(Glyphs.Add, Str.WidgetsB_Settings_Habits_AddList.Text(), () =>
        {
            if (pool.Create(HabitLists.NewListName) is { } id)
            {
                show(id);
            }
        }, disabled: !pool.Writable));

        if (current is not null)
        {
            // [S-1429] Always asked, empty or not: it takes every habit and streak in it.
            var label = Shown(current);
            var detail = current.Habits.Count == 0
                ? Str.WidgetsB_Settings_Habits_DeleteEmpty.Format(("name", label))
                : Str.WidgetsB_Settings_Habits_DeleteFull.Plural(current.Habits.Count, ("name", label));
            var currentId = current.Id;

            lines.Add(SettingsLine.Separator);

            // Every widget showing it says so rather than being handed another list's habits.
            lines.Add(menu.Confirm(Glyphs.Delete, Str.WidgetsB_Settings_Habits_DeleteList.Text(), Str.WidgetsB_Settings_Habits_DeleteQuestion.Text(), Str.Common_Delete.Text(),
                () => pool.Delete(currentId), danger: true, disabled: !pool.Writable, detail: detail));
        }

        return WidgetMenuLines.Submenu(Glyphs.Checklist, title, lines, value: current is null ? null : Shown(current));
    }

    /// <summary>
    /// [S-1422] [S-6074] How often the periods turn, under a divider apart from the list: Resets, and the custom period's
    /// minutes under it only while that period is picked (picking it builds the menu again with them), typed in place
    /// ([S-2332]) and read by the cadence's own rule, its reason under the box.
    /// </summary>
    public static void Cadence(WidgetMenuLines menu, HabitCadence cadence, Action<HabitPeriod> period, Action<int> minutes)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(minutes);

        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.Add(menu.Choice(Glyphs.Calendar, Str.WidgetsB_Settings_Habits_Resets_Label.Text(), Periods(), cadence.Period, period));
        if (cadence.Period != HabitPeriod.Custom)
        {
            return;
        }

        var label = Str.WidgetsB_Settings_Habits_IntervalLabel.Text();
        menu.Lines.Add(new SettingsAsk(label, label, Glyphs.Countdown, Str.WidgetsB_Settings_Habits_Interval_Desc.Format(("min", HabitCadence.MinCustomMinutes), ("max", HabitCadence.MaxCustomMinutes)), cadence.Minutes.ToString(CultureInfo.InvariantCulture), typed => HabitCadence.TryParseMinutes(typed, out _, out var refusal) ? null : refusal ?? string.Empty, typed =>
            {
                if (HabitCadence.TryParseMinutes(typed, out var typedMinutes, out _) && typedMinutes != cadence.Minutes)
                {
                    minutes(typedMinutes);
                    menu.Save();
                }
            })
        {
            AllowEmpty = false,
            Value = $"{cadence.Minutes}{Str.WidgetsC_Pomodoro_MinutesUnit.Text()}",
        });
    }

    /// <summary>A list's name, or "Untitled list".</summary>
    private static string Shown(HabitList list)
        => string.IsNullOrWhiteSpace(list.Name) ? Str.WidgetsB_Settings_Habits_UntitledList.Text() : list.Name;
}
