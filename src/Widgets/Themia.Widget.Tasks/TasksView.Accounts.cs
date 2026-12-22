using Themia.App.Services.Tasks;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Widget.Tasks;

namespace Themia.App.Widgets;

/// <summary>
/// [S-18855]..[S-18858] [S-20043] The list over several sources (WR-107, owner 2026-12-17: "Yes, as proposed"): a feed per
/// account's list shown (its default, those named, or its Today) and the lists on this PC, merged by <see cref="TaskMerge"/>
/// into one list sorted by due date with each row's list name; every write goes to the list its row came from, and a typed
/// task to the "Add to" source.
/// </summary>
internal sealed partial class TasksView
{
    /// <summary>[S-18855] Each account's list the widget merges, in the accounts' order; empty while it shows one list.</summary>
    private List<AccountRead> _reads = [];

    /// <summary>[S-18855] The merged rows by their key, for the writes back to their account.</summary>
    private Dictionary<string, MergedTask> _merged = new(StringComparer.Ordinal);

    /// <summary>[S-20043] Several lists merged (every account always is), not one list with an order of its own.</summary>
    private bool Merged => _config.Merges(_local?.Lists ?? []);

    /// <summary>[S-20041] The lists on this PC it shows.</summary>
    private IReadOnlyList<LocalTaskList> LocalShown => _config.LocalShown(_local?.Lists ?? []);

    /// <summary>[S-596] The rows are a Today and nothing else (one account's, or each account's merged).</summary>
    private bool TodayShown => _config.Source == TaskSource.Account
        && (Merged ? _reads.Count > 0 && _reads.All(r => TaskRules.IsToday(r.ListId)) : _feed?.IsToday ?? TaskRules.IsToday(_config.OneList?.ListId));

    /// <summary>[S-789] [S-18856] Each row says the list it is from: under Today, and always over several lists.</summary>
    private bool ListNamesShown => Merged || _feed?.IsToday == true;

    /// <summary>The feeds held now: the one account list's, or each one merged.</summary>
    private IEnumerable<ITaskFeed> HeldFeeds => _feed is { } one ? [one] : _reads.Select(r => r.Feed).OfType<ITaskFeed>();

    /// <summary>One list of an account among those merged (null its default): what is held of it and why not.</summary>
    private sealed class AccountRead(TaskAccount account, string? listId = null)
    {
        public TaskAccount Account { get; } = account;

        public string? ListId { get; } = listId;

        public ITaskFeed? Feed { get; set; }

        public IReadOnlyList<TaskListInfo>? Lists { get; set; }

        public AccountException? ListsFailure { get; set; }

        public bool NoLists { get; set; }

        public TaskAccountRead State => new(Account.Label, Account.Problem is not null, ListsFailure, NoLists, Feed is not null, Feed?.Loaded == true, Feed?.Failure, Feed?.FetchedAt);
    }

    /// <summary>[S-18855] Take hold of every chosen account's lists: an account to sign in again is asked nothing.</summary>
    private void BindMerged(int generation)
    {
        var accounts = _service!.Accounts.Where(a => _config.Choice.Shows(a.Id)).ToList();
        if (accounts.Count == 0 && _config.Source == TaskSource.Account)
        {
            Show(NamedGone ? AccountGone : NoAccount);
            return;
        }

        _reads = [.. accounts.SelectMany(a => _config.ListsOf(a.Id) is { Count: > 0 } lists ? lists.Select(l => new AccountRead(a, l)) : [new AccountRead(a)])];
        foreach (var read in _reads.Where(r => r.Account.Problem is null))
        {
            if (read.ListId is { } named)
            {
                HoldMerged(read, named);
            }

            // The default list is known from the lists; the rows want their names.
            _ = ReadListsAsync(read, generation, hold: read.ListId is null);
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
                    HoldMerged(read, list.Id);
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

            // A named list's feed says its own failure; only a default list that is not known is this account's problem.
            if (hold)
            {
                read.ListsFailure = ex;
            }

            Render();
        }
    }

    private void HoldMerged(AccountRead read, string listId)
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

    private void ReleaseMerged()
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

    /// <summary>[S-18855] [S-20042] Every held list's rows through the one filter, merged, with the done section; null while none is held.</summary>
    private IReadOnlyList<TaskItem>? MergedRows(DateOnly today)
    {
        var feeds = _reads
            .Where(r => r.Feed is { Loaded: true })
            .Select(r => new TaskFeedRows(
                r.Account.Id,
                r.Account.Label,
                Visible(r.Feed!.IsToday ? TaskRules.Today(r.Feed.Tasks, today, TimeZoneInfo.Local) : r.Feed.Tasks, today, r.Feed.IsToday),
                r.Feed.Lists ?? r.Lists ?? []))
            .Concat(LocalShown.Select(l => new TaskFeedRows(
                TaskSources.LocalFeed(l.Id),
                TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text(),
                Visible([.. l.Tasks.Select(t => LocalTaskLists.ToItem(t, l.Id))], today, finishedToday: false),
                [new TaskListInfo(l.Id, l.Name, false)])))
            .ToList();

        if (feeds.Count == 0)
        {
            _merged = new(StringComparer.Ordinal);
            return null;
        }

        var merged = TaskMerge.Merge(feeds, TimeZoneInfo.Local);
        _merged = merged.ToDictionary(m => m.Key, StringComparer.Ordinal);
        return TaskRules.Sectioned([.. merged.Select(m => m.Row)]);
    }

    /// <summary>[S-18858] No rows held yet: loading, to sign in again, every account failed, or nothing at all.</summary>
    private KitScreen MergedScreen()
    {
        if (_reads.Count == 0)
        {
            return NoLocalList();
        }

        var screen = TaskFreshness.Screen(Strings.Current, States, EmptyListText());
        return screen.Kind == KitScreenKind.Problem && !screen.OffersAccounts
            ? screen with { Fix = new KitFix(TasksStr.Connect_TryAgain.Text(), Refresh) }
            : screen;
    }

    /// <summary>[S-18858] How each account stands, in their order: of several lists the first that is not well speaks for it.</summary>
    private IReadOnlyList<TaskAccountRead> States =>
        [.. _reads.GroupBy(r => r.Account.Id).Select(g => g.Select(r => r.State).ToList()).Select(s => s.Find(r => TaskFreshness.Outcome(r).Status != FetchStatus.Ok) ?? s[0])];

    /// <summary>[S-18858] One outcome per account, in their order: the problem glyph's lines and the Refresh line's age.</summary>
    private IReadOnlyList<KitOutcome> MergedOutcomes() => [.. States.Select(TaskFreshness.Outcome)];

    /// <summary>[S-20042] The list on this PC a row came from, and the task's id there; null for an account's row.</summary>
    private (string ListId, string TaskId)? LocalTarget(TaskItem row)
        => IsLocal ? _localListId is { } one ? (one, row.Id) : null
            : _merged.TryGetValue(row.Id, out var merged) && TaskSources.IsLocalFeed(merged.AccountId) ? (merged.Task.ListId, merged.Task.Id)
            : null;

    /// <summary>[S-18855] The account a row came from, and the task as that account holds it: where its writes go.</summary>
    private (ITaskFeed Feed, TaskItem Task)? Target(TaskItem row)
    {
        if (IsLocal)
        {
            return null;
        }

        if (!Merged)
        {
            return _feed is { } feed ? (feed, row) : null;
        }

        return _merged.TryGetValue(row.Id, out var merged)
            && _reads.FirstOrDefault(r => r.Account.Id == merged.AccountId && r.Feed?.Tasks.Any(t => t.Id == merged.Task.Id) == true)?.Feed is { } owner
            ? (owner, merged.Task)
            : null;
    }

    /// <summary>
    /// [S-18857] The feed a typed task is created through: the one list's, or over several the "Add to" account's (its default
    /// list where that is shown, else its first; a Today creates in the default list, due today). Null where it goes to this PC.
    /// </summary>
    private ITaskFeed? AddFeed
    {
        get
        {
            if (!Merged)
            {
                return _feed;
            }

            var reads = _reads.Where(r => r.Account.Id == AddTarget?.Id).ToList();
            return (reads.Find(r => r.ListId is null || r.ListId == TaskRules.DefaultList(r.Feed?.Lists ?? r.Lists ?? [])?.Id) ?? reads.FirstOrDefault())?.Feed;
        }
    }

    /// <summary>[S-18857] Over several sources, the one a typed task goes to.</summary>
    private TaskAccount? AddTarget => TaskMerge.AddTarget(TasksMenu.AddTargets(_reads.Select(r => r.Account).DistinctBy(a => a.Id), LocalShown), _config.AddToAccountId);

    /// <summary>[S-20042] The list on this PC a typed task goes to: the one shown, or over several sources the first of them.</summary>
    private string? AddLocalListId => IsLocal ? _localListId : Merged && AddTarget?.Id == TaskSources.ThisPc ? LocalShown[0].Id : null;
}
