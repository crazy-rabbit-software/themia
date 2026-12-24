using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-16960]..[S-16963] The meetings on the item base (owner, 2026-11-23: "the meetings should get a join button on the right side
/// for example instead of the percent thingy"): which meetings a list shows and in what order, which one a Meeting shows,
/// the lines of a list (days and meetings, in the words every calendar widget uses) and a meeting as an item. Pure.
/// </summary>
public static class MeetingItems
{
    /// <summary>[S-16963] The parts a meeting item has, in a table's order: when, the meeting, where, Join.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Subtitle, ItemPart.Title, ItemPart.Note, ItemPart.End];

    /// <summary>[S-21921] The cells of an item past its parts, in a table.</summary>
    private const int Where = 0, With = 1, Length = 2;

    /// <summary>
    /// [S-21921] What the table can say, in the order it matters: the meeting, when, Join, where, how long, who with. Who with goes with the place's
    /// column and how long with the time's when the user leaves that one out.
    /// </summary>
    public static IReadOnlyList<ItemField> Fields(Locale locale) =>
    [
        new(ItemPart.Title) { Least = NameLeast },
        new(ItemPart.Subtitle),
        new(ItemPart.End, Title: string.Empty),
        new(ItemPart.Note, Where),
        new(ItemPart.Subtitle, Length, MeetingsStr.Meetings_Column_Length.Text(locale), Right: true),
        new(ItemPart.Note, With, MeetingsStr.Meeting_With.Text(locale)),
    ];

    /// <summary>[S-21921] What a table's name keeps before another column joins it: a name as long as the event row's held one (<see cref="EventRowLayout.HeldName"/>) stands whole in every table.</summary>
    public const double NameLeast = 14 * FamilySpace.S3;

    /// <summary>A meeting's fingerprint: its account, its provider's id and its start (an id may be long).</summary>
    public static string Id(CalendarEvent meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return KitItems.Fingerprint($"{meeting.AccountId}|{meeting.Id}|{meeting.Start.UtcTicks}");
    }

    /// <summary>A meeting: timed, not declined.</summary>
    private static bool IsMeeting(CalendarEvent e) => !e.AllDay && !e.Declined;

    /// <summary>
    /// [S-16962] The meetings a list shows at <paramref name="now"/>: the timed ones not declined, coming up (not over: one under
    /// way too) up to the end of the last day of its reach, past (over) back to the start of the first day of its reach, or
    /// both; the next one left out where <see cref="MeetingsConfig.AfterNext"/> (After this's rule, [S-11408]: only those still
    /// to start after it); soonest or latest first, a tie broken as <see cref="NextMeetingRules.Pick"/> breaks it.
    /// </summary>
    public static IReadOnlyList<CalendarEvent> Select(IEnumerable<CalendarEvent> events, MeetingsConfig config, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(zone);
        var all = events.Where(IsMeeting).ToList();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var days = config.EffectiveDays;
        var until = Midnight(today.AddDays(days), zone);
        var since = Midnight(today.AddDays(1 - days), zone);

        IEnumerable<CalendarEvent> chosen = config.When switch
        {
            MeetingWhen.Past => all.Where(e => e.End <= now && e.Start >= since),
            MeetingWhen.Both => all.Where(e => (e.End <= now && e.Start >= since) || (e.End > now && e.Start < until)),
            _ => all.Where(e => e.End > now && e.Start < until),
        };

        if (config.AfterNext && config.When != MeetingWhen.Past && NextMeetingRules.Pick(all, now) is { } next)
        {
            var after = NextMeetingRules.After(all, next, now, zone).Select(CalendarShare.Key).ToHashSet();
            chosen = chosen.Where(e => e.End <= now || after.Contains(CalendarShare.Key(e)));
        }

        var ordered = chosen
            .OrderBy(e => e.Start)
            .ThenBy(e => e.JoinUrl is null)
            .ThenBy(e => e.End - e.Start)
            .ThenBy(e => e.Subject, StringComparer.Ordinal)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();
        if (config.Order == MeetingOrder.Latest)
        {
            ordered.Reverse();
        }

        return ordered;
    }

    /// <summary>
    /// [S-21922] The lines of a list: <see cref="Select"/>'s meetings under their days ([S-21871]), the days and the meetings of one latest first where
    /// the list is. Today has a heading only where it is not simply the first of what is coming.
    /// </summary>
    public static IReadOnlyList<EventLine> Lines(IEnumerable<CalendarEvent> events, MeetingsConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var shown = Select(events, config, scope.Now, scope.Zone);
        if (shown.Count == 0)
        {
            return [];
        }

        var days = shown.Select(e => CalendarRules.StartDay(e, scope.Zone)).ToList();

        // One still under way since yesterday stands under today, not under a day that is over.
        var first = config.When == MeetingWhen.Future ? scope.Today : days.Min();
        var latest = config.Order == MeetingOrder.Latest;
        var listing = new EventListing(TodayHeading: latest || config.When != MeetingWhen.Future, AllDay: false, Over: true);
        var lines = EventRows.Lines(shown, [], first, days.Max(), scope, listing)
            .Select(l => l.Row is { } row ? l with { Row = Told(row, config) } : l);
        return latest
            ? [.. lines.GroupBy(l => l.Day).Reverse().SelectMany(d => d.Where(l => !l.IsItem).Concat(d.Where(l => l.IsItem).Reverse()))]
            : [.. lines];
    }

    /// <summary>[S-19012] A row without the details the user left out.</summary>
    private static EventRow Told(EventRow row, MeetingsBaseConfig config) => row with
    {
        Places = config.Says(MeetingDetail.Place) ? row.Places : [],
        Organizer = config.Says(MeetingDetail.Organizer) ? row.Organizer : string.Empty,
    };

    /// <summary>
    /// [S-20434] What is left today of the meetings a list shows (<paramref name="shown"/>, <see cref="Select"/>'s), [S-21862]: how many are not
    /// over, one under way too, and the time they still take.
    /// </summary>
    public static TimeLeft LeftToday(IEnumerable<CalendarEvent> shown, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return BusyTime.Left(shown, scope.Today, scope.Today, scope.Now, scope.Zone);
    }

    /// <summary>
    /// [S-21923] The title bar's phrase: a List's what is left today ("4 left · 2h 45m"), a Table's how long until the next one of today ("next in
    /// 18m", "Now, 25m left"). Empty where today holds nothing more.
    /// </summary>
    public static string Phrase(IReadOnlyList<CalendarEvent> shown, MeetingsConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(config);
        var left = LeftToday(shown, scope);
        if (left.Count == 0)
        {
            return string.Empty;
        }

        if (config.Style != ItemStyle.Table || NextMeetingRules.Pick(shown, scope.Now) is not { } next)
        {
            return ScheduleWords.Left(scope.Locale, left);
        }

        return next.Start <= scope.Now
            ? ScheduleWords.NowLeft(scope.Locale, next, scope.Now)
            : MeetingsStr.Meetings_Head_Next.Format(scope.Locale, ("when", ScheduleWords.When(scope.Locale, next, scope.Now, scope.Zone)));
    }

    /// <summary>[S-21923] The length in a Table's phrase, all of it that a narrow title bar keeps ("18m"); null where the phrase's first number is the answer.</summary>
    public static string? PhraseFigure(IReadOnlyList<CalendarEvent> shown, MeetingsConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style != ItemStyle.Table || LeftToday(shown, scope).Count == 0 || NextMeetingRules.Pick(shown, scope.Now) is not { } next
            ? null
            : ScheduleWords.Length(scope.Locale, ScheduleWords.Until(next.Start <= scope.Now ? next.End : next.Start, scope.Now));
    }

    /// <summary>
    /// [S-21924] What the list's small forms say (root [S-22110]): how many are left today, "0 left" too (a list of the past says none); the next one
    /// with its start and, on another day, that day, else how long until it or where; the ones after it.
    /// </summary>
    public static ListFace Face(IReadOnlyList<EventRow> rows, MeetingsConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var locale = scope.Locale;
        var density = config.Drawn();
        var from = rows.TakeWhile(r => r.Over).Count();
        var ahead = from < rows.Count && config.When != MeetingWhen.Past ? [.. rows.Skip(from)] : rows;
        var left = LeftToday(rows.Select(r => r.Event!), scope).Count;
        return new ListFace
        {
            Answer = config.When == MeetingWhen.Past ? null : ListAnswer.Of(LocaleFormat.Integer(locale, left), n => Strings.Format(locale, Str.Schedule_Left, ("count", n))),
            First = ahead.Count == 0 ? null : new ListFaceItem(ahead[0].Name)
            {
                End = new ItemFact(ahead[0].Start) { Hold = HeldTime.Clock(locale) },
                EndFrom = EventRowLayout.TimesFrom,
                Second = ItemFact.Of(Second(ahead[0], density, scope), ColourRole.TextTertiary),
                Strong = ahead[0].Next,
            },
            Others = [.. ahead.Skip(1).Select(r => r.Name)],
            Row = density switch { ItemDensity.Compact => EventRowLayout.Compact, ItemDensity.Dense => EventRowLayout.Dense, _ => EventRowLayout.Regular },
            Glyph = Glyphs.Calendar,
        };
    }

    /// <summary>The day the list's heading would say; of today's what its second line does, where the item size has one.</summary>
    private static string Second(EventRow row, ItemDensity density, EventScope scope)
    {
        var day = CalendarRules.StartDay(row.Event!, scope.Zone);
        return day != scope.Today ? Formatting.DayHeading(scope.Locale, day, scope.Today)
            : density == ItemDensity.Compact ? string.Empty
            : row.Soon.Length > 0 ? row.Soon
            : row.Places.Count > 0 ? row.Places[^1] : string.Empty;
    }

    /// <summary>
    /// [S-16960] The meeting a Meeting shows at <paramref name="now"/>: the one picked while it is not over, else the next one
    /// (<see cref="NextMeetingRules.Pick"/>); null with nothing coming.
    /// </summary>
    public static CalendarEvent? Pick(IEnumerable<CalendarEvent> events, MeetingConfig config, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        var all = events.Where(IsMeeting).ToList();
        if (config.Pick == MeetingPick.Chosen && all.FirstOrDefault(e => Id(e) == config.Chosen && e.End > now) is { } chosen)
        {
            return chosen;
        }

        return NextMeetingRules.Pick(all, now);
    }

    /// <summary>[S-16960] The meetings a Meeting's page offers to pick: those not over, soonest first.</summary>
    public static IReadOnlyList<CalendarEvent> Upcoming(IEnumerable<CalendarEvent> events, DateTimeOffset now)
        => [.. (events ?? []).Where(e => IsMeeting(e) && e.End > now).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal)];

    /// <summary>
    /// [S-16963] A meeting's row as an item: a List draws its event ([S-21616]), a Table its subject, when ("11:00–11:45"; its day stands over it), its
    /// cells ([S-21921]) and Join where it can be joined; the next one strong, one over quiet. <paramref name="heading"/>: its day's, over the first of it.
    /// </summary>
    public static Item Item(EventRow row, EventScope scope, ItemHeading? heading = null)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(scope);
        var meeting = row.Event ?? throw new ArgumentException("a meeting's row holds its event", nameof(row));
        var locale = scope.Locale;
        var place = row.Places.Count > 0 ? row.Places[0] : string.Empty;
        var clashes = row.Clash.Length > 0;
        return new Item(
            Id(meeting),
            row.Name,
            null,
            row.Range,
            row.Joins ? ItemEnd.Action(MeetingsStr.Meeting_Join.Text(locale)) : null,
            null,
            Note(row),
            Tooltip: Tooltip(row, scope),
            Strong: row.Next,
            Muted: row.Over)
        {
            Event = row,
            Heading = heading,
            Cells =
            [
                clashes ? new ItemCell(Strings.Get(locale, Str.Schedule_OverlapsShort), Role: ColourRole.Caution) : new ItemCell(place),
                new ItemCell(row.Organizer),
                new ItemCell(row.Length, End: true),
            ],
        };
    }

    /// <summary>[S-21922] A line that heads a day as the list's heading: today's is the one the list is about.</summary>
    public static ItemHeading Heading(EventLine line, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(line);
        return new ItemHeading(line.Text, line.Unit, line.End, Current: line.Day == today);
    }

    /// <summary>What a meeting's tooltip says: its subject, when, where and who.</summary>
    public static string Tooltip(CalendarEvent meeting, MeetingsBaseConfig config, EventScope scope) => Tooltip(Told(EventRows.Of(meeting, scope), config), scope);

    private static string Tooltip(EventRow row, EventScope scope)
        => string.Join(Environment.NewLine, new[] { row.Name, Dayed(row, row.Event!, scope), Note(row) }.Where(t => t.Length > 0));

    private static string Note(EventRow row) => string.Join(ScheduleWords.Dot, new[] { row.Places.Count > 0 ? row.Places[0] : string.Empty, row.Organizer }.Where(t => t.Length > 0));

    private static string Dayed(EventRow row, CalendarEvent meeting, EventScope scope)
    {
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        return day == scope.Today ? row.Range : Formatting.DayHeading(scope.Locale, day, scope.Today) + ScheduleWords.Dot + row.Range;
    }

    /// <summary>[S-16963] A meeting item's words for its parts: "Meeting", "When", "Join", "Where".</summary>
    public static string PartName(ItemPart part, Locale locale) => part switch
    {
        ItemPart.Title => MeetingsStr.Meetings_Part_Title.Text(locale),
        ItemPart.Subtitle => MeetingsStr.Meetings_Part_Subtitle.Text(locale),
        ItemPart.End => MeetingsStr.Meetings_Part_End.Text(locale),
        ItemPart.Note => MeetingsStr.Meetings_Part_Note.Text(locale),
        _ => Strings.Get(locale, Str.Items_Part_Lead),
    };

    /// <summary>
    /// [S-16965] A new list, its title bar aside: a List of four meetings in its density, with the blocks between them on a transparent card; a
    /// Table 540 x 220, wide enough for a held name, when, Join and a held place on either clock.
    /// </summary>
    public static WidgetSizing Sizing(MeetingsConfig config, WidgetGround ground = WidgetGround.Card)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == ItemStyle.Table ? WidgetSizing.Of(540, 220) : ItemLayout.Sizing(config, Parts, action: true, ground: ground);
    }

    /// <summary>[S-16965] How many meetings a new list stands: a day's.</summary>
    public const int NewRows = 4;

    private static DateTimeOffset Midnight(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
