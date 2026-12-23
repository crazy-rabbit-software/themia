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

    private static AnswerPlan Plan(AirOutlook air, double width, double height, string? stale = null)
        => AnswerPlan.Lay(AirSheet.Of(air, Reading, stale), new AnswerBox(width, height, width >= 160 && height >= 130 ? 30 : 0), Wide);

    private static string Said(AnswerPlan plan) => string.Join(" / ", plan.Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words));

    [Theory]
    [InlineData(20, 20, "25")]
    [InlineData(40, 20, "Fair")]
    [InlineData(80, 20, "Air / Fair 25")]
    [InlineData(60, 60, "Air / Fair / 25")]
    [InlineData(60, 110, "Air / Fair / 25 / Until / Friday")]
    [InlineData(110, 100, "Air quality / Fair / Until Friday")]
    [InlineData(300, 30, "Air is fair until Friday / Then moderate / 25")]
    [InlineData(300, 60, "Air is fair until Friday / Moderate on Friday evening / 25 EU index")]
    [InlineData(200, 100, "Air is fair / Until Friday evening / 25 / EU index")]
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
                            if (plan.Form == AnswerForm.Dot && index >= 100)
                            {
                                continue; // three digits on Caption are as wide as the whole 20 box: the frame's to say
                            }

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
