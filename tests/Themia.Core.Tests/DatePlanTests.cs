using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21476] The date's faces over the sizes from 20 to 800: nothing cut, nothing over another, no larger card with a smaller date or fewer words.</summary>
public sealed class DatePlanTests
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new();

    /// <summary>Segoe UI Variable's own widths, near enough: the table of <see cref="HeroFit"/> is the widest of them over every weight.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text.TrimEnd(), HeroFit.Ems) * step.FontSize);

    private static DateSays Says(string language)
    {
        static DateText T(string now, string widest) => new(now, widest);
        return language switch
        {
            "de" => new(T("23", "28"), T("Mittwoch", "Donnerstag"), T("Mi.", "Mo."), T("Mi", "Mi"), T("Mittwoch, 23. Dezember", "Donnerstag, 28. November"), T("Mi., 23. Dez.", "Mo., 28. Nov."),
                T("23. Dezember", "28. November"), T("23. Dez.", "28. Nov."), T("23. Dezember 2026", "28. November 2028"), T("Dezember", "November"), T("Dez.", "Nov."), T("Dezember 2026", "November 2028"),
                T("2026", "2028"), T("Woche 52", "Woche 52"), T("2026, Woche 52", "2028, Woche 52"), T("Woche 52, noch 8 Tage in diesem Jahr", "Woche 28, noch 288 Tage in diesem Jahr"), T("noch 8 Tage in diesem Jahr", "noch 288 Tage in diesem Jahr"),
                T("Mittwoch, Woche 52", "Donnerstag, Woche 52"), T("2026, Mi.", "2028, Mo."), T("2026, Mittwoch", "2028, Donnerstag"), T("23.12.2026", "28.08.2028"), T("23.12.", "28.08."), T("2026", "2028"), false),
            "ja" => new(T("23", "28"), T("水曜日", "水曜日"), T("水", "水"), T("水", "水"), T("12月23日 水曜日", "12月28日 水曜日"), T("12/23(水)", "12/28(水)"),
                T("12月23日", "12月28日"), T("12月23日", "12月28日"), T("2026年12月23日", "2028年12月28日"), T("12月", "12月"), T("12月", "12月"), T("2026年12月", "2028年12月"),
                T("2026", "2028"), T("第52週", "第52週"), T("2026年 第52週", "2028年 第52週"), T("第52週、今年はあと8日", "第52週、今年はあと288日"), T("今年はあと8日", "今年はあと288日"),
                T("水曜日、第52週", "水曜日、第52週"), T("2026、水", "2028、水"), T("2026、水曜日", "2028、水曜日"), T("2026/12/23", "2028/12/28"), T("12/23", "12/28"), T("2026/", "2028/"), true),
            _ => new(T("23", "28"), T("Wednesday", "Wednesday"), T("Wed", "Wed"), T("We", "We"), T("Wednesday, December 23", "Wednesday, December 28"), T("Wed, Dec 23", "Wed, Nov 28"),
                T("December 23", "December 28"), T("Dec 23", "Nov 28"), T("December 23, 2026", "December 28, 2028"), T("December", "December"), T("Dec", "Nov"), T("December 2026", "December 2028"),
                T("2026", "2028"), T("Week 52", "Week 52"), T("2026, week 52", "2028, week 52"), T("Week 52, 8 days left this year", "Week 28, 288 days left this year"), T("8 days left this year", "288 days left this year"),
                T("Wednesday, week 52", "Wednesday, week 52"), T("2026, Wed", "2028, Wed"), T("2026, Wednesday", "2028, Wednesday"), T("12/23/2026", "12/28/2028"), T("12/23", "12/28"), T("/2026", "/2028"), false),
        };
    }

    public static TheoryData<string, string, bool> Every
    {
        get
        {
            var all = new TheoryData<string, string, bool>();
            foreach (var look in new[] { "written", "page", "numbers" })
            {
                foreach (var language in new[] { "en", "de", "ja" })
                {
                    all.Add(look, language, false);
                    all.Add(look, language, true);
                }
            }

            return all;
        }
    }

    private static DatePlan Lay(string look, DateSays says, double width, double height, bool bare) => look switch
    {
        "page" => DateFace.Page(says, width, height, bare, Wide),
        "numbers" => DateFace.Numbers(says, width, height, bare, Wide),
        _ => DateFace.Written(says, width, height, bare, Wide),
    };

    [Fact]
    public void S21476_a_numeric_dates_weekday_is_whole_where_its_line_has_the_room()
    {
        string Under(double width, double height) => string.Concat(Lay("numbers", Says("en"), width, height, false).Lines.Skip(1).SelectMany(l => l.Runs).Select(r => r.Text));
        foreach (var height in new[] { 70, 80, 100, 120, 200 })
        {
            Assert.Contains("Wednesday", Under(200, height), StringComparison.Ordinal);
        }
    }

    /// <summary>What a card says, from the most of it to the least: the day, the month, the weekday, the year, the week, the days left.</summary>
    private static int Parts(DatePlan plan, DateSays says)
    {
        var text = string.Join('\n', plan.Lines.Select(l => string.Concat(l.Runs.Select(r => r.Text))));
        bool Has(params string[] any) => any.Any(a => text.Contains(a, StringComparison.Ordinal));
        return (Has("23") ? 1 : 0) | (Has(says.Month.Now, says.MonthShort.Now, says.NumericDay.Now) ? 2 : 0) | (Has(says.Weekday.Now, says.WeekdayShort.Now) ? 4 : 0)
            | (Has("2026") ? 8 : 0) | (Has("52") ? 16 : 0) | (Has(says.Left.Now) ? 32 : 0)
            | (Has(says.Weekday.Now) ? 64 : 0);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S21476_every_part_stands_whole_and_a_larger_card_never_draws_the_date_smaller_nor_says_less(string look, string language, bool bare)
    {
        var says = Says(language);
        List<string> wrong = [];

        // Every cell to 300, every fourth above; a face's six cases stand on all of them between them (BoxSides).
        var sides = BoxSides.Of(Array.IndexOf(["en", "de", "ja"], language) + (bare ? 3 : 0));
        var plans = new (DatePlan Plan, int Parts)[sides.Length, sides.Length];
        for (var x = 0; x < sides.Length; x++)
        {
            for (var y = 0; y < sides.Length; y++)
            {
                var (width, height) = (sides[x], sides[y]);
                var now = Lay(look, says, width, height, bare);
                var parts = Parts(now, says);
                plans[x, y] = (now, parts);
                if (ClockPlanTests.Fault(new ClockPlan(ClockShown.Figures, now.Size, now.Lines, null, []), width, height, bare) is { } fault)
                {
                    wrong.Add($"{width}x{height}: {fault}");
                }

                foreach (var (was, said) in new[] { x > 0 ? plans[x - 1, y] : default, y > 0 ? plans[x, y - 1] : default }.Where(p => p.Plan is not null))
                {
                    var less = said & ~parts;
                    if ((was.Look == now.Look && now.Size < was.Size) || less != 0)
                    {
                        wrong.Add($"{width}x{height}: {was.Size} to {now.Size}, less {less}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(14)));
    }

    [Theory]
    [InlineData("written", 300, 60, 20)]
    [InlineData("written", 200, 100, 28)]
    [InlineData("written", 300, 130, 40)]
    [InlineData("written", 400, 300, 68)]
    [InlineData("page", 110, 100, 40)]
    [InlineData("page", 220, 100, 68)]
    [InlineData("page", 300, 130, 96)]
    [InlineData("page", 300, 200, 96)]
    [InlineData("page", 400, 300, 136)]
    [InlineData("page", 800, 200, 136)]
    [InlineData("numbers", 200, 60, 28)]
    [InlineData("numbers", 110, 100, 28)]
    [InlineData("numbers", 320, 60, 40)]
    [InlineData("numbers", 300, 130, 40)]
    [InlineData("numbers", 400, 300, 68)]
    [InlineData("numbers", 200, 400, 40)]
    public void S21476_the_designs_own_boxes_have_their_step(string look, double width, double height, double step)
        => Assert.Equal(step, Lay(look, Says("en"), width, height, false).Size);

    [Theory]
    [InlineData("written")]
    [InlineData("page")]
    public void S21476_a_small_tile_keeps_two_lines_where_the_month_is_long(string look)
    {
        var says = Says("de");
        Assert.Equal([("Mi.", 12.0), ("23. Dez.", 14.0)], Lay(look, says, 60, 60, false).Lines.Select(l => (l.Runs[0].Text, l.Step.FontSize)));
        Assert.Equal([("Mi.", 12.0), ("23. Dez.", 20.0)], Lay(look, says, 80, 60, false).Lines.Select(l => (l.Runs[0].Text, l.Step.FontSize)));
    }

    [Fact]
    public void S21476_a_page_is_a_row_only_in_a_card_too_low_for_two_lines()
    {
        for (var width = 100; width < 160; width += 10)
        {
            for (var height = 60; height <= 100; height += 10)
            {
                var lines = Lay("page", Says("en"), width, height, false).Lines;
                Assert.True(lines[0].Y + lines[0].Height <= lines[1].Y, $"{width}x{height}");
            }
        }
    }

    [Fact]
    public void S21476_written_lines_stand_from_the_top_inset_and_an_object_in_the_middle()
    {
        foreach (var (width, height) in new[] { (110.0, 100.0), (200.0, 800.0), (400.0, 400.0), (800.0, 800.0) })
        {
            Assert.Equal(12, Lay("written", Says("en"), width, height, false).Lines[0].Y);
            Assert.Equal(0, Lay("written", Says("en"), width, height, true).Lines[0].Y);
            foreach (var look in new[] { "page", "numbers" })
            {
                var lines = Lay(look, Says("en"), width, height, false).Lines;
                Assert.InRange(lines.Min(l => l.Y) - (height - lines.Max(l => l.Y + l.Height)), -1, 1);
            }
        }
    }

    [Fact]
    public void S21477_the_week_and_the_days_left_join_last()
    {
        var says = Says("en");
        Assert.Equal(95, Parts(Lay("written", says, 300, 60, false), says));
        Assert.Equal(127, Parts(Lay("written", says, 300, 130, false), says));
        Assert.Equal(127, Parts(Lay("written", says, 200, 400, false), says));
        Assert.Equal(31, Parts(Lay("written", says, 200, 30, false), says));
        Assert.Equal(95, Parts(Lay("written", says, 200, 60, false), says));
    }

    [Fact]
    public void S21476_a_days_own_text_never_moves_the_face()
    {
        var wednesday = Says("en");
        var friday = wednesday with { Weekday = new("Friday", "Wednesday"), Line = new("Friday, May 1", "Wednesday, December 28"), MonthDay = new("May 1", "December 28"), Full = new("May 1, 2026", "December 28, 2028") };
        foreach (var look in new[] { "written", "page", "numbers" })
        {
            for (var width = 20; width <= 800; width += 20)
            {
                for (var height = 20; height <= 400; height += 10)
                {
                    static IEnumerable<(string, double, double)> Drawn(DatePlan plan) => plan.Lines.Select(l => (l.Part, l.Y, l.Step.FontSize));
                    Assert.Equal(Drawn(Lay(look, wednesday, width, height, false)), Drawn(Lay(look, friday, width, height, false)));
                }
            }
        }
    }

    [Fact]
    public void S21476_a_rows_first_part_stands_at_the_left_inset_and_its_last_at_the_right()
    {
        foreach (var (look, width, height) in new[] { ("written", 240, 30), ("written", 300, 40), ("written", 400, 30), ("page", 200, 30), ("page", 400, 40), ("numbers", 300, 30) })
        {
            var lines = Lay(look, Says("en"), width, height, false).Lines;
            Assert.True(lines.Count > 1, $"{look} {width}x{height}");
            Assert.Equal(12, lines[0].X);
            Assert.Equal((width - 12, FacePlace.End), (lines[^1].X + lines[^1].Width, lines[^1].Place));
        }

        var written = Lay("written", Says("en"), 240, 60, false).Lines;
        Assert.Equal(("week", written[1].Y, 228.0), (written[2].Part, written[2].Y, written[2].X + written[2].Width));
    }

    [Fact]
    public void S21476_the_year_stands_where_the_language_writes_it()
    {
        Assert.Equal("2026/12/23", string.Concat(Lay("numbers", Says("ja"), 300, 60, false).Lines[0].Runs.Select(r => r.Text)));
        Assert.Equal("23.12.2026", string.Concat(Lay("numbers", Says("de"), 300, 60, false).Lines[0].Runs.Select(r => r.Text)));
    }
}
