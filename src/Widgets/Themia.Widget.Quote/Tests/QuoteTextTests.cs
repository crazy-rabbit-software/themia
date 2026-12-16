using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Quote.Tests;

/// <summary>
/// The quote mapped to the text base ([S-11306]): its face (lines, author, mark, set for its list) and its card, its
/// punctuation.
/// </summary>
public class QuoteTextTests
{
    private const string Tree = "The best time to plant a tree was 20 years ago. The second best is now.";

    private static QuoteConfig Of(params (string Text, string Author)[] quotes)
        => new() { Quotes = [.. quotes.Select(q => new QuoteItem { Text = q.Text, Author = q.Author })] };

    // -----------------------------------------------------------------------------------------
    // [S-11306] the face on the text base
    // -----------------------------------------------------------------------------------------

    [Fact]
    public void S11306_S2449_retired_the_quote_is_the_text_base_on_title_with_no_size_and_no_lead()
    {
        Assert.Equal(FamilyType.Title, TextRules.Step);
        Assert.Null(typeof(QuoteConfig).GetProperty("Size"));
        Assert.Equal(3, new QuoteConfig().Lines);
        Assert.False(QuoteText.Kind.Lead);
        Assert.Null(QuoteText.Kind.Opens);
    }

    [Fact]
    public void S11306_its_author_is_the_line_under_while_its_part_shows()
    {
        var shown = Of((Tree, "Chinese Proverb"));
        var hidden = Of((Tree, "Chinese Proverb"));
        hidden.HiddenParts = [QuotePart.Author];

        Assert.True(QuoteText.Face(shown, Locale.En).Under);
        Assert.False(QuoteText.Face(hidden, Locale.En).Under);
        Assert.Equal(16, TextRules.Sizing(QuoteText.Face(shown, Locale.En)).Natural.Height - TextRules.Sizing(QuoteText.Face(hidden, Locale.En)).Natural.Height);
        Assert.Equal("— Chinese Proverb", QuoteText.Shown(new QuoteLine(Tree, "Chinese Proverb"), QuoteStyle.Plain, Locale.En).Under);
    }

    [Fact]
    public void S6405_S11306_the_marks_style_puts_the_base_mark_over_the_quote()
    {
        var plain = Of((Tree, "Chinese Proverb"));
        var marks = Of((Tree, "Chinese Proverb"));
        marks.Style = QuoteStyle.Marks;

        Assert.Null(QuoteText.Face(plain, Locale.En).Mark);
        Assert.Equal(Glyphs.Quote, QuoteText.Face(marks, Locale.En).Mark);
        Assert.Equal(
            TextRules.MarkSize + TextRules.MarkGap,
            TextRules.Sizing(QuoteText.Face(marks, Locale.En)).Natural.Height - TextRules.Sizing(QuoteText.Face(Of((Tree, "Chinese Proverb")), Locale.En) with { Mark = null }).Natural.Height,
            6);
    }

    [Fact]
    public void S11306_WR15_the_card_is_set_for_its_whole_list_so_it_never_changes_from_quote_to_quote()
    {
        var list = Of(("Less is more.", "Mies"), (Tree, "Chinese Proverb"));
        var tree = Of((Tree, "Chinese Proverb"));

        Assert.Equal(QuoteText.Face(tree, Locale.En), QuoteText.Face(list, Locale.En));
        Assert.Equal(3, QuoteText.Face(list, Locale.En).Lines);
    }

    [Fact]
    public void S11306_its_lines_are_the_most_a_quote_takes_a_list_of_short_ones_is_one_line_tall()
    {
        var shorts = Of(("Less is more.", "Mies"), ("Done.", string.Empty));
        shorts.Lines = 6;

        Assert.Equal(1, QuoteText.Face(shorts, Locale.En).Lines);
        Assert.Equal(12 + 28 + 16 + 12, QuoteText.Sizing(shorts).Natural.Height);
    }

    [Fact]
    public void S11306_a_quote_longer_than_its_lines_at_the_widest_card_is_cut_at_its_lines()
    {
        var config = Of((string.Join(' ', Enumerable.Repeat("everything", 80)), "Anyone"));
        config.Lines = 2;
        var face = QuoteText.Face(config, Locale.En);

        Assert.Equal(2, face.Lines);
        Assert.Equal(TextRules.MaxWidth - 24, face.Set);
    }

    [Fact]
    public void S11306_WR14_its_card_scales_as_one_from_its_least_with_the_author_at_the_floor()
    {
        var sizing = QuoteText.Sizing(new QuoteConfig());

        Assert.Equal(StretchRoom.Face, sizing.Room);
        Assert.True(sizing.Min.Width < sizing.Natural.Width);
        Assert.True(sizing.Min.Height < sizing.Natural.Height);

        // The bundled list's natural: the widest of the sixteen on its three lines (the tree proverb), its author under.
        Assert.Equal(12 + (3 * 28) + 16 + 12, sizing.Natural.Height);
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S11306_WR44_an_empty_list_holds_its_set_up_message_whole()
    {
        var empty = new QuoteConfig { Quotes = [] };
        var sizing = QuoteText.Sizing(empty);

        Assert.True(Themia.Sdk.Bases.Message.MessageLayout.Holds(sizing.Min.Width, sizing.Min.Height, Themia.Sdk.Bases.Message.MessageLayout.Widest));

        // The message does not scale: no shape of a face that scales as one, a sound range ([S-19682] holds such a face in its
        // shape, which left this card under the message's least).
        Assert.Null(sizing.Shape);
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S11306_lines_out_of_range_are_repaired_and_copied()
    {
        var config = new QuoteConfig { Lines = 40 };
        Assert.NotEmpty(config.Repair());
        Assert.Equal(6, config.Lines);

        var copy = (QuoteConfig)new QuoteConfig { Lines = 2 }.Clone();
        Assert.Equal(2, copy.Lines);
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

    [Fact]
    public void An_attribution_is_em_dashed()
        => Assert.Equal("— Mark Twain", QuoteText.Attribution("  Mark Twain "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void An_anonymous_quote_gets_no_dash_with_nothing_after_it(string? author)
        => Assert.Equal(string.Empty, QuoteText.Attribution(author));
}
