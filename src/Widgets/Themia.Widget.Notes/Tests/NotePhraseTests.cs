using Themia.Core.Localization;
using Themia.Core.Notes;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-21723] What the title bar says beside the note's name.</summary>
public sealed class NotePhraseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.FromHours(1));

    [Theory]
    [InlineData(300, 3, false, "3 left")]
    [InlineData(300, 0, false, "")]
    [InlineData(400, 3, false, "3 left · Edited yesterday")]
    [InlineData(400, 0, false, "Edited yesterday")]
    [InlineData(300, 3, true, "Not saved, trying again")]
    [InlineData(270, 3, true, "")]
    public void S21723_the_bar_says_what_is_left_and_wide_when_it_was_written(double width, int open, bool unsaved, string words)
        => Assert.Equal(words, NotePhrase.Bar(width, open, Now.AddDays(-1), Now, unsaved, _ => true));

    [Fact]
    public void S1362_the_words_of_a_note_not_saved_stand_whole_or_give_their_place_to_the_glyph()
        => Assert.Equal(string.Empty, NotePhrase.Bar(400, 3, Now, Now, unsaved: true, _ => false));

    [Fact]
    public void S21723_beside_a_long_name_how_long_ago_goes_before_what_is_left()
        => Assert.Equal("3 left", NotePhrase.Bar(400, 3, Now.AddDays(-1), Now, unsaved: false, words => words.Length < 10));

    [Theory]
    [InlineData(24)]
    [InlineData(26)]
    [InlineData(28)]
    [InlineData(60)]
    public void S21723_how_long_ago_never_comes_or_goes_as_the_hours_pass(int room)
    {
        int[] minutes = [1, 59, 60, 600, 1439, 1440, 2880, 28 * 1440];
        var said = minutes.Select(m => NotePhrase.Bar(400, 3, Now.AddMinutes(-m), Now, unsaved: false, words => words.Length <= room)).ToList();
        Assert.Single(said.Select(s => s.Contains(NotePhrase.Between, StringComparison.Ordinal)).Distinct());
    }

    [Fact]
    public void S21723_a_note_with_no_known_time_says_none()
    {
        Assert.Null(NotePhrase.Written(0));
        Assert.Null(NotePhrase.Written(long.MaxValue));
        Assert.Equal("1 left", NotePhrase.Bar(600, 1, null, Now, unsaved: false, _ => true));
    }

    [Theory]
    [InlineData(-18)]
    [InlineData(5)]
    [InlineData(-120)]
    [InlineData(-1440)]
    [InlineData(-40 * 1440)]
    public void S21723_when_is_said_as_everywhere(int minutes)
    {
        var at = Now.AddMinutes(minutes);
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.Equal(KitText.Compact(locale, at, Now), NotePhrase.When(locale, at, Now));
        }

    }

    [Theory]
    [InlineData(-18, RelativeUnit.Minute, -18)]
    [InlineData(-125, RelativeUnit.Hour, -2)]
    // Written at 22:42 two days before: 36 hours, two days on the calendar.
    [InlineData(-36 * 60, RelativeUnit.Day, -2)]
    [InlineData(-3 * 1440, RelativeUnit.Day, -3)]
    [InlineData(-15 * 1440, RelativeUnit.Week, -2)]
    public void S21723_the_bar_says_it_in_the_formatters_words(int minutes, RelativeUnit unit, long count)
        => Assert.Equal("Edited " + LocaleFormat.Relative(Locale.En, unit, count), NotePhrase.Edited(Now.AddMinutes(minutes), Now));

    [Fact]
    public void S21723_yesterday_is_the_calendars_but_the_last_hours_minutes_are_minutes()
    {
        Assert.Equal("Edited yesterday", NotePhrase.Edited(Now.AddHours(-12), Now));
        var midnight = new DateTimeOffset(2026, 12, 23, 0, 10, 0, TimeSpan.FromHours(1));
        Assert.Equal("Edited 20 minutes ago", NotePhrase.Edited(midnight.AddMinutes(-20), midnight));
        Assert.Equal("Edited now", NotePhrase.Edited(Now.AddMinutes(5), Now));
    }
}
