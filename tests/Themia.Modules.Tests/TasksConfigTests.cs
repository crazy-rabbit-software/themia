using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Widget.Tasks;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-611] The task widget's config: its filter and its load repair, moved from Core's TaskRulesTests and TaskSyncTests, unchanged.</summary>
public sealed class TasksConfigTests
{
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
        var config = new TasksConfig { AccountId = "acc", ListId = TaskRules.TodayListId, TaskOrder = ["a", "b"] };
        Assert.Empty(config.Repair());
        Assert.Equal("acc", config.AccountId);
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
    public void S18855_a_new_widget_reads_every_account_and_a_named_list_needs_a_named_account()
    {
        Assert.Empty(new TasksConfig().AccountId);
        Assert.Empty(new TasksConfig { ListId = TaskRules.TodayListId }.Repair());

        var config = new TasksConfig { ListId = "l2", ListName = "Shopping" };
        Assert.Single(config.Repair());
        Assert.Equal((string.Empty, string.Empty), (config.ListId, config.ListName));

        // One account named, or a list on this PC: its list is its own.
        Assert.Empty(new TasksConfig { AccountId = "acc", ListId = "l2" }.Repair());
        Assert.Empty(new TasksConfig { Source = TaskSource.Local, ListId = "l2" }.Repair());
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
