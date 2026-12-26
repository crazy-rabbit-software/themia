using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Sdk.Schedule;

namespace Themia.Sdk.Devices;

/// <summary>[S-24079]..[S-24081] Today's calendar as a desktop icon: a leaf of today and, where there is one, the event that matters now.</summary>
public static partial class DeskThings
{
    /// <summary>The one id of the calendar's icon.</summary>
    public const string CalendarId = "calendar";

    /// <summary>The fewest letters of an event's name worth writing beside its time.</summary>
    private const int LeastSubject = 5;

    /// <summary>The longest an account's id is taken for.</summary>
    private const int MaxAccount = 200;

    /// <summary>[S-24079] The calendar's icon, of every account or of the one <paramref name="account"/> names.</summary>
    public static DeskThing Calendar(Locale locale, string? account = null)
        => new() { Kind = DeskThingKind.Calendar, Id = CalendarId, Name = Strings.Get(locale, Str.Desktop_Thing_Calendar), Which = AccountOf(account) };

    /// <summary>The calendar's icon of what a widget of <paramref name="accounts"/> shows: an icon is of one account, or of all.</summary>
    public static DeskThing Calendar(Locale locale, IReadOnlyList<string> accounts)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        return Calendar(locale, accounts is [var only] ? only : null);
    }

    /// <summary><paramref name="id"/> where it can be an account's.</summary>
    public static string? AccountOf(string? id) => string.IsNullOrWhiteSpace(id) || id.Length > MaxAccount || id.Any(char.IsControl) ? null : id;

    /// <summary>The accounts <paramref name="thing"/> reads, as an account widget's config names them: none is every one.</summary>
    public static IReadOnlyList<string> Accounts(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Which is { } one ? [one] : [];
    }

    /// <summary>
    /// [S-24079] The calendar's face. The date needs no account and no network, so it always stands; the event is on the label only on its own day, in
    /// the tip whenever it is known.
    /// </summary>
    /// <param name="next">The event that matters now (<see cref="NextMeetingRules.Pick"/>).</param>
    /// <param name="problems">What is to be said of the accounts: none is signed in, one could not be asked.</param>
    /// <param name="old">Whether what is held is of a sync before one that failed.</param>
    public static DeskThingFace Calendar(Locale locale, DeskThing thing, CalendarEvent? next, IReadOnlyList<string> problems, bool old, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(problems);
        ArgumentNullException.ThrowIfNull(zone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        List<string> tip = [LocaleFormat.Date(locale, today, DateStyle.Full)];
        IReadOnlyList<DeskThingWord> words = [];
        if (next is not null)
        {
            var subject = DeviceRules.DisplayName(next.Subject) is { Length: > 0 } called ? called : Strings.Get(locale, Str.Desktop_Thing_Event);
            tip.Add(subject);
            tip.Add(NextMeetingRules.When(locale, next, now, zone));
            var running = NextMeetingRules.Phase(next, now) == MeetingPhase.Running;
            if (running || DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(next.Start, zone).DateTime) == today)
            {
                // Under way its name says more than that it is; one to come is waited for by its time.
                var clock = running ? Strings.Get(locale, Str.Answer_Now) : ScheduleWords.Clock(locale, next.Start, zone);
                var brief = running ? clock : ScheduleWords.Brief(locale, next.Start, zone);
                var forms = running ? [$"{clock} {subject}", .. Cuts(subject, LeastSubject)] : Cuts(subject, LeastSubject).Select(s => $"{brief} {s}");
                words = [.. forms.Select(f => new DeskThingWord(f)), new(clock)];
            }
        }

        return new(DeskThingState.Here, thing.Name, new DeskThingPicture(Glyphs.Calendar), words, [.. tip, .. problems],
            Shows: new LeafTile(Glyphs.Calendar, LocaleFormat.MonthName(locale, today.Month, NameWidth.Short).TrimEnd('.'), LocaleFormat.Number(locale, today.Day, 0)),
            Dim: old && words.Count > 0);
    }

    /// <summary>[S-24080] The wordings of a name that may be cut (an event's, a song's), the whole one first, each a letter shorter and ending in "…", down to <paramref name="least"/> letters.</summary>
    public static IEnumerable<string> Cuts(string text, int least)
    {
        ArgumentNullException.ThrowIfNull(text);
        yield return text;
        var letters = new System.Globalization.StringInfo(text);
        for (var kept = letters.LengthInTextElements - 1; kept >= least; kept--)
        {
            var cut = letters.SubstringByTextElements(0, kept);
            if (!char.IsWhiteSpace(cut[^1]))
            {
                yield return cut.TrimEnd(',', ':', ';', '-', '.') + "\u2026";
            }
        }
    }

    /// <summary>[S-24079] What Add icon shows of the calendar: the sample day's meeting.</summary>
    public static DeskThingFace SampleCalendar(Locale locale, DeskThing thing)
    {
        var events = SampleSchedule.Events(SampleDay.Today, TimeZoneInfo.Local);
        return Calendar(locale, thing, NextMeetingRules.Pick(events, SampleDay.Now), [], old: false, SampleDay.Now, TimeZoneInfo.Local);
    }
}
