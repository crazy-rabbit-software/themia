using Themia.App.Services.Tasks;

namespace Themia.Core.Tasks;

/// <summary>[S-18855] One account's rows as the Tasks widget hands them to the merge: its default list's tasks, or its Today's.</summary>
/// <param name="AccountId">The account the rows are from.</param>
/// <param name="AccountLabel">Its name, which stands in for a list's name that more than one account carries ([S-18856]).</param>
/// <param name="Tasks">The rows in the provider's order (Today's already narrowed to today and overdue).</param>
/// <param name="Lists">The account's lists, for each row's list name; empty while they are not known.</param>
public sealed record TaskFeedRows(string AccountId, string AccountLabel, IReadOnlyList<TaskItem> Tasks, IReadOnlyList<TaskListInfo> Lists);

/// <summary>[S-18855] A row of the merged list: the task as its account holds it, which account that is, and what its row says it is from.</summary>
/// <param name="Key">Unique across every account and stable while the task is (<see cref="TaskMerge.Key"/>).</param>
/// <param name="Task">The task as its account holds it: every write goes to that account with this task.</param>
/// <param name="ListName">The row's small words: its list's name, the account's name where that name repeats ([S-18856]), or null (one list is all that is read, [S-24822]).</param>
public sealed record MergedTask(string Key, string AccountId, TaskItem Task, string? ListName)
{
    /// <summary>The task as the widget's rows carry it: its id is <see cref="Key"/>, so rows of two accounts never meet.</summary>
    public TaskItem Row => Task with { Id = Key };
}

/// <summary>
/// [S-18855]..[S-18857] The Tasks widget over every account (WR-107, owner 2026-12-17: "Yes, as proposed"): the rows of
/// several accounts as one list sorted by due date, each with its list's name; which accounts it reads; where a typed
/// task goes. Pure, so the view only hands feeds in and writes back to the account a row names.
/// </summary>
public static class TaskMerge
{
    /// <summary>
    /// [S-18855] A row's key: the account's id and the task's, the account's length first so no two pairs can spell the
    /// same key ("a/b" + "c" and "a" + "b/c" differ).
    /// </summary>
    public static string Key(string accountId, string taskId)
    {
        ArgumentNullException.ThrowIfNull(accountId);
        ArgumentNullException.ThrowIfNull(taskId);
        return $"{accountId.Length}:{accountId}/{taskId}";
    }

    /// <summary>
    /// [S-18855] [S-18856] Every account's rows as one list: sorted by due day (earliest first; a task without a due date
    /// after every dated one), ties in the order the accounts were given (the order they were added) and, inside an
    /// account, the provider's order. A task an account holds twice is one row. Each row carries its list's name, or
    /// the account's name in place of a list name more than one account's rows carry (two lists called "Tasks" would
    /// not tell the rows apart). [S-24822] Where one list is all that is read, no row says its name: it would say the same on each.
    /// </summary>
    public static IReadOnlyList<MergedTask> Merge(IReadOnlyList<TaskFeedRows> feeds, TimeZoneInfo viewer)
    {
        ArgumentNullException.ThrowIfNull(feeds);
        ArgumentNullException.ThrowIfNull(viewer);

        var rows = new List<(TaskFeedRows Feed, TaskItem Task, string? Name)>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feed in feeds)
        {
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var list in feed.Lists)
            {
                names.TryAdd(list.Id, list.Name);
            }

            foreach (var task in feed.Tasks)
            {
                if (keys.Add(Key(feed.AccountId, task.Id)))
                {
                    rows.Add((feed, task, names.TryGetValue(task.ListId, out var name) && !string.IsNullOrWhiteSpace(name) ? name.Trim() : null));
                }
            }
        }

        // [S-18856] A name rows of two accounts carry, in any case: those rows say their account instead.
        var owners = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (feed, _, name) in rows)
        {
            if (name is not null)
            {
                if (!owners.TryGetValue(name, out var accounts))
                {
                    owners[name] = accounts = new HashSet<string>(StringComparer.Ordinal);
                }

                accounts.Add(feed.AccountId);
            }
        }

        var one = feeds.Count == 1 && rows.Select(r => r.Task.ListId).Distinct(StringComparer.Ordinal).Count() < 2;

        string? Said((TaskFeedRows Feed, TaskItem Task, string? Name) row)
            => one ? null
                : row.Name is { } name && owners[name].Count > 1 && !string.IsNullOrWhiteSpace(row.Feed.AccountLabel) ? row.Feed.AccountLabel
                : row.Name;

        return rows
            .Select(row => (Row: row, Due: TaskDue.Day(row.Task.DueRaw, viewer)))
            .OrderBy(r => r.Due is null ? 1 : 0) // OrderBy is stable: ties keep the accounts' and the provider's order
            .ThenBy(r => r.Due ?? DateOnly.MinValue)
            .Select(r => new MergedTask(
                Key(r.Row.Feed.AccountId, r.Row.Task.Id),
                r.Row.Feed.AccountId,
                r.Row.Task,
                Said(r.Row)))
            .ToList();
    }

    /// <summary>
    /// [S-18855] The accounts a widget (or its sync interest) reads: every task account for an empty id, else the one it
    /// names while it is there (a named account that has gone is not swapped for another, [S-590]).
    /// </summary>
    public static IReadOnlyList<TaskAccount> Read(IReadOnlyList<TaskAccount> accounts, string? accountId)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        return string.IsNullOrEmpty(accountId) ? accounts : [.. accounts.Where(a => a.Id == accountId).Take(1)];
    }

    /// <summary>[S-18857] Whether a task typed into the widget can be created on an account: not read-only ([S-621]) and signed in.</summary>
    public static bool TakesTasks(TaskAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return !account.ReadOnly && account.Problem is null;
    }

    /// <summary>
    /// [S-18857] Where a task typed into the widget over every account goes: the "Add to" account while it is there and
    /// takes tasks, else the first that does (an empty choice is the first); null when none does, and then there is no
    /// add row. Its default list takes it ([S-596] <see cref="TaskRules.CreateTarget"/>).
    /// </summary>
    public static TaskAccount? AddTarget(IReadOnlyList<TaskAccount> accounts, string? addTo)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        return accounts.FirstOrDefault(a => a.Id == addTo && TakesTasks(a)) ?? accounts.FirstOrDefault(TakesTasks);
    }
}
