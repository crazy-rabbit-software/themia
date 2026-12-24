using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-6714] What every habit widget (the tracker's rows, the history's grid) says with no habit to draw.</summary>
public static class HabitStates
{
    /// <summary>
    /// [S-6714] No pool and an empty list are plain states; a list that was deleted or lists that could not be read are a
    /// problem. <paramref name="listId"/> is the list the widget points at (empty: none chosen yet).
    /// </summary>
    public static (bool Problem, string Sentence, string? Shorter) Empty(IHabitLists? pool, HabitList? list, string listId)
    {
        if (pool is null)
        {
            return (false, Str.WidgetsB_Habits_Unavailable.Text(), null);
        }

        if (list is null)
        {
            return (true, string.IsNullOrEmpty(listId) || !pool.Writable
                ? Str.WidgetsB_Habits_Unreadable.Text()
                : Str.WidgetsB_Habits_ListDeleted.Text().Replace('\n', ' '), null);
        }

        return (false, Str.WidgetsB_Habits_Empty.Text(), Str.WidgetsB_Habits_EmptyShort.Text());
    }

    /// <summary>[S-6714] <see cref="Empty"/> as the message in <paramref name="panel"/>, its shorter wording with it ([S-22523]).</summary>
    public static void Show(KitStatePanel panel, IHabitLists? pool, HabitList? list, string listId)
    {
        ArgumentNullException.ThrowIfNull(panel);
        var (problem, sentence, shorter) = Empty(pool, list, listId);
        var state = panel.Stated(sentence, offerAccounts: false, problem: problem);
        panel.Show(shorter is null ? state : state with { Shorter = [shorter] });
    }
}
