using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Quote.Tests;

/// <summary>[S-21290] What the quote's card says: the quote in its language's marks, and who said it.</summary>
public class QuoteTextTests
{
    [Fact]
    public void S21290_it_says_the_quote_in_the_languages_marks_and_who_said_it()
    {
        var config = new QuoteConfig { Quotes = [new() { Text = "One", Author = "Ann Ahn" }, new() { Text = "Two" }] };

        Assert.Equal(new QuoteWords("“One”", "“", "Ann Ahn"), QuoteText.Said(config, 0, Locale.En));
        Assert.Equal(new QuoteWords("„Two“", "„", string.Empty), QuoteText.Said(config, 1, Locale.De));
        Assert.Equal(string.Empty, QuoteText.Said(config, 2, Locale.En).Quote);
    }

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
