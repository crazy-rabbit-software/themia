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

namespace Themia.Widget.Meetings.Tests;

/// <summary>
/// [S-16960]..[S-16964] The Meeting and the Meetings: which meetings a list shows and in what order, which
/// one a Meeting shows, a meeting as an item (Join at its end), and the old Next meeting and After this replaced in place.
/// </summary>
public sealed class MeetingsTests
{
    private static readonly DateTimeOffset Today = new(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Today.AddHours(10).AddMinutes(18);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static EventScope Scope(DateTimeOffset now) => new(now, Utc, Locale.En, _ => null, _ => null);

    /// <summary>A meeting as the list of all of them shows it.</summary>
    private static Item ItemOf(CalendarEvent meeting, DateTimeOffset now, MeetingsConfig? config = null)
    {
        config ??= new MeetingsConfig();
        config.When = MeetingWhen.Both;
        var row = MeetingItems.Lines([.. Day.Where(e => e.Id != meeting.Id), meeting], config, Scope(now)).Single(l => l.Row?.Event?.Id == meeting.Id).Row!;
        return MeetingItems.Item(row, Scope(now));
    }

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
    public void S16962_a_list_shows_what_is_coming_up_past_or_both_within_its_reach_in_its_order()
    {
        Assert.Equal(["Design review", "1:1", "Planning"], Subjects(MeetingItems.Select(Day, new MeetingsConfig { Days = 7 }, Now, Utc)));
        Assert.Equal(["Design review", "1:1"], Subjects(MeetingItems.Select(Day, new MeetingsConfig { Days = 1 }, Now, Utc)));
        Assert.Equal(["Design review", "1:1", "Planning", "Next week"], Subjects(MeetingItems.Select(Day, new MeetingsConfig(), Now, Utc)));
        Assert.Equal(["Standup"], Subjects(MeetingItems.Select(Day, new MeetingsConfig { When = MeetingWhen.Past }, Now, Utc)));
        Assert.Equal(["Planning", "1:1", "Design review", "Standup"], Subjects(MeetingItems.Select(Day, new MeetingsConfig { When = MeetingWhen.Both, Days = 2, Order = MeetingOrder.Latest }, Now, Utc)));
    }

    [Fact]
    public void S20434_left_today_are_the_lists_meetings_not_over_that_begin_by_the_end_of_the_day()
    {
        int Left(MeetingsConfig config, DateTimeOffset now) => MeetingItems.LeftToday(MeetingItems.Select(Day, config, now, Utc), Scope(now)).Count;

        // The design review and the 1:1; not the declined one, the holiday, tomorrow's planning or next week's.
        Assert.Equal(2, Left(new MeetingsConfig(), Now));

        // Under way it still counts, over it does not; after the last one nothing is left.
        Assert.Equal(2, Left(new MeetingsConfig(), Today.AddHours(11)));
        Assert.Equal(1, Left(new MeetingsConfig(), Today.AddHours(11.5)));
        Assert.Equal(0, Left(new MeetingsConfig(), Today.AddHours(15)));

        // It counts what the list shows: the next one left out is not in it, past ones are never left.
        Assert.Equal(1, Left(new MeetingsConfig { AfterNext = true }, Now));
        Assert.Equal(2, Left(new MeetingsConfig { When = MeetingWhen.Both }, Now));
        Assert.Equal(0, Left(new MeetingsConfig { When = MeetingWhen.Past }, Now));
    }

    [Fact]
    public void S16962_S11408_leaving_out_the_next_meeting_keeps_those_after_it()
    {
        // The design review starts in 12 minutes: the next one; after it, those still to start.
        Assert.Equal(["1:1", "Planning"], Subjects(MeetingItems.Select(Day, new MeetingsConfig { AfterNext = true, Days = 7 }, Now, Utc)));
    }

    [Fact]
    public void S16960_a_meeting_shows_the_next_one_or_the_one_picked_while_it_is_not_over()
    {
        Assert.Equal("Design review", MeetingItems.Pick(Day, new MeetingConfig(), Now)!.Subject);

        var planning = Day.Single(e => e.Subject == "Planning");
        var picked = new MeetingConfig { Pick = MeetingPick.Chosen, Chosen = MeetingItems.Id(planning) };
        Assert.Equal("Planning", MeetingItems.Pick(Day, picked, Now)!.Subject);

        // Over: the next one again.
        Assert.Equal("Next week", MeetingItems.Pick(Day, picked, planning.End.AddMinutes(1))!.Subject);
        var standup = new MeetingConfig { Pick = MeetingPick.Chosen, Chosen = MeetingItems.Id(Day[0]) };
        Assert.Equal("Design review", MeetingItems.Pick(Day, standup, Now)!.Subject);
        Assert.Equal(["Design review", "1:1", "Planning", "Next week"], Subjects(MeetingItems.Upcoming(Day, Now)));

        // A picked one without its id is the next one, loudly.
        var bad = new MeetingConfig { Pick = MeetingPick.Chosen };
        Assert.NotEmpty(bad.Repair());
        Assert.Equal(MeetingPick.Next, bad.Pick);
    }

    [Fact]
    public void S16963_a_meeting_is_its_subject_when_where_and_who_and_ends_with_join()
    {
        var review = Day[1] with { Location = "Room 4.12", Organizer = "Ana" };
        var item = ItemOf(review, Now);

        Assert.Equal("Design review", item.Title);
        Assert.Equal((ItemEndKind.Action, "Join"), (item.End!.Kind, item.End.Value));
        Assert.Equal(ScheduleWords.Range(Locale.En, review, Utc), item.Subtitle);
        Assert.Equal("Room 4.12 · Ana", item.Note);
        Assert.Same(item.Event!.Event, review);
        Assert.Equal(["Design review", item.Subtitle!, "Room 4.12 · Ana"], item.Tooltip!.Split(Environment.NewLine));

        // [S-19012] No place nor organiser where those details are left out.
        var bare = ItemOf(review, Now, new MeetingsConfig { HiddenDetails = [MeetingDetail.Place, MeetingDetail.Organizer] });
        Assert.Equal((string.Empty, string.Empty, string.Empty), (bare.Note, bare.Cells[0].Text, bare.Cells[1].Text));
    }

    [Fact]
    public void S16963_the_next_one_is_strong_one_over_quiet_and_none_without_a_link_ends_with_anything()
    {
        Assert.True(ItemOf(Day[1], Now).Strong);
        Assert.False(ItemOf(Day[3], Now).Strong);
        Assert.Null(ItemOf(Day[3], Now).End);

        var over = ItemOf(Day[1], Today.AddHours(12));
        Assert.Null(over.End);
        Assert.True(over.Muted);

        // Another day's stands under its heading; its tooltip says which.
        Assert.StartsWith("9:30", ItemOf(Day[4], Now).Subtitle, StringComparison.Ordinal);
        Assert.Contains("Tomorrow · 9:30", ItemOf(Day[4], Now).Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S21924_a_card_too_small_for_the_list_says_how_many_are_left_and_the_next_one()
    {
        static Themia.Sdk.Lists.ListFace Said(MeetingsConfig config, DateTimeOffset now)
            => MeetingItems.Face([.. MeetingItems.Lines(Day, config, Scope(now)).Where(l => l.IsItem).Select(l => l.Row!)], config, Scope(now));

        var now = Said(new MeetingsConfig(), Now);
        Assert.Equal(("2 left", "Design review", "in 12m", true), (now.Answer!.Said, now.First!.Name, now.First.Second!.Text, now.First.Strong));
        Assert.StartsWith("10:30", now.First.End!.Text, StringComparison.Ordinal);
        Assert.Equal(["1:1", "Planning", "Next week"], now.Others);
        Assert.Null(Said(new MeetingsConfig { Density = ItemDensity.Compact }, Now).First!.Second);

        // Nothing more today is an answer, and the next one's day is said in every item size.
        var evening = Said(new MeetingsConfig { Density = ItemDensity.Compact }, Today.AddHours(15));
        Assert.Equal(("0 left", "Planning", "Tomorrow"), (evening.Answer!.Said, evening.First!.Name, evening.First.Second!.Text));

        // Both ways the next one still leads; a list of the past has nothing left to count.
        Assert.Equal("Design review", Said(new MeetingsConfig { When = MeetingWhen.Both }, Now).First!.Name);
        Assert.Equal((null, "Standup"), (Said(new MeetingsConfig { When = MeetingWhen.Past }, Now).Answer, Said(new MeetingsConfig { When = MeetingWhen.Past }, Now).First!.Name));
    }

    [Fact]
    public void S21922_the_list_is_its_meetings_under_their_days_in_its_order()
    {
        static string[] Said(IReadOnlyList<EventLine> lines) => [.. lines.Select(l => l.Kind == EventLineKind.Heading ? "# " + l.Text : l.Row!.Name)];

        // Coming up: today needs no heading, it is what the list begins with; no entry of a whole day, none declined.
        var coming = MeetingItems.Lines(Day, new MeetingsConfig { Days = 7 }, Scope(Now));
        Assert.Equal(["Design review", "1:1", "# Tomorrow", "Planning"], Said(coming));
        Assert.Equal("1 event · 30m", coming[2].End);

        // Latest first: the days and the meetings of each, a heading over its own.
        Assert.Equal(["# Tomorrow", "Planning", "# Today", "1:1", "Design review", "Standup"],
            Said(MeetingItems.Lines(Day, new MeetingsConfig { When = MeetingWhen.Both, Order = MeetingOrder.Latest, Days = 2 }, Scope(Now))));

        // Every meeting picked is listed, one under way since yesterday too.
        CalendarEvent[] late = [At("Overnight", -1, 120), .. Day];
        Assert.Equal("Overnight", MeetingItems.Lines(late, new MeetingsConfig(), Scope(Today.AddMinutes(30)))[0].Row!.Name);
        foreach (var when in Enum.GetValues<MeetingWhen>())
        {
            foreach (var order in Enum.GetValues<MeetingOrder>())
            {
                var config = new MeetingsConfig { When = when, Order = order };
                Assert.Equal(Subjects(MeetingItems.Select(Day, config, Now, Utc)), MeetingItems.Lines(Day, config, Scope(Now)).Where(l => l.IsItem).Select(l => l.Row!.Name));
            }
        }

        Assert.Empty(MeetingItems.Lines([], new MeetingsConfig(), Scope(Now)));
    }

    [Fact]
    public void S21923_the_title_bar_says_what_is_left_today_and_over_a_table_how_long_until_the_next()
    {
        static string Said(MeetingsConfig config, DateTimeOffset now) => MeetingItems.Phrase(MeetingItems.Select(Day, config, now, Utc), config, Scope(now));
        Assert.Equal("2 left · 1h 30m", Said(new MeetingsConfig(), Now));
        Assert.Equal("next in 12m", Said(new MeetingsConfig { Style = ItemStyle.Table }, Now));
        Assert.Equal("12m", MeetingItems.PhraseFigure(MeetingItems.Select(Day, new MeetingsConfig(), Now, Utc), new MeetingsConfig { Style = ItemStyle.Table }, Scope(Now)));
        Assert.Equal("Now, 30m left", Said(new MeetingsConfig { Style = ItemStyle.Table }, Today.AddHours(11)));

        // Nothing more today: no phrase, though tomorrow has one; nor over what is past.
        Assert.Equal(string.Empty, Said(new MeetingsConfig(), Today.AddHours(15)));
        Assert.Equal(string.Empty, Said(new MeetingsConfig { When = MeetingWhen.Past }, Now));
    }

    [Fact]
    public void S21921_a_table_says_the_meeting_when_join_and_where_before_how_long_and_who_with()
    {
        var fields = MeetingItems.Fields(Locale.En);
        Assert.Equal([ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Note, ItemPart.Subtitle, ItemPart.Note], fields.Select(f => f.Part));
        Assert.Equal(["Length"], fields.Where(f => f.Right).Select(f => f.Title));

        var item = ItemOf(Day[1] with { Location = "Room 4.12", Organizer = "Ana" }, Now);
        Assert.Equal(["Room 4.12", "1h", "Ana"], fields.Where(f => f.Cell >= 0).Select(f => item.Cells[f.Cell].Text));

        // One that runs into another says so where its place stands, in the caution colour.
        var clash = ItemOf(At("Call", 11, 30) with { Location = "Room 1" }, Now);
        Assert.Equal((Str.Schedule_OverlapsShort.Text(), ColourRole.Caution), (clash.Cells[0].Text, clash.Cells[0].Role));
    }

    /// <summary>The longest time and Join's word go by the language: "10:00 AM–12:30 PM" with "Join", "10:00–12:30" with "Teilnehmen".</summary>
    [Theory]
    [InlineData(112, 40)]
    [InlineData(70, 80)]
    public void S21921_no_column_cuts_a_name_of_thirty_letters_and_a_new_table_says_where(double when, double join)
    {
        var fields = MeetingItems.Fields(Locale.En);

        // As the pictures have them: "Budget check-in with Northwind" (200), when, Join, "Room 4.12 · Microsoft Teams", "Length", an organiser.
        double[] widest = [200, when, join, 156, 40, 80];
        IReadOnlyList<ItemColumn> At(double width) => ItemTable.Choose([.. fields.Zip(widest)], f => fields.ToList().IndexOf(f), width - (2 * FamilySpace.Inset), lead: false);
        for (var width = 200; width <= 900; width += 10)
        {
            Assert.True(At(width).Single(c => c.Part == ItemPart.Title).Width >= Math.Min(200, width - (2 * FamilySpace.Inset)), $"{width}");
        }

        var made = At(new MeetingsModule().Descriptor.Sizing(new MeetingsConfig { Style = ItemStyle.Table }).Natural.Width);
        Assert.Equal([ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Note], made.Select(c => c.Part));
    }

    [Fact]
    public void S16963_S19012_a_new_list_leaves_nothing_out_and_a_copy_keeps_everything_its_details_too()
    {
        var config = new MeetingsConfig { When = MeetingWhen.Both, Order = MeetingOrder.Latest, Days = 7, AfterNext = true, Style = ItemStyle.Table, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, ColumnTitles = false, HiddenDetails = [MeetingDetail.Place], AccountIds = ["a"] };
        Assert.Empty(config.HiddenParts);
        var copy = Assert.IsType<MeetingsConfig>(config.Clone());
        Assert.Equal((MeetingWhen.Both, MeetingOrder.Latest, 7, true, ItemStyle.Table, false, MeetingDetail.Place, "a"), (copy.When, copy.Order, copy.Days, copy.AfterNext, copy.Style, copy.ColumnTitles, copy.HiddenDetails.Single(), copy.AccountIds.Single()));
        Assert.Equal((ItemDensity.Compact, DesktopIconLayout.Beside, DesktopIconSize.Large), (copy.Density, copy.IconLayout, copy.IconSize));

        var off = new MeetingsConfig { Days = 5, ShowBirthdays = true };
        Assert.NotEmpty(off.Repair());
        Assert.Equal((14, false), (off.Days, off.ShowBirthdays));
    }

    [Fact]
    public void S16964_a_placed_next_meeting_becomes_a_meeting_showing_the_next_one()
    {
        var config = Assert.IsType<MeetingConfig>(ConfigJson.Read("NextMeeting", """{ "kind": "nextMeeting", "hiddenDetails": ["place"], "accountIds": ["a"] }"""));
        Assert.Equal((MeetingPick.Next, false, "a"), (config.Pick, Themia.Sdk.Parts.PartRules.Shows<MeetingDetail>(config, MeetingDetail.Place), config.AccountIds.Single()));
    }

    [Fact]
    public void S16964_a_placed_after_this_becomes_a_list_coming_up_without_the_next_one()
    {
        var config = Assert.IsType<MeetingsConfig>(ConfigJson.Read("UpNext", """{ "kind": "upNext", "accountIds": ["a"] }"""));
        Assert.Equal((MeetingWhen.Future, true, ItemStyle.List, ItemDensity.Compact, "a"), (config.When, config.AfterNext, config.Style, config.Density, config.AccountIds.Single()));
    }

    [Fact]
    public void S16961_S16965_a_new_list_and_a_new_table_have_their_own_size_with_the_title_bar_over_it()
    {
        static (double, double) New(MeetingsConfig config)
        {
            var natural = new MeetingsModule().Descriptor.Sizing(config).Natural;
            return (natural.Width, natural.Height);
        }

        Assert.Equal((300, 270), New(new MeetingsConfig()));

        // Whole rows of its density under the bar.
        Assert.Equal((300, 190), New(new MeetingsConfig { Density = ItemDensity.Dense }));
        Assert.Equal((300, 150), New(new MeetingsConfig { Density = ItemDensity.Compact }));
        Assert.Equal((580, 250), New(new MeetingsConfig { Style = ItemStyle.Table }));

        // On a transparent card a list's items stand apart, a table's rows do not.
        var kind = new MeetingsModule().Descriptor;
        Assert.True(kind.TransparentSizing!(new MeetingsConfig()).Natural.Height > kind.Sizing(new MeetingsConfig()).Natural.Height);
        Assert.Equal(kind.Sizing(new MeetingsConfig { Style = ItemStyle.Table }), kind.TransparentSizing(new MeetingsConfig { Style = ItemStyle.Table }));

        // [S-20433] The one meeting's widget is no list: no head.
        Assert.Equal(60.0, new MeetingModule().Descriptor.Sizing(new MeetingConfig()).Natural.Height);
    }

    private static WidgetMenuLines Page(MeetingsConfig config, IOfficeSource? office = null)
    {
        var menu = new WidgetMenuLines(() => { });
        MeetingsMenu.Lines(menu, config, office ?? new Office());
        return menu;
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
    }

    [Fact]
    public void S20383_S20373_with_no_account_nothing_picks_among_meetings_and_the_layout_stays()
    {
        var list = Page(new MeetingsConfig(), new Office(account: false));
        Assert.Equal([Str.WidgetUi_AccountsLabel.Text()], list.Lines.Select(l => l.Text));
        Assert.NotEmpty(list.StyleLines);

        string[] Single(IOfficeSource office)
        {
            var menu = new WidgetMenuLines(() => { });
            MeetingsMenu.Lines(menu, new MeetingConfig(), office);
            return [.. menu.Lines.Select(l => l.Text)];
        }

        Assert.Contains(MeetingsStr.Meetings_Which.Text(), Single(new Office()));
        Assert.DoesNotContain(MeetingsStr.Meetings_Which.Text(), Single(new Office(account: false)));
        Assert.DoesNotContain(Str.Items_Parts.Text(), Single(new Office()));
    }

    [Fact]
    public void S20383_the_time_span_is_a_slider_over_its_spans()
    {
        var config = new MeetingsConfig();
        var span = Assert.IsType<SettingsSteps>(Page(config).Lines.Single(l => l.Text == MeetingsStr.Meetings_Span.Text()));
        Assert.Equal((MeetingsConfig.Spans.Count, MeetingsStr.Meetings_Span_Today.Text()), (span.Stops.Count, span.Stops[0].Text));
        span.Stops[0].Pick();
        Assert.Equal(1, config.Days);
    }

    [Fact]
    public void S20000_S21920_the_kinds_of_list_are_list_and_table_and_a_stored_grid_or_column_list_draws_as_a_list()
    {
        var config = new MeetingsConfig();
        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Table], ((IStyled)config).Styles.Select(s => s.Value));

        // [S-21607] A Grid draws as a List and keeps what is stored; [S-6004] a Column list is no kind of list any more and is repaired, loudly.
        var grid = new MeetingsConfig { Style = ItemStyle.Grid };
        Assert.Null(WidgetStyles.Repair(grid));
        Assert.Equal((ItemStyle.List, ItemStyle.Grid), (((IItemListLayout)grid).Kind, grid.Style));
        var stored = new MeetingsConfig { Style = ItemStyle.ColumnList, Density = ItemDensity.Dense, Days = 7 };
        Assert.NotNull(WidgetStyles.Repair(stored));
        Assert.Equal((ItemStyle.List, ItemDensity.Dense, 7), (stored.Style, stored.Density, stored.Days));
    }

    [Fact]
    public void S20001_a_new_list_draws_the_rows_it_always_had_and_an_unknown_density_is_that()
    {
        var config = new MeetingsConfig();
        Assert.Equal((ItemDensity.Regular, ItemStyle.List), (config.Density, ((IItemList)config).Arrangement));
        config.Density = ItemDensity.Compact;
        Assert.Equal(ItemStyle.ColumnList, ((IItemList)config).Arrangement);

        var broken = new MeetingsConfig { Density = (ItemDensity)9 };
        Assert.Contains(broken.Repair(), r => r.Contains("density", StringComparison.Ordinal));
        Assert.Equal(ItemDensity.Regular, broken.Density);
    }

    [Fact]
    public void S20002_the_layout_tab_is_the_kinds_lines_and_the_details_and_no_rows_are_set_anywhere()
    {
        var details = Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details);
        var config = new MeetingsConfig();
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text(), details], Page(config).StyleLines.Select(l => l.Text));

        string[] which = [MeetingsStr.Meetings_When.Text(), MeetingsStr.Meetings_Order.Text(), MeetingsStr.Meetings_Span.Text(), MeetingsStr.Meetings_AfterNext.Text()];
        Assert.Equal([Str.WidgetUi_AccountsLabel.Text(), string.Empty, .. which], Page(config).Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));

        config.Style = ItemStyle.Table;
        var table = Page(config);
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), details], table.StyleLines.Select(l => l.Text));
    }
}
