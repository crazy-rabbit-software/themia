using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-21837] The cards' own sentences say a time and a length as every other widget does.</summary>
public sealed class CardWordsTests
{
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21837_a_time_and_a_length_are_the_apps_one_wording(Locale locale)
    {
        var length = new TimeSpan(2, 45, 0);
        var start = new DateTimeOffset(2026, 12, 23, 14, 30, 0, TimeSpan.Zero);
        var (said, clock) = (Formatting.Duration(locale, length), LocaleFormat.Time(locale, start.DateTime));
        Assert.Contains(said, CardWords.Booked(locale, length), StringComparison.Ordinal);
        Assert.Contains(said, CardWords.BookedToday(locale, length), StringComparison.Ordinal);
        Assert.Contains(clock, CardWords.NextAt(locale, start, TimeZoneInfo.Utc), StringComparison.Ordinal);
        Assert.Contains(clock, CardWords.NextAt(locale, start, TimeZoneInfo.Utc, brief: true), StringComparison.Ordinal);
    }

    [Fact]
    public void S21837_the_least_room_says_the_hours_alone()
    {
        Assert.Equal(["3h", "12h", "45m"], new[] { new TimeSpan(2, 45, 0), new(12, 15, 0), new(0, 45, 0) }.Select(t => CardWords.Hours(Locale.En, t)));
        Assert.True(CardWords.LongDay > TimeSpan.FromHours(8));
    }

    [Theory]
    [InlineData("Budget check-in with Northwind")]
    [InlineData("Weekend in the mountains")]
    [InlineData("Mia Chen turns 32")]
    public void S21837_a_name_is_cut_as_an_events_row_cuts_it_and_more_room_never_says_fewer_letters(string name)
    {
        static double Wide(string text, TypeStep step) => text.Length;
        var before = 0;
        for (var room = 3; room < name.Length; room++)
        {
            var said = EventRowLayout.Cut(name, FamilyType.Body, room, Wide);
            Assert.True(said.Length <= room && said[^1] == '\u2026' && said[^2] is not (' ' or '-'), $"{room}: {said}");
            Assert.True(said.Length >= before, $"{room}: {said}");
            before = said.Length;
        }

        Assert.Equal(name, EventRowLayout.Cut(name, FamilyType.Body, name.Length + 1, Wide));
        Assert.Equal("Budget check\u2026", EventRowLayout.Cut("Budget check-in", FamilyType.Body, 14, Wide));
    }

    [Fact]
    public void S21837_a_range_that_does_not_break_takes_a_line_of_its_own()
    {
        static double Wide(string text) => text.Length;
        Assert.Equal(1, CardWords.Lines("Weekend", 3, Wide));
        Assert.Equal(2, CardWords.Lines("Weekend in the mountains", 14, Wide));
        Assert.Equal(2, CardWords.Lines("Weekend in the mountains, 26", 14, Wide));
        Assert.Equal(3, CardWords.Lines("Weekend in the mountains, 26\u00A0\u2013\u00A027", 14, Wide));
    }
}
