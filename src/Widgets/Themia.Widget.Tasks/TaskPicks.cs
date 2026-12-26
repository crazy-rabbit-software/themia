using Themia.App.Services.Tasks;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Tasks;

/// <summary>[S-24563] An account in the title bar's picker: its lists as they are held, or the sentence that stands in their place.</summary>
/// <param name="Lists">Its lists; null while they are read, or where they cannot be.</param>
/// <param name="Said">Why there are none yet ("Loading lists…", "Sign in again to see the lists").</param>
public sealed record TaskPickAccount(string Id, string Label, IReadOnlyList<TaskListInfo>? Lists, string? Said = null);

/// <summary>
/// [S-24563] The task lists the title bar's picker offers ([S-24560]) and what a pick writes: the very settings the widget's
/// page writes ([S-20030]), so there is one choice, set in two places. The page may switch several lists on; a pick here
/// shows that one alone, and the menu checks every list that is shown.
/// </summary>
public static class TaskPicks
{
    /// <summary>
    /// The menu: All accounts where there are several, each account's Today and lists under its name, the lists on this PC, and
    /// New list last, which is made on this PC.
    /// </summary>
    /// <param name="writable">Whether a list can be made on this PC now.</param>
    /// <param name="shows">Told after a pick has written <paramref name="config"/>.</param>
    /// <param name="make">Makes the list on this PC and gives its id.</param>
    public static IReadOnlyList<HeadChoice> Lines(TasksConfig config, IReadOnlyList<TaskPickAccount> accounts, IReadOnlyList<LocalTaskList> local, bool writable, Action shows, Func<string> make)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(shows);
        ArgumentNullException.ThrowIfNull(make);

        HeadChoice Pick(string text, bool shown, string? group, Action write) => new(HeadChoiceKind.Choice, text, shown, Run: () =>
        {
            write();
            shows();
        }, Group: group);

        var lines = new List<HeadChoice>();
        var every = accounts.Count > 1 && Every(config);
        if (accounts.Count > 1)
        {
            lines.Add(Pick(Str.AccountsBlock_All.Text(), every, null, () => ShowEvery(config)));
        }

        // Whose the lists are is said only where they could be another's.
        var several = accounts.Count > 1 || (accounts.Count > 0 && (local.Count > 0 || writable));
        foreach (var account in accounts)
        {
            Group(lines, several ? account.Label : null);
            if (account.Lists is not { } lists)
            {
                lines.Add(new HeadChoice(HeadChoiceKind.Note, account.Said ?? string.Empty, Group: account.Label));
                continue;
            }

            var read = config.Source != TaskSource.Local && config.Choice.Shows(account.Id) && !every;
            var chosen = config.ListsOf(account.Id);
            lines.Add(Pick(TasksStr.Todo_TodayList.Text(), read && Shown(chosen, TaskRules.TodayListId, lists), account.Label, () => Show(config, account.Id, TaskRules.TodayListId, string.Empty)));
            lines.AddRange(lists.Select(l => Pick(Named(l.Name), read && Shown(chosen, l.Id, lists), account.Label, () => Show(config, account.Id, l.Id, l.Name))));
        }

        if (local.Count > 0 || writable)
        {
            var here = TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text();
            Group(lines, several ? here : null);
            var shown = config.LocalShown(local);
            lines.AddRange(local.Select(l => Pick(Named(l.Name), shown.Contains(l), here, () => ShowLocal(config, l.Id))));
            if (writable)
            {
                if (!several && local.Count > 0)
                {
                    lines.Add(HeadChoice.Divider);
                }

                lines.Add(new HeadChoice(HeadChoiceKind.Make, LocalTaskLists.NewListName, Run: () =>
                {
                    ShowLocal(config, make());
                    shows();
                }));
            }
        }

        return lines;
    }

    /// <summary>Whether the account's list is what the widget asks for: those named (one that has gone checks nothing, the widget says so), or its default.</summary>
    private static bool Shown(IReadOnlyList<string> chosen, string id, IReadOnlyList<TaskListInfo> lists)
        => chosen.Count > 0 ? chosen.Contains(id) : TaskSources.Shows(chosen, id, lists);

    /// <summary>[S-24563] One list of an account, or its Today: that account alone, that list alone.</summary>
    public static void Show(TasksConfig config, string accountId, string listId, string name)
    {
        ArgumentNullException.ThrowIfNull(config);
        (config.Source, config.AccountIds) = (TaskSource.Account, [accountId]);
        config.SetLists(accountId, [listId]);
        config.ShowsAnother(TaskRules.IsToday(listId) ? string.Empty : name);
    }

    /// <summary>[S-24563] One list on this PC, and no account.</summary>
    public static void ShowLocal(TasksConfig config, string listId)
    {
        ArgumentNullException.ThrowIfNull(config);
        (config.Source, config.LocalListIds) = (TaskSource.Local, [listId]);
        config.ShowsAnother();
    }

    /// <summary>[S-24563] Every account, each one's default list, as a new widget shows them; this PC's lists stay beside them where they were.</summary>
    public static void ShowEvery(TasksConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.Source = config.Source == TaskSource.Both ? TaskSource.Both : TaskSource.Account;
        (config.AccountIds, config.Lists) = ([], []);
        config.ShowsAnother();
    }

    /// <summary>Whether it shows every account's default list: another list named makes it a choice of its own, checked list by list.</summary>
    private static bool Every(TasksConfig config) => config.Source != TaskSource.Local && config.AccountIds.Count == 0 && config.Lists.Count == 0;

    private static void Group(List<HeadChoice> lines, string? heading)
    {
        if (lines.Count > 0)
        {
            lines.Add(HeadChoice.Divider);
        }

        if (heading is not null)
        {
            lines.Add(new HeadChoice(HeadChoiceKind.Heading, heading, Group: heading));
        }
    }

    private static string Named(string name) => string.IsNullOrWhiteSpace(name) ? TasksStr.WidgetsC_Tasks_UntitledList.Text() : name;
}
