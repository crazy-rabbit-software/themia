using Themia.Core.Tasks;

namespace Themia.Widget.Tasks;

/// <summary>[S-20040]..[S-20042] What a Tasks widget shows of each source it reads: an account's lists, and the lists on this PC.</summary>
public static class TaskSources
{
    /// <summary>[S-20042] Lists on this PC in <c>AddToAccountId</c>'s and a merged row's account's place.</summary>
    public const string ThisPc = "this-pc";

    /// <summary>[S-20042] The account's place of one list on this PC among merged rows: its name repeats as an account's list's does.</summary>
    public static string LocalFeed(string listId) => ThisPc + "/" + listId;

    public static bool IsLocalFeed(string accountId)
    {
        ArgumentNullException.ThrowIfNull(accountId);
        return accountId.StartsWith(ThisPc + "/", StringComparison.Ordinal);
    }

    /// <summary>
    /// [S-20040] An account's lists after one is flipped. None named (<paramref name="chosen"/> empty) is its default list, so
    /// the default alone is stored as none and flipping the last one off gives the default again. Today holds every list's
    /// tasks due today: it stands alone, and a list picked under it takes its place.
    /// </summary>
    public static List<string> Flip(IReadOnlyList<string> chosen, string id, IReadOnlyList<TaskListInfo> lists)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(lists);
        if (TaskRules.IsToday(id))
        {
            return chosen.Any(TaskRules.IsToday) ? [] : [id];
        }

        var fallback = TaskRules.DefaultList(lists)?.Id;
        List<string> next = [.. lists.Select(l => l.Id).Where(l => l == id ? !Shows(chosen, l, lists) : Shows(chosen, l, lists))];
        return next.Count == 1 && next[0] == fallback ? [] : next;
    }

    /// <summary>[S-20040] Whether the account's list (or Today) is among what is shown of it; a named list that has gone gives the default back.</summary>
    public static bool Shows(IReadOnlyList<string> chosen, string id, IReadOnlyList<TaskListInfo> lists)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(lists);
        return chosen.Any(TaskRules.IsToday) ? TaskRules.IsToday(id)
            : chosen.Any(c => lists.Any(l => l.Id == c)) ? chosen.Contains(id)
            : id == TaskRules.DefaultList(lists)?.Id;
    }
}
