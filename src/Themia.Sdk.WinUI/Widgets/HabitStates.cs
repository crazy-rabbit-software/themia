using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>[S-6714] What every habit widget (the tracker's rows, the history's grid) says with no habit to draw.</summary>
public static class HabitStates
{
    /// <summary>
    /// [S-6714] No pool and an empty list are plain states; a list that was deleted or lists that could not be read are a
    /// problem. <paramref name="listId"/> is the list the widget points at (empty: none chosen yet).
    /// </summary>
    public static (bool Problem, string Sentence) Empty(IHabitLists? pool, HabitList? list, string listId)
    {
        if (pool is null)
        {
            return (false, Str.WidgetsB_Habits_Unavailable.Text());
        }

        if (list is null)
        {
            return (true, string.IsNullOrEmpty(listId) || !pool.Writable
                ? Str.WidgetsB_Habits_Unreadable.Text()
                : Str.WidgetsB_Habits_ListDeleted.Text().Replace('\n', ' '));
        }

        return (false, Str.WidgetsB_Habits_Empty.Text());
    }
}
