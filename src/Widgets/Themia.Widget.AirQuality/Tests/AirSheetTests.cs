using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>[S-21238] [S-21239] What the air card says in every box, and its size.</summary>
public sealed class AirSheetTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly AirReading Reading = new(Now) { Uv = 1.1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 12, [PollenType.Mugwort] = 2 } };

    /// <summary>A text's width near enough to Segoe UI's as drawn, by the letter: "Hazardous" is 56 at 12 and, set wider there, 45 at 9.</summary>
    private static double Wide(AnswerText text, TypeStep step)
        => text.Runs.Sum(r => r.Text.Sum(Letter) * r.On(step).FontSize * (r.On(step).FontSize < 11 ? 1.07 : 1) * (r.On(step).SemiBold ? 1.04 : 1));

    private static double Letter(char c) => c switch
    {
        ' ' or 'i' or 'l' or 'j' or 'I' or '.' or ',' => 0.26,
        'r' or 't' or 'f' => 0.34,
        'm' or 'w' or 'M' => 0.82,
        's' or 'z' or 'c' or 'v' or 'x' => 0.46,
        >= 'A' and <= 'Z' => 0.63,
        _ => 0.55,
    };

    private static AirOutlook Air(double index, AirQualityScale scale = AirQualityScale.European, bool hours = true)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        var ahead = Enumerable.Range(0, 98).Select(i => i is >= 57 and < 61 ? 46.0 : 25).Select((v, i) => new AirHour(at.AddHours(i)) { EuropeanAqi = v, UsAqi = v * 2.5 });
        return AirOutlook.Of(scale, index, hours ? new AirHours([.. ahead]) : null, Now, TimeZoneInfo.Utc);
    }

    /// <summary>A bad day that clears in the evening: until tonight, then better.</summary>
    private static AirOutlook Bad(double index, AirQualityScale scale = AirQualityScale.European)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        return AirOutlook.Of(scale, index, new AirHours([.. Enumerable.Range(0, 98).Select(i => new AirHour(at.AddHours(i)) { EuropeanAqi = i < 9 ? index : 30, UsAqi = i < 9 ? index : 60 })]), Now, TimeZoneInfo.Utc);
    }

    /// <summary>The same band in every coming hour, its index a little higher.</summary>
    private static AirOutlook Steady(double index)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        return AirOutlook.Of(AirQualityScale.European, index, new AirHours([.. Enumerable.Range(0, 98).Select(i => new AirHour(at.AddHours(i)) { EuropeanAqi = index + 5 })]), Now, TimeZoneInfo.Utc);
    }

    /// <summary>The days the boxes are walked with: both indexes, fine and bad, with a change ahead, with none, with no hours.</summary>
    private static readonly IReadOnlyList<AirOutlook> Days =
    [
        Air(12), Air(25), Air(25, hours: false), Steady(25), Bad(45), Bad(72), Bad(95), Bad(130),
        Air(36, AirQualityScale.Us), Bad(118, AirQualityScale.Us), Bad(160, AirQualityScale.Us), Bad(240, AirQualityScale.Us), Bad(340, AirQualityScale.Us),
    ];

    private static AnswerPlan Plan(AirOutlook air, double width, double height, string? stale = null, bool bar = true)
        => AnswerPlan.Lay(AirSheet.Of(air, Reading, stale), new AnswerBox(width, height, bar && width >= 160 && height >= 130 ? 30 : 0), Wide);

    /// <summary>What a box can say that every box holding it has to say too.</summary>
    private static readonly IReadOnlyList<(string What, Func<AnswerPlan, AirOutlook, bool, bool> Says)> Kept =
    [
        ("the index", (plan, air, _) => SaysIndex(plan, air)),
        ("how long", (plan, air, _) => SaysHowLong(plan, air)),
        ("the part of the day", (plan, air, _) => air.End is { } end && Words(plan).Any(w => AirText.When(end).Split(' ') is [_, .., var part] && w.EndsWith(part, StringComparison.Ordinal))),
        ("what comes", (plan, air, _) => SaysWhatComes(plan, air)),
        // [S-21181] Where a pair has no room for all three the band and its index stand before the name.
        ("the subject", (plan, air, bar) => bar || (plan.Form == AnswerForm.Pair && Words(plan).Any(w => w.StartsWith(AirText.Short(air.Scale, air.Band), StringComparison.Ordinal))) || Words(plan).Any(w => w == AirQualityStr.Online_Air_Label.Text() || w.Split(' ').Contains("air", StringComparer.OrdinalIgnoreCase))),
        ("the index's name", (plan, air, _) => Words(plan).Any(w => w == AirText.IndexShort(air.Scale) || w.Contains(AirText.IndexName(air.Scale), StringComparison.Ordinal)) || plan.Pieces.Any(p => p.Facts.Any(f => f.Name == AirText.IndexName(air.Scale)))),
        ("the pollen", (plan, _, _) => Words(plan).Any(w => w.Contains("Grass", StringComparison.Ordinal)) || plan.Pieces.Any(p => p.Facts.Any(f => f.Name.Contains("Grass", StringComparison.Ordinal)))),
        ("the UV", (plan, _, _) => Words(plan).Any(w => w.StartsWith("UV", StringComparison.Ordinal)) || plan.Pieces.Any(p => p.Facts.Any(f => f.Name == "UV"))),
        ("the band marks", (plan, _, _) => plan.Pieces.Any(p => p.Part is AnswerPart.MarkLine or AnswerPart.TileFoot)),
        ("that it is old", (plan, _, bar) => bar || plan.Pieces.Any(p => p.Part == AnswerPart.Stale)),
    ];

    private static IEnumerable<string> Words(AnswerPlan plan) => plan.Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words);

    private static bool SaysIndex(AnswerPlan plan, AirOutlook air)
    {
        var number = AirText.Index(air.Index);
        return plan.Pieces.Any(p => p.Part == AnswerPart.TileFoot || (p.Text?.Words.Split(' ').Contains(number) ?? false) || p.Facts.Any(f => f.Values.Any(v => v.Text == number)));
    }

    /// <summary>The end is said by its word or by its moment: "Until Fri", "Moderate on Friday".</summary>
    private static bool SaysHowLong(AnswerPlan plan, AirOutlook air)
        => Words(plan).Any(w => w.Contains("ntil", StringComparison.Ordinal) || w.Contains("hrough", StringComparison.Ordinal)
            || (air.End is { } end && w.Contains(AirText.WhenShort(end, NameWidth.Short).TrimEnd('.'), StringComparison.Ordinal)));

    /// <summary>What comes after fine air; bad air's shortened sentence keeps its end alone.</summary>
    private static bool SaysWhatComes(AnswerPlan plan, AirOutlook air)
        => air.End is not null && AirQualityRules.Tone(air.Band) == AirTone.Good
            && Words(plan).Any(w => w.Contains(AirText.Short(air.Scale, air.Next), StringComparison.Ordinal) || w.Contains(AirText.Within(air.Scale, air.Next), StringComparison.Ordinal));

    /// <summary>The sides walked: by tens where the forms change, then by eighties.</summary>
    private static readonly int[] Sides = [.. Enumerable.Range(2, 39).Select(i => i * 10), 480, 560, 640, 720, 800];

    /// <summary>One look walked over both sides, with and without the title bar: every step to a wider or a taller box that loses something.</summary>
    private static IEnumerable<(string What, string Lost)> Walk(AirOutlook air, string? stale)
    {
        Dictionary<(AnswerText, TypeStep), double> widths = [];
        double Measured(AnswerText text, TypeStep step)
        {
            if (!widths.TryGetValue((text, step), out var width))
            {
                widths[(text, step)] = width = Wide(text, step);
            }

            return width;
        }

        var sheet = AirSheet.Of(air, Reading, stale);
        CardWalk.Level(sheet);
        int Says(AnswerPlan plan, bool bar) => Enumerable.Range(0, Kept.Count).Where(k => Kept[k].Says(plan, air, bar)).Sum(k => 1 << k);
        AnswerPlan Lay(int w, int h, bool bar) => AnswerPlan.Lay(sheet, new AnswerBox(Sides[w], Sides[h], bar ? 30 : 0), Measured);
        bool Barred(int w, int h) => Sides[w] >= 160 && Sides[h] >= 130;

        var bare = new int[Sides.Length, Sides.Length];
        var under = new int[Sides.Length, Sides.Length];
        for (var w = 0; w < Sides.Length; w++)
        {
            for (var h = 0; h < Sides.Length; h++)
            {
                bare[w, h] = Says(Lay(w, h, false), false);
                under[w, h] = Barred(w, h) ? Says(Lay(w, h, true), true) : bare[w, h];
            }
        }

        foreach (var (said, bar) in new[] { (bare, false), (under, true) })
        {
            for (var w = 0; w < Sides.Length; w++)
            {
                for (var h = 0; h < Sides.Length; h++)
                {
                    foreach (var (wide, tall) in new[] { (w + 1, h), (w, h + 1) })
                    {
                        // Where no box under the bar takes part the step is the bare card's, told once.
                        if (wide >= Sides.Length || tall >= Sides.Length || (bar && !Barred(wide, tall)))
                        {
                            continue;
                        }

                        for (var k = 0; k < Kept.Count; k++)
                        {
                            if ((said[w, h] & ~said[wide, tall] & (1 << k)) != 0)
                            {
                                yield return (Kept[k].What, $"{air.Scale} {air.Index}{(stale is null ? "" : " old")}, bar {bar}, {Sides[w]} x {Sides[h]} says it, {Sides[wide]} x {Sides[tall]} does not: {Said(Lay(wide, tall, bar && Barred(wide, tall)))}, before: {Said(Lay(w, h, bar && Barred(w, h)))}");
                            }
                        }
                    }
                }
            }
        }
    }

    private static readonly Lazy<ILookup<string, string>> Losses = new(() =>
        Days.SelectMany(air => Walk(air, null))
            .Concat(new[] { Air(25), Bad(130), Bad(118, AirQualityScale.Us) }.SelectMany(air => Walk(air, "From 10:30 AM")))
            .ToLookup(l => l.What, l => l.Lost, StringComparer.Ordinal));

    private static string Said(AnswerPlan plan) => string.Join(" / ", plan.Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words));

    [Theory]
    [InlineData(20, 20, "25")]
    [InlineData(40, 20, "25")]
    [InlineData(80, 20, "Air / Fair 25")]
    [InlineData(60, 60, "Air / Fair / 25")]
    [InlineData(60, 130, "Air / Fair / 25 / Until / Fri")]
    [InlineData(100, 60, "Air quality / Fair / 25")]
    [InlineData(110, 100, "Air quality / Fair / Until Fri")]
    [InlineData(200, 20, "Air is fair / Until Fri / 25")]
    [InlineData(300, 30, "Air is fair / Moderate on Friday / 25 EU index")]
    [InlineData(600, 20, "Air is fair until Friday / Moderate on Friday evening / 25 EU index")]
    [InlineData(300, 60, "Air is fair until Friday / Moderate on Friday evening / 25 EU index")]
    [InlineData(200, 100, "Air is fair / Moderate on Friday / 25")]
    [InlineData(300, 160, "Fair until Friday / Moderate on Friday evening / 25 / EU index")]
    public void S21238_each_form_says_its_words(double width, double height, string said)
        => Assert.Equal(said.Split(" / ").Order(), Said(Plan(Air(25), width, height)).Split(" / ").Order());

    [Fact]
    public void S21238_the_facts_come_with_the_height_and_the_figure_is_the_first_of_them_in_a_narrow_card()
    {
        static IEnumerable<string> Facts(AnswerPlan plan) => plan.Pieces.SelectMany(p => p.Facts).Select(f => f.Name);

        Assert.Empty(Facts(Plan(Air(25), 300, 160)));
        Assert.Equal(["Grass pollen"], Facts(Plan(Air(25), 300, 220)));
        Assert.Equal("EU index", Facts(Plan(Air(25), 200, 260)).First());
        Assert.Equal(["Grass pollen", "UV", "Highest index", "Mugwort pollen", "Today", "Tomorrow", "Friday", "Saturday"], Facts(Plan(Air(25), 600, 400)));
    }

    [Fact]
    public void S21234_every_name_of_two_words_has_one_of_one_word()
    {
        var sheet = AirSheet.Of(Air(25), Reading, null);
        Assert.All(sheet.FigureFacts.Concat(sheet.Facts(2).SelectMany(c => c)), row => Assert.DoesNotContain(' ', row.Names[^1]));
    }

    [Theory]
    [InlineData("the index")]
    [InlineData("how long")]
    [InlineData("the part of the day")]
    [InlineData("what comes")]
    [InlineData("the subject")]
    [InlineData("the index's name")]
    [InlineData("the pollen")]
    [InlineData("the UV")]
    [InlineData("the band marks")]
    [InlineData("that it is old")]
    public void S21238_a_box_that_contains_another_never_loses_what_it_says(string what) => None(what, Losses.Value[what]);

    [Theory]
    [InlineData(130)]
    [InlineData(95)]
    public void S21238_a_narrow_stack_says_until_when_only_with_what(double index)
    {
        // "Air / 130 / Until / tonight" says until when, and not what.
        var air = Bad(index);
        var said = Said(Plan(air, 60, 160));
        Assert.True(!said.Contains("Until", StringComparison.Ordinal) || said.Contains(AirText.Short(air.Scale, air.Band), StringComparison.Ordinal), said);
    }

    [Theory]
    [InlineData(60, 60)]
    [InlineData(60, 160)]
    [InlineData(80, 20)]
    [InlineData(100, 80)]
    public void S21238_the_worst_levels_word_stands_before_the_cards_name(double width, double height)
    {
        foreach (var stale in new[] { null, "From 10:30 AM" })
        {
            Assert.Contains("Hazardous", Said(Plan(Bad(130), width, height, stale)), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(60, 20)]
    [InlineData(80, 20)]
    public void S21238_an_old_reading_with_no_room_for_the_glyph_is_quiet(double width, double height)
    {
        Assert.Equal(ColourRole.TextPrimary, Assert.Single(Plan(Bad(130), width, height).Pieces).Role);
        Assert.Equal(ColourRole.TextSecondary, Assert.Single(Plan(Bad(130), width, height, "From 10:30 AM").Pieces).Role);
    }

    [Theory]
    [InlineData(60, 160)]
    [InlineData(200, 20)]
    public void S21238_an_old_reading_is_marked_in_a_stack_and_in_a_strip(double width, double height)
        => Assert.Contains(Plan(Air(25), width, height, "From 10:30 AM").Pieces, p => p.Part == AnswerPart.Stale);

    [Fact]
    public void S21232_the_form_is_the_same_on_every_day_of_the_week()
    {
        // The same air, its end on each of five weekdays: every box places the same parts in the same rows.
        string Form(int ahead, double width, double height)
        {
            var at = Now;
            var hours = Enumerable.Range(0, 160).Select(i => new AirHour(at.AddHours(i)) { EuropeanAqi = i < (ahead * 24) + 9 ? 25 : 46 });
            var air = AirOutlook.Of(AirQualityScale.European, 25, new AirHours([.. hours]), Now, TimeZoneInfo.Utc);
            Assert.True(air.End is { DaysAway: >= 2 }, $"{ahead}: {air.End}");
            return string.Join(' ', Plan(air, width, height).Pieces.Where(p => p.Part is not AnswerPart.Facts).Select(p => $"{p.Part}@{p.Y}"));
        }

        foreach (var (width, height) in new[] { (60.0, 160.0), (110, 100), (160, 60), (200, 40), (240, 100), (260, 160), (300, 60), (300, 160), (400, 30) })
        {
            Assert.Single(new[] { 2, 3, 4, 5, 6 }.Select(d => Form(d, width, height)).Distinct());
        }
    }

    /// <summary>No loss, or the first of them and how many.</summary>
    internal static void None(string what, IEnumerable<string> losses)
    {
        List<string> lost = [.. losses];
        Assert.True(lost.Count == 0, $"{what}: {lost.Count}\n{string.Join('\n', lost.Where((_, i) => i % Math.Max(1, lost.Count / 12) == 0).Take(12))}");
    }

    /// <summary>The same in the language in force: ordinary fair air and the worst.</summary>
    internal static ILookup<string, string> LossesNow() => new[] { Air(25), Bad(130) }.SelectMany(air => Walk(air, null)).ToLookup(l => l.What, l => l.Lost, StringComparer.Ordinal);

    [Theory]
    [InlineData(200, 100, false)]
    [InlineData(160, 60, false)]
    [InlineData(200, 60, false)]
    [InlineData(300, 60, false)]
    [InlineData(300, 160, true)]
    public void S21238_the_us_indexs_bad_day_has_its_subject_its_end_and_its_number(double width, double height, bool bar)
    {
        var air = Bad(118, AirQualityScale.Us);
        var plan = Plan(air, width, height, bar: bar);
        var said = Said(plan);
        Assert.True(bar || said.Contains("Air is risky", StringComparison.Ordinal), said);
        Assert.Contains("ntil tonight", said, StringComparison.Ordinal);
        Assert.True(SaysIndex(plan, air), said);
        Assert.DoesNotContain("sensitive", said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(60, "Through / Sat")]
    [InlineData(150, "Through Saturday")]
    public void S21238_a_narrow_card_says_how_far_unchanged_air_reaches(double width, string says)
        => Assert.Contains(says, Said(Plan(Steady(25), width, 160)), StringComparison.Ordinal);

    [Fact]
    public void S21238_a_tall_narrow_card_says_what_comes_and_what_else_the_reading_holds()
    {
        Assert.EndsWith("Then / moderate / Grass / Moderate / UV / Low, 1 / Highest / Moderate", Said(Plan(Air(25), 60, 300)), StringComparison.Ordinal);
        Assert.EndsWith("Then moderate / Grass pollen / Moderate / UV / Low, 1 / Highest index / Moderate, 46", Said(Plan(Air(25), 110, 340)), StringComparison.Ordinal);
        Assert.EndsWith("Grass pollen / Moderate / UV / Low, 1 / Mugwort pollen / Low", Said(Plan(Air(25, hours: false), 110, 300)), StringComparison.Ordinal);

        // The coming days one under the other, to the foot of a very tall one.
        Assert.Contains("Today / Moderate / Thu / Fair", Said(Plan(Bad(45), 60, 500)), StringComparison.Ordinal);
    }

    [Fact]
    public void S21240_an_old_index_is_secondary_in_every_box_and_marked_on_the_first_line()
    {
        foreach (var old in new[] { false, true })
        {
            var role = old ? ColourRole.TextSecondary : ColourRole.TextPrimary;
            Assert.Equal(role, AirSheet.IndexRole(old));
            foreach (var (width, height) in from w in Enumerable.Range(2, 60) from h in Enumerable.Range(2, 40) select (w * 10, h * 10))
            {
                var plan = Plan(Air(25), width, height, old ? "From 8:12 AM" : null);
                Assert.All(plan.Pieces.Where(p => p.Text?.Words.Split(' ').Contains("25") == true && p.Step.SemiBold), p => Assert.True(p.Role == role, $"{width} x {height}: {p.Text!.Words}"));
                Assert.All(plan.Pieces.SelectMany(p => p.Facts).Where(f => f.Name == AirText.IndexName(AirQualityScale.European)), f => Assert.All(f.Values[0].Pieces, p => Assert.Equal(role, p.Role ?? ColourRole.TextPrimary)));
                if (width >= 80)
                {
                    var marks = plan.Pieces.Where(p => p.Part == AnswerPart.Stale).ToList();
                    Assert.True(marks.Count == (old && !(width >= 160 && height >= 130) ? 1 : 0), $"{width} x {height}: {marks.Count} marks");
                    Assert.All(marks, m => Assert.True(m.Y < plan.Pieces.Where(p => p.Text is not null).Min(p => p.Bottom), $"{width} x {height}: the mark is at {m.Y}"));
                }
            }
        }
    }

    [Fact]
    public void S21238_a_narrow_card_never_says_until_when_or_what_then_without_its_level()
    {
        foreach (var air in Days)
        {
            var level = AirText.Short(air.Scale, air.Band);
            for (var width = 40; width < 100; width += 10)
            {
                for (var height = 60; height <= 600; height += 20)
                {
                    List<string> said = [.. Words(Plan(air, width, height))];
                    Assert.True(said.Contains(level) || !said.Any(w => w is "Until" or "Through" or "Then"), $"{width} x {height}: {string.Join(" / ", said)}");
                }
            }
        }
    }

    [Fact]
    public void S21237_the_marks_are_one_full_line_in_every_row_and_larger_card()
    {
        for (var width = 160; width <= 800; width += 20)
        {
            for (var height = 60; height <= 300; height += 10)
            {
                var plan = Plan(Air(25), width, height);
                Assert.DoesNotContain(plan.Pieces, p => p.Part == AnswerPart.RowMark);
                Assert.Equal(width - (2 * FamilySpace.S3), Assert.Single(plan.Pieces, p => p.Part == AnswerPart.MarkLine).Width);
            }
        }
    }

    [Fact]
    public void S21238_a_tile_says_how_far_unchanged_air_reaches()
        => Assert.Contains("Through Sat", Said(Plan(Steady(25), 110, 100)), StringComparison.Ordinal);

    [Fact]
    public void S21238_no_line_says_what_a_row_under_it_says()
    {
        foreach (var air in Days)
        {
            foreach (var bar in new[] { true, false })
            {
                for (var width = 160; width <= 800; width += 20)
                {
                    for (var height = 130; height <= 500; height += 10)
                    {
                        var plan = Plan(air, width, height, bar: bar);
                        var rows = plan.Pieces.SelectMany(p => p.Facts).ToList();
                        Assert.All(plan.Pieces.Where(p => p.Text is not null), p => Assert.DoesNotContain(rows, r => p.Text!.Words.StartsWith(r.Name + " ", StringComparison.Ordinal)));
                    }
                }
            }
        }
    }

    [Fact]
    public void S21238_a_strip_names_the_index_once_the_sentence_and_its_line_stand()
    {
        foreach (var air in Days)
        {
            var named = $"{AirText.Index(air.Index)} {AirText.IndexName(air.Scale)}";
            for (var width = 160; width <= 800; width += 10)
            {
                var texts = Plan(air, width, 20).Pieces.Where(p => p.Text is not null).ToList();
                var free = texts[^1].X - texts.Take(texts.Count - 1).Max(p => p.Right);
                var more = Wide(named, AnswerType.Strong) + FamilySpace.S3;
                Assert.True(texts.Count < 3 || texts[^1].Text!.Words == named || free < more, $"{width}: {string.Join(" / ", texts.Select(p => p.Text!.Words))}, {free} free");
            }

            Assert.EndsWith(named, Said(Plan(air, 600, 20)), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S21238_no_word_leaves_the_card_on_either_index_in_any_band()
    {
        foreach (var scale in new[] { AirQualityScale.European, AirQualityScale.Us })
        {
            foreach (var index in new[] { 12.0, 25, 45, 72, 95, 120, 160, 250, 400 })
            {
                foreach (var hours in new[] { true, false })
                {
                    for (var width = 20; width <= 800; width += width < 300 ? 10 : 50)
                    {
                        for (var height = 20; height <= 400; height += height < 200 ? 10 : 50)
                        {
                            var plan = Plan(Air(index, scale, hours), width, height, hours ? null : "From 8:12 AM");
                            Assert.NotEmpty(plan.Pieces);
                            Assert.All(plan.Pieces, p => Assert.True(
                                p.X >= 0 && p.Y >= 0 && p.Right <= width + 0.5 && p.Bottom <= height + 0.5,
                                $"{scale} {index} at {width} x {height}: {p.Part} \"{p.Text?.Words}\" {p.X}..{p.Right}, {p.Y}..{p.Bottom}"));
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21239_a_new_card_is_300_by_160_and_30_lower_without_its_bar()
    {
        var config = new AirQualityConfig();
        Assert.Equal((300, 160), (AirLayout.Sizing(config).Natural.Width, AirLayout.Sizing(config).Natural.Height));
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal((300, 130), (AirLayout.Sizing(config).Natural.Width, AirLayout.Sizing(config).Natural.Height));
    }

    [Fact]
    public void S21230_the_sync_keeps_the_places_hours_and_a_clone_keeps_the_title_bar()
    {
        var config = new AirQualityConfig { Latitude = 1, Longitude = 2 };
        config.Head.Place = HeadPlace.Hidden;
        Assert.NotNull(config.HoursInterest(TimeSpan.FromHours(1)));
        Assert.Null(new AirQualityConfig().HoursInterest(TimeSpan.FromHours(1)));

        var copy = Assert.IsType<AirQualityConfig>(config.Clone());
        Assert.NotSame(config.Head, copy.Head);
        Assert.Equal(HeadPlace.Hidden, copy.Head.Place);
    }
}

/// <summary>[S-21238] The card in a language with longer words and a 24-hour clock.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class AirSheetLanguageTests
{
    [Fact]
    public void S21238_in_german_a_box_that_contains_another_never_says_less()
    {
        Strings.SetLocale(Locale.De);
        try
        {
            var lost = AirSheetTests.LossesNow();
            AirSheetTests.None("German", lost.SelectMany(l => l.Select(line => $"{l.Key}: {line}")));
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
