using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.HabitTracker;

/// <summary>
/// [S-1420] [S-7074] The habits on the kit's check look ([S-7037]), as Tasks: a habit's check as the lead (the one
/// pointer target that ticks it, [S-1421]), its name, and in two styles its week or its run at the row's end (<c>HabitLook</c>, [S-22681]); renamed in place, dragged to a
/// new place, the add row under the list ([S-1425], [S-3850]).
/// </summary>
public static class HabitSpec
{
    /// <summary>The action ids the view carries out.</summary>
    public const string ToggleId = "toggle";

    public const string RenameId = "rename";

    public const string DeleteId = "delete";

    public static KitSpec Spec { get; } = new(KitRowLook.Check, KitShow.None, static () => HabitTrackerStr.WidgetsB_Habits_Untitled.Text(), static () => Str.WidgetsB_Habits_Empty.Text(), KitTime.None)
    {
        AddLabel = static () => HabitTrackerStr.WidgetsB_Habits_AddHabit.Text(),
    };

    /// <summary>[S-1421] Habit <paramref name="index"/> of <paramref name="record"/> as a row: done this period or not, its state in words and its run as the tooltip.</summary>
    public static KitItem Item(HabitRecord record, int index, HabitCadence cadence, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(record);
        var habit = record.Habits[index];
        var done = record.Done(index, 0);
        var state = (done ? HabitTrackerStr.WidgetsB_Habits_StateDone : HabitTrackerStr.WidgetsB_Habits_StateNotDone)
            .Format(locale, ("name", Name(habit, locale)), ("when", HabitPeriods.CurrentNoun(locale, cadence.Period)));
        return new KitItem(habit.Id, habit.Name, Lead: KitLead.Check(done), Tooltip: record.Runs[index] > 0 ? $"{state}\n{Run(record, index, cadence, locale)}" : state);
    }

    /// <summary>A habit's name, or "Untitled habit".</summary>
    public static string Name(Habit habit, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(habit);
        return string.IsNullOrWhiteSpace(habit.Name) ? HabitTrackerStr.WidgetsB_Habits_Untitled.Text(locale) : habit.Name;
    }

    /// <summary>[S-21954] "7 days, best 16 days", or, of a run as long as the best there was, "16 days, the best run so far".</summary>
    public static string Run(HabitRecord record, int index, HabitCadence cadence, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(record);
        var units = HabitPeriods.Units(locale, cadence.Period, record.Runs[index]);
        return record.Runs[index] >= record.Bests[index]
            ? HabitTrackerStr.HabitTracker_RunBest.Format(locale, ("units", units))
            : $"{units}, {Best(record, index, cadence, locale)}";
    }

    /// <summary>"Best 16 days".</summary>
    public static string Best(HabitRecord record, int index, HabitCadence cadence, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(record);
        return record.Bests[index] == 0
            ? HabitTrackerStr.WidgetsB_Habits_NoBest.Text(locale)
            : HabitTrackerStr.WidgetsB_Habits_BestRun.Format(locale, ("units", HabitPeriods.Units(locale, cadence.Period, record.Bests[index])));
    }

    /// <summary>[S-22680] "3/5": how many are done now; <paramref name="most"/>: with every habit done, as wide as it can become.</summary>
    public static string Count(HabitRecord record, Locale locale, bool most = false)
    {
        ArgumentNullException.ThrowIfNull(record);
        return HabitWords.Count(locale, most ? record.Habits.Count : record.DoneAt(0), record.Habits.Count);
    }

    /// <summary>[S-1425] A habit's menu: tick or untick it this period, Rename (F2), Delete (Delete); none where the list cannot be written.</summary>
    public static IReadOnlyList<KitAction> Actions(KitItem item, HabitPeriod period, bool writable)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!writable)
        {
            return [];
        }

        var noun = HabitPeriods.CurrentNoun(period);
        var done = item.Lead.IsDone;
        return
        [
            new KitAction(KitActionKind.Toggle, (done ? HabitTrackerStr.WidgetsB_Habits_MarkNotDone : HabitTrackerStr.WidgetsB_Habits_MarkDone).Format(("when", noun)), done ? KitIcon.Undo : KitIcon.Check, Id: ToggleId),
            new KitAction(KitActionKind.Rename, Str.WidgetsB_Folder_Rename.Text(), Id: RenameId),
            new KitAction(KitActionKind.Delete, Str.Common_Delete.Text(), Id: DeleteId),
        ];
    }
}
