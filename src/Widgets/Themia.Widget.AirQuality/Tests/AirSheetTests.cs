using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>[S-21238] [S-21239] What the air card says in every box, and its size.</summary>
public sealed class AirSheetTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly AirReading Reading = new(Now) { Uv = 1.1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 12, [PollenType.Mugwort] = 2 } };

    /// <summary>A text's width near enough to Segoe UI's as drawn: a digit 0.56 of its size, any other letter 0.47, at 600 0.45 on average.</summary>
    private static double Wide(AnswerText text, TypeStep step)
        => text.Runs.Sum(r => r.Text.Sum(c => char.IsDigit(c) ? 0.56 : r.On(step).SemiBold ? 0.45 : 0.47) * r.On(step).FontSize);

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

    /// <summary>The same air in every coming hour.</summary>
    private static AirOutlook Steady(double index)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        return AirOutlook.Of(AirQualityScale.European, index, new AirHours([.. Enumerable.Range(0, 98).Select(i => new AirHour(at.AddHours(i)) { EuropeanAqi = index })]), Now, TimeZoneInfo.Utc);
    }

    /// <summary>The days the boxes are walked with: both indexes, fine and bad, with a change ahead, with none, with no hours.</summary>
    private static readonly IReadOnlyList<AirOutlook> Days =
    [
        Air(12), Air(25), Air(25, hours: false), Steady(25), Bad(45), Bad(72), Bad(95), Bad(130),
        Air(36, AirQualityScale.Us), Bad(118, AirQualityScale.Us), Bad(160, AirQualityScale.Us), Bad(240, AirQualityScale.Us), Bad(340, AirQualityScale.Us),
    ];

    private static AnswerPlan Plan(AirOutlook air, double width, double height, string? stale = null, bool bar = true)
        => AnswerPlan.Lay(AirSheet.Of(air, Reading, stale), new AnswerBox(width, height, bar && width >= 160 && height >= 130 ? 30 : 0), Wide);

    private static bool SaysIndex(AnswerPlan plan, AirOutlook air)
    {
        var number = AirText.Index(air.Index);
        return plan.Pieces.Any(p => p.Part == AnswerPart.TileFoot || (p.Text?.Words.Split(' ').Contains(number) ?? false) || p.Facts.Any(f => f.Values.Any(v => v.Text == number)));
    }

    /// <summary>The end is said by its word or by its moment: "Until Fri", "Moderate on Friday".</summary>
    private static bool SaysHowLong(AnswerPlan plan, AirOutlook air)
        => plan.Pieces.Any(p => p.Text is { } text && (text.Words.Contains("ntil", StringComparison.Ordinal) || text.Words.Contains("hrough", StringComparison.Ordinal)
            || (air.End is { } end && text.Words.Contains(AirText.WhenShort(end, NameWidth.Short), StringComparison.Ordinal))));

    /// <summary>What comes after fine air; bad air's shortened sentence keeps its end alone.</summary>
    private static bool SaysWhatComes(AnswerPlan plan, AirOutlook air)
        => air.End is not null && AirQualityRules.Tone(air.Band) == AirTone.Good
            && plan.Pieces.Any(p => p.Text?.Words.Contains(AirText.Short(air.Scale, air.Next), StringComparison.OrdinalIgnoreCase) ?? false);

    /// <summary>What a box says every box that contains it says too: walked by tens over both sides, with and without the title bar.</summary>
    private static void NeverLost(string what, Func<AnswerPlan, AirOutlook, bool> says)
    {
        foreach (var air in Days)
        {
            foreach (var bar in new[] { true, false })
            {
                List<string> lost = [];
                var said = new bool[81, 81];
                for (var i = 0; i < 81 * 81; i++)
                {
                    said[i / 81, i % 81] = i / 81 >= 2 && i % 81 >= 2 && says(Plan(air, i / 81 * 10, i % 81 * 10, bar: bar), air);
                }

                bool At(int w, int h) => said[w / 10, h / 10];
                for (var width = 20; width <= 800; width += 10)
                {
                    for (var height = 20; height <= 800; height += 10)
                    {
                        if (!At(width, height))
                        {
                            continue;
                        }

                        if (width < 800 && !At(width + 10, height))
                        {
                            lost.Add($"{width} x {height} says it, {width + 10} x {height} does not: {Said(Plan(air, width + 10, height, bar: bar))}");
                        }

                        if (height < 800 && !At(width, height + 10))
                        {
                            lost.Add($"{width} x {height} says it, {width} x {height + 10} does not: {Said(Plan(air, width, height + 10, bar: bar))}");
                        }
                    }
                }

                Assert.True(lost.Count == 0, $"{what}, {air.Scale} {air.Index}, bar {bar}: {lost.Count}\n{string.Join('\n', lost.Take(8))}");
            }
        }
    }

    private static string Said(AnswerPlan plan) => string.Join(" / ", plan.Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words));

    [Theory]
    [InlineData(20, 20, "25")]
    [InlineData(40, 20, "25")]
    [InlineData(80, 20, "Air / Fair 25")]
    [InlineData(60, 60, "Air / Fair / 25")]
    [InlineData(60, 110, "Air / Fair / 25 / Until / Friday")]
    [InlineData(110, 100, "Air quality / Fair / Until Friday")]
    [InlineData(300, 30, "Air is fair until Friday / Then moderate / 25")]
    [InlineData(300, 60, "Air is fair until Friday / Moderate on Friday evening / 25 EU index")]
    [InlineData(200, 100, "Air is fair / Moderate on Friday / 25 / EU index")]
    [InlineData(300, 160, "Fair until Friday evening / Then moderate for a few hours / 25 / EU index")]
    public void S21238_each_form_says_its_words(double width, double height, string said)
        => Assert.Equal(said.Split(" / ").Order(), Said(Plan(Air(25), width, height)).Split(" / ").Order());

    [Fact]
    public void S21238_the_facts_come_with_the_height_and_the_figure_is_the_first_of_them_in_a_narrow_card()
    {
        static IEnumerable<string> Facts(AnswerPlan plan) => plan.Pieces.SelectMany(p => p.Facts).Select(f => f.Name);

        Assert.Empty(Facts(Plan(Air(25), 300, 160)));
        Assert.Equal(["Grass pollen"], Facts(Plan(Air(25), 300, 200)));
        Assert.Equal("EU index", Facts(Plan(Air(25), 200, 260)).First());
        Assert.Equal(["Grass pollen", "UV", "Highest index", "Mugwort pollen", "Today", "Tomorrow", "Friday", "Saturday"], Facts(Plan(Air(25), 600, 400)));
    }

    [Fact]
    public void S21234_every_name_of_two_words_has_one_of_one_word()
    {
        var sheet = AirSheet.Of(Air(25), Reading, null);
        Assert.All(sheet.FigureFacts.Concat(sheet.Facts(2).SelectMany(c => c)), row => Assert.DoesNotContain(' ', row.Names[^1]));
    }

    [Fact]
    public void S21238_a_box_that_contains_another_never_loses_the_index() => NeverLost("the index", SaysIndex);

    [Fact]
    public void S21238_a_box_that_contains_another_never_loses_how_long_the_air_holds() => NeverLost("how long", SaysHowLong);

    [Fact]
    public void S21238_a_box_that_contains_another_never_loses_what_comes_after_fine_air() => NeverLost("what comes", SaysWhatComes);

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
                var more = Wide(named, AnswerType.Strong);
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
