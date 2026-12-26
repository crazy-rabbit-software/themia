using System.Runtime.CompilerServices;
using Themia.App.Services.Tasks;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Parts;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.Parts;

namespace Themia.Widget.Tasks;

/// <summary>
/// [S-7516] The Tasks widget's options, all on its page ([S-3719]): first the Accounts block every account widget has
/// ([S-20030]), with each account's lists under it ([S-20040]) and This PC as its last source ([S-20041]), whose lists are
/// made, renamed and deleted here, the only place they exist; where a typed task goes ([S-18857]) under it; then, after a
/// divider, which tasks the list keeps ([S-611]). On the Layout tab the density and what each task shows ([S-20044]). It has no
/// settings page.
/// </summary>
internal static class TasksMenu
{
    private const string Scope = "tasks-menu";

    /// <summary>[S-3746] Each task service's account lists as the menus last read them, by account.</summary>
    private static readonly ConditionalWeakTable<ITaskSource, MenuLoads<TaskListing>> Listings = new();

    /// <summary>[S-592] An account's lists as last read, or why they could not be.</summary>
    internal sealed record TaskListing(IReadOnlyList<TaskListInfo>? Lists, string? Problem)
    {
        public static bool Same(TaskListing a, TaskListing b)
            => a.Problem == b.Problem && (a.Lists ?? []).SequenceEqual(b.Lists ?? []);
    }

    /// <param name="service">The host's task service (<see cref="SettingsHost.Tasks"/>), null before it has started.</param>
    public static void Lines(WidgetMenuLines menu, TasksConfig config, ITaskSource? service)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        if (service is null)
        {
            menu.Lines.Add(WidgetMenuLines.Note(TasksStr.WidgetsC_Tasks_Settings_NotStarted.Text()));
        }
        else
        {
            menu.Lines.Add(Accounts(menu, config, service));
            if (AddTo(menu, config, service) is { } addTo)
            {
                menu.Lines.Add(addTo);
            }
        }

        // [S-20044] The Layout tab: every list's lines (root [S-19927]), then its part ([S-19003]), the due date: an account's
        // tasks only ([S-6074]).
        ListLayoutLines.Add(menu, config);
        PartLines.Add<TasksPart, TasksParts>(menu, config);

        // [S-7516] Which tasks the list keeps, and where a new one lands.
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.Add(menu.Toggle(Glyphs.Task, TasksStr.Todo_ShowCompleted_Label.Text(), config.ShowCompleted, on => config.ShowCompleted = on));
        menu.Lines.Add(WidgetMenuLines.Submenu(Glyphs.Search, TasksStr.WidgetsC_Tasks_Settings_Filter.Text(), Filters(menu, config, Importance(config, service))));

        // [S-610] Where a new task lands; the stored order ([S-598]) is kept either way. [S-18855] Merged rows are sorted by
        // due date: no order, so nowhere to land. [S-20399] Nor in a read-only list the widget keeps no order of.
        if (!config.Merges(service?.Local.Lists ?? []) && !AsGiven(config, service))
        {
            menu.Lines.Add(menu.Toggle(Glyphs.Sort, TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(), config.NewOnTop, on => config.NewOnTop = on));
        }
    }

    /// <summary>
    /// [S-20399] The one list shown is read-only and stands as its account gives it: nothing is added here, and only a list
    /// with an order of the widget's own (dragged, [S-598]) places the tasks that order has not seen.
    /// </summary>
    private static bool AsGiven(TasksConfig config, ITaskSource? service)
        => config is { OneList: { } one, TaskOrder.Count: 0 } && service?.Find(one.AccountId) is { ReadOnly: true };

    /// <summary>[S-7516] Whether an account the widget reads has importance (before the service has started, assumed so).</summary>
    private static bool Importance(TasksConfig config, ITaskSource? service)
    {
        if (service is null || config.Source == TaskSource.Local)
        {
            return true;
        }

        var read = service.Accounts.Where(a => config.Choice.Shows(a.Id)).ToList();
        return read.Count == 0 ? TasksConfig.HasImportance(null) : read.Any(a => TasksConfig.HasImportance(a.Provider));
    }

    /// <summary>
    /// [S-18857] [S-20036] Add to: over several sources, where a typed task goes. Offered only while at least two could take
    /// one; the first is dotted while none is chosen, or the chosen one has gone or stopped taking them.
    /// </summary>
    private static SettingsLine? AddTo(WidgetMenuLines menu, TasksConfig config, ITaskSource service)
    {
        var targets = AddTargets(service.Accounts.Where(a => config.Choice.Shows(a.Id)), config.LocalShown(service.Local.Lists));
        return TaskMerge.AddTarget(targets, config.AddToAccountId) is { } target
            ? AccountMenuLines.WriteTarget(menu, TasksStr.WidgetsC_Tasks_Settings_AddTo_Label.Text(), [.. targets.Select(a => (a.Id, a.Label))], target.Id, id => config.AddToAccountId = id)
            : null;
    }

    /// <summary>[S-18857] Where a typed task can go: the accounts shown that take tasks, then this PC while a list of it is shown.</summary>
    internal static List<TaskAccount> AddTargets(IEnumerable<TaskAccount> accounts, IReadOnlyList<LocalTaskList> local)
        => [.. accounts.Where(TaskMerge.TakesTasks), .. local.Count > 0 ? [new TaskAccount(TaskSources.ThisPc, default, TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text(), null)] : (TaskAccount[])[]];

    /// <summary>[S-20030] The Accounts block: the accounts with tasks, each one's lists under it, and this PC.</summary>
    private static SettingsLine Accounts(WidgetMenuLines menu, TasksConfig config, ITaskSource service)
        => AccountMenuLines.Block(menu, new AccountBlock(
            HostFeatures.Tasks,
            [.. service.Accounts.Select(a => new AccountPick(a.Id, a.Label, a.Provider, a.Problem))],
            config.Choice,
            choice =>
            {
                config.Choice = choice;

                // [S-604] This PC always has a list to show: the first is made as it is turned on.
                if (choice.Own && service.Local.Lists.Count == 0)
                {
                    service.Local.Ensure(null, TasksStr.Todo_LocalLists_DefaultName.Text());
                }
            })
        {
            Under = pick => AccountLists(menu, config, service, service.Find(pick.Id)!),
            Own = new(TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text(), LocalLists(menu, config, service.Local)),
        });

    /// <summary>
    /// [S-592] [S-596] [S-20040] What stands under an account: its Lists, a switch each after Today (every list's tasks due
    /// today or late), read through the service's cache ([S-3746]); [S-621] and why a read-only account's tasks have no
    /// check, rename, delete or add row.
    /// </summary>
    private static IReadOnlyList<SettingsLine> AccountLists(WidgetMenuLines menu, TasksConfig config, ITaskSource service, TaskAccount account)
    {
        var lines = new List<SettingsLine>();
        var loads = Listings.GetValue(service, _ => new MenuLoads<TaskListing>(TaskListing.Same));
        var listing = loads.Read(account.Id, menu, () => ListAsync(service, account.Id));
        if (listing.Value is { Lists: { } lists })
        {
            var chosen = config.ListsOf(account.Id);
            SettingsToggle Switch(string id, string name)
            {
                var next = TaskSources.Flip(chosen, id, lists);
                return menu.Toggle(null, name, TaskSources.Shows(chosen, id, lists), _ =>
                {
                    config.SetLists(account.Id, next);
                    config.ShowsAnother(next is [var only] ? lists.FirstOrDefault(l => l.Id == only)?.Name ?? string.Empty : string.Empty);
                }) with { Key = id, Disabled = next.SequenceEqual(chosen), Why = Str.SettingsPages_Why_OneStays.Text() };
            }

            var fallback = TaskRules.DefaultList(lists)?.Id;
            var today = TaskSources.Shows(chosen, TaskRules.TodayListId, lists);
            var shown = lists.Where(l => TaskSources.Shows(chosen, l.Id, lists)).Select(l => Display(l.Name)).ToList();
            lines.Add(WidgetMenuLines.Submenu(null, TasksStr.WidgetsC_Tasks_Settings_Lists.Text(),
                [
                    Switch(TaskRules.TodayListId, TasksStr.Todo_TodayList.Text()) with { Value = TasksStr.WidgetsC_Tasks_Settings_List_TodayCaption.Text() },
                    SettingsLine.Separator,
                    .. lists.Select(l => l.Id == fallback ? Switch(l.Id, Display(l.Name)) with { Value = TasksStr.WidgetsC_Tasks_Settings_List_Default.Text() } : Switch(l.Id, Display(l.Name))),
                ],
                value: today ? TasksStr.Todo_TodayList.Text() : AccountMenuLines.Part(shown, lists.Count)));
        }
        else
        {
            lines.Add(WidgetMenuLines.Note(listing.Value?.Problem ?? (listing.Failed ? TasksStr.WidgetsC_Tasks_Settings_List_Failed : TasksStr.Todo_LoadingLists).Text()) with { Busy = listing.Value is null && !listing.Failed });
        }

        if (account.ReadOnly)
        {
            lines.Add(WidgetMenuLines.Note(TasksStr.WidgetsC_Tasks_Settings_ReadOnlyNote.Format(("account", account.Label))));
        }

        return lines;
    }

    /// <summary>[S-592] An account's lists through the service's cache, or why they could not be read.</summary>
    private static async Task<TaskListing> ListAsync(ITaskSource service, string accountId)
    {
        try
        {
            return new TaskListing(await service.ListsAsync(accountId).ConfigureAwait(true), null);
        }
        catch (AccountException ex)
        {
            Log.Warn(Scope, $"could not read the lists of {accountId}", ex);
            return new TaskListing(null, (ex.Error == AccountError.SignInRequired ? TasksStr.WidgetsC_Tasks_Settings_List_SignInAgain : TasksStr.WidgetsC_Tasks_Settings_List_Failed).Text());
        }
    }

    /// <summary>
    /// [S-604] [S-20041] What stands under This PC: its Lists, a switch each (its task count under its name) and Add a list;
    /// then Edit lists, each one renamed, or deleted after asking. A pool every Tasks widget shares, so a rename retitles
    /// each widget showing it.
    /// </summary>
    private static IReadOnlyList<SettingsLine> LocalLists(WidgetMenuLines menu, TasksConfig config, ILocalTaskLists pool)
    {
        List<string> all = [.. pool.Lists.Select(l => l.Id)];
        var shown = config.LocalShown(pool.Lists);
        var chosen = AccountChoice.Of(config.LocalListIds);
        var lists = new List<SettingsLine>();
        foreach (var list in pool.Lists)
        {
            // Every one switched on is every list, those added later too; so is none.
            var next = chosen.Flip(list.Id, all, []);
            next = next.Ids.Count == all.Count ? AccountChoice.Of([]) : next;
            lists.Add(menu.Toggle(null, Display(list.Name), chosen.Shows(list.Id), _ =>
            {
                config.LocalListIds = [.. next.Ids];
                config.ShowsAnother();
            }) with
            {
                Key = list.Id,
                Value = TasksStr.WidgetsC_Tasks_Settings_TaskCount.Plural(list.Tasks.Count),
                Disabled = next.Same(chosen),
                Why = Str.SettingsPages_Why_OneStays.Text(),
            });
        }

        if (pool.Lists.Count == 0)
        {
            lists.Add(WidgetMenuLines.Note(TasksStr.WidgetsC_Tasks_Settings_NoLocalLists.Text()));
        }

        lists.Add(SettingsLine.Separator);
        lists.Add(menu.Command(null, TasksStr.WidgetsC_Tasks_Settings_AddList.Text(), () =>
        {
            var made = pool.Create(LocalTaskLists.NewListName);
            if (config.LocalListIds.Count > 0)
            {
                config.LocalListIds = [.. shown.Select(l => l.Id), made];
            }
        }, disabled: !pool.Writable) with { Why = pool.Problem });

        var lines = new List<SettingsLine>();
        if (pool.Problem is { } problem)
        {
            lines.Add(WidgetMenuLines.Note(problem));
        }

        lines.Add(WidgetMenuLines.Submenu(null, TasksStr.WidgetsC_Tasks_Settings_Lists.Text(), lists,
            value: shown.Count == 0 ? null : AccountMenuLines.Part([.. shown.Select(l => Display(l.Name))], all.Count)));
        if (pool.Lists.Count > 0)
        {
            lines.Add(WidgetMenuLines.Submenu(null, TasksStr.WidgetsC_Tasks_Settings_EditLists.Text(), [.. pool.Lists.SelectMany((list, i) => Edits(menu, config, pool, list, first: i == 0))]));
        }

        return lines;
    }

    /// <summary>[S-604] One list on this PC by its name: Rename…, and Delete after asking, empty or not (it takes every task in it).</summary>
    private static IEnumerable<SettingsLine> Edits(WidgetMenuLines menu, TasksConfig config, ILocalTaskLists pool, LocalTaskList list, bool first)
    {
        var name = Display(list.Name);
        if (!first)
        {
            yield return SettingsLine.Separator;
        }

        yield return new SettingsHeading("name/" + list.Id, name);
        yield return WidgetMenuLines.Ask(null, TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text(), new WidgetTextAsk(
            TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text().TrimEnd('…'),
            TasksStr.Todo_LocalLists_NamePlaceholder.Text(),
            Str.Common_Rename.Text(),
            _ => null,
            typed =>
            {
                // The pool saves itself; the lines are built again to say the new name.
                pool.Rename(list.Id, typed.Trim());
                menu.Outdate();
            },
            Initial: list.Name,
            AllowEmpty: true), disabled: !pool.Writable) with { Key = "rename/" + list.Id, Why = pool.Problem };

        var detail = list.Tasks.Count == 0
            ? TasksStr.WidgetsC_Tasks_Settings_DeleteListEmpty.Format(("name", name))
            : TasksStr.WidgetsC_Tasks_Settings_DeleteListWithTasks.Plural(list.Tasks.Count, ("name", name));
        yield return menu.Confirm(null, TasksStr.WidgetsC_Tasks_Settings_DeleteList.Text() + "…", TasksStr.WidgetsC_Tasks_Settings_DeleteListConfirm.Text(), Str.Common_Delete.Text(), () =>
        {
            pool.Delete(list.Id);

            // The only one named stays named: the widget says "pick or start a list" rather than being handed another's tasks.
            if (config.LocalListIds.Count > 1)
            {
                config.LocalListIds = [.. config.LocalListIds.Where(id => id != list.Id)];
            }
        }, disabled: !pool.Writable, detail: detail) with { Key = "delete/" + list.Id, Why = pool.Problem };
    }

    /// <summary>
    /// [S-611] Filters: the due and importance filters (an account's tasks only, [S-6074]; importance
    /// only where the account has it, [S-7516]), and the words the titles must hold, asked for as
    /// text (at most <see cref="TasksConfig.TextFilterMax"/> characters; an empty box clears it).
    /// </summary>
    private static List<SettingsLine> Filters(WidgetMenuLines menu, TasksConfig config, bool importance)
    {
        var lines = new List<SettingsLine>();
        if (config.Offers(TasksSetting.DueFilter))
        {
            lines.Add(menu.Choice(null, TasksStr.WidgetsC_Tasks_Settings_DueFilter_Label.Text(),
                [
                    (TaskDueFilter.Any, TasksStr.WidgetsC_Tasks_Settings_DueFilter_Any.Text()),
                    (TaskDueFilter.Overdue, TasksStr.WidgetsC_Tasks_Settings_DueFilter_Late.Text()),
                    (TaskDueFilter.Today, Str.Common_Today.Text()),
                    (TaskDueFilter.ThisWeek, TasksStr.WidgetsC_Tasks_Settings_DueFilter_ThisWeek.Text()),
                    (TaskDueFilter.NoDate, TasksStr.WidgetsC_Tasks_Settings_DueFilter_NoDate.Text()),
                ],
                config.DueFilter, value => config.DueFilter = value));
        }

        if (config.Offers(TasksSetting.ImportantOnly) && importance)
        {
            lines.Add(menu.Toggle(null, TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), config.ImportantOnly, on => config.ImportantOnly = on));
        }

        // [S-2332] Typed in place in its box.
        lines.Add(menu.Text(null, TasksStr.WidgetsC_Tasks_Settings_TextFilter_Label.Text(), config.TextFilter,
            typed => config.TextFilter = typed.Trim(), TasksStr.WidgetsC_Tasks_Settings_TextFilter_Placeholder.Text(), TextRefusal));
        return lines;
    }

    /// <summary>[S-611] Why typed words cannot be the filter (more than the filter holds), or null.</summary>
    internal static string? TextRefusal(string typed)
        => typed.Trim().Length > TasksConfig.TextFilterMax
            ? TasksStr.WidgetsC_Tasks_Menu_TextFilterLong.Format(("max", LocaleFormat.Integer(TasksConfig.TextFilterMax)))
            : null;

    private static string Display(string name) => string.IsNullOrWhiteSpace(name) ? TasksStr.WidgetsC_Tasks_UntitledList.Text() : name;
}
