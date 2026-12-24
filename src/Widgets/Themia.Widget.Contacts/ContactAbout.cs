using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Contacts;

/// <summary>[S-21667] The next meeting with a person in the schedule's words: what, in how long ("in 18m"), at what time and where.</summary>
public sealed record ContactMeeting(string Subject, string In, string Clock, string Place)
{
    /// <summary>"in 18m · 11:00 AM"; a meeting that runs or is days away says it the same way.</summary>
    public string When => In + ScheduleWords.Dot + Clock;
}

/// <summary>[S-21667] The last mail from a person in words: its subject, its age ("4m"), its first words.</summary>
public sealed record ContactMail(string Subject, string Age, string Preview);

/// <summary>
/// [S-21667] What the desktop's calendar and mail already hold about a person, joined by their mail addresses. It only looks at what it is handed: the
/// calendar and mail widgets' own copy; without one there is nothing to say. Pure.
/// </summary>
public static class ContactAbout
{
    /// <summary>How far ahead a meeting is looked for.</summary>
    public static readonly TimeSpan Ahead = TimeSpan.FromDays(7);

    /// <summary>The person's addresses, as they are compared: any case, no blanks.</summary>
    private static HashSet<string> Addresses(Contact person)
        => new(new[] { person.Email }.Concat(person.OtherEmails).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a!.Trim()), StringComparer.OrdinalIgnoreCase);

    /// <summary>The next meeting this person organizes that is not over: within <see cref="Ahead"/>, not all day, not declined; null for none.</summary>
    public static CalendarEvent? NextMeeting(Contact person, IEnumerable<CalendarEvent> held, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(held);
        var addresses = Addresses(person);
        return addresses.Count == 0 ? null : held
            .Where(e => e is { AllDay: false, Declined: false, OrganizerAddress: { } by } && e.End > now && e.Start <= now + Ahead && addresses.Contains(by.Trim()))
            .OrderBy(e => e.Start)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    /// <summary>The newest mail from any of this person's addresses; null for none, and one with no time is none.</summary>
    public static MailMessage? LastMail(Contact person, IEnumerable<MailMessage> held)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(held);
        var addresses = Addresses(person);
        return addresses.Count == 0 ? null : held
            .Where(m => m.Received is not null && addresses.Contains(m.FromAddress.Trim()))
            .MaxBy(m => m.Received);
    }

    /// <summary>"Design review", "in 18m", "11:00 AM", "Room 4.12"; one that runs is "now".</summary>
    public static ContactMeeting Say(CalendarEvent meeting, DateTimeOffset now, TimeZoneInfo zone, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return new ContactMeeting(
            string.IsNullOrWhiteSpace(meeting.Subject) ? ContactsStr.Contacts_Row_Meeting.Text(locale) : meeting.Subject.Trim(),
            ScheduleWords.When(locale, meeting, now, zone),
            ScheduleWords.Clock(locale, meeting.Start, zone),
            meeting.Location?.Trim() ?? string.Empty);
    }

    /// <summary>The mail's subject, its age and its first words on one run of text.</summary>
    public static ContactMail Say(MailMessage mail, DateTimeOffset now, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(mail);
        return new ContactMail(
            mail.SubjectLine,
            mail.Received is { } at ? Themia.Sdk.Kit.KitText.Compact(locale, at, now) : string.Empty,
            string.Join(' ', mail.Preview.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    }
}
