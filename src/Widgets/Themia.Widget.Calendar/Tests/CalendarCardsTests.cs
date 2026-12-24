using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-21820]..[S-21825] [S-21834] [S-21836] The cards of the month, the year and the week strip in every box from 20 to 1000 by 800.</summary>
public sealed class CalendarCardsTests
{
    private const int Step = 10, Widest = 1000, Highest = 800;

    private static double Band(double width, double height) => CalendarBar.Stands(width, height) ? CalendarBar.Band : 0;

    private static bool MonthBar(double width, double height) => CalendarBar.Stands(width, height, CalendarBar.MonthHeight);

    private static MonthCard Month(double width, double height, int weeks = 5, bool lines = false, bool bar = true)
        => MonthCard.Of(width, height, bar && MonthBar(width, height) ? CalendarBar.Band : 0, weeks, lines);

    private static YearCard Year(double width, double height, bool numbers = false, bool bar = true) => YearCard.Of(width, height, bar ? Band(width, height) : 0, numbers);

    private static StripCard Strip(double width, double height, bool bar = true) => StripCard.Of(width, height, bar ? Band(width, height) : 0);

    private static IEnumerable<(int Width, int Height)> Boxes()
        => from width in Enumerable.Range(2, (Widest / Step) - 1) from height in Enumerable.Range(2, (Highest / Step) - 1) select (width * Step, height * Step);

    /// <summary>Every part whole DIPs, inside the card, on none of the others; words at least the card's inset from its sides where it has one.</summary>
    private static void Stands<T>(string kind, IReadOnlyList<CardPart<T>> parts, double width, double height)
        where T : struct, Enum
    {
        var body = height - (typeof(T) == typeof(MonthPart) ? MonthBar(width, height) ? CalendarBar.Band : 0 : Band(width, height));
        Assert.NotEmpty(parts);
        foreach (var part in parts)
        {
            var box = part.Box;
            var at = $"{kind} {width} x {height}: {part.Part} {box}";
            Assert.True(box.X == Math.Floor(box.X) && box.Y == Math.Floor(box.Y) && box.Width == Math.Floor(box.Width) && box.Height == Math.Floor(box.Height), at);
            Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= body, at);
            if (part.Step is { } step)
            {
                Assert.True(part.Lines >= 1 && box.Height >= Math.Min(body, (part.Lines * step.LineHeight) - 1), at + " cuts its words");
                Assert.True(part.Side == PartSide.Middle || width < 100 || (box.X >= FamilySpace.Inset && box.X + box.Width <= width - FamilySpace.Inset), at + " leaves its padding");
            }

            foreach (var other in parts.Where(o => !o.Equals(part)))
            {
                var o = other.Box;
                Assert.False(box.X < o.X + o.Width && o.X < box.X + box.Width && box.Y < o.Y + o.Height && o.Y < box.Y + box.Height, at + $" is on {other.Part} {o}");
            }
        }
    }

    [Fact]
    public void S21820_every_part_stands_whole_and_alone_in_every_box()
    {
        foreach (var (width, height) in Boxes())
        {
            Stands("month", Month(width, height).Parts, width, height);
            Stands("month of six", Month(width, height, weeks: 6).Parts, width, height);
            Stands("events month", Month(width, height, lines: true).Parts, width, height);
            Stands("year", Year(width, height).Parts, width, height);
            Stands("year of numbers", Year(width, height, numbers: true).Parts, width, height);
            Stands("strip", Strip(width, height).Parts, width, height);
        }
    }

    [Fact]
    public void S21820_lines_of_words_begin_at_the_edge_and_bare_room_is_at_the_foot()
    {
        foreach (var (width, height) in Boxes().Where(b => b.Width >= 60))
        {
            var at = $"{width} x {height}";
            Assert.True(Strip(width, height).Parts.Where(p => p.Part == StripPart.Today).All(p => p.Side == PartSide.Start), at);
            Assert.True(Year(width, height).Parts.Where(p => p.Step is not null).All(p => p.Side != PartSide.Middle), at);
            Assert.True(Month(width, height).Parts.Where(p => p.Part == MonthPart.Date).All(p => p.Side == PartSide.Start), at);
            if (height >= 60)
            {
                Assert.True(Strip(width, height).Parts.Min(p => p.Box.Y) <= FamilySpace.Inset, at);
                Assert.True(Year(width, height).Parts.Min(p => p.Box.Y) <= FamilySpace.Inset, at);
            }
        }
    }

    [Fact]
    public void S20827_the_mark_of_a_failed_sync_costs_a_small_card_no_part()
    {
        foreach (var (width, height) in new[] { (110, 100), (160, 60), (120, 240), (170, 160) })
        {
            var mark = new GraphBox(width - 17, FamilySpace.S1, 16, 16);
            var whole = Year(width, height).Parts;
            var beside = CalendarBar.Beside(whole, mark);
            Assert.NotNull(beside);
            Assert.Equal(whole.Select(p => p.Part), beside.Select(p => p.Part));
            Assert.DoesNotContain(beside, p => p.Box.X + p.Box.Width > mark.X && p.Box.Y < mark.Y + mark.Height);
            Assert.NotNull(CalendarBar.Beside(Month(width, height).Parts, mark));
            Assert.NotNull(CalendarBar.Beside(Strip(width, height).Parts, mark));
        }

        // Days across the whole card do not make room: the card is laid beside the mark.
        Assert.Null(CalendarBar.Beside(Strip(300, 120).Parts, new GraphBox(283, 4, 16, 16)));
    }

    [Fact]
    public void S21820_a_hidden_bar_gives_its_room_and_the_same_card()
    {
        foreach (var (width, height) in new[] { (180, 200), (300, 230), (560, 400), (900, 700) })
        {
            Assert.Equal(Month(width, height).Parts.Select(p => p.Part), MonthCard.Of(width, height, 0, 5).Parts.Select(p => p.Part).Intersect(Month(width, height).Parts.Select(p => p.Part)));

            // Its month stands in the bar's place, the days where they stand under a bar.
            var (bare, barred) = (MonthCard.Of(width, height, 0, 5), Month(width, height));
            Assert.Equal(barred.Days!.Value.Box, bare.Days!.Value.Box with { Y = bare.Days.Value.Box.Y - CalendarBar.Band });
            Assert.Equal(barred.Days.Value.Step, bare.Days.Value.Step);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21820_a_month_without_a_bar_says_which_month_it_is_on_its_first_line(bool lines)
    {
        foreach (var (width, height) in Boxes().Where(b => MonthBar(b.Width, b.Height)))
        {
            var bare = Month(width, height, lines: lines, bar: false).Parts;
            var title = Assert.Single(bare, p => p.Part == MonthPart.Title).Box;
            Assert.True(title.Y < CalendarBar.Band && bare.Where(p => p.Part is MonthPart.Days or MonthPart.Lines).All(p => p.Box.Y >= title.Y + title.Height), $"{width} x {height}");
            Assert.DoesNotContain(Month(width, height, lines: lines).Parts, p => p.Part == MonthPart.Title);
        }
    }

    [Fact]
    public void S21820_a_small_page_keeps_its_words_off_its_sides_and_its_list_off_its_date()
    {
        foreach (var width in new[] { 60, 70, 80, 90 })
        {
            var weekday = Assert.Single(Month(width, 80).Parts, p => p.Part == MonthPart.Weekday).Box;
            Assert.True(weekday.X >= 4 && weekday.X + weekday.Width <= width - 4, $"{width}");
        }

        var page = Month(120, 240).Parts;
        var date = Assert.Single(page, p => p.Part == MonthPart.Day).Box;
        Assert.Equal(date.Y + date.Height + 4, Assert.Single(page, p => p.Part == MonthPart.Events).Box.Y);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void S21821_a_larger_month_never_says_less(bool lines, bool bar)
        => BoxWalk.Contain($"month, lines {lines}, bar {bar}", (width, height) =>
        {
            var card = Month(width, height, lines: lines, bar: bar);
            string[] titled = bar && MonthBar(width, height) && CalendarForms.Figured(width, 110, 45, marked: false) ? ["week"] : card.Days is { Numbers: > 0 } ? ["week"] : [];
            return card.Parts.SelectMany(p => (string[])(p.Part switch
            {
                MonthPart.Day or MonthPart.Date => ["today"],
                MonthPart.Week => ["week"],
                MonthPart.Next or MonthPart.Until => ["next"],
                MonthPart.Squares => ["month"],
                MonthPart.Days => ["today", "month"],
                MonthPart.Events => ["next", "events"],
                MonthPart.Coming => ["next", "events", "coming"],
                MonthPart.Lines => ["today", "month", "next", "events", "coming", "week"],
                _ => [],
            })).Concat(titled);
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21820_among_the_months_and_among_the_columns_a_larger_card_names_no_event_less(bool bar)
    {
        // A column too narrow for a month names events a month does not: the month is the card's subject (the owner's WR-9). Within either none is lost.
        double Rows(double width, double height)
            => Month(width, height, bar: bar).Parts.Where(p => p.Part == MonthPart.Events).Sum(p => p.Box.Height < 40 ? 1 : p.Box.Height / (width < CalendarBar.LeastWidth ? 60 : 40));

        bool Drawn(double width, double height) => Month(width, height, bar: bar).Days is not null;
        int Days(double width, double height) => Month(width, height, bar: bar).Parts.Any(p => p.Part is MonthPart.Days or MonthPart.Squares) ? 31 : 1;

        foreach (var (width, height) in Boxes())
        {
            foreach (var (w, h) in new[] { (width + Step, height), (width, height + Step) })
            {
                Assert.True(Drawn(width, height) != Drawn(w, h) || (width < CalendarBar.LeastWidth && w >= CalendarBar.LeastWidth) || Rows(w, h) >= Rows(width, height), $"{width} x {height}: {Rows(width, height)}, {w} x {h}: {Rows(w, h)}");
                Assert.True(Days(w, h) >= Days(width, height), $"{width} x {height} shows its month, {w} x {h} does not");
            }
        }
    }

    [Fact]
    public void S21821_the_events_beside_a_month_have_the_room_they_had_under_it()
    {
        static double Events(double width) => Month(width, 300).Parts.Single(p => p.Part == MonthPart.Events).Box.Width;
        Assert.True(Events(MonthCard.BesideWidth) >= 300);
        Assert.True(Events(MonthCard.ThirdWidth) >= 400);
    }

    [Fact]
    public void S21822_a_larger_month_never_draws_smaller_numbers_and_paging_keeps_their_size()
    {
        foreach (var (width, height) in Boxes().Where(b => MonthBar(b.Width, b.Height)))
        {
            var days = Month(width, height).Days!.Value;
            Assert.Contains(days.Step, new[] { FamilyType.Caption, FamilyType.Body, FamilyType.Title });

            // The room and the step are the card's, whatever month is on view; its number, today's round and the mark stand in the row.
            foreach (var weeks in new[] { 4, 6 })
            {
                var other = Month(width, height, weeks).Days!.Value;
                Assert.Equal((days.Box, days.Step), (other.Box, other.Step));
                Assert.True(other.Row + 1e-6 >= other.Step.LineHeight + MonthCard.Mark, $"{width} x {height} of {weeks}: {other.Row}");
            }

            foreach (var larger in new[] { Month(width + Step, height), Month(width, height + Step), Month(width + Step, height + Step) })
            {
                Assert.True(larger.Days!.Value.Step.FontSize >= days.Step.FontSize, $"{width} x {height}: {days.Step} then {larger.Days.Value.Step}");
            }
        }

        // [S-21822] The owner's rule: the numbers grow with the cell.
        Assert.Equal((FamilyType.Caption, FamilyType.Body, FamilyType.Title), (MonthCard.StepOf(22, 19), MonthCard.StepOf(36, 25), MonthCard.StepOf(44, 40)));
    }

    [Fact]
    public void S21823_a_mark_is_as_long_as_its_day_is_booked_and_grows_with_the_cell()
    {
        var small = Month(300, 230).Days!.Value;
        var large = Month(540, 600).Days!.Value;
        Assert.Equal(0, small.MarkOf(TimeSpan.Zero));
        Assert.Equal(FamilySpace.S1, small.MarkOf(TimeSpan.FromMinutes(5)));
        for (var hours = 1; hours < 14; hours++)
        {
            Assert.True(small.MarkOf(TimeSpan.FromHours(hours + 1)) >= small.MarkOf(TimeSpan.FromHours(hours)));
            Assert.True(large.MarkOf(TimeSpan.FromHours(hours)) >= small.MarkOf(TimeSpan.FromHours(hours)));
            Assert.True(small.MarkOf(TimeSpan.FromHours(hours)) <= small.FullMark && small.FullMark < small.Column);
        }

        Assert.Equal(large.MarkOf(TimeSpan.FromHours(6)), large.MarkOf(TimeSpan.FromHours(12)));
    }

    [Theory]
    [InlineData(30, new double[] { 60 }, "0:0+30")]
    [InlineData(30, new double[] { 60, 60 }, "0:0+15 1:16+14")]
    [InlineData(4, new double[] { 600, 1 }, "0:0+2 1:3+1")]
    [InlineData(4, new double[] { 60, 60, 60 }, "1:0+2 2:3+1")]
    [InlineData(10, new double[] { 0 }, "")]
    public void S21823_a_mark_is_shared_by_the_calendars_within_its_length(double length, double[] minutes, string parts)
    {
        var split = BookedMark.Split(length, [.. minutes.Select(TimeSpan.FromMinutes)]);
        Assert.Equal(parts, string.Join(" ", split.Select(p => FormattableString.Invariant($"{p.Index}:{p.From}+{p.Length}"))));
    }

    [Fact]
    public void S21834_a_larger_year_never_shows_fewer_months_nor_loses_what_it_leads_with()
    {
        foreach (var numbers in new[] { false, true })
        {
            foreach (var (width, height) in Boxes())
            {
                var card = Year(width, height, numbers);
                Assert.Contains(card.Parts, p => p.Part is YearPart.When or YearPart.Line);
                Assert.InRange(YearCard.From(Math.Max(1, card.Shown), 12) + Math.Max(1, card.Shown) - 1, 12, 12);

                // Whole blocks of one size, never stretched.
                foreach (var months in card.Parts.Where(p => p.Part == YearPart.Months && p.Box.Height > card.Block.Height))
                {
                    Assert.True(card.Block.RoomOf(card.Columns) + months.Box.X <= width, $"{width} x {height}: {card.Columns} months a line");
                }

                foreach (var larger in new[] { Year(width + Step, height, numbers), Year(width, height + Step, numbers) }.Where(l => l.Block.Written == card.Block.Written))
                {
                    Assert.True(larger.Shown >= card.Shown, $"{(numbers ? "numbers" : "squares")} {width} x {height}: {card.Shown} then {larger.Shown}");
                }
            }
        }
    }

    [Fact]
    public void S21834_the_list_beside_the_year_neither_moves_nor_resizes_its_months()
    {
        for (var height = 330; height <= Highest; height += Step)
        {
            var alone = Year(YearCard.BesideWidth - Step, height);
            for (var width = YearCard.BesideWidth; width <= Widest; width += (int)Step)
            {
                var beside = Year(width, height);
                Assert.Contains(beside.Parts, p => p.Part == YearPart.List);
                Assert.Equal((alone.Block, alone.Columns, alone.Lines), (beside.Block, beside.Columns, beside.Lines));
                Assert.Equal(alone.Parts.Single(p => p.Part == YearPart.Months).Box, beside.Parts.Single(p => p.Part == YearPart.Months).Box);
            }
        }
    }

    [Fact]
    public void S21834_a_low_wide_year_has_the_rows_of_a_narrower_ones_list()
    {
        for (var height = 170.0; height < 300; height += Step)
        {
            // The narrower card's list has a heading of 30 first.
            var list = Assert.Single(Year(YearCard.BesideWidth, height).Parts, p => p.Part == YearPart.List).Box.Height - 30;
            var rows = Assert.Single(Year(YearCard.LowWidth, height).Parts, p => p.Part == YearPart.Rows).Box.Height;
            Assert.True(rows >= list, $"{height}: {rows} for {list}");
        }
    }

    [Theory]
    [InlineData(12, 7, 1)]
    [InlineData(4, 12, 9)]
    [InlineData(4, 2, 1)]
    [InlineData(1, 5, 5)]
    public void S21835_the_months_shown_end_with_todays(int shown, int current, int first) => Assert.Equal(first, YearCard.From(shown, current));

    [Theory]
    [InlineData(1.0, 7, 2)]
    [InlineData(1.25, 9, 2)]
    [InlineData(1.5, 10, 3)]
    [InlineData(1.75, 12, 3)]
    [InlineData(2.0, 14, 4)]
    [InlineData(2.5, 17, 5)]
    [InlineData(3.0, 21, 6)]
    public void S17797_a_years_day_square_and_its_gap_are_whole_device_pixels(double scale, double side, double gap)
    {
        var square = DaySquare.On(7, 2, scale);
        Assert.Equal(side, square.Side * scale, 6);
        Assert.Equal(gap, square.Gap * scale, 6);
        Assert.True(square.Pitch <= 9 + 1e-6);
        Assert.Equal(Math.Round(DaySquare.At(13, scale) * scale), DaySquare.At(13, scale) * scale, 6);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(40)]
    [InlineData(60)]
    [InlineData(80)]
    [InlineData(90)]
    public void S21820_the_smallest_forms_reach_the_edges_of_no_card_and_not_past_them(double card)
    {
        var taken = Themia.Sdk.Kit.FamilySpace.TakenAt(card);
        var (at, width) = CalendarBar.OnNoCard(card + (2 * taken));
        Assert.True(width < 100);

        // A line in the middle has no inset of its own, a wider one its 4: either starts at the card's edge and ends at it.
        var inset = width < CalendarBar.Middled ? 0 : Themia.Sdk.Kit.FamilySpace.S1;
        Assert.InRange(at + inset - taken, -2, 2.5);
        Assert.True(width - (2 * inset) <= card + 4, $"{width} over {card}");
        Assert.Equal((0, 324), CalendarBar.OnNoCard(324));
    }

    [Fact]
    public void S21836_a_wider_strip_never_gives_its_days_less_room_than_a_new_one()
    {
        var least = Strip(StripCard.BesideWidth, 230).Parts.Single(p => p.Part == StripPart.Hours).Box.Width;
        Assert.All(Enumerable.Range((int)(StripCard.NewWidth / Step), 60), w => Assert.True(Strip(w * Step, 230).Parts.Single(p => p.Part == StripPart.Hours).Box.Width >= least, $"{w * Step}"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21836_a_larger_strip_never_says_less(bool bar)
        => BoxWalk.Contain($"strip, bar {bar}", (width, height) => Strip(width, height, bar).Parts.SelectMany(p => (string[])(p.Part switch
        {
            StripPart.Today => ["hours"],
            StripPart.Hours => ["hours", "heads"],
            StripPart.Heads or StripPart.Letters => ["heads"],
            StripPart.Columns => ["columns"],
            StripPart.Events => ["events"],
            StripPart.AllDay => ["all day"],
            _ => [],
        })));

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void S21834_a_larger_year_never_says_less(bool numbers, bool bar)
        => BoxWalk.Contain($"year, numbers {numbers}, bar {bar}", (width, height) =>
        {
            // A name says its days behind it where it has a line for both, or two lines, and no part of its own does.
            var parts = Year(width, height, numbers, bar).Parts;
            var dated = height >= 48 && !parts.Any(p => p.Part is YearPart.Dates or YearPart.Bar);
            return parts.SelectMany(p => (string[])(p.Part switch
            {
                YearPart.When => ["when"],
                YearPart.Dates => ["days"],
                YearPart.Name when dated && (p.Lines > 1 || p.Box.Width >= 236) => ["name", "days"],
                YearPart.Name => ["name"],
                YearPart.Line => p.Box.Width >= 268 ? ["when", "name", "days"] : ["when"],
                YearPart.Months => ["months"],
                YearPart.Rows or YearPart.List => ["after"],
                _ => [],
            }));
        });

    [Fact]
    public void S21836_a_strips_day_stands_in_one_line_from_its_head_to_its_column()
    {
        foreach (var (width, height) in Boxes())
        {
            var across = Strip(width, height).Parts.Where(p => p.Part is StripPart.Heads or StripPart.Hours or StripPart.Columns or StripPart.Letters).Select(p => (p.Box.X, p.Box.Width)).Distinct();
            Assert.True(across.Count() <= 1, $"{width} x {height}");
        }
    }

    // ---- the lines of a month with events ([S-21825]) -----------------------------------------------------------

    [Fact]
    public void S21825_a_days_own_events_stand_before_what_every_day_has()
    {
        Assert.Equal([(1, 1), (2, 2)], MonthLines.Kept([(1, true), (1, false), (2, false)], 3));
        Assert.Equal([(0, 1), (1, 1), (2, 2)], MonthLines.Kept([(1, true), (1, false), (2, false)], 4));
        Assert.Equal([(0, 1)], MonthLines.Kept([(2, false)], 1));
        Assert.Empty(MonthLines.Kept([(1, false)], 0));
        Assert.Empty(MonthLines.Kept([], 3));
    }

    [Fact]
    public void S21825_a_larger_cell_never_names_an_entry_less()
    {
        // The day of the review: two lines, one, one, two, one. A wider column needs fewer lines, a higher row has more of them.
        (int Lines, bool Daily)[][] widths = [[(2, false), (1, false), (1, false), (2, false), (1, false), (1, true)], [(1, false), (1, false), (1, false), (2, false), (1, false), (1, true)], [(1, false), (1, false), (1, false), (1, false), (1, false), (1, true)]];
        for (var room = 0; room < 9; room++)
        {
            for (var w = 0; w < widths.Length; w++)
            {
                var kept = MonthLines.Kept(widths[w], room);
                Assert.True(kept.Sum(k => k.Lines) <= room);
                Assert.Subset(MonthLines.Kept(widths[w], room + 1).Select(k => k.Index).ToHashSet(), kept.Select(k => k.Index).ToHashSet());
                Assert.Subset(MonthLines.Kept(widths[Math.Min(w + 1, 2)], room).Select(k => k.Index).ToHashSet(), kept.Select(k => k.Index).ToHashSet());
            }
        }
    }

    [Fact]
    public void S21825_the_starts_wait_until_every_name_stands_whole_with_its_own()
    {
        Assert.True(MonthLines.StandWhole([], 0));
        Assert.True(MonthLines.StandWhole([3, 2, 1], 6));
        Assert.False(MonthLines.StandWhole([3, 2, 1], 5));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(40)]
    [InlineData(60)]
    [InlineData(80)]
    public void S21836_a_low_strip_keeps_the_line_of_a_narrower_one_beside_its_columns(double height)
    {
        double Room(double width) => Strip(width, height).Parts.Single(p => p.Part == StripPart.Today).Box.Width;
        var least = Room(80);
        Assert.All(Enumerable.Range(5, 36), i => Assert.True(Room(i * 20) >= least, $"{i * 20} x {height}: {Room(i * 20)}"));
    }

    [Fact]
    public void S21825_what_repeats_is_the_same_name_at_the_same_time_on_most_of_the_weeks_days()
    {
        var monday = new DateOnly(2026, 12, 21);
        Themia.Core.Office.CalendarEvent At(string name, int day, int hour) => new()
        {
            Id = $"{name}{day}",
            Subject = name,
            Start = new DateTimeOffset(monday.AddDays(day).ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero),
            End = new DateTimeOffset(monday.AddDays(day).ToDateTime(new TimeOnly(hour + 1, 0)), TimeSpan.Zero),
        };

        var events = Enumerable.Range(0, 4).Select(d => At("Standup", d, 9)).Concat(Enumerable.Range(0, 4).Select(d => At("Review", d, 9 + d))).Concat(Enumerable.Range(0, 3).Select(d => At("Gym", d, 18)));
        Assert.Equal(["Standup"], MonthLines.Repeated(events, monday, TimeZoneInfo.Utc));
    }
}
