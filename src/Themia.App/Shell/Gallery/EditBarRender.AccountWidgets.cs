#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Services.Tasks;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20030] The account widgets' Accounts block over stand-in accounts: every account (<c>accounts-email</c>,
/// <c>-contacts</c>, <c>-calendar</c>, <c>-meeting</c>, <c>-tasks</c>), some of them with their calendars and task lists
/// under them (<c>-calendar-some</c>, <c>-calendar-lists</c>, <c>-tasks-some</c>), nobody signed in (<c>-email-none</c>, <c>-tasks-none</c>). A
/// Microsoft and a Google account, a mail server to sign in again, a calendar server (read-only tasks) and an account with
/// every category off. No account is real and nothing is asked of a server.
/// </summary>
internal static partial class EditBarRender
{
    private static async Task AccountWidgetShots(Grid screen, Ticker ticker, string outDir, string theme)
    {
        static PropsCard[] Card(string kind, string? config = null) => [new(new WidgetId(kind), 140, 160, 320, 220, true, Config: config)];
        const string Weather = """{"latitude":47.37,"longitude":8.54,"locationName":"Zurich"}""";
        var open = "w/" + Str.WidgetUi_AccountsLabel.Text();

        (PropsCard[] Layout, string Name, string? Click, bool SignedIn)[] cases =
        [
            (Card("email"), "accounts-email", open, true),
            (Card("contacts"), "accounts-contacts", open, true),
            (Card("calendar"), "accounts-calendar", open, true),
            (Card("meeting"), "accounts-meeting", open, true),
            (Card("tasks"), "accounts-tasks", open, true),
            (Card("calendar", """{"accountIds":["work"],"calendars":{"work":["c1","c2"]}}"""), "accounts-calendar-some", open, true),
            (Card("tasks", """{"source":"Both","accountIds":["work","dav"],"lists":{"work":["w1","w2"]}}"""), "accounts-tasks-some", open, true),
            (Card("calendar", """{"accountIds":["work"],"calendars":{"work":["c1","c2"]}}"""), "accounts-calendar-lists", open + "/" + Str.WidgetsA_Calendar_Settings_Calendars.Text(), true),
            (Card("tasks"), "accounts-tasks-layout", "tab:style" + TabThen + "style/w/" + PartGroups.Name(PartGroup.Details), true),
            (Card("contact"), "accounts-contact", open, true),
            (Card("calendarDay"), "content-day", "tab:content", true),
            // [S-20660] [S-20661] Refresh and its mark, on a widget of each cadence and on several's page.
            (Card("weatherNow", Weather), "refresh-weather", "tab:content", true),
            (Card("airQuality", Weather), "refresh-air", "tab:content", true),
            (Card("stock", """{"symbol":"MSFT","displayName":"Microsoft"}"""), "refresh-stock", "tab:content", true),
            (Card("rss", """{"feeds":[{"url":"https://a.example/feed","title":"A feed"}]}"""), "refresh-rss", "tab:content", true),
            (Card("email"), "refresh-email", "tab:content", true),
            (Card("calendar"), "refresh-calendar", "tab:content", true),
            ([.. Card("weatherNow", Weather), new(new WidgetId("weatherForecast"), 140, 420, 320, 160, true, Config: Weather), new(new WidgetId("rainNextHour"), 480, 160, 320, 160, true, Config: Weather)], "refresh-several", null, true),

            // [S-24372] The shared formats' lines and their mark, one open, and once on several's page.
            (Card("clock"), "formats-clock", "tab:content", true),
            (Card("clock"), "formats-clock-open", "w/timeFormat", true),
            (Card("cpuUptime"), "formats-uptime", "tab:content", true),
            ([.. Card("clock"), new(new WidgetId("calendar"), 140, 420, 320, 260, true), new(new WidgetId("weatherNow"), 480, 160, 320, 160, true, Config: Weather)], "formats-several", null, true),

            // [S-20385] The people to find are the ones a Contacts card beside it holds, the sample day's.
            ([.. Card("contact"), new(new WidgetId(PeopleKind), 140, 420, 320, 220, false)], "contact-person", "w/Person", true),
            (Card("email"), "accounts-email-none", open, false),
            (Card("tasks"), "accounts-tasks-none", open, false),
        ];

        foreach (var (layout, name, click, signedIn) in cases.Where(c => _case is null || c.Name == _case))
        {
            var accounts = signedIn ? StandInAccounts : [];
            var office = new StandInOffice(accounts);
            SettingsHost.StandIn(office, new StandInTasks(accounts), accounts);
            try
            {
                await SelectionShot(screen, ticker, layout, System.IO.Path.Combine(outDir, $"select-{theme}-{name}.png"), click).ConfigureAwait(true);
            }
            finally
            {
                SettingsHost.StandIn(null, null, null);
            }
        }
    }

    private static readonly IReadOnlyList<AccountInfo> StandInAccounts =
    [
        new("work", HostProviders.Microsoft, "alex@contoso.example", "Alex Wilber", "Work", null, null),
        new("home", HostProviders.Google, "alex@fabrikam.example", "Alex Wilber", "Home", null, null),
        new("mail", HostProviders.Imap, "alex@adatum.example", string.Empty, "Adatum mail", null, Str.Shell_Accounts_MailPasswordRefused.Text()),
        new("dav", HostProviders.CalDav, "alex@dav.example", string.Empty, "Family server", "https://dav.example/", null),
        new("club", HostProviders.Google, "club@fabrikam.example", "Club", null, null, null) { Off = FeatureSet.Of(AccountCategories.All) },
    ];

    private sealed class StandInOffice(IReadOnlyList<AccountInfo> accounts) : IOfficeSource
    {
        public event Action? Changed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<AccountInfo> Accounts(FeatureId feature) => [.. accounts.Where(a => a.Features.Has(feature))];

        public Task<Synced<IReadOnlyList<CalendarEvent>>> EventsAsync(CalendarTarget target, DateTimeOffset from, DateTimeOffset to, bool force, CancellationToken cancellation)
            => Task.FromResult(new Synced<IReadOnlyList<CalendarEvent>>([], FetchStatus.Empty, null, null));

        public Task<Synced<IReadOnlyList<CalendarInfo>>> CalendarsAsync(string accountId, bool force, CancellationToken cancellation)
            => Task.FromResult(new Synced<IReadOnlyList<CalendarInfo>>(
                accountId == "work" ? [new("c1", "Calendar", true, null), new("c2", "Team", false, null), new("c3", "Holidays", false, null)] : [new("d1", "Personal", true, null)],
                FetchStatus.Ok, null, null));

        public Task<Synced<IReadOnlyList<Birthday>>> BirthdaysAsync(string accountId, bool force, CancellationToken cancellation)
            => Task.FromResult(new Synced<IReadOnlyList<Birthday>>([], FetchStatus.Empty, null, null));

        public Task<Synced<IReadOnlyList<Contact>>> ContactsAsync(string accountId, int max, bool force, CancellationToken cancellation)
            => Task.FromResult(new Synced<IReadOnlyList<Contact>>([], FetchStatus.Empty, null, null));

        public Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation) => Task.FromResult(new Synced<byte[]>([], FetchStatus.Ok, null, null));
    }

    /// <summary>The accounts' task lists and two lists on this PC, to choose from only: no widget reads a task here.</summary>
    private sealed class StandInTasks(IReadOnlyList<AccountInfo> accounts) : ITaskSource, ILocalTaskLists
    {
        public event Action? AccountsChanged
        {
            add { }
            remove { }
        }

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<TaskAccount> Accounts { get; } =
            [.. accounts.Where(a => a.Features.Has(HostFeatures.Tasks)).Select(a => new TaskAccount(a.Id, a.Provider, a.Label, a.Problem, a.Provider == HostProviders.CalDav))];

        public ILocalTaskLists Local => this;

        public bool Writable => true;

        public string? Problem => null;

        public IReadOnlyList<LocalTaskList> Lists { get; } =
            [new("l1", "Shopping", [new("t1", "Milk", false), new("t2", "Bread", true)]), new("l2", "House", [])];

        public TaskAccount? Find(string? accountId) => Accounts.FirstOrDefault(a => a.Id == accountId);

        LocalTaskList? ILocalTaskLists.Find(string? id) => Lists.FirstOrDefault(l => l.Id == id);

        public Task<IReadOnlyList<TaskListInfo>> ListsAsync(string accountId, bool fresh = false)
            => Task.FromResult<IReadOnlyList<TaskListInfo>>(accountId == "work" ? [new("w1", "Tasks", true), new("w2", "Project", false), new("w3", "Reading", false)] : [new("h1", "My tasks", true)]);

        public ITaskFeed Acquire(string accountId, string listId, bool showCompleted) => throw new NotSupportedException();

        public void Release(ITaskFeed feed) => throw new NotSupportedException();

        public void Refresh(ITaskFeed feed, TimeSpan interval, bool force) => throw new NotSupportedException();

        public Task SetCompletedAsync(ITaskFeed feed, TaskItem task, bool completed) => throw new NotSupportedException();

        public Task RenameAsync(ITaskFeed feed, TaskItem task, string title) => throw new NotSupportedException();

        public Task RenameListAsync(string accountId, TaskListInfo list, string name) => throw new NotSupportedException();

        public Task DeleteAsync(ITaskFeed feed, TaskItem task) => throw new NotSupportedException();

        public Task<TaskItem?> CreateAsync(ITaskFeed feed, string title) => throw new NotSupportedException();

        public string Create(string baseName) => "l1";

        public string Ensure(string? preferred, string baseName) => "l1";

        public void Rename(string id, string name) => throw new NotSupportedException();

        public void Delete(string id) => throw new NotSupportedException();

        public void Update(string listId, Func<IReadOnlyList<LocalTask>, IReadOnlyList<LocalTask>> change) => throw new NotSupportedException();
    }
}
#endif
