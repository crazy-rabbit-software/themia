using Themia.Core.Office;
using Themia.Sdk.Samples;
using Themia.Core.Accounts;
using Themia.Core.Mail;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2053] The contacts' sample: the sample day's cast as the address book on the reserved
/// <c>.example</c> domain, never an account's people.
/// </summary>
internal sealed partial class ContactsView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        _feed.Held = SamplePeople();
        _query = string.Empty;
        Render();
        return Task.CompletedTask;
    }

    /// <summary>[S-2053] The sample cast as contacts.</summary>
    internal static IReadOnlyList<Contact> SamplePeople() => ContactRules.Merge([[
        .. SampleCast.Contacts.Select((p, i) => new Contact
        {
            Id = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
            Name = p.Name,
            JobTitle = p.JobTitle,
            Company = p.Company,
            Email = p.Email,
            Phone = p.Phone,
        }),
    ]]);
}

/// <summary>
/// [S-11850] [S-16973] The Contact's sample: Ana of the sample day's cast, with the design review she called and her mail about it, never an account's
/// people, calendar or mail.
/// </summary>
internal sealed partial class ContactView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        _feed.Held = ContactsView.SamplePeople();
        _sample = SampleAbout();
        Render();
        return Task.CompletedTask;
    }

    private static bool IsSampled(Contact person) => person.Name == SampleCast.Ana.Name;

    /// <summary>[S-21667] What the sample day holds about her: the review in eighteen minutes, her mail four minutes ago.</summary>
    private static (DateTimeOffset, IReadOnlyList<CalendarEvent>, IReadOnlyList<MailMessage>) SampleAbout()
    {
        var now = SampleDay.Now;
        var ana = SampleCast.Ana;
        return (now,
            [new CalendarEvent { Id = "sample-review", Subject = SampleSchedule.NextMeetingSubject, Start = now.AddMinutes(18), End = now.AddMinutes(18 + SampleSchedule.NextMeetingMinutes), Location = SampleSchedule.NextMeetingRoom, Organizer = ana.Name, OrganizerAddress = ana.Email }],
            [new MailMessage(SampleSchedule.WorkAccount, HostProviders.Microsoft, MailFolder.Inbox, "sample-mail", "Design review at 11", ana.Name, ana.Email, now.AddMinutes(-4), true, "Room 4.12, or join on Teams. I'll walk through the onboarding flow first.", string.Empty)]);
    }
}
