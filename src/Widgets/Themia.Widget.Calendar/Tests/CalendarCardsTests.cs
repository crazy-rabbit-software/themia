using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-21820] [S-24641] [S-22930] The cards of the month and the year in every box from 20 to 1000 by 800.</summary>
public sealed class CalendarCardsTests
{
    private const int Step = 10, Widest = 1000, Highest = 800;

    private static bool MonthBar(double width, double height) => CalendarBar.Stands(width, height);

    private static MonthCard Month(double width, double height, bool bar = true)
        => MonthCard.Of(width, height, bar && MonthBar(width, height) ? CalendarBar.Band : 0);

    private static IEnumerable<(int Width, int Height)> Boxes()
        => from width in Enumerable.Range(2, (Widest / Step) - 1) from height in Enumerable.Range(2, (Highest / Step) - 1) select (width * Step, height * Step);

    /// <summary>Every part whole DIPs, inside the card, on none of the others; words at least the card's inset from its sides where it has one.</summary>
    private static void Stands<T>(string kind, IReadOnlyList<CardPart<T>> parts, double width, double height, bool bar = true)
        where T : struct, Enum
    {
        var body = height - (bar && MonthBar(width, height) ? CalendarBar.Band : 0);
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
            Stands("month without a bar", Month(width, height, bar: false).Parts, width, height, bar: false);
        }
    }

    [Fact]
    public void S21820_the_months_date_begins_at_the_edge()
    {
        foreach (var (width, height) in Boxes().Where(b => b.Width >= 60))
        {
            var at = $"{width} x {height}";
            Assert.True(Month(width, height).Parts.Where(p => p.Part == MonthPart.Date).All(p => p.Side == PartSide.Start), at);
        }
    }

    [Fact]
    public void S24641_a_hidden_bar_gives_its_room_to_the_same_month()
    {
        foreach (var (width, height) in Boxes().Where(b => MonthBar(b.Width, b.Height)))
        {
            var (bare, barred) = (Month(width, height, bar: false).Parts, Month(width, height).Parts);
            Assert.Equal([MonthPart.Title, MonthPart.Grid], bare.Select(p => p.Part));
            Assert.Equal([MonthPart.Grid], barred.Select(p => p.Part));
            Assert.True(bare[1].Box.Height >= barred[0].Box.Height && bare[1].Box.Y >= bare[0].Box.Y + bare[0].Box.Height, $"{width} x {height}");
        }
    }

    [Fact]
    public void S24641_the_month_fills_every_card_with_room_for_its_numbers_and_has_no_list()
    {
        foreach (var (width, height) in Boxes())
        {
            foreach (var bar in new[] { true, false })
            {
                var parts = Month(width, height, bar).Parts;
                var grid = parts.Where(p => p.Part == MonthPart.Grid).ToList();
                Assert.Equal(width >= MonthGrid.LeastWidth && height >= MonthGrid.LeastHeight, grid.Count == 1);
                if (grid.Count == 1)
                {
                    var under = height - (bar && MonthBar(width, height) ? CalendarBar.Band : 0);
                    Assert.Equal((0, width, under), (grid[0].Box.X, grid[0].Box.Width, grid[0].Box.Y + grid[0].Box.Height));
                    Assert.All(parts, p => Assert.True(p.Part is MonthPart.Grid or MonthPart.Title));
                }
            }
        }
    }

    [Fact]
    public void S24641_a_small_page_keeps_its_words_off_its_sides()
    {
        foreach (var width in new[] { 60, 70, 80, 90 })
        {
            var weekday = Assert.Single(Month(width, 80).Parts, p => p.Part == MonthPart.Weekday).Box;
            Assert.True(weekday.X >= 4 && weekday.X + weekday.Width <= width - 4, $"{width}");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S24641_a_larger_card_never_says_less_of_today(bool bar)
        => BoxWalk.Contain($"month, bar {bar}", (width, height) => Month(width, height, bar).Parts.SelectMany(p => (string[])(p.Part switch
        {
            MonthPart.Day or MonthPart.Date => ["today"],
            MonthPart.Squares => ["month"],
            MonthPart.Grid => ["today", "month"],
            _ => [],
        })));

    // ---- the year ([S-22930], [S-22931]) ---------------------------------------------------------------------------

    private static YearCard Year(double width, double height, bool numbers = false) => YearCard.Of(new GraphBox(12, 12, width, height), numbers);

    [Fact]
    public void S22930_a_larger_year_never_shows_fewer_months_and_every_month_stands_in_its_room()
    {
        foreach (var numbers in new[] { false, true })
        {
            foreach (var (width, height) in Boxes())
            {
                var card = Year(width, height, numbers);
                Assert.True(card.Months is not null || card.Next is not null);
                for (var i = 0; i < card.Shown; i++)
                {
                    var (x, y) = card.At(i);
                    var high = (card.Named ? YearCard.Name : 0) + ((card.Written ? 7 : 6) * card.Pitch);
                    Assert.True(x >= 11.9 && y >= 11.9 && x + (7 * card.Pitch) <= 12.1 + width && y + high <= 12.1 + height, $"{width} x {height}: month {i} at {x}, {y}");
                }

                foreach (var larger in new[] { Year(width + Step, height, numbers), Year(width, height + Step, numbers) }.Where(l => l.Written == card.Written))
                {
                    Assert.True(larger.Shown >= card.Shown, $"{(numbers ? "numbers" : "squares")} {width} x {height}: {card.Shown} then {larger.Shown}");
                }
            }
        }
    }

    [Fact]
    public void S22931_what_comes_next_has_its_line_only_where_it_costs_no_month()
    {
        foreach (var (width, height) in Boxes())
        {
            var card = Year(width, height);
            if (card is { Next: { } line, Months: { } months })
            {
                Assert.Equal((12, YearCard.NextLine, 12 + YearCard.NextLine), (line.Y, line.Height, months.Y));
                Assert.Equal(card.Shown, Year(width, height + YearCard.NextLine).Shown >= card.Shown ? card.Shown : -1);
            }
        }

        Assert.NotNull(Year(306, 276).Next);
        Assert.Equal((12, true), (Year(306, 276).Shown, Year(306, 276).Named));
        Assert.Null(Year(30, 20).Months);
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
}
