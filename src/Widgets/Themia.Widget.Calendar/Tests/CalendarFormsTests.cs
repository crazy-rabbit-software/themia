using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20820]..[S-20826] What the calendars show at every size, and what they say when nothing else fits.</summary>
public sealed class CalendarFormsTests
{
    private const double Title = 110;
    private static readonly DateOnly Today = new(2026, 12, 23);
    private static readonly DateTimeOffset Now = new(new DateTime(2026, 12, 23, 10, 15, 0));

    private static readonly CalendarKindConfig[] Kinds =
    [
        new CalendarWidgetConfig(), new CalendarWidgetConfig { Style = MonthStyle.Events }, new CalendarDayConfig(),
        new CalendarDayConfig { Style = DayStyle.Timeline }, new CalendarWeekConfig(), new CalendarStripConfig(), new CalendarYearConfig(),
        new CalendarAgendaConfig(),
    ];

    private static CalendarShape Of(CalendarKindConfig config, double width, double height) => CalendarForms.Of(config, width, height, Title);

    /// <summary>How much a form shows: the week's row and its column the same seven days.</summary>
    private static int Rank(CalendarForm form) => form switch { CalendarForm.Headed => 3, CalendarForm.Bare => 2, CalendarForm.Headline => 0, _ => 1 };

    [Fact]
    public void S20820_a_new_card_is_the_whole_face_and_the_smallest_the_headline()
    {
        foreach (var config in Kinds)
        {
            var natural = CalendarSizing.Sizing(config).Natural;
            var shape = Of(config, natural.Width, natural.Height);
            Assert.Equal((CalendarForm.Headed, true, true), (shape.Form, shape.Arrows, shape.Search));
            Assert.All(new[] { (20, 20), (80, 20), (20, 80), (60, 60) }, box => Assert.Equal(CalendarForm.Headline, Of(config, box.Item1, box.Item2).Form));
        }
    }

    [Theory]
    [InlineData(110, 100, CalendarForm.Bare)]
    [InlineData(100, 100, CalendarForm.Bare)]
    [InlineData(100, 90, CalendarForm.Bare)]
    [InlineData(300, 100, CalendarForm.Bare)]
    [InlineData(240, 120, CalendarForm.Bare)]
    [InlineData(300, 180, CalendarForm.Bare)]
    [InlineData(300, 190, CalendarForm.Headed)]
    [InlineData(160, 60, CalendarForm.WeekRow)]
    [InlineData(600, 20, CalendarForm.WeekRow)]
    [InlineData(30, 400, CalendarForm.WeekColumn)]
    [InlineData(60, 160, CalendarForm.WeekColumn)]
    [InlineData(90, 60, CalendarForm.Headline)]
    public void S20820_S20828_the_month_in_a_box(double width, double height, CalendarForm form)
        => Assert.Equal(form, Of(new CalendarWidgetConfig(), width, height).Form);

    [Fact]
    public void S20820_growing_a_card_never_takes_a_form_a_face_or_a_button_back()
    {
        foreach (var config in Kinds)
        {
            for (var length = 20; length <= 900; length += 5)
            {
                foreach (var other in new[] { 20, 40, 60, 80, 100, 130, 160, 300, 400, 800 })
                {
                    var held = new[] { (Of(config, length, other), Of(config, length + 5, other)), (Of(config, other, length), Of(config, other, length + 5)) };
                    foreach (var (small, large) in held)
                    {
                        Assert.True(Rank(large.Form) >= Rank(small.Form), $"{config.GetType().Name} {length} with {other}: {small.Form} then {large.Form}");
                        Assert.True((large.Arrows || !small.Arrows) && (large.Search || !small.Search));

                        // The week's strip and its hours, a list's cells and its rows: never back and forth.
                        Assert.False(small.Face == CalendarFaceKind.Week && large.Face == CalendarFaceKind.Strip, $"{length} with {other}");
                        Assert.False(small.Face is CalendarFaceKind.Rows or CalendarFaceKind.Hours && large.Face == CalendarFaceKind.Cells, $"{length} with {other}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S20823_the_search_leaves_before_the_arrows_and_never_as_the_month_changes()
    {
        var all = CalendarForms.HeadWidth(Title * CalendarForms.TitleShare, 3);
        Assert.Equal((true, true), CalendarForms.HeadButtons(all, Title));
        Assert.Equal((true, false), CalendarForms.HeadButtons(all - 1, Title));
        Assert.Equal((false, false), CalendarForms.HeadButtons(CalendarForms.HeadWidth(Title * CalendarForms.TitleShare, 2) - 1, Title));

        // The widest of the year's months, not the one on screen; a month 200 wide has them all, as it always had.
        var widest = CalendarForms.WidestTitle(CalendarStyle.Month, 2026, 7, Locale.En);
        var may = HeroFit.Ems(CalendarRules.Title(CalendarStyle.Month, new DateOnly(2026, 5, 1), Today, new CalendarPeriod(WeekStartDay.Sunday, 7, WeekFirstDay.Week), Locale.En)) * FamilyType.BodyStrong.FontSize;
        Assert.True(widest > may);
        Assert.Equal((true, true), CalendarForms.HeadButtons(200, widest));
    }

    [Fact]
    public void S20824_a_week_is_its_strip_until_its_hours_hold_all_seven_days()
    {
        Assert.Equal(CalendarFaceKind.Week, Of(new CalendarWeekConfig(), 400, 400).Face);
        Assert.All(new[] { (120, 240), (200, 160), (240, 180), (300, 200), (200, 800), (399, 800), (400, 200), (400, 269) }, box => Assert.Equal(CalendarFaceKind.Strip, Of(new CalendarWeekConfig(), box.Item1, box.Item2).Face));
        for (var width = 400; width < 900; width++)
        {
            Assert.True(CalendarForms.WeekGutter(width) + (7 * CalendarForms.LeastDay) <= width + LayoutMath.Tolerance);
        }
    }

    // ---- a day's cell ([S-20821]) -----------------------------------------------------------------------

    [Theory]
    [InlineData(160.0 / 7, 60, DayCellForm.Marked)]
    [InlineData(600.0 / 7, 20, DayCellForm.Line)]
    [InlineData(200.0 / 7, 20, DayCellForm.Number)]
    [InlineData(30, 400.0 / 7, DayCellForm.Marked)]
    [InlineData(60, 160.0 / 7, DayCellForm.Line)]
    [InlineData(20, 20, DayCellForm.Number)]
    [InlineData(40, 20, DayCellForm.Beside)]
    [InlineData(80, 20, DayCellForm.Line)]
    [InlineData(40, 40, DayCellForm.Marked)]
    public void S20821_a_day_in_its_cell(double width, double height, DayCellForm form)
        => Assert.Equal(form, CalendarForms.CellOf(width, height).Form);

    [Fact]
    public void S20821_a_larger_cell_never_loses_a_part_nor_draws_a_smaller_number()
    {
        static int Parts(DayCellForm form) => form switch { DayCellForm.Marked or DayCellForm.Line => 2, DayCellForm.Named or DayCellForm.Beside => 1, _ => 0 };
        foreach (var most in new[] { CalendarForms.MostNumber, CalendarForms.MostAlone })
        {
            for (var width = 14.5; width <= 120; width++)
            {
                for (var height = 12.0; height <= 100; height++)
                {
                    var cell = CalendarForms.CellOf(width, height, most);
                    Assert.True(cell.Number >= ScaleFloor.Text && cell.Letters >= ScaleFloor.Text);
                    foreach (var larger in new[] { CalendarForms.CellOf(width + 1, height, most), CalendarForms.CellOf(width, height + 1, most) })
                    {
                        Assert.True(Parts(larger.Form) >= Parts(cell.Form), $"{width} x {height}: {cell.Form} then {larger.Form}");
                        Assert.True(larger.Number >= cell.Number - 0.5, $"{width} x {height}: {cell} then {larger}");
                    }

                    // What stands over each other stands in the cell.
                    var tall = CalendarForms.LineOf(cell.Number) + (cell.Form is DayCellForm.Marked or DayCellForm.Named ? CalendarForms.LineOf(cell.Letters) : 0) + (cell.Form == DayCellForm.Marked ? MonthLayouts.DotRoom : 0);
                    Assert.True(tall <= Math.Max(height, 12) + 0.6, $"{width} x {height}: {cell} is {tall}");
                }
            }
        }
    }

    [Fact]
    public void S20827_a_failed_sync_has_its_own_room_on_every_card_but_the_two_smallest()
    {
        foreach (var (width, height) in new[] { (80.0, 20.0), (40, 40), (60, 60), (100, 30), (20, 80), (60, 160), (160, 60), (30, 400), (600, 20), (200, 20) })
        {
            foreach (var form in new[] { CalendarForm.WeekRow, CalendarForm.WeekColumn, CalendarForm.Headline })
            {
                var (end, top) = CalendarForms.MarkAt(form, width, height);
                Assert.True((end > 0) != (top > 0), $"{form} {width} x {height}");
            }
        }

        Assert.Equal((0.0, 0.0), CalendarForms.MarkAt(CalendarForm.Headline, 20, 20));
        Assert.Equal((0.0, 0.0), CalendarForms.MarkAt(CalendarForm.Headline, 40, 20));
    }

    [Theory]
    [InlineData(12, 4, 1)]
    [InlineData(3, 3, 10)]
    [InlineData(1, 1, 12)]
    [InlineData(4, 2, 9)]
    [InlineData(10, 5, 3)]
    public void S20825_a_year_in_a_small_card_shows_the_lines_that_hold_todays_month(int shown, int across, int first)
    {
        Assert.Equal(first, CalendarSizing.YearFrom(shown, across, 12));
        for (var month = 1; month <= 12; month++)
        {
            var from = CalendarSizing.YearFrom(shown, across, month);
            Assert.InRange(month, from, from + shown - 1);
        }
    }

    [Theory]
    [InlineData(10, 2, 6)]
    [InlineData(5, 5, 4)]
    [InlineData(4, 3, 4)]
    [InlineData(5, 1, 5)]
    [InlineData(20, 9, 12)]
    public void S20825_a_whole_year_stands_in_even_lines(int columns, int lines, int across)
        => Assert.Equal(across, CalendarSizing.YearAcross(columns, lines));

    // ---- the next events ([S-20826]) ----------------------------------------------------------------------

    private static CalendarEvent At(string subject, DateOnly day, int hour, bool allDay = false) => new()
    {
        Id = subject,
        Subject = subject,
        AllDay = allDay,
        Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0))),
        End = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0))).AddHours(allDay ? 24 : 1),
    };

    private static string[] Coming(params CalendarEvent[] events)
    {
        var days = Enumerable.Range(0, 2).Select(i => Today.AddDays(i)).Select(day => (day, CalendarRules.DayItems(events, [], day, TimeZoneInfo.Local)));
        return [.. EventCells.Coming(Locale.En, days, Today, Now).Select(w => $"{w.Time} {w.Name}")];
    }

    [Fact]
    public void S20826_the_next_events_are_those_not_over_a_days_timed_ones_first()
    {
        Assert.Equal(["11:00 Review", "All day Fair", "Thu 14:00 Call"], Coming(At("Fair", Today, 0, allDay: true), At("Standup", Today, 9), At("Review", Today, 11), At("Call", Today.AddDays(1), 14)));
        Assert.Equal(["09:00 Standup"], Coming(At("Standup", Today, 9)));
        Assert.Empty(Coming());
    }

    private static IReadOnlyList<EventPlace> Cells(double width, double height, int events = 5) => EventCells.Plan(width, height, [.. Enumerable.Repeat(new EventEms(2.6, 2.6, 9.0), events)]);

    [Theory]
    [InlineData(40, 20, 1, EventCellForm.Time)]
    [InlineData(80, 20, 1, EventCellForm.Time)]
    [InlineData(100, 30, 1, EventCellForm.Beside)]
    [InlineData(60, 60, 1, EventCellForm.Stacked)]
    [InlineData(40, 40, 1, EventCellForm.Time)]
    [InlineData(110, 100, 2, EventCellForm.Stacked)]
    [InlineData(60, 160, 4, EventCellForm.Stacked)]
    [InlineData(30, 400, 5, EventCellForm.Time)]
    [InlineData(600, 20, 3, EventCellForm.Beside)]
    [InlineData(600, 60, 5, EventCellForm.Beside)]
    [InlineData(160, 60, 2, EventCellForm.Beside)]
    public void S20826_the_events_a_room_holds(double width, double height, int shown, EventCellForm form)
    {
        var places = Cells(width, height);
        Assert.Equal(shown, places.Count);
        Assert.All(places, p => Assert.Equal(form, p.Form));
    }

    [Fact]
    public void S20826_cells_stand_whole_in_their_room_and_none_leaves_as_it_grows()
    {
        Assert.Empty(Cells(20, 20));
        for (var width = 40; width <= 640; width += 5)
        {
            for (var height = 20; height <= 420; height += 10)
            {
                var places = Cells(width, height);
                Assert.True(Cells(width, height + 10).Count >= places.Count, $"{width} x {height} taller");
                Assert.True(Cells(width + 5, height).Count >= places.Count, $"{width} x {height} wider");
                Assert.All(places, p =>
                {
                    Assert.True(p.TimeSize >= ScaleFloor.Text && p.Y >= -0.01 && p.Y + p.Height <= height + 0.01 && p.X + p.Width <= width + 0.01, $"{width} x {height}: {p}");
                    Assert.True(p.Form == EventCellForm.Time || p.Width - (2 * EventCells.Pad(width)) - EventCells.Bar >= EventCells.LeastName);
                });
                for (var i = 1; i < places.Count; i++)
                {
                    Assert.True(places[i].X > places[i - 1].X || places[i].Y >= places[i - 1].Y + places[i - 1].Height - 0.01);
                }
            }
        }
    }

    // ---- growing ([S-20839]) ---------------------------------------------------------------------------------

    /// <summary>A day like the sample's: a birthday's worth of an all-day event, one over, four to come, and two more days.</summary>
    private static readonly CalendarEvent[] Days =
    [
        At("Fair", Today, 0, allDay: true), At("Standup", Today, 9), At("Review", Today, 11), At("Lunch", Today, 12), At("One", Today, 14), At("Budget", Today, 16),
        At("Standup 2", Today.AddDays(1), 9), At("Call", Today.AddDays(1), 14), At("Release", Today.AddDays(1), 15), At("Retro", Today.AddDays(2), 15), At("Trip", Today.AddDays(3), 0, allDay: true),
    ];

    /// <summary>The events still to come that a card says, by the same steps the view takes.</summary>
    private static HashSet<string> Said(CalendarKindConfig config, double width, double height)
    {
        var zone = TimeZoneInfo.Local;
        IReadOnlyList<(DateOnly, IReadOnlyList<DayItem>)> days = config is CalendarAgendaConfig
            ? CalendarRules.Agenda(Days, [], Today, Today.AddDays(13), zone, 50, Now)
            : [(Today, CalendarRules.DayItems(Days, [], Today, zone))];
        var shape = Of(config, width, height);
        var room = height - (shape.Form == CalendarForm.Headed ? HeadLayout.NaturalBand : 0);
        var strip = shape.Face == CalendarFaceKind.Strip;
        if (strip && shape.Form > CalendarForm.Bare)
        {
            return [];
        }

        IEnumerable<DayItem> said;
        if (shape.Face is CalendarFaceKind.Rows or CalendarFaceKind.Hours || (strip && CalendarForms.StripRows(config, width, height)))
        {
            said = CalendarShown.Listed(config, width, height, days, Today, Now).Select(i => i.Item);
        }
        else if (shape.Face == CalendarFaceKind.Week)
        {
            // The week's hours: today's among them, its all-day events in the band.
            var hours = CalendarSizing.DayHours(room - CalendarSizing.WeekHoursOver, ItemGrid.Default());
            var window = CalendarFit.HoursOf(hours.Shown, hours.Pitch, 9, 17, 11);
            said = days[0].Item2.Where(i => i.Event!.AllDay || CalendarFit.Place(i.Event.Start, i.Event.End, Today, zone, window) is not null);
        }
        else
        {
            var under = strip ? room - CalendarSizing.StripIn(room, ItemGrid.Default()).Band : room;
            var words = CalendarShown.Words(config, width, height, days, Today, Now, Locale.En);
            said = CalendarShown.Cells(width, under, words).Select(c => c.Words.Item);
        }

        return [.. said.Where(i => !EventCells.Over(i, Now)).Select(i => i.Event!.Subject)];
    }

    [Fact]
    public void S20839_an_event_a_card_says_is_still_there_wider_taller_and_both()
    {
        CalendarKindConfig[] kinds = [new CalendarAgendaConfig(), new CalendarAgendaConfig { Lines = 2 }, new CalendarDayConfig(), new CalendarDayConfig { Style = DayStyle.Timeline }, new CalendarStripConfig(), new CalendarWeekConfig()];
        foreach (var config in kinds)
        {
            var said = new Dictionary<(int, int), HashSet<string>>();
            HashSet<string> At(int width, int height) => said.TryGetValue((width, height), out var held) ? held : said[(width, height)] = Said(config, width, height);
            for (var width = 20; width <= 900; width += 10)
            {
                for (var height = 20; height <= 500; height += 10)
                {
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10), (width + 10, height + 10) })
                    {
                        Assert.True(At(w, h).IsSupersetOf(At(width, height)), $"{config.GetType().Name} {width} x {height}: {string.Join(", ", At(width, height))}; {w} x {h}: {string.Join(", ", At(w, h))}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(160, 80, 3)]
    [InlineData(200, 100, 4)]
    [InlineData(240, 120, 5)]
    [InlineData(280, 140, 5)]
    [InlineData(300, 210, 5)]
    public void S20839_the_agenda_from_a_small_card_to_a_new_one(double width, double height, int events)
        => Assert.Equal(events, Said(new CalendarAgendaConfig(), width, height).Count);

    [Fact]
    public void S20839_a_months_dots_and_weekdays_never_leave_as_its_title_comes()
    {
        foreach (var events in new[] { false, true })
        {
            var config = new CalendarWidgetConfig { Style = events ? MonthStyle.Events : MonthStyle.Month };
            MonthLayout At(double width, double height)
            {
                var headed = Of(config, width, height).Form == CalendarForm.Headed;
                return MonthLayouts.Plan(width, height - (headed ? HeadLayout.NaturalBand : 0), 0, ItemGrid.Default(), 3, 5, events);
            }

            for (var width = 110; width <= 800; width += 10)
            {
                for (var height = 100; height <= 500; height += 10)
                {
                    var small = At(width, height);
                    foreach (var large in new[] { At(width + 10, height), At(width, height + 10), At(width + 10, height + 10) })
                    {
                        Assert.True(large.KeepsDots || large.Face == MonthFace.Chips || !small.KeepsDots, $"{width} x {height}: dots gone");
                        Assert.True(large.HeaderHeight > 0 || small.HeaderHeight <= 0, $"{width} x {height}: weekdays gone");
                        Assert.Equal(CalendarSizing.MonthWeeks, large.Rows);
                    }
                }
            }
        }
    }

    [Fact]
    public void S20839_a_day_whose_next_event_is_past_the_lists_foot_leaves_out_what_is_over()
    {
        var items = CalendarRules.DayItems(Days, [], Today, TimeZoneInfo.Local);
        string[] Rows(int held, DateTimeOffset now, bool always = false) => [.. EventCells.Rows(items, held, always, now).Take(held).Select(i => i.Event!.Subject)];

        // The next one is the third row: as it always was. Later in the day it is not among three.
        Assert.Equal(["Fair", "Standup", "Review"], Rows(3, Now));
        Assert.Equal(["Fair", "One", "Budget"], Rows(3, Now.AddHours(3)));
        Assert.Equal(["Fair", "Review", "Lunch"], Rows(3, Now, always: true));
        Assert.Equal(6, Rows(6, Now, always: true).Length);
    }

    [Fact]
    public void S20930_the_mark_of_a_failed_sync_has_its_own_room_or_the_face_gives_way()
    {
        Assert.Equal((CalendarForms.MarkRoom, 0.0), CalendarForms.MarkBeside(CalendarFaceKind.Month, 110, 80));
        Assert.Equal((0.0, CalendarForms.MarkRoom), CalendarForms.MarkBeside(CalendarFaceKind.Month, 100, 100));
        Assert.Null(CalendarForms.MarkBeside(CalendarFaceKind.Month, 100, 80));
        Assert.Equal((CalendarForms.MarkRoom, 0.0), CalendarForms.MarkBeside(CalendarFaceKind.Hours, 110, 150));

        // Under a head the title is whole beside it, or the head leaves.
        var least = CalendarForms.Need(new CalendarWidgetConfig(), Title).Width;
        Assert.Equal(CalendarForm.Headed, CalendarForms.Of(new CalendarWidgetConfig(), least, 300, Title).Form);
        Assert.Equal(CalendarForm.Bare, CalendarForms.Of(new CalendarWidgetConfig(), least, 300, Title, marked: true).Form);
        Assert.Equal(CalendarForm.Headed, CalendarForms.Of(new CalendarWidgetConfig(), least + 28, 300, Title, marked: true).Form);
    }

    [Fact]
    public void S20932_no_column_is_cut_while_another_has_room_to_spare()
    {
        Assert.Equal([110.0, 90, 100], ColumnShares.Of([100, 80, 90], 300));
        Assert.Equal([80.0, 110, 110], ColumnShares.Of([80, 200, 150], 300));
        Assert.Equal([100.0, 100, 100], ColumnShares.Of([200, 200, 200], 300));
    }

    // ---- the strip and the lists ([S-20833], [S-20834]) -----------------------------------------------------

    [Fact]
    public void S20833_a_low_strip_gives_its_inset_and_then_its_counts_and_a_new_ones_band_stays()
    {
        var grid = ItemGrid.Default();
        Assert.Equal((100.0, 12.0), CalendarSizing.StripIn(190, grid));
        Assert.Equal((100.0, 12.0), CalendarSizing.StripIn(128, grid));
        Assert.Equal(92, CalendarSizing.StripIn(120, grid).Band, 6);
        Assert.Equal(110, CalendarSizing.StripIn(110, grid).Band);
        for (var height = Math.Ceiling(CalendarSizing.LeastStrip); height < 130; height++)
        {
            var (band, top) = CalendarSizing.StripIn(height, grid);
            var marks = height >= CalendarSizing.CountedStrip ? CalendarFit.WeekMarks + 1 : CalendarFit.WeekMarks;
            Assert.True(top + CalendarSizing.WeekHead + CalendarFit.MarksHeight([marks]) <= band + 0.01, $"{height}");
        }
    }

    [Theory]
    [InlineData(100, 5, 90)]
    [InlineData(109, 5, 109)]
    [InlineData(99.9, 5, 90)]
    [InlineData(100, 4, 90)]
    [InlineData(90, 3, 90)]
    [InlineData(100, 2, 100)]
    [InlineData(20, 5, 20)]
    public void S20834_a_last_row_of_which_less_than_a_third_would_show_is_not_drawn(double room, int rows, double held)
        => Assert.Equal(held, CalendarSizing.Unslivered(room, 30, rows), 6);
}
