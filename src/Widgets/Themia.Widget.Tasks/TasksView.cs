using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Tasks;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Tasks;
using Themia.Sdk;
using Themia.Sdk.Parts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-590] A task list: Microsoft To Do or Google Tasks through Themia's own accounts, or a list kept
/// on this PC — read, ticked off, added to, renamed, reordered and deleted from the widget itself, under the head ([S-18850],
/// root [S-18800]: the list's name as its title, renamed there, and its search icon, which finds tasks by their title).
/// <para>
/// No connection of its own. The one <see cref="TaskService"/> owns the requests, the refresh
/// cadence and the optimistic writes, and two widgets on the same list share one feed. This view
/// decides only <i>which</i> list it shows and how a row looks.
/// </para>
/// <para>
/// Every state that is not a list says which it is and what to do about it ([S-181]): no account,
/// an account that needs signing in again, an account gone, no lists, loading, offline, and a
/// provider error each have their own sentence, and the ones settings › Accounts can mend link to it.
/// A list on this PC needs no account at all.
/// </para>
/// <para>
/// [S-18854] ([S-2044] retired; owner, 2026-12-17, WR-112): nothing in it opens a web page, so it says nothing a click on its card opens: a
/// click on the card does nothing.
/// </para>
/// </summary>
internal sealed partial class TasksView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetGroundAware
{
    private const string Scope = "tasks-widget";


    /// <summary>[S-615] [S-12481] The kit's status: the problem glyph and the ring, in the head before its search icon.</summary>
    private readonly KitStatus _status;

    /// <summary>[S-18850] The head on the card's top edge: the list's name and the search icon.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the widget says where its card is too small for a list.</summary>
    private readonly ListFaceView _small = new();

    private HeadView Head => _frame.Head;

    /// <summary>[S-616] The rows: the kit's check look, with its add row.</summary>
    private readonly KitList _list;

    /// <summary>[S-617] The state panel over the list's slot.</summary>
    private readonly KitStatePanel _state;

    /// <summary>The second way out of the no-account state: a list on this PC needs no account.</summary>

    /// <summary>[S-24563] The title bar's picker of the lists (root [S-24560]).</summary>
    private readonly HeadPicker _picker;

    private ITaskSource? _service;

    /// <summary>The lists on this PC the rows are read from: the service's (a debug render's own fixture).</summary>
    private ILocalTaskLists? _local;
    private Ticker? _ticker;
    private IWidgetSurface? _surface;
    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private TasksConfig _config = new();

    /// <summary>The account feed this widget holds, or null for a list on this PC or no list at all.</summary>
    private ITaskFeed? _feed;

    /// <summary>The list on this PC this widget shows, or null.</summary>
    private string? _localListId;

    /// <summary>The account the widget resolved to, for the empty states that name it.</summary>
    private TaskAccount? _account;

    /// <summary>Why the lists could not be read, when resolving the default list failed.</summary>
    private AccountException? _listsFailure;

    /// <summary>[S-7077] What the widget shows instead of, or as well as, a list: the kit's screen, worded when shown ([S-1109]).</summary>
    private Func<KitScreen> _screen = null!;
    private string? _bound;
    private int _bindGeneration;
    private bool _detached;

    /// <summary>The slot the card last gave this view ([S-663]); unmeasured until the first layout pass.</summary>
    private WidgetArea _area;

    /// <summary>[S-789] List names by id, for the Today view's rows on a panel. Read from the service's cache.</summary>
    private IReadOnlyDictionary<string, string> _listNames = new Dictionary<string, string>();

    /// <summary>[S-6913] What the view asks of the host: its accounts and task lists, settings › Accounts.</summary>
    private readonly IWidgetHost _widgetHost;

    public TasksView(IWidgetHost host)
    {
        _widgetHost = host;
        _screen = Starting;
        // [S-615] A change the provider refused, or a refresh that failed with tasks still on screen:
        // the list stays, and the kit's problem glyph says it may be out of date and why.
        _status = new KitStatus(host);


        // [S-617] Every state that is not a list is the kit's state panel, over the list's own slot
        // (above the add row): the sentence, the Accounts link where only the user can mend it, and
        // Tasks' own way out (try again, start a list on this PC).
        _state = new KitStatePanel(host) { Visibility = Visibility.Collapsed };
        _list = NewList();

        // [S-18850] The head on the card's top edge, the rows right under it; its search finds tasks by their title as typed
        // (root [S-18803]); the title is the list's name, renamed in place where the list may be renamed ([S-614]).
        Head.Searched += _ => Render();
        Head.PickFirst = () =>
        {
            if (_displayed.Count > 0)
            {
                _list.Focus(0);
            }
        };
        Head.Keys = on =>
        {
            _heading = on;
            UpdateKeyboard();
        };
        var tools = new LineParts();
        _picker = new HeadPicker(tools, this, Glyphs.Task, () => TasksStr.Tasks_ChooseList.Text(), PickerLines, on => _surface?.RequestTextInput(on));
        Head.Trail = tools;
        _frame.BodySized = Sized;
        _frame.Over(_list);
        _frame.SmallList(_small);
        Children.Add(_frame);
        _list.Overlay(_state);

        // [S-18801] The state stands in the list's slot under the head, never in the head's band (WR-20).
        HeadView.Under(_state);

        // [S-12481] The problem glyph and the ring in the head, before its search icon.
        _status.Place(this);
    }

    /// <summary>Whether the list is on screen (not a state).</summary>
    private bool Ready => _screen().Kind == KitScreenKind.Items;

    // ---- [S-617] [S-7077] the states, as the kit's screens: each needs a different action ([S-181]) -----------------

    private static KitScreen Stated(KitScreenKind kind, string sentence, bool accounts = false, KitFix? fix = null) => new(kind, sentence, accounts, []) { Fix = fix };

    private KitScreen ListShown() => Stated(KitScreenKind.Items, string.Empty);

    private KitScreen Starting() => Stated(KitScreenKind.Loading, TasksStr.WidgetsC_OneDrive_Starting.Text());

    /// <summary>[S-1862] The card's Set up button covers this; its page offers a local list.</summary>
    private KitScreen NoAccount() => Stated(KitScreenKind.NoAccounts, string.Empty);

    /// <summary>[S-3567] The account named is signed out, or signed in with tasks switched off: each says which.</summary>
    private KitScreen AccountGone() => KitScreens.SwitchedOff(
        Strings.Current,
        Stated(KitScreenKind.AccountsGone, TasksStr.WidgetsC_OneDrive_AccountGone.Text(), accounts: true),
        _config.AccountIds,
        [.. _widgetHost.AccountsSwitchedOff(HostFeatures.Tasks).Select(a => a.Id)]);

    private KitScreen NeedsSignIn() => Stated(KitScreenKind.SignInRequired, _account?.Label is not { } who ? TasksStr.WidgetsC_Tasks_ThisAccountNeedsSignIn.Text() : TasksStr.WidgetsC_OneDrive_AccountNeedsSignIn.Format(("account", who)), accounts: true);

    private KitScreen NoLists() => TaskFreshness.NoList(Strings.Current, _account?.Label is not { } who ? TasksStr.WidgetsC_Tasks_NoListsThisAccount.Text() : TasksStr.WidgetsC_Tasks_NoLists.Format(("account", who)));

    private KitScreen ListsFailed() => Unread(_listsFailure);

    private KitScreen NoLocalList() => TaskFreshness.NoList(Strings.Current, TasksStr.WidgetsC_Tasks_PickLocal.Text(), TaskFreshness.Start(Strings.Current, StartLocalList));

    private KitScreen Fetching() => Stated(KitScreenKind.Loading, TasksStr.WidgetsC_Tasks_Loading.Text());

    private KitScreen Failed() => _feed?.Failure?.Error is AccountError.SignInRequired or AccountError.UnknownAccount
        ? Stated(KitScreenKind.Problem, Explain(_feed?.Failure), accounts: true)
        : Unread(_feed?.Failure);

    private KitScreen Unread(AccountException? failure)
        => TaskFreshness.Unread(Strings.Current, failure, Explain(failure), TaskFreshness.Retry(Strings.Current, Refresh));

    /// <summary>[S-603] One list on this PC is shown (or none is left to show), with its own order.</summary>
    private bool IsLocal => _config.Source == TaskSource.Local && !Merged;

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _list.Attach();
        _ticker = ticker;
        _service = _widgetHost.Tasks;
        _local = _service?.Local;

        if (_service is not null)
        {
            _service.AccountsChanged += OnAccountsChanged;
            _service.Local.Changed += OnLocalChanged;
        }

        _config = config as TasksConfig ?? new TasksConfig();
        _frame.Attach(_surface);
        _links.Join(_surface?.Links);
        _frame.Show(_config.Head);
        Strings.Changed += OnLanguage;
        Resubscribe();
        Rebind();
    }

    /// <summary>[S-1110] The fixed texts again, then the list redrawn from what is in hand (no fetch).</summary>
    private void OnLanguage(Locale locale)
    {
        _list.Relabel();
        _frame.Relabel();
        _picker.Relabel();
        UpdateStatus();
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as TasksConfig ?? new TasksConfig();
        _frame.Show(_config.Head);
        Resubscribe();

        // [S-183] Only what changes the request re-binds; the rest redraws what is in hand. The
        // selection's page edits this very config object in place, so the comparison is against what
        // the widget last bound to, never against "the previous config".
        if (BoundTo(_config) != _bound)
        {
            Rebind();
        }
        else
        {
            Render();
        }
    }

    /// <summary>The settings that decide which lists are asked for, as they were when they were bound.</summary>
    private static string BoundTo(TasksConfig config) => string.Join('\n',
    [
        $"{config.Source}|{config.ShowCompleted}",
        .. config.AccountIds,
        "|",
        .. config.Lists.Select(l => l.Key + "\t" + string.Join('\t', l.Value)),
        "|",
        .. config.LocalListIds,
    ]);

    /// <summary>
    /// The card's menu: Refresh and Rename list…, both in its bar, [S-24562] and the picker where the bar has none standing. [S-1746] The layout and completed tasks shown or hidden are how the
    /// widget looks: they are in its settings only.
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        [
            .. !IsLocal && HeldFeeds.Any() ? [new WidgetAction(Glyphs.Refresh, KitFreshness.RefreshLabel(Strings.Current, Outcomes(), DateTimeOffset.Now), Refresh)] : (WidgetAction[])[],
            .. RenameAction(),
            .. !_detached && _service is not null ? _picker.Actions : [],
        ];

    // ---- which list --------------------------------------------------------------------------------

    /// <summary>
    /// Work out which list the config means and take hold of it. Re-run when anything that changes
    /// the request changes: the config's source, account, list or filter, or the accounts themselves.
    /// </summary>
    private void Rebind()
    {
        if (_detached)
        {
            return;
        }

        var generation = ++_bindGeneration;
        _bound = BoundTo(_config);
        ReleaseFeed();
        _localListId = null;
        _account = null;
        _listNames = new Dictionary<string, string>();
        _listsFailure = null;

        if (_service is null)
        {
            // Only reachable in a teardown race; a widget with no service still says so.
            Show(Starting);
            return;
        }

        WarmPicker();
        if (IsLocal)
        {
            _localListId = LocalShown.FirstOrDefault()?.Id;
            Render();
            return;
        }

        // [S-18855] [S-20043] Several lists, every account's among them: merged.
        if (_config.OneList is not { } one)
        {
            BindMerged(generation);
            return;
        }

        _account = _service.Find(one.AccountId);

        if (_account is null)
        {
            // A named account that has gone is not quietly swapped for another one: the widget
            // would start showing somebody else's tasks without being asked.
            Show(NamedGone ? AccountGone : NoAccount);
            return;
        }

        if (_account.Problem is not null)
        {
            Show(NeedsSignIn);
            return;
        }

        if (one.ListId.Length == 0)
        {
            Show(Fetching);
            _ = ResolveDefaultListAsync(_account, generation);
            return;
        }

        Hold(_account.Id, one.ListId);

        // The name may have changed at the provider since it was picked; Today wants every list's
        // name for its rows. Either way the lists are cached.
        _ = RefreshListNameAsync(_account.Id, one.ListId, generation);
    }

    /// <summary>
    /// The accounts named are not there while others are, [S-3567] or one is signed in with tasks switched off (said even
    /// when it was the only one).
    /// </summary>
    private bool NamedGone => _config.AccountIds.Count > 0
        && (_service!.Accounts.Count > 0 || _widgetHost.AccountsSwitchedOff(HostFeatures.Tasks).Any(a => _config.AccountIds.Contains(a.Id)));

    private async Task ResolveDefaultListAsync(TaskAccount account, int generation)
    {
        try
        {
            var lists = await _service!.ListsAsync(account.Id).ConfigureAwait(true);

            if (_detached || generation != _bindGeneration)
            {
                return;
            }

            if (TaskRules.DefaultList(lists) is not { } list)
            {
                Show(NoLists);
                return;
            }

            Hold(account.Id, list.Id);
        }
        catch (AccountException ex)
        {
            if (_detached || generation != _bindGeneration)
            {
                return;
            }

            Log.Warn(Scope, $"could not read the task lists of {account.Id}", ex);
            _listsFailure = ex;
            Show(ex.Error == AccountError.SignInRequired ? NeedsSignIn : ListsFailed);
        }
    }

    private async Task RefreshListNameAsync(string accountId, string listId, int generation)
    {
        try
        {
            var lists = await _service!.ListsAsync(accountId).ConfigureAwait(true);

            if (_detached || generation != _bindGeneration)
            {
                return;
            }

            if (TaskRules.IsToday(listId))
            {
                _listNames = Names(lists);
                Render();
            }

            UpdateStatus();
        }
        catch (AccountException ex)
        {
            // The feed reports the failure.
            Log.Debug(Scope, $"could not refresh the list name: {ex.Message}");
        }
    }

    private void Hold(string accountId, string listId)
    {
        _feed = _service!.Acquire(accountId, listId, _config.ShowCompleted);
        _feed.Changed += OnFeedChanged;

        // A feed another widget already filled is drawn as it is; its own tick keeps it fresh.
        if (!_feed.Loaded)
        {
            _service.Refresh(_feed, _config.RefreshInterval, force: true);
        }

        Render();
    }

    private void ReleaseFeed()
    {
        ReleaseMerged();
        if (_feed is null)
        {
            return;
        }

        _feed.Changed -= OnFeedChanged;
        _service?.Release(_feed);
        _feed = null;
    }

    /// <summary>
    /// The ticker drives refreshes of an account list (the service skips one that is not due) and
    /// keeps "Today" and "Overdue" honest across midnight. A list on this PC has no clock in it.
    /// </summary>
    private void Resubscribe()
    {
        if (_detached)
        {
            return;
        }

        _ = _tick.Set(_ticker, _config.Source == TaskSource.Local ? TimeSpan.Zero : _config.RefreshInterval, OnTick);
    }

    private void OnTick()
    {
        if (_detached)
        {
            return;
        }

        foreach (var feed in HeldFeeds)
        {
            _service?.Refresh(feed, _config.RefreshInterval, force: false);
        }

        Render(quiet: true);
    }

    private void Refresh()
    {
        // [S-18858] An account whose lists could not be read holds no feed: it is asked again from the start.
        var feeds = HeldFeeds.ToList();
        if (feeds.Count > 0 && !_reads.Any(r => r.ListsFailure is not null))
        {
            foreach (var feed in feeds)
            {
                _service?.Refresh(feed, _config.RefreshInterval, force: true);
            }
        }
        else
        {
            Rebind();
        }
    }

    /// <summary>[S-614] A sync or a rename may have renamed a list: the title and Today's row names follow.</summary>
    private void OnFeedChanged()
    {
        if (_feed?.Lists is { } lists && TaskRules.IsToday(_feed.ListId))
        {
            _listNames = Names(lists);
        }

        Render(quiet: true);
    }

    private static Dictionary<string, string> Names(IReadOnlyList<TaskListInfo> lists)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var each in lists)
        {
            names.TryAdd(each.Id, each.Name);
        }

        return names;
    }

    private void OnAccountsChanged() => Rebind();

    private void OnLocalChanged()
    {
        // A list deleted, created or renamed from settings or another widget; beside accounts their feeds stay held.
        if (_config.Source == TaskSource.Local)
        {
            Rebind();
        }
        else if (_config.Source == TaskSource.Both)
        {
            Render();
        }
    }

    // ---- what to draw --------------------------------------------------------------------------------

    /// <summary>The rows to draw, in the order to draw them, or null when there is no list to draw.</summary>
    private IReadOnlyList<TaskItem>? Rows(DateOnly today)
    {
        if (IsLocal)
        {
            if (_local?.Find(_localListId) is not { } list)
            {
                return null;
            }

            // A list on this PC is its own order.
            var items = list.Tasks.Select(t => LocalTaskLists.ToItem(t, list.Id)).ToList();
            return TaskRules.Sectioned(Visible(items, today, finishedToday: false));
        }

        if (Merged)
        {
            return MergedRows(today);
        }

        return _feed is { Loaded: true } feed ? TaskRules.Sectioned(Visible(Arranged(feed, today), today, feed.IsToday)) : null;
    }

    /// <summary>[S-595] [S-611] [S-612] The one filter rule over a list already in its order.</summary>
    private IReadOnlyList<TaskItem> Visible(IReadOnlyList<TaskItem> tasks, DateOnly today, bool finishedToday)
        => TaskRules.Visible(tasks, _config.Filter(finishedToday, Importance), today, TimeZoneInfo.Local, RegionFormat.Current.WeekStart);

    /// <summary>
    /// [S-598] [S-610] Every task of an account feed (Today's for Today) in the widget's order, hidden
    /// ones included: what the rows are filtered from, and what an order is written over.
    /// </summary>
    private IReadOnlyList<TaskItem> Arranged(ITaskFeed feed, DateOnly today)
    {
        var tasks = feed.IsToday ? TaskRules.Today(feed.Tasks, today, TimeZoneInfo.Local) : feed.Tasks;
        return TaskRules.ApplyOrder(tasks, TaskRules.CleanOrder(_config.TaskOrder), t => t.Id, _config.NewOnTop);
    }

    /// <summary>[S-22621] What the list was last drawn from.</summary>
    private (IReadOnlyList<TaskItem> Rows, IReadOnlyList<TaskItem> All, DateOnly Today, string Names, bool CanAdd)? _drawn;

    /// <param name="quiet">[S-22621] A tick or a sync spoke, no hand and no setting: the same tasks as last time are drawn already.</param>
    private void Render(bool quiet = false)
    {
        if (_detached)
        {
            return;
        }

        UpdateStatus();
        Retitle();

        // One "today" per render, so a list drawn across midnight cannot disagree with itself.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var all = Rows(today);

        // [S-22082] Its phrase counts the whole list, not what a search or a filter's screen leaves.
        Head.CountPhrase(all is { Count: > 0 } ? TaskSpec.Phrase(Strings.Current, all, today, TimeZoneInfo.Local, PartRules.Shows(_config, TasksPart.DueDate)) : null);
        RollUp(all, today);

        // [S-18850] The head's search: the tasks whose title holds every word typed (root [S-18804]), in their order.
        var rows = all is null ? null : HeadSearch.Filter(all, Head.Query, t => [t.Title]);

        if (rows is null)
        {
            Show(IsLocal
                ? NoLocalList
                : Merged ? (_reads.Count > 0 || _config.Source != TaskSource.Account ? MergedScreen : _screen)
                : _feed is { Failure: not null } ? Failed
                : _feed is not null ? Fetching
                : _screen);
            return;
        }

        var plan = Plan(rows.Count);
        var names = string.Join('\n', _listNames.Select(n => n.Key + '\t' + n.Value));
        if (quiet && rows.Count > 0 && _screen == ListShown && _drawn is { } drawn && drawn.Today == today && drawn.Names == names && drawn.CanAdd == CanAdd
            && plan == _drawnPlan && drawn.Rows.SequenceEqual(rows) && drawn.All.SequenceEqual(all!))
        {
            return;
        }

        _drawn = (rows, all!, today, names, CanAdd);
        _screen = ListShown;
        _displayed = rows;
        _drawnPlan = plan;
        var items = Items(rows, today, plan);
        _list.Show(items, plan, _area, DateTimeOffset.Now);
        _small.Show(TaskSpec.Face(Strings.Current, all!, rows.Count == all!.Count ? items : Items(all, today, plan), today, TimeZoneInfo.Local, PartRules.Shows(_config, TasksPart.DueDate), _config.RowsShown.Density ?? Themia.Sdk.Items.ItemDensity.Compact, CanAdd));

        UpdateStatus();

        if (rows.Count == 0)
        {
            ShowState(Stated(KitScreenKind.Empty, all!.Count > 0 ? Str.Kit_HeadNoMatch.Text() : EmptyListText()));
        }
        else
        {
            _state.Hide();
        }
    }

    /// <summary>
    /// [S-20166] [S-22087] Rolled up, the head says the open card's phrase; a bar with no room for a title's letters stands on its glyph and its number.
    /// </summary>
    private void RollUp(IReadOnlyList<TaskItem>? all, DateOnly today)
    {
        if (Head.Phrase is { } phrase && all is not null)
        {
            var (number, words) = TaskSpec.RolledNumber(Strings.Current, all, today, TimeZoneInfo.Local, PartRules.Shows(_config, TasksPart.DueDate));
            if (_area.Width <= 0 || _area.Width >= HeadForms.LeastTitle + (2 * FamilySpace.Inset))
            {
                Head.Overview(TaskSpec.Rolled(Strings.Current, phrase, number));
                return;
            }

            Head.Overview(Glyphs.Task, number, words);
            return;
        }

        Head.Overview(Glyphs.Task, null, static _ => string.Empty);
    }

    /// <summary>[S-780] [S-7037] The kit's check ladder for the slot the card gave this view, and the rows there are to show.</summary>
    private KitPlan Plan(int count) => KitChecks.Plan(
        _area,
        TaskSpec.Spec,
        new KitChoices((ListNamesShown ? KitShow.Subtitle : KitShow.None) | (PartRules.Shows(_config, TasksPart.DueDate) ? KitShow.When : KitShow.None))
        {
            CanAdd = CanAdd,
            Rows = _config.RowsShown,
        });

    /// <summary>[S-663] A new slot: re-lay the rows only when the ladder lands somewhere else.</summary>
    public void ApplySize(WidgetArea area)
    {
        // [S-18801] The rows and the add row are planned under the head: on the whole card the add row stood its band below the foot.
        Sized(_frame.Size(area));
    }

    /// <summary>The slot beside the head: the rows laid in it.</summary>
    private void Sized(WidgetArea body)
    {
        _area = body;
        if (Ready)
        {
            if (Plan(_displayed.Count) != _drawnPlan)
            {
                Render();
            }
        }
        else
        {
            _list.Clear(Plan(0));
        }
    }

    /// <summary>[S-12481] The busy ring and the warning, the status over the content's top end.</summary>
    private void UpdateStatus()
    {
        var busy = HeldFeeds.Any(f => f.Busy) || _screen().Kind == KitScreenKind.Loading;

        // [S-615] The one stale rule ([S-7042]): the widget's own note (a list on this PC that could
        // not be saved, a change the provider refused), then the failed refresh with when the list is from.
        string[] notes =
        [
            .. _config.Source != TaskSource.Account && _local?.Problem is { } note ? [note] : (string[])[],
            .. HeldFeeds.Select(f => f.WriteProblem).OfType<string>().Distinct(StringComparer.Ordinal),
        ];
        var lines = Ready ? [.. notes, .. KitFreshness.Lines(Strings.Current, Outcomes(), DateTimeOffset.Now)] : notes;

        _status.Show(lines, busy);
    }

    /// <summary>[S-7516] Whether the account shown has importance, so "Important only" applies ([S-611]).</summary>
    private bool Importance => Merged ? _reads.Any(r => TasksConfig.HasImportance(r.Account.Provider)) : TasksConfig.HasImportance(_account?.Provider);

    /// <summary>[S-615] [S-18858] The account list's last refresh as the kit's outcome (one per account over several lists); none for a list on this PC.</summary>
    private IReadOnlyList<KitOutcome> Outcomes()
        => Merged ? MergedOutcomes()
        : IsLocal || _feed is not { } feed ? [] : TaskFreshness.Outcomes(_account?.Label ?? string.Empty, feed.Loaded, feed.Failure, feed.FetchedAt);

    private string EmptyListText()
    {
        // [S-611] A filter that leaves nothing says so, rather than "all done".
        if (_config.Filter(today: false, Importance).Narrows)
        {
            return TasksStr.WidgetsC_Tasks_NoMatch.Text();
        }

        if (TodayShown)
        {
            return TasksStr.WidgetsC_Tasks_NothingDueToday.Text();
        }

        return (_config.ShowCompleted ? TasksStr.WidgetsC_Tasks_ListEmpty : TasksStr.WidgetsC_Tasks_AllDone).Text();
    }

    /// <summary>Say what is actually true, because every one of these needs a different action ([S-181]).</summary>
    private void Show(Func<KitScreen> screen)
    {
        _screen = screen;

        // No list, so nothing to rename or add to.
        _list.Clear(Plan(0));
        _displayed = [];
        _drawnPlan = null;
        _small.Show(new Themia.Sdk.Lists.ListFace { Glyph = Glyphs.Task });
        UpdateStatus();

        var shown = screen();
        if (shown.Kind == KitScreenKind.NoAccounts)
        {
            _state.Hide();
            return;
        }

        ShowState(shown);
    }

    /// <summary>A failure in the user's words: the network state, else what the provider said.</summary>
    private static string Explain(AccountException? failure) => failure?.Error switch
    {
        null => TasksStr.WidgetsC_Tasks_ReadFailed.Text(),
        AccountError.SignInRequired => TasksStr.WidgetsC_Tasks_ThisAccountNeedsSignIn.Text(),
        AccountError.Forbidden => TasksStr.WidgetsC_Tasks_Error_Forbidden.Text(),
        AccountError.NotFound => TasksStr.WidgetsC_Tasks_Error_NotFound.Text(),
        AccountError.UnknownAccount => TasksStr.WidgetsC_OneDrive_AccountGone.Text(),
        _ => FetchState.Message(failure.ToFetchStatus()) is { Length: > 0 } message ? message : TasksStr.WidgetsC_Tasks_ReadFailed.Text(),
    };

    /// <summary>[S-617] A state on the kit's panel, with its way out (the Accounts link, Retry, Start a list).</summary>
    private void ShowState(KitScreen screen)
    {
        // WR-44, WR-46: the message base in place of the list.
        _state.Show(screen);
    }

    /// <summary>[S-604] Start a list on this PC: the one it had if that still exists, else the first, else a new one.</summary>
    private void StartLocalList()
    {
        if (_service is null)
        {
            return;
        }

        _config.Source = TaskSource.Local;
        _config.LocalListIds = [_service.Local.Ensure(_config.LocalListIds.FirstOrDefault(), TasksStr.Todo_LocalLists_DefaultName.Text())];
        _surface?.RequestSave();
        Resubscribe();
        Rebind();
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _frame.Detach();
        _list.Detach();
        RowLights.Clear();
        _links.Leave();
        _detached = true;
        _bindGeneration++;
        Strings.Changed -= OnLanguage;

        _state.Detach();
        _status.Detach();

        _tick.Dispose();

        ReleaseFeed();

        if (_service is not null)
        {
            _service.AccountsChanged -= OnAccountsChanged;
            _service.Local.Changed -= OnLocalChanged;
            _service = null;
        }

        _local = null;

        _ticker = null;
        _surface?.RequestTextInput(false);
    }
}
