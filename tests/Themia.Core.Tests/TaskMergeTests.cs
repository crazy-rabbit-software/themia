using Themia.App.Services.Tasks;
using Themia.Core.Accounts;
using Themia.Core.Tasks;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18855]..[S-18857] The Tasks widget over every account: the merged rows, their names, which accounts it reads, where a typed task goes.</summary>
public sealed class TaskMergeTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static string D(int day) => TaskStamp.OfDay(new DateOnly(2026, 8, day)).Wire();

    private static TaskItem Task(string id, string list, string? due = null, bool done = false) => new(id, list, id, done, DueRaw: due);

    private static TaskFeedRows Feed(string account, string label, IReadOnlyList<TaskItem> tasks, params TaskListInfo[] lists) => new(account, label, tasks, lists);

    private static readonly TaskListInfo WorkTasks = new("wl", "Tasks", true);
    private static readonly TaskListInfo HomeChores = new("hl", "Chores", true);

    [Fact]
    public void S18855_rows_of_every_account_are_sorted_by_due_day_undated_last_ties_in_account_then_provider_order()
    {
        var merged = TaskMerge.Merge(
            [
                Feed("work", "Work", [Task("w1", "wl"), Task("w2", "wl", D(12)), Task("w3", "wl", D(10)), Task("w4", "wl")], WorkTasks),
                Feed("home", "Home", [Task("h1", "hl", D(10)), Task("h2", "hl"), Task("h3", "hl", D(9))], HomeChores),
            ],
            Utc);

        Assert.Equal(["h3", "w3", "h1", "w2", "w1", "w4", "h2"], merged.Select(m => m.Task.Id));
        Assert.Equal(["home", "work", "home", "work", "work", "work", "home"], merged.Select(m => m.AccountId));
    }

    [Fact]
    public void S18855_a_rows_key_is_unique_across_accounts_and_stable_and_its_row_carries_it()
    {
        var merged = TaskMerge.Merge(
            [
                Feed("a/b", "One", [Task("c", "l")]),
                Feed("a", "Two", [Task("b/c", "l"), Task("b/c", "l")]),
                Feed("x", "Three", [Task("same", "l")]),
                Feed("y", "Four", [Task("same", "l")]),
            ],
            Utc);

        // An account holding a task twice is one row; the same task id on two accounts is two.
        Assert.Equal(4, merged.Count);
        Assert.Equal(merged.Count, merged.Select(m => m.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.NotEqual(TaskMerge.Key("a/b", "c"), TaskMerge.Key("a", "b/c"));
        Assert.Equal(TaskMerge.Key("x", "same"), TaskMerge.Merge([Feed("x", "Three", [Task("same", "l")])], Utc)[0].Key);

        var row = merged[0];
        Assert.Equal(row.Key, row.Row.Id);
        Assert.Equal(row.Task with { Id = row.Key }, row.Row);
    }

    [Fact]
    public void S18855_nothing_held_merges_to_nothing_and_completed_tasks_stay_for_the_filter()
    {
        Assert.Empty(TaskMerge.Merge([], Utc));
        Assert.Empty(TaskMerge.Merge([Feed("work", "Work", [])], Utc));

        var merged = TaskMerge.Merge([Feed("work", "Work", [Task("open", "wl"), Task("done", "wl", done: true)], WorkTasks)], Utc);
        var rows = merged.Select(m => m.Row).ToList();

        Assert.Equal(2, rows.Count);
        Assert.Single(TaskRules.Visible(rows, new TaskFilter(ShowCompleted: false), new DateOnly(2026, 8, 10), Utc));
        Assert.Equal(["open", "done"], TaskRules.Sectioned(rows).Select(r => merged.Single(m => m.Key == r.Id).Task.Id));
    }

    [Fact]
    public void S18856_each_row_says_its_lists_name_and_a_name_two_accounts_carry_says_the_account()
    {
        var merged = TaskMerge.Merge(
            [
                Feed("work", "Work", [Task("w1", "wl"), Task("w2", "other")], WorkTasks, new TaskListInfo("other", "  ", false)),
                Feed("home", "Home", [Task("h1", "hl")], new TaskListInfo("hl", "tasks", true)),
                Feed("club", "Club", [Task("c1", "cl")], new TaskListInfo("cl", "Chores", true)),
            ],
            Utc);

        Assert.Equal(["Work", null, "Home", "Chores"], merged.Select(m => m.ListName));

        // One account alone keeps its list's name; a list not known (or blank) says nothing.
        Assert.Equal(["Tasks", null], TaskMerge.Merge([Feed("work", "Work", [Task("w1", "wl"), Task("w9", "gone")], WorkTasks)], Utc).Select(m => m.ListName));
    }

    /// <summary>Every account by default, and one account with one list: "Tasks" behind each task said nothing and took the title's room.</summary>
    [Fact]
    public void S24822_issue_221_the_name_of_the_only_list_read_is_not_said()
    {
        TaskItem[] tasks = [Task("w1", "wl"), Task("w2", "wl")];

        Assert.Equal([null, null], TaskMerge.Merge([Feed("work", "Work", tasks, WorkTasks)], Utc).Select(m => m.ListName));

        // A second list read tells them apart, also while it holds no task.
        Assert.Equal(["Tasks", "Tasks"], TaskMerge.Merge([Feed("work", "Work", tasks, WorkTasks), Feed("home", "Home", [], new TaskListInfo("hl", "Chores", true))], Utc).Select(m => m.ListName));
    }

    private static readonly TaskAccount Work = new("work", HostProviders.Microsoft, "Work", null);
    private static readonly TaskAccount Cloud = new("cloud", HostProviders.CalDav, "Nextcloud", null, ReadOnly: true);
    private static readonly TaskAccount Expired = new("old", HostProviders.Google, "Old", "sign in again");
    private static readonly TaskAccount Home = new("home", HostProviders.Google, "Home", null);

    [Fact]
    public void S18855_an_empty_account_reads_every_account_and_a_named_one_only_itself_while_it_is_there()
    {
        IReadOnlyList<TaskAccount> accounts = [Work, Cloud, Home];

        Assert.Equal(accounts, TaskMerge.Read(accounts, string.Empty));
        Assert.Equal(accounts, TaskMerge.Read(accounts, null));
        Assert.Equal([Home], TaskMerge.Read(accounts, "home"));
        Assert.Empty(TaskMerge.Read(accounts, "gone"));
        Assert.Empty(TaskMerge.Read([], string.Empty));
    }

    [Fact]
    public void S18857_a_typed_task_goes_to_the_add_to_account_else_the_first_that_takes_tasks_else_nowhere()
    {
        Assert.False(TaskMerge.TakesTasks(Cloud));
        Assert.False(TaskMerge.TakesTasks(Expired));
        Assert.True(TaskMerge.TakesTasks(Work));

        Assert.Equal(Work, TaskMerge.AddTarget([Cloud, Expired, Work, Home], string.Empty));
        Assert.Equal(Home, TaskMerge.AddTarget([Cloud, Work, Home], "home"));

        // Gone, read-only or to sign in again: the first that takes tasks.
        Assert.Equal(Work, TaskMerge.AddTarget([Cloud, Work, Home], "gone"));
        Assert.Equal(Work, TaskMerge.AddTarget([Cloud, Work, Home], "cloud"));
        Assert.Equal(Work, TaskMerge.AddTarget([Expired, Work], "old"));
        Assert.Null(TaskMerge.AddTarget([Cloud, Expired], string.Empty));
        Assert.Null(TaskMerge.AddTarget([], "work"));
    }
}
