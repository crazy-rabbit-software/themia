using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>[S-21260] [S-21266] [S-21267] The moon's card: its size and its words in every box.</summary>
public sealed class MoonTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    [Fact]
    public void S21267_a_new_card_is_300_by_160_with_its_title_bar_and_130_without()
    {
        Assert.Equal(new Themia.Sdk.SizeDip(300, 160), MoonLayout.Sizing(new MoonConfig()).Natural);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), MoonLayout.Sizing(new MoonConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
        Assert.Empty(MoonLayout.Sizing(new MoonConfig()).Problems());
    }

    public static TheoryData<string, double, Locale> Skies => new()
    {
        { "2026-12-23T10:42:00+01:00", 47.37, Locale.En },
        { "2026-12-23T22:42:00+01:00", 47.37, Locale.En },
        { "2026-12-10T12:00:00+01:00", 47.37, Locale.De },
        { "2026-12-23T12:00:00+01:00", 78.2, Locale.En },
        { "2026-12-10T12:00:00+01:00", 78.2, Locale.En },
    };

    /// <summary>What the card says stands whole and apart in every box, and a higher or wider card of the same form says no less.</summary>
    [Theory]
    [MemberData(nameof(Skies))]
    public void S21260_every_box_from_20_to_800_holds_its_words_apart_and_a_larger_one_says_no_less(string at, double latitude, Locale locale)
    {
        var sky = MoonSky.Of(DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture), latitude, 8.54, Zurich);
        CardWalk.Check(MoonCard.Sheet(MoonWords.Of(locale, sky, Zurich), sky.Pass is not null));
    }

    /// <summary>What a box says stays in every box that contains it: the disc, the phase, when it is up, the next full or new moon, every row.</summary>
    [Theory]
    [InlineData(23, 10, "3:38", "New moon")]
    [InlineData(24, 23, "ntil", "New moon")]
    [InlineData(15, 20, "11:02", "Full moon")]
    [InlineData(13, 23, "ises", "Full moon")]
    public void S21260_a_box_that_contains_another_never_says_less(int day, int hour, string up, string next)
    {
        var sky = MoonSky.Of(new DateTimeOffset(2026, 12, day, hour, 0, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich);
        var words = MoonWords.Of(Locale.En, sky, Zurich);
        string[] of = words.Share is null ? [words.TwoLines.Reading, "Thu"] : [.. words.TwoLines.Over];
        CardWalk.KeepsSaying(MoonCard.Sheet(words, path: true),
            new("how it looks", words.Tag) { Pictured = true }, new("the reading", words.Tag), new("its day or shape", of), new("when it is up", up),
            new("the next one", next), new("how much is lit", "Lit now"), new("the dark hours", "Dark sky"));
    }

    /// <summary>The form is chosen by the widest time, share and count, so it stands still from one night to the next.</summary>
    [Fact]
    public void S21261_the_card_keeps_its_parts_from_one_night_to_the_next()
    {
        AnswerSheet At(int day) => MoonCard.Sheet(MoonWords.Of(Locale.En, MoonSky.Of(new DateTimeOffset(2026, 12, day, 12, 0, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich), Zurich), path: true);

        CardWalk.Same(At(27), At(28));
        CardWalk.Same(At(27), At(29));
    }

    /// <summary>The box alone gives the sentence its size: under the title bar a full moon today, a crescent and a half moon stand on one step.</summary>
    [Fact]
    public void S21261_the_sentence_has_one_size_on_every_day_of_a_month()
    {
        var sheets = Enumerable.Range(1, 30).Select(day => MoonCard.Sheet(
            MoonWords.Of(Locale.En, MoonSky.Of(new DateTimeOffset(2026, 12, day, 20, 0, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich), Zurich), path: true)).ToList();
        for (var width = 160; width <= 800; width += 10)
        {
            for (var height = 130; height <= 300; height += 10)
            {
                var steps = sheets.Select(sheet => CardWalk.Lay(sheet, width, height).Pieces.First(p => p.Part == AnswerPart.Text).Step.FontSize).Distinct().ToList();
                Assert.True(steps.Count == 1 && (width < 320 || steps[0] == FamilyType.TitleSize), $"{width}x{height}: {string.Join(", ", steps)}");
            }
        }
    }

    [Fact]
    public void S21265_the_disc_is_never_larger_than_the_blocks_picture()
    {
        var sky = MoonSky.Of(new DateTimeOffset(2026, 12, 23, 10, 42, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich);
        var sheet = MoonCard.Sheet(MoonWords.Of(Locale.En, sky, Zurich), sky.Pass is not null);
        foreach (var side in (double[])[20, 60, 110, 200, 300, 800])
        {
            Assert.All(CardWalk.Lay(sheet, side, side).Pieces.Where(p => p.Part == AnswerPart.Picture), p => Assert.InRange(p.Width, side < 24 ? 12 : FamilyShape.Icon, FamilyShape.IconLarge));
        }
    }

    /// <summary>One form alone is too small for the disc beside its reading: there the reading says what the disc shows.</summary>
    [Fact]
    public void S21265_every_box_has_the_disc_but_the_one_that_holds_the_reading_alone()
    {
        var sky = MoonSky.Of(new DateTimeOffset(2026, 12, 17, 22, 0, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich);
        var words = MoonWords.Of(Locale.En, sky, Zurich);
        var sheet = MoonCard.Sheet(words, path: true);
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = CardWalk.Lay(sheet, width, height);
                if (plan.Form == AnswerForm.Tag)
                {
                    Assert.Equal(words.Tag, Assert.Single(plan.Pieces).Text?.Words);
                }
                else
                {
                    Assert.True(plan.Pieces.Count(p => p.Part == AnswerPart.Picture) == 1, $"{width}x{height} {plan.Form}");
                }
            }
        }
    }
}
