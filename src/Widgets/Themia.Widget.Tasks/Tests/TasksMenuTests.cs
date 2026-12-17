using Themia.App.Services.Tasks;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Tasks;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Tasks.Tests;

/// <summary>[S-7516] The Tasks widget's options on its page ([S-3719]): where the list comes from, which list, and what the rows keep.</summary>
public sealed class TasksMenuTests
{
    private sealed class Service(IReadOnlyList<TaskAccount> accounts, ILocalTaskLists local, Func<string, Task<IReadOnlyList<TaskListInfo>>> lists) : ITaskSource
    {
        public event Action? AccountsChanged;

        public IReadOnlyList<TaskAccount> Accounts => accounts;

        public ILocalTaskLists Local => local;

        public TaskAccount? Find(string? accountId) => accounts.FirstOrDefault(a => a.Id == accountId);

        public Task<IReadOnlyList<TaskListInfo>> ListsAsync(string accountId, bool fresh = false) => lists(accountId);

        public ITaskFeed Acquire(string accountId, string listId, bool showCompleted) => throw new NotSupportedException();

        public void Release(ITaskFeed feed) => AccountsChanged?.Invoke();

        public void Refresh(ITaskFeed feed, TimeSpan interval, bool force) => throw new NotSupportedException();

        public Task SetCompletedAsync(ITaskFeed feed, TaskItem task, bool completed) => throw new NotSupportedException();

        public Task RenameAsync(ITaskFeed feed, TaskItem task, string title) => throw new NotSupportedException();

        public Task RenameListAsync(string accountId, TaskListInfo list, string name) => throw new NotSupportedException();

        public Task DeleteAsync(ITaskFeed feed, TaskItem task) => throw new NotSupportedException();

        public Task<TaskItem?> CreateAsync(ITaskFeed feed, string title) => throw new NotSupportedException();
    }

    private int _saves;

    private WidgetTextAsk? _asked;

    private SettingsConfirm? _confirm;

    private static readonly IReadOnlyList<TaskAccount> Work = [new("a", HostProviders.Microsoft, "Work", null)];

    private static readonly IReadOnlyList<TaskListInfo> WorkLists = [new("l1", "Tasks", true), new("l2", "Shopping", false)];

    private static Service Accounts(Func<string, Task<IReadOnlyList<TaskListInfo>>>? lists = null)
        => new(Work, new MemoryTaskLists([]), lists ?? (_ => Task.FromResult(WorkLists)));

    private WidgetMenuLines Build(TasksConfig config, ITaskSource? service)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        TasksMenu.Lines(lines, config, service);
        return lines;
    }

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    private static string From => TasksStr.WidgetsC_Tasks_Settings_ShowFrom_Label.Text();

    private static string ListLabel => TasksStr.WidgetsC_Tasks_Settings_List_Label.Text();

    [Fact]
    public void S7516_an_account_list_offers_the_source_the_list_the_row_lines_and_the_filters()
    {
        var lines = Build(new TasksConfig { AccountId = "a" }, Accounts());

        Assert.Equal(
            [
                From, ListLabel, string.Empty, Str.Kit_Rows.Text(), Str.Kit_Density.Text(), string.Empty,
                TasksStr.Todo_ShowCompleted_Label.Text(), TasksStr.WidgetsC_Tasks_Settings_Filter.Text(), TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));

        // [S-19003] The due date is its part, in the Details card at the top.
        Assert.Equal(Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), lines.StyleLines[0].Text);
        Assert.Equal([TasksStr.WidgetsC_Tasks_Settings_ShowDue_Label.Text()], lines.StyleLines[0].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S602_S17330_rows_and_the_density_are_offered_always_never_lines_per_row()
    {
        var plain = Build(new TasksConfig(), Accounts()).Lines.Select(l => l.Text).ToList();
        var today = Build(new TasksConfig { ListId = Themia.Core.Tasks.TaskRules.TodayListId }, Accounts()).Lines.Select(l => l.Text).ToList();

        Assert.Contains(Str.Kit_Rows.Text(), plain);
        Assert.Contains(Str.Kit_Density.Text(), plain);
        Assert.Contains(Str.Kit_Density.Text(), today);
        Assert.DoesNotContain(Str.Kit_Lines.Text(), plain);
        Assert.DoesNotContain(Str.Kit_Lines.Text(), today);
    }

    [Fact]
    public void S7516_important_only_is_offered_for_microsoft_tasks_and_not_for_google_tasks()
    {
        var google = new Service([new("g", HostProviders.Google, "Home", null)], new MemoryTaskLists([]), _ => Task.FromResult(WorkLists));
        string[] Filters(TasksConfig config, ITaskSource service)
            => [.. Line(Build(config, service).Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!.Select(c => c.Text)];

        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig(), Accounts()));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig(), google));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig { AccountId = "g" }, google));
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_DueFilter_Label.Text(), Filters(new TasksConfig(), google));
    }

    [Fact]
    public void S7516_important_only_kept_from_another_account_does_not_filter_tasks_without_importance()
    {
        var config = new TasksConfig { ImportantOnly = true };

        Assert.True(config.Filter(today: false, importance: true).ImportantOnly);
        Assert.False(config.Filter(today: false, importance: false).ImportantOnly);
        Assert.False(config.Filter(today: false, importance: false).Narrows);
        Assert.True(TasksConfig.HasImportance(HostProviders.Microsoft));
        Assert.False(TasksConfig.HasImportance(HostProviders.Google));
    }

    [Fact]
    public void S7517_a_caldav_account_says_its_tasks_are_read_only_and_has_importance()
    {
        var dav = new Service([new("d", HostProviders.CalDav, "Nextcloud", null, ReadOnly: true)], new MemoryTaskLists([]), _ => Task.FromResult(WorkLists));
        var note = TasksStr.WidgetsC_Tasks_Settings_ReadOnlyNote.Format(("account", "Nextcloud"));

        Assert.Contains(note, Build(new TasksConfig(), dav).Lines.Select(l => l.Text));
        Assert.Contains(note, Build(new TasksConfig { AccountId = "d" }, dav).Lines.Select(l => l.Text));
        Assert.DoesNotContain(note, Build(new TasksConfig { Source = TaskSource.Local }, dav).Lines.Select(l => l.Text));
        Assert.DoesNotContain(Build(new TasksConfig(), Accounts()).Lines, l => l.Text.Contains("Nextcloud", StringComparison.Ordinal));
        Assert.True(TasksConfig.HasImportance(HostProviders.CalDav)); // PRIORITY 1 to 4 ([S-619])
    }

    [Fact]
    public void S7516_a_list_on_this_pc_has_no_due_dates_or_importance()
    {
        var lines = Build(new TasksConfig { Source = TaskSource.Local }, Accounts());

        Assert.DoesNotContain(lines.Lines, l => l.Text == TasksStr.WidgetsC_Tasks_Settings_ShowDue_Label.Text());
        Assert.Equal(
            [TasksStr.WidgetsC_Tasks_Settings_TextFilter_Label.Text()],
            Line(lines.Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!.Select(c => c.Text));
    }

    [Fact]
    public void S7516_before_the_service_has_started_it_says_so()
    {
        var lines = Build(new TasksConfig(), service: null);

        Assert.True(lines.Lines[0].Note);
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_NotStarted.Text(), lines.Lines[0].Text);
    }

    [Fact]
    public void S18859_the_source_is_every_account_each_account_and_this_pc_then_manage_accounts()
    {
        var from = Line(Build(new TasksConfig(), Accounts()).Lines, From);
        var source = from.Children!.Where(l => !l.IsSeparator).ToList();

        Assert.Equal(
            [TasksStr.WidgetsC_Tasks_Settings_EveryAccount.Text(), "Work", TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text(), Str.WidgetsA_Office_ManageAccounts.Text()],
            source.Select(l => l.Text));
        Assert.True(source[0].Checked);
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_EveryAccount.Text(), from.Value);
    }

    [Fact]
    public void S7516_another_account_starts_from_its_default_list_and_order()
    {
        var config = new TasksConfig { ListId = "l2", ListName = "Shopping", TaskOrder = ["t1"] };
        Line(Line(Build(config, Accounts()).Lines, From).Children!, "Work").Action!();

        Assert.Equal("a", config.AccountId);
        Assert.Empty(config.ListId);
        Assert.Empty(config.TaskOrder);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S7516_a_signed_out_account_stays_listed_by_its_id()
    {
        var source = Line(Build(new TasksConfig { AccountId = "gone" }, Accounts()).Lines, From);

        Assert.True(Line(source.Children!, "gone").Checked);
        Assert.Equal("gone", source.Value);
    }

    [Fact]
    public void S7516_this_pc_takes_a_list_kept_here_making_one_when_there_is_none()
    {
        var service = Accounts();
        var config = new TasksConfig();
        Line(Line(Build(config, service).Lines, From).Children!, TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text()).Action!();

        Assert.Equal(TaskSource.Local, config.Source);
        Assert.Equal(service.Local.Lists.Single().Id, config.LocalListId);
    }

    [Fact]
    public void S7516_the_account_lists_are_the_default_today_and_each_list()
    {
        var list = Line(Build(new TasksConfig { AccountId = "a" }, Accounts()).Lines, ListLabel);

        Assert.Equal(
            [
                TasksStr.WidgetsC_Tasks_Settings_List_DefaultNamed.Format(("name", "Tasks")),
                TasksStr.WidgetsC_Tasks_Settings_List_Today.Text(),
                "Tasks",
                "Shopping",
            ],
            list.Children!.Select(c => c.Text));
        Assert.True(list.Children![0].Checked);
    }

    [Fact]
    public void S7516_picking_a_list_keeps_its_name_and_starts_its_order_afresh()
    {
        var config = new TasksConfig { AccountId = "a", TaskOrder = ["t1"] };
        Line(Line(Build(config, Accounts()).Lines, ListLabel).Children!, "Shopping").Action!();

        Assert.Equal("l2", config.ListId);
        Assert.Equal("Shopping", config.ListName);
        Assert.Empty(config.TaskOrder);
    }

    [Fact]
    public void S7516_lists_that_could_not_be_read_say_why()
    {
        var service = Accounts(_ => Task.FromException<IReadOnlyList<TaskListInfo>>(new AccountException(AccountError.SignInRequired, "expired")));
        var note = Assert.Single(Line(Build(new TasksConfig { AccountId = "a" }, service).Lines, ListLabel).Children!);

        Assert.True(note.Note);
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_List_SignInAgain.Text(), note.Text);
    }

    [Fact]
    public void S7516_lists_on_this_pc_are_picked_added_renamed_and_deleted_after_asking()
    {
        var pool = new MemoryTaskLists([new("p1", "Home", []), new("p2", "Errands", [])]);
        var service = new Service(Work, pool, _ => Task.FromResult(WorkLists));
        var config = new TasksConfig { Source = TaskSource.Local, LocalListId = "p1" };

        var lists = Line(Build(config, service).Lines, ListLabel).Children!;
        Line(lists, "Errands").Action!();
        Assert.Equal("p2", config.LocalListId);

        _asked = Typed.Ask(Line(Line(Build(config, service).Lines, ListLabel).Children!, TasksStr.WidgetsC_Tasks_RenameListEllipsis.Text()));
        _asked!.Done(" Shop ");
        Assert.Equal("Shop", pool.Find("p2")!.Name);

        _confirm = (Line(Line(Build(config, service).Lines, ListLabel).Children!, TasksStr.WidgetsC_Tasks_Settings_DeleteList.Text() + "…")).Confirm;
        Assert.NotNull(pool.Find("p2"));
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_DeleteListConfirm.Text(), _confirm!.Question);
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_DeleteListEmpty.Format(("name", "Shop")), _confirm.Detail);
        _confirm.Done();
        Assert.Null(pool.Find("p2"));
        Assert.Empty(config.LocalListId);

        Line(Line(Build(config, service).Lines, ListLabel).Children!, TasksStr.WidgetsC_Tasks_Settings_AddList.Text()).Action!();
        Assert.Equal(2, pool.Lists.Count);
        Assert.Equal(pool.Lists[^1].Id, config.LocalListId);
    }

    [Fact]
    public void S7516_the_words_filter_refuses_more_than_it_holds_and_an_empty_box_clears_it()
    {
        var config = new TasksConfig { TextFilter = "milk" };
        var filters = Line(Build(config, Accounts()).Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!;
        _asked = Typed.Ask(Line(filters, TasksStr.WidgetsC_Tasks_Settings_TextFilter_Label.Text()));

        Assert.NotNull(_asked!.Refuse(new string('x', TasksConfig.TextFilterMax + 1)));
        Assert.Null(_asked.Refuse("bread"));
        Assert.True(_asked.AllowEmpty);

        _asked.Done(string.Empty);
        Assert.Empty(config.TextFilter);
        Assert.Equal(1, _saves);
    }

    private static readonly IReadOnlyList<TaskAccount> Three =
    [
        new("a", HostProviders.Microsoft, "Work", null),
        new("d", HostProviders.CalDav, "Nextcloud", null, ReadOnly: true),
        new("g", HostProviders.Google, "Home", null),
    ];

    private static Service Several(IReadOnlyList<TaskAccount>? accounts = null) => new(accounts ?? Three, new MemoryTaskLists([]), _ => Task.FromResult(WorkLists));

    private static string AddToLabel => TasksStr.WidgetsC_Tasks_Settings_AddTo_Label.Text();

    [Fact]
    public void S18859_over_every_account_the_list_is_each_default_list_or_today_only()
    {
        var list = Line(Build(new TasksConfig(), Several()).Lines, ListLabel);

        Assert.Equal([TasksStr.WidgetsC_Tasks_Settings_List_Default.Text(), TasksStr.WidgetsC_Tasks_Settings_List_Today.Text()], list.Children!.Select(c => c.Text));
        Assert.True(list.Children![0].Checked);

        var config = new TasksConfig();
        Line(Line(Build(config, Several()).Lines, ListLabel).Children!, TasksStr.WidgetsC_Tasks_Settings_List_Today.Text()).Action!();
        Assert.Equal(Themia.Core.Tasks.TaskRules.TodayListId, config.ListId);
        Assert.True(Line(Build(config, Several()).Lines, ListLabel).Children![1].Checked);
    }

    [Fact]
    public void S18859_add_to_offers_the_accounts_that_take_tasks_the_first_by_default()
    {
        var config = new TasksConfig();
        var addTo = Line(Build(config, Several()).Lines, AddToLabel);

        // The read-only account is not offered; the first that takes tasks is dotted.
        Assert.Equal(["Work", "Home"], addTo.Children!.Select(c => c.Text));
        Assert.True(addTo.Children![0].Checked);
        Assert.Equal("Work", addTo.Value);

        Line(addTo.Children!, "Home").Action!();
        Assert.Equal("g", config.AddToAccountId);
        Assert.Equal(1, _saves);
        Assert.Equal("Home", Line(Build(config, Several()).Lines, AddToLabel).Value);

        // A chosen account that has gone: the first again.
        Assert.Equal("Work", Line(Build(config, Several([Three[0], Three[1], new("h", HostProviders.Google, "Club", null)])).Lines, AddToLabel).Value);
    }

    [Fact]
    public void S18859_add_to_shows_only_over_every_account_with_two_that_take_tasks_and_new_on_top_never_there()
    {
        string[] Texts(TasksConfig config, ITaskSource service) => [.. Build(config, service).Lines.Select(l => l.Text)];

        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig { AccountId = "a" }, Several()));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig { Source = TaskSource.Local }, Several()));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig(), Several([Three[0], Three[1]])));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig(), Accounts()));

        // [S-18855] Sorted by due date: no hand order, so no New tasks at the top.
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(), Texts(new TasksConfig(), Several()));
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(), Texts(new TasksConfig { AccountId = "a" }, Several()));
    }

    [Fact]
    public void S18859_every_account_says_each_read_only_account_and_offers_important_only_when_one_has_importance()
    {
        var texts = Build(new TasksConfig(), Several()).Lines.Select(l => l.Text).ToList();
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ReadOnlyNote.Format(("account", "Nextcloud")), texts);

        string[] Filters(ITaskSource service) => [.. Line(Build(new TasksConfig(), service).Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!.Select(c => c.Text)];
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(Several()));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(Several([Three[2]])));
    }
}
