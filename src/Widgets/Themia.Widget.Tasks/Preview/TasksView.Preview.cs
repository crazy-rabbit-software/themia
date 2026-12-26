using Themia.App.Services.Tasks;
using Themia.App.Shell.Gallery;
using Themia.Core.Accounts;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Sdk.Samples;
using Themia.Widget.Tasks;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>tasks</c> is the sample (<see cref="ShowSampleAsync"/>); <c>few</c>, <c>empty</c>
/// and <c>done</c> other lists on this PC held in memory. <c>stale</c> is an
/// account's list held from 20 minutes ago whose last refresh failed (no network), through a fixture
/// feed that asks nothing; <c>failed</c> the same failure with nothing held (its "Retry");
/// <c>nolocal</c> a list on this PC that is gone (its "Start a list"); <c>caldav</c> a CalDAV account's
/// list ([S-621]: read-only, no add row, a due date, a high-priority task and one finished). [S-18850] The head's <c>search</c>
/// open, <c>searching</c> with words typed, <c>searchClosed</c> typed in and closed again, <c>title</c> the list's name being
/// renamed, each over the sample. [S-18855] <c>every</c>: three accounts merged, sorted by due date, each row's list name (two
/// accounts' lists both called "Tasks" say their account instead), a CalDAV account's rows read-only, the add row to the first
/// account that takes tasks. [S-24563] <c>picker</c>, the title bar's picker open over three accounts (one to sign in again) and this
/// PC, and <c>pickerMany</c>, over an account of many lists with words typed in its search box.
/// </summary>
internal sealed partial class TasksView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "few", "empty", "done", "stale", "failed", "nolocal", "caldav", "adding", "typing", "renaming", "search", "searching", "searchClosed", "title", "every", "everyPc", "picker", "pickerMany"];

    /// <summary>Words wider than any row, typed into a box: they scroll in it, never wrap it taller.</summary>
    private const string LongWords = "Pick up the parcel from the post office before it closes at six";

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "every")
        {
            ShowEverySample();
            return Task.CompletedTask;
        }

        // [S-20042] The accounts and a list on this PC, merged.
        if (state == "everyPc")
        {
            ShowEverySample();
            _config.Source = TaskSource.Both;
            _config.LocalListIds = [];
            _local = new MemoryTaskLists([new LocalTaskList("pc", "Shopping", [new("p1", "Buy milk", false), new("p2", "Bring the bottles back", false)])]);
            Render();
            return Task.CompletedTask;
        }

        if (state is "picker" or "pickerMany")
        {
            _ = ShowSampleAsync();
            return ShowPickerAsync(many: state == "pickerMany");
        }

        if (state == "nolocal")
        {
            _config.Source = TaskSource.Local;
            _config.LocalListIds = ["gone"];
            _feed = null;
            _local = new MemoryTaskLists([]);
            _localListId = null;
            Render();
            return Task.CompletedTask;
        }

        if (state == "caldav")
        {
            var today = SampleDay.Today;
            string Day(int days) => TaskStamp.OfDay(today.AddDays(days)).Wire();

            _config.Source = TaskSource.Account;
            _config.AccountIds = ["preview-account"];
            _config.SetLists("preview-account", ["preview-account-list"]);
            _config.ListName = "Household";
            _config.ShowCompleted = true;
            _local = null;
            _localListId = null;
            _feed = new PreviewTaskFeed(
            true,
            [
                new("c1", "preview-account-list", "Take the recycling out", false, DueRaw: Day(0)),
                new("c2", "preview-account-list", "Renew the bike insurance", false, Important: true, DueRaw: Day(3)),
                new("c3", "preview-account-list", "Descale the kettle", false, DueRaw: Day(-1)),
                new("c4", "preview-account-list", "Fix the bathroom tap", false),
                new("c5", "preview-account-list", "Order birthday present", true, CompletedOn: TaskStamp.At(SampleDay.MinutesAgo(90))),
            ],
            SampleDay.Now,
            readOnly: true);
            Render();
            return Task.CompletedTask;
        }

        if (state is "stale" or "failed")
        {
            _config.Source = TaskSource.Account;
            _config.AccountIds = ["preview-account"];
            _config.SetLists("preview-account", ["preview-account-list"]);
            _config.ListName = "Errands";
            _config.ShowCompleted = false;
            _local = null;
            _localListId = null;
            _feed = new PreviewTaskFeed(
            state == "stale",
            [
                new("a1", "preview-account-list", "Pick up the parcel", false),
                new("a2", "preview-account-list", "Water the plants", false),
                new("a3", "preview-account-list", "Send the invoice", false),
            ],
            SampleDay.MinutesAgo(20));
            Render();
            return Task.CompletedTask;
        }

        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        // Held open without the keys: a render's cards each show their box.
        if (state is "search" or "searching" or "searchClosed" or "title")
        {
            _ = ShowSampleAsync();
            if (state == "title")
            {
                RenameInHead(Head.Title);
                return Task.CompletedTask;
            }

            Head.OpenSearch(state == "search" ? string.Empty : "the", takeKeys: false);
            if (state == "searchClosed")
            {
                Head.CloseSearch();
            }

            return Task.CompletedTask;
        }

        // [S-13950] The inline boxes over the sample: the add row open (empty, then with words longer than
        // the row), a row's title renamed in place.
        if (state is "adding" or "typing" or "renaming")
        {
            _ = ShowSampleAsync();
            if (state == "renaming" && _displayed.Count > 0)
            {
                _list.BeginRename(Items(_displayed, DateOnly.FromDateTime(DateTime.Now), Plan(_displayed.Count))[0]);
            }
            else
            {
                _list.BeginAdd(state == "typing" ? LongWords : string.Empty);
            }

            return Task.CompletedTask;
        }

        LocalTask[]? tasks = state switch
        {
            "few" => [new("t1", "Pick up the parcel", false), new("t2", "Water the plants", false)],

            // [S-784] Finished tasks shown, under their heading.
            "done" =>
            [
                new("t1", "Pick up the parcel", false),
                new("t2", "Water the plants", true),
                new("t3", "Send the invoice", false),
                new("t4", "Call Grandma", true),
                new("t5", "Back up the laptop", false),
            ],
            "empty" => [],
            _ => null,
        };

        if (tasks is null)
        {
            return Task.CompletedTask;
        }

        ShowLocalSample(tasks, showCompleted: state == "done");
        return Task.CompletedTask;
    }

    /// <summary>The picker open over sample lists once the card is laid out; a pick changes nothing.</summary>
    private async Task ShowPickerAsync(bool many)
    {
        for (var i = 0; i < 20 && (XamlRoot is null || ActualWidth <= 0); i++)
        {
            await Task.Delay(50).ConfigureAwait(true);
        }

        TaskPickAccount[] accounts =
        [
            new("work", "Work", [new("w1", "Tasks", true), new("w2", "Invoices", false), .. many ? Enumerable.Range(1, 14).Select(i => new TaskListInfo("m" + i, "Project " + i, false)) : []]),
            new("home", "Home", [new("h1", "My Tasks", true), new("h2", "Groceries", false)]),
            new("cloud", "Nextcloud", null, TasksStr.WidgetsC_Tasks_Settings_List_SignInAgain.Text()),
        ];
        _picker.Show(TaskPicks.Lines((TasksConfig)_config.Clone(), accounts, _local?.Lists ?? [], writable: true, static () => { }, static () => string.Empty), many ? "home" : string.Empty);

        // What is typed reaches the lines a moment after the menu opened.
        await Task.Delay(300).ConfigureAwait(true);
    }

    /// <summary>
    /// [S-18855] Three sample accounts over every account, held in the view alone: Work (Microsoft) and Home (Google) each
    /// with a default list called "Tasks", Nextcloud (CalDAV, read-only) with "Household"; nothing is ever asked.
    /// </summary>
    private void ShowEverySample()
    {
        var today = SampleDay.Today;
        string Day(int days) => TaskStamp.OfDay(today.AddDays(days)).Wire();

        _bindGeneration++;
        ReleaseFeed();
        _feed = null;
        if (_service is { } real)
        {
            // On a real host ([S-24557]) its service knows none of these feeds and would bind its own over them.
            real.AccountsChanged -= OnAccountsChanged;
            real.Local.Changed -= OnLocalChanged;
            _service = null;
        }

        _local = null;
        _localListId = null;
        _config.Source = TaskSource.Account;
        _config.AccountIds = [];
        _config.Lists = [];
        _config.ShowCompleted = false;

        AccountRead Read(TaskAccount account, string listId, string listName, IReadOnlyList<TaskItem> tasks)
            => new(account) { Feed = new PreviewTaskFeed(true, tasks, SampleDay.MinutesAgo(2), account.ReadOnly, account.Id, listId, [new TaskListInfo(listId, listName, true)]) };

        _reads =
        [
            Read(new("work", HostProviders.Microsoft, "Work", null), "w-tasks", "Tasks",
            [
                new("w1", "w-tasks", "Send the invoice", false, Important: true, DueRaw: Day(1)),
                new("w2", "w-tasks", "Book the team lunch", false),
                new("w3", "w-tasks", "Review the budget", false, DueRaw: Day(-1)),
            ]),
            Read(new("home", HostProviders.Google, "Home", null), "h-tasks", "Tasks",
            [
                new("h1", "h-tasks", "Pick up the parcel", false, DueRaw: Day(0)),
                new("h2", "h-tasks", "Water the plants", false),
            ]),
            Read(new("cloud", HostProviders.CalDav, "Nextcloud", null, ReadOnly: true), "n-house", "Household",
            [
                new("n1", "n-house", "Descale the kettle", false, DueRaw: Day(3)),
                new("n2", "n-house", "Fix the bathroom tap", false),
            ]),
        ];

        Render();
    }

    /// <summary>An account's list as a feed holds it after a refresh that failed; nothing is ever asked.</summary>
    private sealed class PreviewTaskFeed(
        bool loaded,
        IReadOnlyList<TaskItem> tasks,
        DateTimeOffset fetchedAt,
        bool readOnly = false,
        string accountId = "preview-account",
        string listId = "preview-account-list",
        IReadOnlyList<TaskListInfo>? lists = null) : ITaskFeed
    {
        public event Action? Changed { add { } remove { } }

        public string AccountId => accountId;

        public string ListId => listId;

        public bool ShowCompleted => false;

        public bool IsToday => false;

        public bool ReadOnly => readOnly;

        public TaskEdits Edits { get; } = new();

        public IReadOnlyList<TaskItem> Tasks => loaded ? tasks : [];

        public bool Loaded => loaded;

        public bool Busy => false;

        public Themia.Core.Accounts.AccountException? Failure { get; } = readOnly || lists is not null ? null : new(Themia.Core.Accounts.AccountError.Offline, "no network");

        public string? WriteProblem => null;

        public DateTimeOffset? FetchedAt => loaded ? fetchedAt : null;

        public IReadOnlyList<TaskListInfo>? Lists => lists;
    }
}
