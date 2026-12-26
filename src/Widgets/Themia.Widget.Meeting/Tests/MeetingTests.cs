using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.Core.Accounts;
using Themia.Core.Settings;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Meeting.Tests;

/// <summary>[S-16960] [S-16964] Which meeting a Meeting shows, the old Next meeting replaced in place, its page without an account.</summary>
public sealed class MeetingTests
{
    private static readonly DateTimeOffset Today = new(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Today.AddHours(10).AddMinutes(18);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static EventScope Scope(DateTimeOffset now) => new(now, Utc, Locale.En, _ => null, _ => null);

    private static CalendarEvent At(string subject, double hour, double minutes = 30, string? join = null) => new()
    {
        Id = subject,
        Subject = subject,
        Start = Today.AddHours(hour),
        End = Today.AddHours(hour).AddMinutes(minutes),
        AccountId = "a",
        JoinUrl = join,
    };

    private static readonly CalendarEvent[] Day =
    [
        At("Standup", 9, 15),
        At("Design review", 10.5, 60, "https://teams.microsoft.com/l/meetup-join/x"),
        At("Declined", 12, 60) with { Declined = true },
        At("1:1", 14),
        At("Planning", 33.5),
        At("Next week", 24 * 8),
        CalendarEvent.AllDayEvent("holiday", "Holiday", DateOnly.FromDateTime(Today.DateTime), DateOnly.FromDateTime(Today.DateTime).AddDays(1)),
    ];

    private static string[] Subjects(IEnumerable<CalendarEvent> events) => [.. events.Select(e => e.Subject)];

    [Fact]
    public void S16960_a_meeting_shows_the_next_one_or_the_one_picked_while_it_is_not_over()
    {
        Assert.Equal("Design review", MeetingItems.Pick(Day, new MeetingConfig(), Now, Utc)!.Subject);

        var planning = Day.Single(e => e.Subject == "Planning");
        var picked = new MeetingConfig { Pick = MeetingPick.Chosen, Chosen = MeetingItems.Id(planning) };
        Assert.Equal("Planning", MeetingItems.Pick(Day, picked, Now, Utc)!.Subject);

        // Over: the next one again.
        Assert.Equal("Next week", MeetingItems.Pick(Day, picked, planning.End.AddMinutes(1), Utc)!.Subject);
        var standup = new MeetingConfig { Pick = MeetingPick.Chosen, Chosen = MeetingItems.Id(Day[0]) };
        Assert.Equal("Design review", MeetingItems.Pick(Day, standup, Now, Utc)!.Subject);
        Assert.Equal(["Holiday", "Design review", "1:1", "Planning", "Next week"], Subjects(MeetingItems.Upcoming(Day, Now, Utc)));

        // A picked one without its id is the next one, loudly.
        var bad = new MeetingConfig { Pick = MeetingPick.Chosen };
        Assert.NotEmpty(bad.Repair());
        Assert.Equal(MeetingPick.Next, bad.Pick);
    }

    [Fact]
    public void S23352_whole_days_are_next_only_where_no_event_with_a_time_comes_first()
    {
        static CalendarEvent Whole(string name, int day, int days = 1) => CalendarEvent.AllDayEvent(name, name, DateOnly.FromDateTime(Today.DateTime).AddDays(day), DateOnly.FromDateTime(Today.DateTime).AddDays(day + days));
        string? Next(params CalendarEvent[] events) => MeetingItems.Pick(events, new MeetingConfig(), Now, Utc)?.Subject;

        Assert.Equal("Trip", Next(Whole("Trip", 1), At("Later", 72)));
        Assert.Equal("Call", Next(Whole("Trip", 1), At("Call", 24 + 9)));
        Assert.Equal("Later", Next(Whole("Holiday", 0), At("Later", 72)));
        Assert.Equal("Holiday", Next(Whole("Holiday", -1, 2)));
        Assert.Null(Next(Whole("Gone", -1), Whole("No", 1) with { Declined = true }));

        // One picked stays until its last day is over.
        var trip = Whole("Trip", 0, 2);
        var picked = new MeetingConfig { Pick = MeetingPick.Chosen, Chosen = MeetingItems.Id(trip) };
        Assert.Equal("Trip", MeetingItems.Pick([trip, At("Call", 34)], picked, Now.AddDays(1), Utc)!.Subject);
        Assert.Equal("Later", MeetingItems.Pick([trip, At("Later", 72)], picked, Now.AddDays(2), Utc)!.Subject);
    }

    [Fact]
    public void S16964_a_placed_next_meeting_becomes_a_meeting_showing_the_next_one()
    {
        var config = Assert.IsType<MeetingConfig>(ConfigJson.Read("NextMeeting", """{ "kind": "nextMeeting", "hiddenDetails": ["place"], "accountIds": ["a"] }"""));
        Assert.Equal((MeetingPick.Next, false, "a"), (config.Pick, Themia.Sdk.Parts.PartRules.Shows<MeetingDetail>(config, MeetingDetail.Place), config.AccountIds.Single()));
    }

    /// <summary>One calendar account signed in, its calendars never read; or none.</summary>
    private sealed class Office(bool account = true) : IOfficeSource
    {
        public event Action? Changed { add { } remove { } }

        public IReadOnlyList<AccountInfo> Accounts(FeatureId feature) => account ? [new("a", HostProviders.Google, "a@example.com", "Work", null, null, null)] : [];

        public Task<Synced<IReadOnlyList<CalendarEvent>>> EventsAsync(CalendarTarget target, DateTimeOffset from, DateTimeOffset to, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<CalendarInfo>>> CalendarsAsync(string accountId, bool force, CancellationToken cancellation)
            => new TaskCompletionSource<Synced<IReadOnlyList<CalendarInfo>>>().Task;

        public Task<Synced<IReadOnlyList<Birthday>>> BirthdaysAsync(string accountId, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<Contact>>> ContactsAsync(string accountId, int max, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation) => throw new NotSupportedException();
    }

    [Fact]
    public void S16960_with_no_account_nothing_picks_among_meetings()
    {
        string[] Single(IOfficeSource office)
        {
            var menu = new WidgetMenuLines(() => { });
            MeetingMenu.Lines(menu, new MeetingConfig(), office);
            return [.. menu.Lines.Select(l => l.Text)];
        }

        Assert.Contains(MeetingStr.Meetings_Which.Text(), Single(new Office()));
        Assert.DoesNotContain(MeetingStr.Meetings_Which.Text(), Single(new Office(account: false)));
        Assert.DoesNotContain(Str.Items_Parts.Text(), Single(new Office()));
    }
}
