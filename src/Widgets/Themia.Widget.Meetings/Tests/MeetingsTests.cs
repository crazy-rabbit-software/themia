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
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Meetings.Tests;

/// <summary>
/// [S-16960]..[S-16964] The Meeting and the Meetings on the item base: which meetings a list shows and in what order, which
/// one a Meeting shows, a meeting as an item (Join at its end), and the old Next meeting and After this replaced in place.
/// </summary>
public sealed class MeetingsTests
{
    private static readonly DateTimeOffset Today = new(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Today.AddHours(10).AddMinutes(18);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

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
        int Left(MeetingsConfig config, DateTimeOffset now) => MeetingItems.LeftToday(MeetingItems.Select(Day, config, now, Utc), now, Utc);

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
    public void S16963_a_meeting_with_a_join_link_ends_with_join_and_says_how_long_until_it()
    {
        var item = MeetingItems.Item(Day[1] with { Location = "Room 4.12", Organizer = "Ana" }, new MeetingConfig(), Now, Utc, Locale.En);

        Assert.Equal("Design review", item.Title);
        Assert.Equal((ItemEndKind.Action, "Join"), (item.End!.Kind, item.End.Value));
        Assert.StartsWith("in 12 min", item.Subtitle, StringComparison.Ordinal);
        Assert.Equal("Room 4.12 · Ana", item.Note);
        Assert.Null(item.Bar);

        // [S-19012] No place nor organiser where those details are left out.
        Assert.Equal(string.Empty, MeetingItems.Item(Day[1] with { Location = "x", Organizer = "y" }, new MeetingConfig { HiddenDetails = [MeetingDetail.Place, MeetingDetail.Organizer] }, Now, Utc, Locale.En).Note);
    }

    [Fact]
    public void S16963_without_a_link_its_end_is_empty_how_long_until_leads_its_line_under_way_its_bar_how_far_and_over_none()
    {
        // WR-21: "An item's value stands at one place": how long until it leads the line, link or none; no end without a link.
        var oneOnOne = MeetingItems.Item(Day[3], new MeetingConfig(), Now, Utc, Locale.En);
        Assert.Null(oneOnOne.End);
        var soon = MeetingItems.Item(Day[3], new MeetingConfig(), Today.AddHours(14).AddMinutes(-18), Utc, Locale.En);
        Assert.Null(soon.End);
        Assert.StartsWith("in 18 min", soon.Subtitle, StringComparison.Ordinal);

        var running = MeetingItems.Item(Day[1], new MeetingConfig(), Today.AddHours(11), Utc, Locale.En);
        Assert.True(running.Strong);
        Assert.Equal(0.5, running.Bar!.To, 6);

        var over = MeetingItems.Item(Day[0], new MeetingConfig(), Now, Utc, Locale.En);
        Assert.Null(over.End);
        Assert.True(over.Muted);
    }

    [Fact]
    public void S16963_S19012_a_meeting_leaves_out_its_lead_and_bar_by_default_and_a_copy_keeps_everything_its_details_too()
    {
        var config = new MeetingsConfig { When = MeetingWhen.Both, Order = MeetingOrder.Latest, Days = 7, AfterNext = true, Style = ItemStyle.Table, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, ColumnTitles = false, HiddenDetails = [MeetingDetail.Place], AccountIds = ["a"] };
        Assert.Equal([ItemPart.Lead, ItemPart.Bar], config.HiddenParts);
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
        Assert.Equal((MeetingPick.Next, false, "a"), (config.Pick, Themia.Sdk.Parts.PartRules.Shows(config, MeetingDetail.Place), config.AccountIds.Single()));
    }

    [Fact]
    public void S16964_a_placed_after_this_becomes_a_list_coming_up_without_the_next_one()
    {
        var config = Assert.IsType<MeetingsConfig>(ConfigJson.Read("UpNext", """{ "kind": "upNext", "accountIds": ["a"] }"""));
        Assert.Equal((MeetingWhen.Future, true, ItemStyle.List, ItemDensity.Compact, "a"), (config.When, config.AfterNext, config.Style, config.Density, config.AccountIds.Single()));
    }

    [Fact]
    public void S16961_a_list_is_its_rows_of_one_item_with_join()
    {
        var sizing = new MeetingsModule().Descriptor.Sizing(new MeetingsConfig());

        // No lead nor bar: the title over its subtitle beside the 28 button, the insets: 60 a meeting.
        Assert.Equal((HeadLayout.NaturalBand + 60, HeadLayout.NaturalBand + (3 * 60)), (sizing.Min.Height, sizing.Natural.Height));

        // [S-20433] The one meeting's widget is no list: no head.
        var face = new MeetingModule().Descriptor.Sizing(new MeetingConfig());
        Assert.Equal((60.0, 60.0), (face.Min.Height, face.Natural.Height));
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
        Assert.Contains(Str.Items_Parts.Text(), Single(new Office(account: false)));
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
    public void S20000_the_kinds_of_list_are_list_grid_and_table_and_a_column_list_is_none()
    {
        var config = new MeetingsConfig();
        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Grid, (int)ItemStyle.Table], ((IStyled)config).Styles.Select(s => s.Value));

        // [S-6004] A stored Column list is a List in a new list's density.
        var stored = new MeetingsConfig { Style = ItemStyle.ColumnList };
        Assert.NotNull(WidgetStyles.Repair(stored));
        Assert.Equal((ItemStyle.List, ItemDensity.Regular), (stored.Style, stored.Density));
    }

    [Fact]
    public void S20540_a_grid_stands_desktop_icon_cells_at_its_item_size_and_style()
    {
        // A new Grid: the desktop's Medium cell with the name below, two across at least, its three meetings in a line, under the head.
        var grid = new MeetingsConfig { Style = ItemStyle.Grid };
        var sizing = new MeetingsModule().Descriptor.Sizing(grid);
        Assert.Equal(new(160, HeadLayout.NaturalBand + 100), sizing.Min);
        Assert.Equal(new(240, HeadLayout.NaturalBand + 100), sizing.Natural);

        foreach (var size in Enum.GetValues<DesktopIconSize>())
        {
            foreach (var layout in Enum.GetValues<DesktopIconLayout>())
            {
                (grid.IconSize, grid.IconLayout) = (size, layout);
                Assert.Equal(ItemCells.Icons(size, layout), grid.Cells());
                Assert.Equal(ItemLayout.Sizing(grid, MeetingItems.Parts, cells: ItemCells.Icons(size, layout)), MeetingItems.Sizing(grid, Locale.En));
            }
        }

        // A List and a Table keep the item base's own, whatever item size is stored.
        grid.Style = ItemStyle.List;
        Assert.Same(ItemCells.Base, grid.Cells());
        grid.Style = ItemStyle.Table;
        Assert.Same(ItemCells.Base, grid.Cells());
    }

    [Fact]
    public void S20001_a_new_list_draws_the_rows_it_always_had_and_an_unknown_density_is_that()
    {
        var config = new MeetingsConfig();
        Assert.Equal((ItemDensity.Regular, ItemStyle.List), (config.Density, ((IItemList)config).Arrangement));
        config.Density = ItemDensity.Compact;
        Assert.Equal(ItemStyle.ColumnList, ((IItemList)config).Arrangement);
        Assert.Equal(3 * 30, MeetingItems.Sizing(config, Locale.En).Natural.Height);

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

        config.Style = ItemStyle.Grid;
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text(), details], Page(config).StyleLines.Select(l => l.Text));

        config.Style = ItemStyle.Table;
        var table = Page(config);
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), details], table.StyleLines.Select(l => l.Text));
    }

    [Fact]
    public void S16965_a_table_at_its_least_holds_every_column_head_and_a_cell()
    {
        // WR-14: the table at the shared least (260) read "M…", "W…", "W…" over one letter each.
        var table = new MeetingsConfig { Style = ItemStyle.Table };
        var least = MeetingItems.TableLeast(table, Locale.En);
        var sizing = MeetingItems.Sizing(table, Locale.En);
        Assert.Equal(least, sizing.Min.Width);
        Assert.True(least > ItemLayout.TableWidths.Min, $"{least}");
        Assert.True(sizing.Natural.Width >= least && sizing.Max.Width >= sizing.Natural.Width);

        // Each column shown takes room: hiding the place makes it narrower; the titles off never make it wider.
        Assert.True(MeetingItems.TableLeast(new MeetingsConfig { Style = ItemStyle.Table, HiddenParts = [ItemPart.Lead, ItemPart.Bar, ItemPart.Note] }, Locale.En) < least);
        Assert.True(MeetingItems.TableLeast(new MeetingsConfig { Style = ItemStyle.Table, ColumnTitles = false }, Locale.En) <= least);

        // The list, thin and grid keep the item base's own.
        var list = new MeetingsConfig();
        Assert.Equal(ItemLayout.Sizing(list, MeetingItems.Parts, action: true).Min, MeetingItems.Sizing(list, Locale.En).Min);
    }
}
