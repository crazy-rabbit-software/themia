using Themia.Core.Model;
using Themia.Core.Accounts;
using Themia.Core.Tasks;
using Themia.Widget.Tasks;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-611] The task widget's config: its filter and its load repair, moved from Core's TaskRulesTests and TaskSyncTests, unchanged.</summary>
public sealed class TasksConfigTests
{
    [Fact]
    public void S22084_a_new_widget_shows_the_completed_tasks_and_a_stored_choice_stays()
    {
        Assert.True(new TasksConfig().ShowCompleted);
        Assert.False(((TasksConfig)new TasksConfig { ShowCompleted = false }.Clone()).ShowCompleted);
        Assert.False(((TasksConfig)Themia.Core.Tests.ConfigJson.Read("Tasks", """{ "kind": "tasks", "showCompleted": false }""")).ShowCompleted);
    }

    [Fact]
    public void S611_a_list_on_this_pc_keeps_only_its_text_filter()
    {
        var config = new TasksConfig { Source = TaskSource.Local, DueFilter = TaskDueFilter.Today, ImportantOnly = true, TextFilter = "milk", ShowCompleted = true };
        Assert.Equal(new TaskFilter(true, Text: "milk"), config.Filter(today: false, importance: true));

        config.Source = TaskSource.Account;
        Assert.Equal(new TaskFilter(true, TaskDueFilter.Today, true, "milk", FinishedTodayOnly: true), config.Filter(today: true, importance: true));
    }

    [Fact]
    public void A_valid_config_needs_no_repair()
    {
        var config = new TasksConfig { AccountIds = ["acc"], Lists = new() { ["acc"] = [TaskRules.TodayListId] }, TaskOrder = ["a", "b"] };
        Assert.Empty(config.Repair());
        Assert.Equal(["acc"], config.AccountIds);
    }

    [Fact]
    public void S611_a_hand_edited_filter_is_repaired_and_the_clone_carries_every_setting()
    {
        var config = new TasksConfig { DueFilter = (TaskDueFilter)42, TextFilter = new string('x', 500), NewOnTop = true, ImportantOnly = true };
        Assert.Equal(2, config.Repair().Count);
        Assert.Equal(TaskDueFilter.Any, config.DueFilter);
        Assert.Equal(TasksConfig.TextFilterMax, config.TextFilter.Length);

        var clone = (TasksConfig)config.Clone();
        Assert.True(clone.NewOnTop);
        Assert.True(clone.ImportantOnly);
        Assert.Equal(config.TextFilter, clone.TextFilter);
    }

    [Fact]
    public void S18855_S20031_the_choice_is_every_account_the_ones_named_this_pc_or_both()
    {
        var config = new TasksConfig { TaskOrder = ["t"], ListName = "Shopping" };
        Assert.True(config.Choice.Same(new AccountChoice(true, [])));

        config.Choice = new AccountChoice(false, ["acc"], Own: true);
        Assert.Equal(TaskSource.Both, config.Source);
        Assert.Equal(["acc"], config.AccountIds);
        Assert.Empty(config.TaskOrder);
        Assert.Empty(config.ListName);

        config.Choice = new AccountChoice(false, [], Own: true);
        Assert.Equal(TaskSource.Local, config.Source);
        Assert.True(config.Choice.Same(new AccountChoice(false, [], true)));

        config.Choice = new AccountChoice(true, [], Own: true);
        Assert.Equal(TaskSource.Both, config.Source);
        Assert.True(config.Choice.Every);
    }

    [Fact]
    public void S20043_one_account_list_or_one_list_on_this_pc_keeps_its_order_and_everything_else_is_merged()
    {
        IReadOnlyList<LocalTaskList> pool = [new("p1", "Home", []), new("p2", "Shop", [])];

        Assert.True(new TasksConfig().Merges(pool));
        var one = new TasksConfig { AccountIds = ["acc"] };
        Assert.False(one.Merges(pool));
        Assert.Equal(("acc", string.Empty), one.OneList);
        one.SetLists("acc", ["l1"]);
        Assert.Equal(("acc", "l1"), one.OneList);
        one.SetLists("acc", ["l1", "l2"]);
        Assert.True(one.Merges(pool));

        Assert.True(new TasksConfig { AccountIds = ["a", "b"] }.Merges(pool));
        Assert.True(new TasksConfig { AccountIds = ["a"], Source = TaskSource.Both }.Merges(pool));
        Assert.True(new TasksConfig { Source = TaskSource.Local }.Merges(pool));
        Assert.False(new TasksConfig { Source = TaskSource.Local, LocalListIds = ["p2"] }.Merges(pool));
        Assert.False(new TasksConfig { Source = TaskSource.Local }.Merges([pool[0]]));
        Assert.Empty(new TasksConfig { LocalListIds = ["p2"] }.LocalShown(pool));
    }

    [Fact]
    public void S20040_hand_edited_accounts_and_lists_are_repaired_and_today_stands_alone()
    {
        var config = new TasksConfig
        {
            AccountIds = ["a", "", "a"],
            LocalListIds = null!,
            Lists = new() { ["a"] = ["l1", TaskRules.TodayListId], ["b"] = [], ["c"] = null!, ["d"] = ["l1"] },
        };

        Assert.Equal(4, config.Repair().Count);
        Assert.Equal(["a"], config.AccountIds);
        Assert.Empty(config.LocalListIds);
        Assert.Equal([TaskRules.TodayListId], config.ListsOf("a"));
        Assert.Equal(["a", "d"], config.Lists.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(config.Repair());

        var clone = (TasksConfig)config.Clone();
        clone.Lists["d"].Add("l2");
        Assert.Equal(["l1"], config.ListsOf("d"));
    }

    [Fact]
    public void S20040_the_interests_are_every_list_shown_and_none_for_this_pc_alone()
    {
        (string, string)[] Of(TasksConfig config)
        {
            var interests = new Themia.Core.Sync.InterestsBuilder(new RefreshPreferences(), default);
            config.AddInterests(interests);
            return [.. interests.Of<Themia.Core.Sync.TaskInterest>().Select(i => (i.AccountId, i.ListId))];
        }

        Dictionary<string, List<string>> lists = new() { ["a"] = ["l1", "l2"] };
        Assert.Equal([("", ""), ("a", "l1"), ("a", "l2")], Of(new TasksConfig { Lists = lists }));
        Assert.Equal([("a", "l1"), ("a", "l2"), ("b", "")], Of(new TasksConfig { AccountIds = ["a", "b"], Lists = lists, Source = TaskSource.Both }));
        Assert.Empty(Of(new TasksConfig { Source = TaskSource.Local, Lists = lists }));
    }

    [Fact]
    public void S18857_add_to_is_repaired_from_a_json_null_and_cloned()
    {
        var config = new TasksConfig { AddToAccountId = null! };
        Assert.Empty(config.Repair());
        Assert.Empty(config.AddToAccountId);

        config.AddToAccountId = "home";
        Assert.Equal("home", ((TasksConfig)config.Clone()).AddToAccountId);
    }

    [Fact]
    public void S18855_its_interest_names_no_account_so_every_task_accounts_list_is_kept_fresh()
    {
        var interests = new Themia.Core.Sync.InterestsBuilder(new RefreshPreferences(), default);
        new TasksConfig().AddInterests(interests);

        var interest = Assert.Single(interests.Of<Themia.Core.Sync.TaskInterest>());
        Assert.Empty(interest.AccountId);

        IReadOnlyList<Themia.App.Services.Tasks.TaskAccount> accounts =
        [
            new("work", Themia.Core.Accounts.HostProviders.Microsoft, "Work", null),
            new("home", Themia.Core.Accounts.HostProviders.Google, "Home", null),
        ];
        Assert.Equal(["work", "home"], TaskMerge.Read(accounts, interest.AccountId).Select(a => a.Id));
        Assert.Equal(["home"], TaskMerge.Read(accounts, "home").Select(a => a.Id));
    }
}
