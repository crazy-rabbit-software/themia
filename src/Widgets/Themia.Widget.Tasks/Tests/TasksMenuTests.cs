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

    private static string From => Str.WidgetUi_AccountsLabel.Text();

    private static string ListsLabel => TasksStr.WidgetsC_Tasks_Settings_Lists.Text();

    private static string ThisPc => TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text();

    private static string Today => TasksStr.Todo_TodayList.Text();

    /// <summary>The Accounts block's lines.</summary>
    private IReadOnlyList<SettingsLine> Block(TasksConfig config, ITaskSource service) => Line(Build(config, service).Lines, From).Children!;

    /// <summary>The Lists under the one source shown.</summary>
    private SettingsLine Lists(TasksConfig config, ITaskSource service) => Line(Block(config, service), ListsLabel);

    [Fact]
    public void S7516_an_account_list_offers_the_accounts_first_and_the_filters_then_the_layout_tab_the_density_and_the_due_date()
    {
        var lines = Build(new TasksConfig { AccountIds = ["a"] }, Accounts());

        Assert.Equal(
            [
                From, string.Empty,
                TasksStr.Todo_ShowCompleted_Label.Text(), TasksStr.WidgetsC_Tasks_Settings_Filter.Text(), TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));

        // [S-20044] [S-19003] The Layout tab: the density, then the due date, its part, in the Details card.
        Assert.Equal([Str.Kit_Density.Text(), Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details)], lines.StyleLines.Select(l => l.Text));
        Assert.Equal([TasksStr.WidgetsC_Tasks_Settings_ShowDue_Label.Text()], lines.StyleLines[1].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S602_S20044_the_density_is_offered_always_never_rows_or_lines_per_row()
    {
        string[] Texts(TasksConfig config) => Build(config, Accounts()) is var page ? [.. page.Lines.Concat(page.StyleLines).Select(l => l.Text)] : [];
        var plain = Texts(new TasksConfig());
        var today = Texts(new TasksConfig { AccountIds = ["a"], Lists = new() { ["a"] = [Themia.Core.Tasks.TaskRules.TodayListId] } });

        Assert.DoesNotContain(Str.Kit_Rows.Text(), plain);
        Assert.DoesNotContain(Str.Kit_Rows.Text(), today);
        Assert.Contains(Str.Kit_Density.Text(), plain);
        Assert.Contains(Str.Kit_Density.Text(), today);
        Assert.DoesNotContain(Str.Kit_Lines.Text(), plain);
        Assert.DoesNotContain(Str.Kit_Lines.Text(), today);
    }

    [Fact]
    public void S22083_the_item_size_is_compact_or_dense_and_not_asked_of_this_pcs_list()
    {
        var line = Assert.Single(Build(new TasksConfig { AccountIds = ["a"] }, Accounts()).StyleLines, l => l.Text == Str.Kit_Density.Text());
        Assert.Equal(2, line.Children!.Count);
        Assert.DoesNotContain(Build(new TasksConfig { Source = Themia.Core.Tasks.TaskSource.Local }, Accounts()).StyleLines, l => l.Text == Str.Kit_Density.Text());
    }

    [Fact]
    public void S7516_important_only_is_offered_for_microsoft_tasks_and_not_for_google_tasks()
    {
        var google = new Service([new("g", HostProviders.Google, "Home", null)], new MemoryTaskLists([]), _ => Task.FromResult(WorkLists));
        string[] Filters(TasksConfig config, ITaskSource service)
            => [.. Line(Build(config, service).Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!.Select(c => c.Text)];

        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig(), Accounts()));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig(), google));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(new TasksConfig { AccountIds = ["g"] }, google));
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

        Assert.Contains(note, Block(new TasksConfig(), dav).Select(l => l.Text));
        Assert.Contains(note, Block(new TasksConfig { AccountIds = ["d"] }, dav).Select(l => l.Text));
        Assert.DoesNotContain(note, Block(new TasksConfig { Source = TaskSource.Local }, dav).Select(l => l.Text));
        Assert.DoesNotContain(Block(new TasksConfig(), Accounts()), l => l.Text.Contains("Nextcloud", StringComparison.Ordinal));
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
    public void S18859_the_accounts_are_all_of_them_each_one_with_its_lists_then_this_pc_and_manage_accounts()
    {
        var from = Line(Build(new TasksConfig(), Accounts()).Lines, From);

        Assert.Equal(
            [Str.AccountsBlock_All.Text(), "Work", ListsLabel, ThisPc, Str.WidgetsA_Office_ManageAccounts.Text()],
            from.Children!.Where(l => !l.IsSeparator).Select(l => l.Text));
        Assert.Equal(Str.AccountsBlock_All.Text(), from.Value);
        Assert.False(Line(from.Children!, ThisPc).Checked);
    }

    [Fact]
    public void S20041_this_pc_joins_the_accounts_making_a_list_when_there_is_none_and_stays_alone()
    {
        var service = Accounts();
        var config = new TasksConfig { TaskOrder = ["t1"] };
        Line(Block(config, service), ThisPc).Action!();

        Assert.Equal(TaskSource.Both, config.Source);
        Assert.Single(service.Local.Lists);
        Assert.Empty(config.LocalListIds);
        Assert.Empty(config.TaskOrder);
        Assert.Equal(1, _saves);

        Line(Block(config, service), Str.AccountsBlock_All.Text()).Action!();
        Assert.Equal(TaskSource.Local, config.Source);
    }

    [Fact]
    public void S20040_an_accounts_lists_are_today_and_a_switch_each_the_default_shown_and_not_to_be_flipped_off()
    {
        var lists = Lists(new TasksConfig { AccountIds = ["a"] }, Accounts());

        Assert.Equal([Today, "Tasks", "Shopping"], lists.Children!.Where(l => !l.IsSeparator).Select(c => c.Text));
        Assert.True(Line(lists.Children!, "Tasks").Checked);
        Assert.True(Line(lists.Children!, "Tasks").Disabled);
        Assert.Equal("Tasks", lists.Value);
    }

    [Fact]
    public void S20040_lists_are_flipped_today_stands_alone_and_the_default_alone_is_stored_as_none()
    {
        var config = new TasksConfig { AccountIds = ["a"], TaskOrder = ["t1"] };
        void Flip(string name) => Line(Lists(config, Accounts()).Children!, name).Action!();

        Flip("Shopping");
        Assert.Equal(["l1", "l2"], config.ListsOf("a"));
        Assert.Equal("2 of 2", Lists(config, Accounts()).Value);
        Assert.Empty(config.TaskOrder);

        Flip("Tasks");
        Assert.Equal(["l2"], config.ListsOf("a"));
        Assert.Equal("Shopping", config.ListName);

        Flip(Today);
        Assert.Equal([Themia.Core.Tasks.TaskRules.TodayListId], config.ListsOf("a"));
        Assert.Equal(Today, Lists(config, Accounts()).Value);

        Flip("Shopping");
        Assert.Equal(["l2"], config.ListsOf("a"));
        Flip("Shopping");
        Assert.Empty(config.Lists);
    }

    [Fact]
    public void S7516_lists_that_could_not_be_read_say_why()
    {
        var service = Accounts(_ => Task.FromException<IReadOnlyList<TaskListInfo>>(new AccountException(AccountError.SignInRequired, "expired")));

        Assert.True(Line(Block(new TasksConfig { AccountIds = ["a"] }, service), TasksStr.WidgetsC_Tasks_Settings_List_SignInAgain.Text()).Note);
    }

    [Fact]
    public void S20041_lists_on_this_pc_are_all_shown_flipped_added_renamed_and_deleted_after_asking()
    {
        var pool = new MemoryTaskLists([new("p1", "Home", []), new("p2", "Errands", [])]);
        var service = new Service(Work, pool, _ => Task.FromResult(WorkLists));
        var config = new TasksConfig { Source = TaskSource.Local };
        IReadOnlyList<SettingsLine> Edit() => Line(Block(config, service), TasksStr.WidgetsC_Tasks_Settings_EditLists.Text()).Children!;
        Assert.Equal("2 of 2", Lists(config, service).Value);

        Line(Lists(config, service).Children!, "Home").Action!();
        Assert.Equal(["p2"], config.LocalListIds);

        // Every one on again is every list, those made later too.
        Line(Lists(config, service).Children!, "Home").Action!();
        Assert.Empty(config.LocalListIds);
        Line(Lists(config, service).Children!, "Home").Action!();

        _asked = Typed.Ask(Assert.Single(Edit(), l => l.Key == "rename/p2"));
        _asked!.Done(" Shop ");
        Assert.Equal("Shop", pool.Find("p2")!.Name);

        _confirm = Assert.Single(Edit(), l => l.Key == "delete/p2").Confirm;
        Assert.NotNull(pool.Find("p2"));
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_DeleteListConfirm.Text(), _confirm!.Question);
        Assert.Equal(TasksStr.WidgetsC_Tasks_Settings_DeleteListEmpty.Format(("name", "Shop")), _confirm.Detail);
        _confirm.Done();
        Assert.Null(pool.Find("p2"));

        // The only list it named has gone: it is not handed another's tasks.
        Assert.Empty(config.LocalShown(pool.Lists));

        Line(Lists(config, service).Children!, TasksStr.WidgetsC_Tasks_Settings_AddList.Text()).Action!();
        Assert.Equal([pool.Lists[^1].Id], config.LocalListIds);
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
    public void S20042_add_to_offers_this_pc_where_it_is_shown_beside_an_account()
    {
        var service = new Service(Work, new MemoryTaskLists([new("p1", "Home", [])]), _ => Task.FromResult(WorkLists));
        var config = new TasksConfig { AccountIds = ["a"], Source = TaskSource.Both };
        var addTo = Line(Build(config, service).Lines, AddToLabel);

        Assert.Equal(["Work", ThisPc], addTo.Children!.Select(c => c.Text));
        Line(addTo.Children!, ThisPc).Action!();
        Assert.Equal(TaskSources.ThisPc, config.AddToAccountId);
        Assert.Equal(ThisPc, Line(Build(config, service).Lines, AddToLabel).Value);
    }

    [Fact]
    public void S18859_add_to_shows_only_over_every_account_with_two_that_take_tasks_and_new_on_top_never_there()
    {
        string[] Texts(TasksConfig config, ITaskSource service) => [.. Build(config, service).Lines.Select(l => l.Text)];

        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig { AccountIds = ["a"] }, Several()));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig { Source = TaskSource.Local }, Several()));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig(), Several([Three[0], Three[1]])));
        Assert.DoesNotContain(AddToLabel, Texts(new TasksConfig(), Accounts()));

        // [S-18855] Sorted by due date: no hand order, so no New tasks at the top.
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(), Texts(new TasksConfig(), Several()));
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text(), Texts(new TasksConfig { AccountIds = ["a"] }, Several()));
    }

    [Fact]
    public void S20399_a_read_only_list_offers_no_place_for_new_tasks_until_it_is_dragged()
    {
        var newOnTop = TasksStr.WidgetsC_Tasks_Settings_NewOnTop_Label.Text();

        Assert.DoesNotContain(newOnTop, Build(new TasksConfig { AccountIds = ["d"] }, Several()).Lines.Select(l => l.Text));
        Assert.Contains(newOnTop, Build(new TasksConfig { AccountIds = ["d"], TaskOrder = ["t2", "t1"] }, Several()).Lines.Select(l => l.Text));
    }

    [Fact]
    public void S18859_every_account_says_each_read_only_account_and_offers_important_only_when_one_has_importance()
    {
        var texts = Block(new TasksConfig(), Several()).Select(l => l.Text).ToList();
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ReadOnlyNote.Format(("account", "Nextcloud")), texts);

        string[] Filters(ITaskSource service) => [.. Line(Build(new TasksConfig(), service).Lines, TasksStr.WidgetsC_Tasks_Settings_Filter.Text()).Children!.Select(c => c.Text)];
        Assert.Contains(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(Several()));
        Assert.DoesNotContain(TasksStr.WidgetsC_Tasks_Settings_ImportantOnly_Label.Text(), Filters(Several([Three[2]])));
    }
}
