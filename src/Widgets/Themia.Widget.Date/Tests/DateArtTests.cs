using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Faces;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Date.Tests;

/// <summary>[S-22980]..[S-23001] The date's drawn styles over many sizes and languages: nothing cut, nothing over another, nothing moved by the day.</summary>
public sealed class DateArtTests
{
    private static readonly DateOnly Day = new(2026, 12, 25);

    private static readonly RegionValues Region = RegionFormat.Current with { WeekStart = WeekStartDay.Monday, FirstWeek = FirstWeekRule.FourDays };

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> Ems = new();

    private static double Wide(string text, TypeStep step) => Math.Ceiling(0.95 * Ems.GetOrAdd(text, HeroFit.Ems) * step.FontSize);

    private static ArtPlan? Lay(DateArtLook look, DateArtSays says, double width, double height, bool bare = false) => DateArt.Of(look, says, width, height, bare, Wide);

    public static TheoryData<DateArtLook> Looks => [.. Enum.GetValues<DateArtLook>()];

    private static readonly double[] Sides = [20, 30, 50, 60, 80, 100, 110, 120, 130, 150, 170, 200, 240, 300, 380, 450, 600, 800];

    private static IEnumerable<GraphBox> Boxes(ArtMark mark) => mark switch
    {
        ArtBlock block => [block.Box],
        ArtFrame frame => [frame.Box],
        ArtLeaf leaf => [leaf.Box],
        ArtArc arc => [new(arc.X - arc.Radius - (arc.Stroke / 2), arc.Y - arc.Radius - (arc.Stroke / 2), (2 * arc.Radius) + arc.Stroke, (2 * arc.Radius) + arc.Stroke)],
        ArtLine line => [new(Math.Min(line.X1, line.X2), Math.Min(line.Y1, line.Y2), Math.Abs(line.X1 - line.X2), Math.Abs(line.Y1 - line.Y2))],
        ArtDigits digits => [new(digits.X, digits.Y, DrawnDigits.NumberWidth(digits.Number) * digits.Height / DrawnDigits.Cap, digits.Height)],
        ArtText text => [Held(text)],
        _ => throw new ArgumentOutOfRangeException(nameof(mark)),
    };

    /// <summary>The room the widest text of its part takes, its digits' height high; a letter on a circle takes its own middle.</summary>
    private static GraphBox Held(ArtText text)
    {
        var wide = text.Angle != 0 ? Math.Min(text.Held, text.Cap) : text.Held;
        var x = text.Place switch
        {
            FacePlace.Start => text.X,
            FacePlace.End => text.X + text.Width - wide,
            _ => text.X + ((text.Width - wide) / 2),
        };
        return new(x, text.Middle - (text.Cap / 2), wide, text.Cap);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S22982_every_mark_stands_in_the_card_and_no_text_over_another(DateArtLook look)
    {
        foreach (var says in new[] { Locale.En, Locale.De, Locale.Ja }.Select(l => DateWords.Art(l, Day, Region)))
        {
            foreach (var (width, height, bare) in Sides.SelectMany(w => Sides.SelectMany(h => new[] { (w, h, false), (w, h, true) })))
            {
                if (Lay(look, says, width, height, bare) is not { } plan)
                {
                    continue;
                }

                var at = $"{look} {width}x{height} bare {bare}";
                Assert.Equal(look == DateArtLook.Cropped, plan.Clips);
                var texts = plan.Marks.OfType<ArtText>().ToList();
                foreach (var mark in plan.Marks.Where(m => !plan.Clips || m is ArtText { Part: not "day" }))
                {
                    foreach (var box in Boxes(mark))
                    {
                        Assert.True(box.X >= -0.6 && box.Y >= -0.6 && box.X + box.Width <= width + 0.6 && box.Y + box.Height <= height + 0.6, $"{at}: {mark} runs out");
                    }
                }

                Assert.All(texts, t => Assert.True(t.Step.FontSize >= FamilyType.CaptionSize, $"{at}: {t.Part} on {t.Step.FontSize}"));
                var straight = texts.Where(t => t.Angle == 0).ToList();
                for (var i = 0; i < straight.Count; i++)
                {
                    for (var j = i + 1; j < straight.Count; j++)
                    {
                        var (one, other) = (Held(straight[i]), Held(straight[j]));
                        var over = Math.Min(one.X + one.Width, other.X + other.Width) - Math.Max(one.X, other.X) > 1
                            && Math.Min(one.Y + one.Height, other.Y + other.Height) - Math.Max(one.Y, other.Y) > 1;
                        Assert.False(over, $"{at}: {straight[i].Part} over {straight[j].Part}");
                    }
                }
            }
        }
    }

    /// <summary>[S-24284] Each style the page offers an alignment for moves with it, in a small card and a wide one: the month beside its day stood in the middle whatever was chosen.</summary>
    [Theory]
    [InlineData(DateWidgetStyle.BigDay, DateArtLook.BigDay)]
    [InlineData(DateWidgetStyle.Stack, DateArtLook.Stack)]
    [InlineData(DateWidgetStyle.Line, DateArtLook.Line)]
    [InlineData(DateWidgetStyle.DeskCalendar, DateArtLook.DeskCalendar)]
    [InlineData(DateWidgetStyle.Block, DateArtLook.Block)]
    [InlineData(DateWidgetStyle.Watch, DateArtLook.Watch)]
    [InlineData(DateWidgetStyle.Dots, DateArtLook.Dots)]
    [InlineData(DateWidgetStyle.Digital, DateArtLook.Digital)]
    [InlineData(DateWidgetStyle.Stamp, DateArtLook.Stamp)]
    [InlineData(DateWidgetStyle.Month, DateArtLook.Month)]
    [InlineData(DateWidgetStyle.YearRing, DateArtLook.YearRing)]
    [InlineData(DateWidgetStyle.Rings, DateArtLook.Rings)]
    public void S24284_a_style_with_an_alignment_stands_where_it_says(DateWidgetStyle style, DateArtLook look)
    {
        Assert.True(((IContentAligned)new DateConfig { Style = style }).AlignApplies);
        var says = DateWords.Art(Locale.En, Day, Region);
        foreach (var (width, height) in new (double, double)[] { (300, 130), (450, 130), (600, 200) })
        {
            (double Left, double Right) Ink(FacePlace place)
            {
                var boxes = DateArt.Of(look, says, width, height, false, Wide, place)!.Marks.SelectMany(m => m is ArtText { Part: "line" } line ? [Held(line)] : Boxes(m)).ToList();
                return (boxes.Min(b => b.X), boxes.Max(b => b.X + b.Width));
            }

            var (start, middle, end) = (Ink(FacePlace.Start), Ink(FacePlace.Middle), Ink(FacePlace.End));
            Assert.True(start.Left < middle.Left && middle.Left < end.Left, $"{style} {width}x{height}: {start} {middle} {end}");
            Assert.True(start.Left < 24 && end.Right > width - 24, $"{style} {width}x{height}: {start} {end}");
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S22982_no_day_moves_a_text_or_changes_its_size(DateArtLook look)
    {
        // The letters of a round word are placed one by one, and the month's and the week's own days move through their grid.
        string[] free = look == DateArtLook.Stamp ? ["weekday", "year"] : ["near", "today", .. look == DateArtLook.Week || look == DateArtLook.Digital ? new[] { "day", "weekday" } : []];
        foreach (var locale in new[] { Locale.En, Locale.De, Locale.Ja, Locale.Ru })
        {
            foreach (var (width, height) in new (double, double)[] { (120, 130), (300, 130), (240, 100), (200, 300), (450, 300) })
            {
                var shown = new[] { new DateOnly(2026, 5, 1), new(2026, 9, 30), new(2027, 2, 24), Day }
                    .Select(day => Lay(look, DateWords.Art(locale, day, Region), width, height))
                    .Select(plan => plan?.Marks.OfType<ArtText>().Where(t => !free.Contains(t.Part)).Select(t => (t.Part, t.X, t.Middle, t.Width, t.Step)).ToList())
                    .ToList();
                Assert.All(shown, texts => Assert.Equal(shown[0], texts));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S22982_a_new_card_shows_its_style_in_the_languages_the_width_table_knows(DateArtLook look)
    {
        var style = Enum.Parse<DateWidgetStyle>(look.ToString());
        var natural = DateModule.Natural(style);
        var missing = Enum.GetValues<Locale>().Where(Known).Where(locale => Lay(look, DateWords.Art(locale, Day, Region), natural.Width, natural.Height) is null).ToList();
        Assert.True(missing.Count == 0, $"{look}: {string.Join(", ", missing)}");
    }

    /// <summary>Whether the width table is near enough for the language: Latin letters, and the scripts drawn a full em wide.</summary>
    private static bool Known(Locale locale) => Enum.GetValues<DayOfWeek>().Select(d => LocaleFormat.WeekdayName(locale, d, NameWidth.Wide)).All(name => name.All(c => c is < '\u0250' or >= '\u2E80'));

    [Fact]
    public void S22982_every_drawn_look_is_a_style()
        => Assert.Equal(Enum.GetNames<DateArtLook>().Order(), Enum.GetNames<DateWidgetStyle>().Except(["Written", "Page", "Numbers"]).Order());

    [Fact]
    public void S22984_a_name_in_capitals_follows_its_language()
    {
        Assert.Equal("FRI", DateWords.Capitals(Locale.En, "Fri"));
        Assert.Equal("N\u0130SAN", DateWords.Capitals(Locale.Tr, "Nisan"));
        Assert.Equal("ΜΑΙΟΣ", DateWords.Capitals(Locale.El, "Μάιος"));
        Assert.Equal("金", DateWords.Capitals(Locale.Ja, "金"));
    }

    [Fact]
    public void S22986_the_lit_number_is_the_day_and_never_a_part_of_another()
    {
        Assert.Equal(5, ArtRules.NumberAt("12/1/2", "2"));
        Assert.Equal(0, ArtRules.NumberAt("1. Dez. 2011", "1"));
        Assert.Equal(-1, ArtRules.NumberAt("Dec 25", "5"));
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var day in new[] { 1, 2, 11, 12 })
            {
                var says = DateWords.Says(locale, new(2026, 12, day), Region);
                Assert.True(ArtRules.NumberAt(says.LineShort.Now, says.Day.Now) >= 0, $"{locale}: {says.Day.Now} in {says.LineShort.Now}");
            }
        }
    }

    [Fact]
    public void S22987_every_drawn_digit_fills_the_caps_height()
    {
        for (var digit = 0; digit < 10; digit++)
        {
            var points = DrawnDigits.Of(digit).SelectMany(line => line).ToList();
            Assert.InRange(points.Min(p => p.Y), -1, 12);
            Assert.InRange(points.Max(p => p.Y), DrawnDigits.Cap - 12, DrawnDigits.Cap + 1);
            Assert.InRange(DrawnDigits.Width(digit), 100, 520);
        }

        Assert.Equal([2, 5], DrawnDigits.Split(25));
        Assert.Equal([7], DrawnDigits.Split(7));
    }

    [Fact]
    public void S22995_the_digits_stand_in_the_languages_order()
    {
        Assert.False(DateWords.Art(Locale.En, Day, Region).DayFirst);
        Assert.True(DateWords.Art(Locale.De, Day, Region).DayFirst);
        Assert.False(DateWords.Art(Locale.Ja, Day, Region).DayFirst);
    }

    [Fact]
    public void S22996_a_script_whose_letters_join_is_not_bent()
    {
        Assert.True(ArtRules.Splits("Freitag"));
        Assert.True(ArtRules.Splits("金曜日"));
        Assert.False(ArtRules.Splits("الجمعة"));
        Assert.False(ArtRules.Splits("शुक्रवार"));
        Assert.True(ArtRules.Splits("٢٠٢٦"));
    }

    [Fact]
    public void S22997_the_week_and_the_month_begin_on_the_regions_first_day()
    {
        var monday = DateWords.Art(Locale.En, Day, Region);
        Assert.Equal(("Mo", "21"), (monday.Near[monday.WeekFrom].Name, monday.Near[monday.WeekFrom].Day));
        Assert.Equal((1, 31, "Day 5 of 7"), (monday.Lead, monday.Month.Count, monday.WeekShare.Now));
        var sunday = DateWords.Art(Locale.En, Day, Region with { WeekStart = WeekStartDay.Sunday });
        Assert.Equal(("Su", "20"), (sunday.Near[sunday.WeekFrom].Name, sunday.Near[sunday.WeekFrom].Day));
        Assert.Equal((2, "Day 6 of 7"), (sunday.Lead, sunday.WeekShare.Now));
    }

    [Fact]
    public void S23001_the_year_is_full_on_its_last_day_alone()
    {
        Assert.Equal("2026, 98%", DateWords.Art(Locale.En, Day, Region).YearShare.Now);
        Assert.Equal("2026, 99%", DateWords.Art(Locale.En, new(2026, 12, 30), Region).YearShare.Now);
        Assert.Equal("2028, 100%", DateWords.Art(Locale.En, new(2028, 12, 31), Region).YearShare.Now);
    }

    [Fact]
    public void S22980_the_same_day_draws_nothing_again()
    {
        var says = DateWords.Art(Locale.En, Day, Region);
        Assert.True(ArtRules.Same(Lay(DateArtLook.Watch, says, 130, 130), Lay(DateArtLook.Watch, DateWords.Art(Locale.En, Day, Region), 130, 130)));
        Assert.False(ArtRules.Same(Lay(DateArtLook.Watch, says, 130, 130), Lay(DateArtLook.Watch, DateWords.Art(Locale.En, Day.AddDays(1), Region), 130, 130)));
    }

    /// <summary>[S-24376] A style has the week's line exactly where its face, over the cards' sizes, is another with another first day.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void S24376_a_style_says_the_first_day_of_the_week_where_its_face_goes_by_it(DateWidgetStyle style)
    {
        string Face(RegionValues region, DateOnly day, double width, double height)
        {
            var drawn = Enum.TryParse<DateArtLook>(style.ToString(), out var look) ? Lay(look, DateWords.Art(Locale.En, day, region), width, height) : null;
            var says = DateWords.Says(Locale.En, day, region);
            return drawn is not null ? string.Join("|", drawn.Marks) : string.Join("|", (style switch
            {
                DateWidgetStyle.Page => DateFace.Page(says, width, height, false, Wide),
                DateWidgetStyle.Numbers => DateFace.Numbers(says, width, height, false, Wide),
                _ => DateFace.Written(says, width, height, false, Wide),
            }).Lines.SelectMany(l => l.Runs.Select(r => r.Text)));
        }

        // A Sunday, the last day of one week and the first of the other: the 24th week of 2025, or the 25th.
        var goes = new[] { 120d, 200, 300, 450 }.SelectMany(w => new[] { 60d, 120, 200, 300 }.Select(h => (w, h)))
            .Any(at => Face(Region, new(2025, 6, 15), at.w, at.h) != Face(Region with { WeekStart = WeekStartDay.Sunday }, new(2025, 6, 15), at.w, at.h));

        Assert.Equal(goes, ((IShowsFormats)new DateConfig { Style = style }).Formats == WidgetFormats.WeekStart);
    }

    public static TheoryData<DateWidgetStyle> Styles => [.. Enum.GetValues<DateWidgetStyle>()];
}
