using Themia.App.Services.Accounts;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24079]..[S-24081] Today's calendar as a desktop icon.</summary>
public sealed class DeskCalendarTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    private static CalendarEvent Event(DateTimeOffset start, string subject = "Standup")
        => new() { Id = "e", Subject = subject, Start = start, End = start.AddMinutes(30) };

    private static DeskThingFace Face(CalendarEvent? next, IReadOnlyList<string>? problems = null, bool old = false)
        => DeskThings.Calendar(Locale.En, DeskThings.Calendar(Locale.En), next, problems ?? [], old, Now, TimeZoneInfo.Utc);

    [Fact]
    public void S24079_the_date_stands_without_an_account()
    {
        var face = Face(null, ["No account"]);
        var leaf = Assert.IsType<LeafTile>(face.Shows);
        Assert.Equal(("Dec", "26"), (leaf.Head, leaf.Body));
        Assert.Equal((DeskThingState.Here, false), (face.State, face.Dim));
        Assert.Empty(face.Words);
        Assert.Equal("No account", face.Tip[^1]);
    }

    [Fact]
    public void S24079_an_event_is_on_the_label_on_its_own_day_only()
    {
        var today = Face(Event(Now.AddHours(2)));
        Assert.Contains("Standup", today.Fact, StringComparison.Ordinal);
        Assert.DoesNotContain("Standup", today.Words[^1].Text, StringComparison.Ordinal);
        Assert.Contains("11:00", today.Words[^1].Text, StringComparison.Ordinal);

        var tomorrow = Face(Event(Now.AddDays(1)));
        Assert.Empty(tomorrow.Words);
        Assert.Contains("Standup", tomorrow.Tip);

        Assert.Equal("Now", Face(Event(Now.AddMinutes(-5))).Words[^1].Text);
        Assert.True(Face(Event(Now.AddHours(2)), old: true).Dim);
    }

    [Fact]
    public void S24080_a_name_is_cut_a_letter_at_a_time_and_never_to_a_stump()
    {
        Assert.Equal(["Design review", "Design revie\u2026", "Design revi\u2026", "Design rev\u2026", "Design re\u2026", "Design r\u2026", "Design\u2026"], DeskThings.Cuts("Design review", 5).Take(7));
        Assert.Equal(["Ski"], DeskThings.Cuts("Ski", 5));
        Assert.Equal("Caf\u00E9\u2026", DeskThings.Cuts("Caf\u00E9s", 4).Last());
    }

    [Fact]
    public void S24079_a_stored_calendar_is_always_the_one_there_is_of_an_account_that_can_be_one()
    {
        var thing = new DeskThing { Kind = DeskThingKind.Calendar, Id = "other", Which = "a\nb" };
        Assert.True(thing.Repair([]));
        Assert.Equal((DeskThings.CalendarId, null), (thing.Id, thing.Which));
        Assert.Equal(["work"], DeskThings.Accounts(DeskThings.Calendar(Locale.En, ["work"])));
        Assert.Empty(DeskThings.Accounts(DeskThings.Calendar(Locale.En, ["work", "home"])));
        Assert.False(DeskThings.Same(DeskThings.Calendar(Locale.En, ["work"]), DeskThings.Calendar(Locale.En)));
    }

    [Theory]
    [InlineData("google", "a@example.com", "https://calendar.google.com/calendar/?authuser=a%40example.com")]
    [InlineData("microsoft", "a@outlook.com", "https://outlook.live.com/calendar/")]
    [InlineData("microsoft", "a@example.com", "https://outlook.office.com/calendar/")]
    [InlineData("caldav", "a@example.com", null)]
    public void S24081_a_calendars_page_is_its_providers_and_may_be_launched(string provider, string address, string? page)
    {
        var id = provider switch { "google" => HostProviders.Google, "microsoft" => HostProviders.Microsoft, _ => new Themia.Sdk.ProviderId(provider) };
        Assert.Equal(page, CalendarLinks.Page(new AccountInfo("id", id, address, "", null, null, null)));
        Assert.True(page is null || CalendarLinks.IsLaunchable(page));
    }
}
