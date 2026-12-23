using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Quote.Tests;

/// <summary>[S-21290]..[S-21294] What the quote's card says: the quote in its language's marks, who said it, and which quote comes when.</summary>
public class QuoteTextTests
{
    private static readonly DateTimeOffset Wednesday = new(2026, 5, 6, 10, 42, 0, TimeSpan.Zero);

    private static QuoteConfig Four(QuoteCadence cadence = QuoteCadence.Daily) => new()
    {
        Cadence = cadence,
        Quotes = [.. new[] { ("One", "Ann Ahn"), ("Two", "Leonardo da Vinci"), ("Three", ""), ("Four", "Plato"), ("Five", "Eve Ek") }.Select(q => new QuoteItem { Text = q.Item1, Author = q.Item2 })],
    };

    /// <summary>A full hour as the app writes it, in this PC's 12 or 24 hours.</summary>
    private static string Clock(int hour) => LocaleFormat.Time(Locale.En, new TimeOnly(hour, 0));

    private static QuoteWords Said(QuoteConfig config) => QuoteText.Said(config, 0, 0, Wednesday, Locale.En);

    [Fact]
    public void S21290_it_says_the_quote_in_the_languages_marks_and_who_said_it_without_a_dash()
    {
        var said = Said(Four());

        Assert.Equal(("“One”", "“", "Ann Ahn", "Ahn"), (said.Quote, said.Mark, said.Author, said.Surname));
        Assert.Null(said.Foot);
    }

    [Fact]
    public void S21294_the_quotes_to_come_are_the_rotations_each_with_its_day_and_its_author()
    {
        var next = Said(Four()).Next;

        Assert.Equal(["Two", "Three", "Four"], next.Select(n => n.Text));
        Assert.Equal(["Tomorrow, Leonardo da Vinci", "Friday", "Saturday, Plato"], next.Select(n => n.Line));
        Assert.Equal("Tomorrow, da Vinci", next[0].Short);
    }

    [Fact]
    public void S21294_an_hourly_one_names_its_hours_and_one_on_click_only_the_next()
    {
        Assert.Equal([$"At {Clock(11)}, Leonardo da Vinci", $"At {Clock(12)}", $"At {Clock(13)}, Plato"], Said(Four(QuoteCadence.Hourly)).Next.Select(n => n.Line));
        Assert.Equal(["Next, Leonardo da Vinci", "", "Plato"], Said(Four(QuoteCadence.Manual)).Next.Select(n => n.Line));
    }

    [Fact]
    public void S21294_with_what_comes_next_off_it_says_when_it_turns_and_nothing_on_click_only()
    {
        QuoteWords Off(QuoteCadence cadence)
        {
            var config = Four(cadence);
            config.HiddenParts = [QuotePart.Next];
            return Said(config);
        }

        Assert.Equal(("Next one at midnight", 0), (Off(QuoteCadence.Daily).Foot, Off(QuoteCadence.Daily).Next.Count));
        Assert.Equal($"Next one at {Clock(11)}", Off(QuoteCadence.Hourly).Foot);
        Assert.Null(Off(QuoteCadence.Manual).Foot);
    }

    [Fact]
    public void S21294_a_single_quote_has_nothing_to_come_and_two_never_say_the_one_up_again()
    {
        var one = new QuoteConfig { Quotes = [new() { Text = "Only" }] };
        Assert.Empty(Said(one).Next);
        Assert.Null(Said(one).Foot);

        var two = new QuoteConfig { Quotes = [new() { Text = "First" }, new() { Text = "Second" }] };
        Assert.Equal(["Second"], Said(two).Next.Select(n => n.Text));
    }

    [Fact]
    public void S11306_a_hidden_author_is_said_nowhere()
    {
        var config = Four();
        config.HiddenParts = [QuotePart.Author];
        var said = Said(config);

        Assert.Equal(string.Empty, said.Author);
        Assert.Equal(["Tomorrow", "Friday", "Saturday"], said.Next.Select(n => n.Line));
    }

    [Theory]
    [InlineData("Leonardo da Vinci", "da Vinci")]
    [InlineData("Antoine de Saint-Exupéry", "de Saint-Exupéry")]
    [InlineData("Steve Jobs", "Jobs")]
    [InlineData("Plato", "Plato")]
    [InlineData("", "")]
    public void S21292_a_surname_keeps_the_small_words_before_it(string author, string surname)
        => Assert.Equal(surname, QuoteText.Surname(author));

    // -----------------------------------------------------------------------------------------
    // Punctuation
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void A_quote_is_set_in_typographic_quotation_marks()
        => Assert.Equal("“Done is better than perfect.”", QuoteText.Quoted(Locale.En, "Done is better than perfect."));

    [Theory]
    [InlineData(Locale.De, "„Kurz.“")]
    [InlineData(Locale.Fr, "« Kurz. »")]
    [InlineData(Locale.Ja, "「Kurz.」")]
    public void The_marks_are_the_languages_own(Locale locale, string expected)
        => Assert.Equal(expected, QuoteText.Quoted(locale, " Kurz. "));

    [Fact]
    public void The_marks_are_added_round_the_words_and_not_round_the_padding()
        => Assert.Equal("“Brevity.”", QuoteText.Quoted(Locale.En, "   Brevity.   "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Nothing_is_not_quoted_as_an_empty_pair_of_marks(string? text)
        => Assert.Equal(string.Empty, QuoteText.Quoted(Locale.De, text));
}
