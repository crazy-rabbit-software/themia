using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21476] The date's faces over every size from 20 to 800: nothing cut, nothing over another, no larger card with a smaller date or fewer words.</summary>
public sealed class DatePlanTests
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new();

    /// <summary>Segoe UI Variable's own widths, near enough: the table of <see cref="HeroFit"/> is the widest of them over every weight.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text, HeroFit.Ems) * step.FontSize);

    private static DateSays Says(string language)
    {
        static DateText T(string now, string widest) => new(now, widest);
        return language switch
        {
            "de" => new(T("23", "28"), T("Mittwoch", "Donnerstag"), T("Mi.", "Mo."), T("M", "M"), T("Mittwoch, 23. Dezember", "Donnerstag, 28. November"), T("Mi., 23. Dez.", "Mo., 28. Nov."),
                T("23. Dezember", "28. November"), T("23. Dez.", "28. Nov."), T("23. Dezember 2026", "28. November 2028"), T("Dezember", "November"), T("Dez.", "Nov."), T("Dezember 2026", "November 2028"),
                T("2026", "2028"), T("Woche 52", "Woche 52"), T("2026, Woche 52", "2028, Woche 52"), T("Woche 52, noch 8 Tage in diesem Jahr", "Woche 28, noch 288 Tage in diesem Jahr"), T("noch 8 Tage in diesem Jahr", "noch 288 Tage in diesem Jahr"),
                T("Mittwoch, Woche 52", "Donnerstag, Woche 52"), T("2026, Mi.", "2028, Mo."), T("2026, Mittwoch", "2028, Donnerstag"), T("23.12.2026", "28.08.2028"), T("23.12.", "28.08."), T("2026", "2028"), false),
            "ja" => new(T("23", "28"), T("水曜日", "水曜日"), T("水", "水"), T("水", "水"), T("12月23日 水曜日", "12月28日 水曜日"), T("12/23(水)", "12/28(水)"),
                T("12月23日", "12月28日"), T("12月23日", "12月28日"), T("2026年12月23日", "2028年12月28日"), T("12月", "12月"), T("12月", "12月"), T("2026年12月", "2028年12月"),
                T("2026", "2028"), T("第52週", "第52週"), T("2026年 第52週", "2028年 第52週"), T("第52週、今年はあと8日", "第52週、今年はあと288日"), T("今年はあと8日", "今年はあと288日"),
                T("水曜日、第52週", "水曜日、第52週"), T("2026、水", "2028、水"), T("2026、水曜日", "2028、水曜日"), T("2026/12/23", "2028/12/28"), T("12/23", "12/28"), T("2026/", "2028/"), true),
            _ => new(T("23", "28"), T("Wednesday", "Wednesday"), T("Wed", "Wed"), T("W", "W"), T("Wednesday, December 23", "Wednesday, December 28"), T("Wed, Dec 23", "Wed, Nov 28"),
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

    [Theory]
    [MemberData(nameof(Every))]
    public void S21476_every_part_stands_whole_in_the_card_and_none_over_another(string look, string language, bool bare)
    {
        List<string> wrong = [];
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = Lay(look, Says(language), width, height, bare);
                if (ClockPlanTests.Fault(new ClockPlan(ClockShown.Figures, plan.Size, plan.Lines, null, []), width, height, bare) is { } fault)
                {
                    wrong.Add($"{width}x{height}: {fault}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("; ", wrong.Take(12)));
    }

    /// <summary>What a card says, from the most of it to the least: the day, the month, the weekday, the year, the week, the days left.</summary>
    private static int Parts(DatePlan plan, DateSays says)
    {
        var text = string.Join('\n', plan.Lines.Select(l => string.Concat(l.Runs.Select(r => r.Text))));
        bool Has(params string[] any) => any.Any(a => text.Contains(a, StringComparison.Ordinal));
        return (Has("23") ? 1 : 0) | (Has(says.Month.Now, says.MonthShort.Now, says.NumericDay.Now) ? 2 : 0) | (Has(says.Weekday.Now, says.WeekdayShort.Now) ? 4 : 0)
            | (Has("2026") ? 8 : 0) | (Has("52") ? 16 : 0) | (Has(says.Left.Now) ? 32 : 0);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S21476_a_larger_card_never_draws_the_date_smaller_and_never_says_less(string look, string language, bool bare)
    {
        var says = Says(language);
        List<string> wrong = [];
        for (var x = 20; x <= 800; x += 10)
        {
            for (var y = 20; y <= 800; y += 10)
            {
                var now = Lay(look, says, x, y, bare);
                foreach (var (a, b) in new[] { (x - 10, y), (x, y - 10) })
                {
                    if (a < 20 || b < 20)
                    {
                        continue;
                    }

                    var was = Lay(look, says, a, b, bare);
                    var less = Parts(was, says) & ~Parts(now, says);
                    if ((was.Look == now.Look && now.Size < was.Size) || less != 0)
                    {
                        wrong.Add($"{a}x{b} to {x}x{y}: {was.Size} to {now.Size}, less {less}");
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
        Assert.Equal(31, Parts(Lay("written", says, 300, 60, false), says));
        Assert.Equal(63, Parts(Lay("written", says, 300, 130, false), says));
        Assert.Equal(63, Parts(Lay("written", says, 200, 400, false), says));
        Assert.Equal(31, Parts(Lay("written", says, 200, 30, false), says));
    }

    [Fact]
    public void S21476_a_days_own_text_never_moves_the_face()
    {
        var wednesday = Says("en");
        var friday = wednesday with { Weekday = new("Friday", "Wednesday"), Line = new("Friday, May 1", "Wednesday, December 28"), MonthDay = new("May 1", "December 28"), Full = new("May 1, 2026", "December 28, 2028") };
        for (var width = 100; width <= 800; width += 20)
        {
            Assert.Equal(Lay("written", wednesday, width, 200, false).Size, Lay("written", friday, width, 200, false).Size);
        }
    }

    [Fact]
    public void S21476_the_year_stands_where_the_language_writes_it()
    {
        Assert.Equal("2026/12/23", string.Concat(Lay("numbers", Says("ja"), 300, 60, false).Lines[0].Runs.Select(r => r.Text)));
        Assert.Equal("23.12.2026", string.Concat(Lay("numbers", Says("de"), 300, 60, false).Lines[0].Runs.Select(r => r.Text)));
    }
}
