using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-21250] [S-21255]..[S-21257] The sun's card: its one look, its size and its words in every box.</summary>
public sealed class SunTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    [Theory]
    [InlineData("arc")]
    [InlineData("dayBar")]
    [InlineData("row")]
    [InlineData("thinRow")]
    [InlineData("tile")]
    public void S21255_a_saved_look_it_no_longer_has_opens_as_the_one_it_has(string saved)
    {
        var config = (SunConfig)ConfigJson.Read("Sun", $$"""{ "kind": "sun", "style": "{{saved}}", "place": "Bern", "latitude": 46.95, "longitude": 7.45 }""");

        Assert.Equal(("Bern", 46.95), (config.Place, config.Latitude));
        Assert.IsNotAssignableFrom<IStyled>(config);
        Assert.Null(WidgetStyles.Repair(config));
    }

    [Fact]
    public void S21257_a_new_card_is_300_by_160_with_its_title_bar_and_130_without()
    {
        Assert.Equal(new Themia.Sdk.SizeDip(300, 160), SunLayout.Sizing(new SunConfig()).Natural);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), SunLayout.Sizing(new SunConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
        Assert.Empty(SunLayout.Sizing(new SunConfig()).Problems());
    }

    public static TheoryData<string, double, double, Locale> Skies => new()
    {
        { "2026-12-23T10:42:00+01:00", 47.37, 8.54, Locale.En },
        { "2026-12-23T22:42:00+01:00", 47.37, 8.54, Locale.En },
        { "2026-12-23T10:42:00+01:00", 47.37, 8.54, Locale.De },
        { "2026-06-21T12:00:00+02:00", 78.2, 15.6, Locale.En },
        { "2026-12-23T12:00:00+01:00", 78.2, 15.6, Locale.En },
    };

    /// <summary>What the card says stands whole and apart in every box, and a higher or wider card of the same form says no less.</summary>
    [Theory]
    [MemberData(nameof(Skies))]
    public void S21250_every_box_from_20_to_800_holds_its_words_apart_and_a_larger_one_says_no_less(string at, double latitude, double longitude, Locale locale)
    {
        var sky = SunSky.Of(DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture), latitude, longitude, Zurich);
        CardWalk.Check(SunCard.Sheet(SunWords.Of(locale, sky, Zurich), sky.Pass is not null));
    }

    /// <summary>What a box says stays in every box that contains it: the event, the hours to it, its time, every row.</summary>
    [Theory]
    [InlineData(10, "Set", "5h", "4:38", "Last light")]
    [InlineData(22, "Rise", "9h", "8:11", "First light")]
    public void S21250_a_box_that_contains_another_never_says_less(int hour, string name, string span, string time, string row)
    {
        var sky = SunSky.Of(new DateTimeOffset(2026, 12, 23, hour, 42, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich);
        CardWalk.KeepsSaying(SunCard.Sheet(SunWords.Of(Locale.En, sky, Zurich), path: true),
            new("the event", name, $"Sun{name}"), new("the span", span), new("its time", time),
            new(row, row), new("the sunset in a month", "Jan 23"), new("the noon", "Sun at noon"));
    }

    /// <summary>The frame draws a small line whole or not at all: the narrowest box of each small form still names the event, in every language.</summary>
    [Fact]
    public void S21251_a_small_box_names_the_event_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var hour in new[] { 10, 22 })
            {
                var sky = SunSky.Of(new DateTimeOffset(2026, 12, 23, hour, 42, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich);
                var words = SunWords.Of(locale, sky, Zurich);
                var sheet = SunCard.Sheet(words, path: true);
                foreach (var (width, height) in new[] { (60, 60), (100, 60), (100, 90), (100, 100) })
                {
                    Assert.True(
                        CardWalk.Drawn(CardWalk.Lay(sheet, width, height)).Any(text => words.Tile.Over.Concat(words.TwoLines.Over).Append(words.Stack[0]).Any(text.Contains)),
                        $"{locale} at {hour}, {width}x{height}: no name");
                }
            }
        }
    }

    [Theory]
    [InlineData("2026-06-21T12:00:00+02:00", "Light", "Aug")]
    [InlineData("2026-12-23T12:00:00+01:00", "Dark", "Feb")]
    public void S21254_a_day_without_a_rise_or_a_set_never_says_less_either(string at, string state, string back)
    {
        var sky = SunSky.Of(DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture), 78.2, 15.6, Zurich);
        CardWalk.KeepsSaying(SunCard.Sheet(SunWords.Of(Locale.En, sky, Zurich), path: false), new("the state", state), new("what ends it", back));
    }

    /// <summary>The form is chosen by the widest time and length, so it stands still while the minutes run down.</summary>
    [Fact]
    public void S21251_the_card_keeps_its_parts_as_the_hours_run_down()
    {
        AnswerSheet At(int hour, int minute) => SunCard.Sheet(
            SunWords.Of(Locale.En, SunSky.Of(new DateTimeOffset(2026, 12, 23, hour, minute, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich), Zurich), path: true);

        CardWalk.Same(At(10, 42), At(8, 14));
        CardWalk.Same(At(10, 42), At(14, 30));
        CardWalk.Same(At(10, 42), At(16, 18));
    }

    /// <summary>The box alone gives the sentence its size: by day and by night, in every season, it has the same.</summary>
    [Fact]
    public void S21251_the_sentence_has_one_size_by_day_and_by_night_in_every_season()
    {
        AnswerSheet[] sheets =
        [
            .. from month in new[] { 3, 6, 9, 12 }
               from hour in new[] { 1, 12, 22 }
               let sky = SunSky.Of(new DateTimeOffset(2026, month, 21, hour, 42, 0, TimeSpan.FromHours(1)), 47.37, 8.54, Zurich)
               select SunCard.Sheet(SunWords.Of(Locale.En, sky, Zurich), path: true),
        ];
        for (var width = 160; width <= 800; width += 10)
        {
            for (var height = 100; height <= 300; height += 10)
            {
                var steps = sheets.Select(sheet => CardWalk.Lay(sheet, width, height).Pieces.First(p => p.Part == AnswerPart.Text).Step.FontSize).Distinct().ToList();
                Assert.True(steps.Count == 1 && (width < 320 || steps[0] == FamilyType.TitleSize), $"{width}x{height}: {string.Join(", ", steps)}");
            }
        }
    }

    [Fact]
    public void S21254_a_day_nothing_rises_or_sets_on_has_no_path()
    {
        var sky = SunSky.Of(new DateTimeOffset(2026, 6, 21, 12, 0, 0, TimeSpan.FromHours(2)), 78.2, 15.6, Zurich);
        var sheet = SunCard.Sheet(SunWords.Of(Locale.En, sky, Zurich), sky.Pass is not null);

        Assert.DoesNotContain(CardWalk.Lay(sheet, 300, 160).Pieces, p => p.Part is AnswerPart.Graph);
        Assert.DoesNotContain(CardWalk.Lay(sheet, 110, 100).Pieces, p => p.Part is AnswerPart.TileFoot);
    }
}
