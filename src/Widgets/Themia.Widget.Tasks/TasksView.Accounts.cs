using Themia.App.Services.Tasks;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Sdk.Kit;
using Themia.Widget.Tasks;

namespace Themia.App.Widgets;

/// <summary>
/// [S-18855]..[S-18858] The list over every account (WR-107, owner 2026-12-17: "Yes, as proposed"): a feed per account (each
/// one's default list, or its Today), merged by <see cref="TaskMerge"/> into one list sorted by due date with each row's list
/// name; every write goes to the account its row came from, and a typed task to the "Add to" account.
/// </summary>
internal sealed partial class TasksView
{
    /// <summary>[S-18855] Each account the widget reads over every account, in the order they were added; empty otherwise.</summary>
    private List<AccountRead> _reads = [];

    /// <summary>[S-18855] The merged rows by their key, for the writes back to their account.</summary>
    private Dictionary<string, MergedTask> _merged = new(StringComparer.Ordinal);

    /// <summary>[S-18855] The widget names no account: it reads every account that holds tasks.</summary>
    private bool Every => !IsLocal && string.IsNullOrEmpty(_config.AccountId);

    /// <summary>[S-596] The rows are a Today (one account's, or each account's merged).</summary>
    private bool TodayShown => !IsLocal && (Every ? TaskRules.IsToday(_config.ListId) : _feed?.IsToday == true);

    /// <summary>[S-789] [S-18856] Each row says the list it is from: under Today, and always over every account.</summary>
    private bool ListNamesShown => !IsLocal && (Every || _feed?.IsToday == true);

    /// <summary>The feeds held now: the one account list's, or each account's over every account.</summary>
    private IEnumerable<ITaskFeed> HeldFeeds => _feed is { } one ? [one] : _reads.Select(r => r.Feed).OfType<ITaskFeed>();

    /// <summary>One account over every account: what is held of it and why not.</summary>
    private sealed class AccountRead(TaskAccount account)
    {
        public TaskAccount Account { get; } = account;

        public ITaskFeed? Feed { get; set; }

        public IReadOnlyList<TaskListInfo>? Lists { get; set; }

        public AccountException? ListsFailure { get; set; }

        public bool NoLists { get; set; }

        public TaskAccountRead State => new(Account.Label, Account.Problem is not null, ListsFailure, NoLists, Feed is not null, Feed?.Loaded == true, Feed?.Failure, Feed?.FetchedAt);
    }

    /// <summary>[S-18855] Take hold of every account's default list (or Today): an account to sign in again is asked nothing.</summary>
    private void BindEvery(int generation)
    {
        var accounts = _service!.Accounts;
        if (accounts.Count == 0)
        {
            Show(NoAccount);
            return;
        }

        _reads = [.. accounts.Select(a => new AccountRead(a))];
        var today = TaskRules.IsToday(_config.ListId);
        foreach (var read in _reads.Where(r => r.Account.Problem is null))
        {
            if (today)
            {
                HoldEvery(read, TaskRules.TodayListId);
            }

            // The default list is known from the lists; Today's rows want their names.
            _ = ReadListsAsync(read, generation, hold: !today);
        }

        Render();
    }

    private async Task ReadListsAsync(AccountRead read, int generation, bool hold)
    {
        try
        {
            var lists = await _service!.ListsAsync(read.Account.Id).ConfigureAwait(true);
            if (_detached || generation != _bindGeneration)
            {
                return;
            }

            read.Lists = lists;
            if (hold)
            {
                if (TaskRules.DefaultList(lists) is { } list)
                {
                    HoldEvery(read, list.Id);
                }
                else
                {
                    read.NoLists = true;
                }
            }

            Render();
        }
        catch (AccountException ex)
        {
            if (_detached || generation != _bindGeneration)
            {
                return;
            }

            Log.Warn(Scope, $"could not read the task lists of {read.Account.Id}", ex);

            // Under Today the feed says its own failure; only a default list that is not known is this account's problem.
            if (hold)
            {
                read.ListsFailure = ex;
            }

            Render();
        }
    }

    private void HoldEvery(AccountRead read, string listId)
    {
        var feed = _service!.Acquire(read.Account.Id, listId, _config.ShowCompleted);
        read.Feed = feed;
        feed.Changed += OnFeedChanged;

        // A feed another widget already filled is drawn as it is; its own tick keeps it fresh.
        if (!feed.Loaded)
        {
            _service.Refresh(feed, _config.RefreshInterval, force: true);
        }
    }

    private void ReleaseEvery()
    {
        foreach (var read in _reads)
        {
            if (read.Feed is { } feed)
            {
                feed.Changed -= OnFeedChanged;
                _service?.Release(feed);
                read.Feed = null;
            }
        }

        _reads = [];
        _merged = new(StringComparer.Ordinal);
    }

    /// <summary>[S-18855] Every held account's rows merged, then the one filter and the done section; null while none is held.</summary>
    private IReadOnlyList<TaskItem>? EveryRows(DateOnly today)
    {
        var feeds = _reads
            .Where(r => r.Feed is { Loaded: true })
            .Select(r => new TaskFeedRows(
                r.Account.Id,
                r.Account.Label,
                r.Feed!.IsToday ? TaskRules.Today(r.Feed.Tasks, today, TimeZoneInfo.Local) : r.Feed.Tasks,
                r.Feed.Lists ?? r.Lists ?? []))
            .ToList();

        if (feeds.Count == 0)
        {
            _merged = new(StringComparer.Ordinal);
            return null;
        }

        var merged = TaskMerge.Merge(feeds, TimeZoneInfo.Local);
        _merged = merged.ToDictionary(m => m.Key, StringComparer.Ordinal);
        return TaskRules.Sectioned(Visible([.. merged.Select(m => m.Row)], today));
    }

    /// <summary>[S-18858] No account's rows held yet: loading, to sign in again, every account failed, or nothing at all.</summary>
    private KitScreen EveryScreen()
    {
        var screen = TaskFreshness.Screen(Strings.Current, [.. _reads.Select(r => r.State)], EmptyListText());
        return screen.Kind == KitScreenKind.Problem && !screen.OffersAccounts
            ? screen with { Fix = new KitFix(TasksStr.Connect_TryAgain.Text(), Refresh) }
            : screen;
    }

    /// <summary>[S-18858] One outcome per account, in their order: the problem glyph's lines and the Refresh line's age.</summary>
    private IReadOnlyList<KitOutcome> EveryOutcomes() => [.. _reads.Select(r => TaskFreshness.Outcome(r.State))];

    /// <summary>[S-18855] The account a row came from, and the task as that account holds it: where its writes go.</summary>
    private (ITaskFeed Feed, TaskItem Task)? Target(TaskItem row)
    {
        if (IsLocal)
        {
            return null;
        }

        if (!Every)
        {
            return _feed is { } feed ? (feed, row) : null;
        }

        return _merged.TryGetValue(row.Id, out var merged) && _reads.FirstOrDefault(r => r.Account.Id == merged.AccountId)?.Feed is { } owner
            ? (owner, merged.Task)
            : null;
    }

    /// <summary>
    /// [S-18857] The feed a typed task is created through: the one list's, or over every account the "Add to" account's
    /// (its default list, or its Today, which creates in its default list due today), else the first that takes tasks.
    /// </summary>
    private ITaskFeed? AddFeed
    {
        get
        {
            if (!Every)
            {
                return _feed;
            }

            var target = TaskMerge.AddTarget([.. _reads.Select(r => r.Account)], _config.AddToAccountId);
            return target is null ? null : _reads.First(r => r.Account.Id == target.Id).Feed;
        }
    }
}
