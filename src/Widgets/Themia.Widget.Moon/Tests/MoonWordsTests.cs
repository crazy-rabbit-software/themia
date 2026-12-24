using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Tests;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>[S-21260]..[S-21264] What the moon card says at a moment: near a full or new moon, between them, up, down and where it never rises.</summary>
public sealed class MoonWordsTests
{
    private const double Latitude = 47.37, Longitude = 8.54;

    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private static DateTimeOffset At(int month, int day, int hour, int minute = 0)
    {
        var local = new DateTime(2026, month, day, hour, minute, 0);
        return new DateTimeOffset(local, Zurich.GetUtcOffset(local));
    }

    private static (MoonSky Sky, MoonWords Words) Say(DateTimeOffset now, double latitude = Latitude, double longitude = Longitude, Locale locale = Locale.En)
    {
        var sky = MoonSky.Of(now, latitude, longitude, Zurich);
        return (sky, MoonWords.Of(locale, sky, Zurich));
    }

    [Fact]
    public void S21261_the_day_before_a_full_moon_names_it_and_counts_to_the_new_one()
    {
        var (sky, words) = Say(At(12, 23, 10, 42));

        Assert.Equal("Full moon tomorrow", words.Answer[0]);
        Assert.Equal(["Full tomorrow", "Full Thu"], words.AnswerUnderBar);
        Assert.Equal("Full", words.Tag);
        Assert.Equal(["Full tomorrow", "Full Thu", "Full"], words.Pair);
        Assert.Equal("Tomorrow", words.TwoLines.Reading);
        Assert.Null(words.Share);
        Assert.Equal(("15", " days"), (words.Figure.Value, words.Figure.Unit));
        Assert.Equal(["to new moon", "to new"], words.Figure.Under);
        Assert.Equal(MoonTonight.Rises, sky.Tonight);
        Assert.StartsWith("Up tonight from 3:", words.Line[0], StringComparison.Ordinal);
        Assert.True(sky.AllNight);
    }

    [Fact]
    public void S21262_a_full_moon_is_named_from_two_days_before_to_the_day_after_by_the_calendar()
    {
        Assert.Equal("Full moon on Thursday", Say(At(12, 22, 0, 5)).Words.Answer[0]);
        Assert.Equal("Full moon today", Say(At(12, 24, 0, 5)).Words.Answer[0]);
        Assert.Equal("Full moon today", Say(At(12, 24, 23, 55)).Words.Answer[0]);
        Assert.Equal("Full moon yesterday", Say(At(12, 25, 12)).Words.Answer[0]);

        // Two days on, the app's phase is still "full" for some hours; the words are not.
        Assert.Equal("Waning gibbous", Say(At(12, 26, 0, 5)).Words.Answer[0]);
        Assert.Equal("Waxing gibbous", Say(At(12, 21, 23)).Words.Answer[0]);
    }

    [Fact]
    public void S21262_a_day_with_a_name_of_its_own_is_never_said_by_its_weekday_alone()
    {
        var today = Say(At(12, 24, 10)).Words;
        string[] said = [.. today.Pair, .. today.Stack.Under, .. today.AnswerUnderBar, .. today.Answer, today.TwoLines.Reading];
        Assert.All(said, text => Assert.DoesNotContain("Thu", text, StringComparison.Ordinal));
        Assert.Equal((IReadOnlyList<string>)["Full today", "Full"], today.Pair);
        Assert.Equal(["Today"], today.Stack.Under);
        Assert.Equal("Yesterday", Say(At(12, 25, 12)).Words.Stack.Under[0]);
        Assert.Equal(["on Thu", "Thu"], Say(At(12, 22, 12)).Words.Stack.Under);
    }

    [Fact]
    public void S21264_the_moons_ahead_leave_out_the_one_the_sentence_names_and_alternate()
    {
        for (var hour = 0; hour < 24 * 60; hour += 7)
        {
            var sky = Say(At(1, 1, 0).AddHours(hour)).Sky;
            Assert.Equal(MoonSky.Majors, sky.Ahead.Count);
            Assert.All(sky.Ahead, a => Assert.True(a.At > sky.Now));
            Assert.NotEqual(sky.Ahead[0].Name, sky.Ahead[1].Name);
            Assert.Equal(sky.Ahead[0].Name, sky.Ahead[2].Name);
            Assert.InRange((sky.Ahead[1].At - sky.Ahead[0].At).TotalDays, 14, 15.5);
            if (sky.Near is { } near)
            {
                Assert.NotEqual(near.Event.Name, sky.Ahead[0].Name);
            }
        }
    }

    [Fact]
    public void S21264_the_facts_stand_in_their_order()
    {
        var words = Say(At(12, 23, 10, 42)).Words;

        Assert.Equal(["New moon", "Full moon", "Lit now", "Dark sky", "Sets", "New moon"], words.Facts(1)[0].Select(f => f.Name));
        Assert.Equal("Thu, Jan 7", words.Facts(1)[0][0].Values[0]);
        Assert.EndsWith(", in 30 days", words.Facts(1)[0][1].Values[0], StringComparison.Ordinal);
        // The day before the full moon it is not all lit yet, whatever the rounding says.
        Assert.Equal("99%, still growing", words.Facts(1)[0][2].Values[0]);
        Assert.Matches("^5:1. PM to 7:3. AM$", words.Facts(1)[0][3].Values[0]);
        Assert.Equal(["Dark sky", "Sets", "Lit now"], words.Facts(2)[0].Select(f => f.Name));
        Assert.StartsWith("Tomorrow 8:", words.Facts(2)[0][1].Values[0], StringComparison.Ordinal);
        Assert.Equal(["New moon", "Full moon", "New moon"], words.Facts(2)[1].Select(f => f.Name));

        // Tonight and the coming phases are the two groups there are: a third column has none.
        Assert.Equal(words.Facts(2).Select(c => string.Join(',', c.Select(f => f.Name))), words.Facts(3).Select(c => string.Join(',', c.Select(f => f.Name))));
        Assert.Subset(words.Facts(2).SelectMany(c => c).Select(f => f.Name).ToHashSet(), words.Facts(1)[0].Select(f => f.Name).ToHashSet());
    }

    [Fact]
    public void S21263_a_moon_that_is_up_says_until_when_and_a_new_moon_by_day_is_not_up_tonight()
    {
        // A waxing crescent, in the evening sky.
        var (evening, crescent) = Say(At(12, 13, 18));
        Assert.Equal(MoonTonight.Up, evening.Tonight);
        Assert.True(evening.Pass!.Value.Holds(evening.Now));
        Assert.StartsWith("Up until ", crescent.Line[0], StringComparison.Ordinal);
        Assert.StartsWith("Up until ", crescent.TileUp[0], StringComparison.Ordinal);
        Assert.Equal("Waxing crescent", crescent.Answer[0]);
        Assert.Equal("growing", crescent.Stack.Under[0]);

        // Once it has set, its next rise is tomorrow's, by day.
        var (late, words) = Say(evening.Pass.Value.To.AddMinutes(30));
        Assert.Equal(MoonTonight.Away, late.Tonight);
        Assert.StartsWith("Not up tonight, rises ", words.Line[0], StringComparison.Ordinal);
        Assert.StartsWith("Rises ", words.Line[1], StringComparison.Ordinal);
        Assert.False(late.AllNight);
    }

    [Fact]
    public void S21263_the_pass_a_moon_is_on_never_changes_while_it_is_up()
    {
        var pass = Say(At(12, 23, 20)).Sky.Pass!.Value;
        var later = Say(pass.To.AddMinutes(-10)).Sky.Pass!.Value;

        Assert.Equal(pass.From, later.From, TimeSpan.FromMinutes(1));
        Assert.Equal(pass.To, later.To, TimeSpan.FromMinutes(1));
        Assert.Equal(pass.From, Say(pass.From.AddMinutes(1)).Sky.Pass!.Value.From, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void S21263_near_the_pole_a_moon_that_stays_up_or_down_has_no_pass_and_still_has_words()
    {
        var states = new HashSet<string>();
        for (var hour = 0; hour < 24 * 30; hour += 5)
        {
            foreach (var latitude in new[] { -90, 69.65, 85, 90 })
            {
                var (sky, words) = Say(At(12, 1, 0).AddHours(hour), latitude, 18.96);
                Assert.NotEmpty(words.Line);
                Assert.NotEmpty(words.Answer);
                Assert.Equal(sky.Pass is null, words.SetLabel.Count == 0);
                states.Add(words.Line[^1]);
            }
        }

        Assert.Contains("Up day and night", states);
        Assert.Contains("Not up tonight", states);
    }

    [Fact]
    public void S21263_a_white_night_has_no_dark_hours_and_the_dark_stretches_lie_in_the_pass()
    {
        Assert.Null(Say(At(6, 21, 12), 65, 25).Sky.Dark);

        for (var day = 1; day <= 28; day++)
        {
            var sky = Say(At(12, day, 12)).Sky;
            Assert.All(sky.DarkOnPass, dark => Assert.True(sky.Pass!.Value.Covers(dark) && dark.To > dark.From));
        }
    }

    [Fact]
    public void S21261_every_phase_of_a_month_has_whole_words()
    {
        for (var day = 1; day <= 30; day++)
        {
            var (sky, words) = Say(At(11, day, 12));
            string[] said = [words.Tag, .. words.Pair, words.Stack.Value, .. words.Stack.Under, .. words.TwoLines.Over, words.TwoLines.Reading, .. words.TileUp, .. words.LitLine, .. words.Answer, .. words.AnswerUnderBar, .. words.Line];
            Assert.All(said, text => Assert.True(text.Length > 0 && !text.Contains('{'), $"{sky.Now}: '{text}'"));
        }
    }

    [Fact]
    public void S21261_on_the_day_of_the_full_moon_the_share_stands_alone()
        => Assert.Equal(["100%"], Say(At(12, 24, 10)).Words.Facts(1)[0].Single(f => f.Name == "Lit now").Values);

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21261_a_share_a_time_and_the_days_to_a_phase_are_the_apps_own(Locale locale)
    {
        var words = Say(At(12, 23, 10, 42), locale: locale).Words;

        Assert.Contains(LocaleFormat.Relative(locale, RelativeUnit.Day, 30), words.Facts(1)[0][1].Values[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Percent(locale, 99), words.Facts(1)[0][2].Values[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21261_every_small_form_keeps_the_reading_of_the_one_before()
    {
        var words = Say(At(12, 15, 20)).Words;

        Assert.All((string?[])[words.Pair[0], words.Stack.Value, words.TwoLines.Reading, words.Share], said => Assert.Equal(words.Tag, said));
        Assert.All(words.LitLine, line => Assert.StartsWith(words.Tag, line, StringComparison.Ordinal));
        Assert.Equal("First quarter", words.TwoLines.Over[0]);
    }
}
