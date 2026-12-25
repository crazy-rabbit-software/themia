using System.Text.Json;
using Themia.Core.Office;
using Themia.Core.Sync;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23350] An event's notes: the organiser's words, plain, without what a meeting service adds.</summary>
public sealed class EventNotesTests
{
    private const string Teams = """
        ________________________________________________________________________________
        Microsoft Teams meeting
        Join: https://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0
        Meeting ID: 312 445 910 22
        Passcode: aB3x9q
        ________________________________
        Need help? | System reference
        For organizers: Meeting options
        """;

    private const string Zoom = """
        Ana Silva is inviting you to a scheduled Zoom meeting.

        Topic: Design review
        Join Zoom Meeting
        https://us02web.zoom.us/j/81234567890?pwd=x

        Meeting ID: 812 3456 7890
        One tap mobile
        +41432107108,,81234567890# Switzerland
        """;

    private const string Meet = """
        -::~:~::~:~:~:~:~:~:~:~:~:~:~:~:~:~:~::~:~::-
        Mit Google Meet teilnehmen: https://meet.google.com/abc-defg-hij
        Oder per Telefon: (CH) +41 43 430 65 00
        Bitte bearbeite diesen Abschnitt nicht.
        -::~:~::~:~:~:~:~:~:~:~:~:~:~:~:~:~:~::~:~::-
        """;

    [Theory]
    [InlineData(Teams)]
    [InlineData(Zoom)]
    [InlineData(Meet)]
    [InlineData("-- Do not delete or change any of the following text. --\n\nJoin Webex meeting\nMeeting number: 123")]
    [InlineData("https://meet.google.com/abc-defg-hij")]
    [InlineData("Zoom link: https://zoom.us/j/123456")]
    [InlineData("  \r\n \u00a0 ")]
    [InlineData("<html><body><div><br></div></body></html>")]
    [InlineData(null)]
    public void S23350_what_only_a_service_wrote_is_no_note(string? raw) => Assert.Null(EventNotes.Of(raw));

    [Fact]
    public void S23350_the_organisers_words_before_and_behind_a_services_part_stay()
    {
        Assert.Equal("Bring the new flow.\nTwo open questions.", EventNotes.Of($"Bring the new flow.\r\n\r\nTwo open questions.\r\n\r\n{Teams}"));
        Assert.Equal("Agenda\nBudget", EventNotes.Of($"Agenda\n{Meet}\nBudget"));
        Assert.Equal("Agenda", EventNotes.Of($"Agenda\n\n{Zoom}"));

        // A link of its own line costs the lines behind it nothing.
        Assert.Equal("Agenda: budget, hiring", EventNotes.Of("https://zoom.us/j/123456\nMeeting ID: 123 456\nAgenda: budget, hiring"));

        // Cut off by the provider in the middle of the service's part.
        Assert.Equal("Agenda", EventNotes.Of("Agenda\r\n________________\r\nMicrosoft Teams-Besprechung\r\nAuf dem Computer, in der mob"));
    }

    [Fact]
    public void S23350_markup_and_entities_are_read_and_a_less_than_is_none()
    {
        Assert.Equal("Agenda\nBudget & hiring\nPlan", EventNotes.Of("<p>Agenda</p><ul><li>Budget &amp; hiring</li>\n<li><a href=\"https://x.example\">Plan</a></li></ul>"));
        Assert.Equal("Agenda\nBudget", EventNotes.Of("<b>Agenda</b>\nBudget"));
        Assert.Equal("cost < 5 and size > 3, R&D", EventNotes.Of("cost < 5 and size > 3, R&amp;D"));
        Assert.Equal("The plan is here", EventNotes.Of("The plan<https://x.example/a?b=c> is here"));
    }

    [Fact]
    public void S23350_long_notes_are_kept_to_a_whole_word()
    {
        var notes = EventNotes.Of(string.Concat(Enumerable.Repeat("words of the agenda ", 200)))!;
        Assert.True(notes.Length <= EventNotes.Most);
        Assert.EndsWith("a\u2026", notes.Replace("agenda\u2026", "a\u2026", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void S23350_every_provider_gives_them_and_the_store_keeps_them()
    {
        var graph = OfficeWire.FromGraph(JsonSerializer.Deserialize("""{"id":"1","isAllDay":false,"start":{"dateTime":"2026-10-04T09:00:00"},"end":{"dateTime":"2026-10-04T10:00:00"},"bodyPreview":"Bring the deck."}""", OfficeJsonContext.Default.GraphEvent)!)!;
        var google = OfficeWire.FromGoogle(JsonSerializer.Deserialize("""{"id":"1","start":{"date":"2026-10-04"},"end":{"date":"2026-10-05"},"description":"Bring<br>the deck."}""", OfficeJsonContext.Default.GoogleEvent)!)!;
        var ics = Assert.Single(IcsEvents.Read("BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\nUID:1\r\nDTSTART:20261004T090000Z\r\nDTEND:20261004T100000Z\r\nDESCRIPTION:Bring\\nthe deck\\, please\r\nEND:VEVENT\r\nEND:VCALENDAR", new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc));
        Assert.Equal(["Bring the deck.", "Bring\nthe deck.", "Bring\nthe deck, please"], new[] { graph, google, ics }.Select(e => e.Notes));
        Assert.Equal(google.Notes, OfficeShelves.Restore(OfficeShelves.Store(google)).Notes);
    }
}
