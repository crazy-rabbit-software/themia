using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Parts;
using Themia.Widget.Quote;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-11306] [S-6404] The quote mapped to the text base's record (<see cref="TextFace"/>, <see cref="TextShown"/>): no layout
/// of its own. Its face is the text base's with three of its parts: its Lines the most lines a quote takes, its author the
/// line under ([S-14937]) while its part shows, the Marks style's mark over it ([S-14939]), set for the whole list
/// ([S-14938], WR-15: the card does not change size from quote to quote). Here too the punctuation each style sets.
/// </summary>
public static class QuoteText
{
    /// <summary>[S-11306] The quote's kind on the text base: no lead (a quote says what it is), on the Title step, opening nothing.</summary>
    public static TextKind Kind { get; } = new(
        "quote",
        "quote",
        Glyphs.Quote,
        QuoteStr.WidgetsA_Catalog_Quote_Label.Local(),
        QuoteStr.WidgetsA_Catalog_Quote_Description.Local(),
        ["inspiration", "daily quote", "saying", "motivation"],
        () => new QuoteConfig())
    {
        Lines = QuoteConfig.DefaultLines,
        Lead = false,
    };

    /// <summary>The lines the config gives the quote, held to <see cref="QuoteConfig.MinLines"/>..<see cref="QuoteConfig.MostLines"/>.</summary>
    public static int LinesOf(QuoteConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Math.Clamp(config.Lines, QuoteConfig.MinLines, QuoteConfig.MostLines);
    }

    /// <summary>
    /// [S-11306] The quote's face for <paramref name="config"/> in <paramref name="locale"/>: at most its Lines, its author's line
    /// under while the part shows, the mark on the Marks style, set for every quote of its list as the style punctuates it.
    /// </summary>
    public static TextFace Face(QuoteConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Own(config, locale) with { Card = NewCard(config.Style, locale) };
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(QuoteStyle, Locale), (double, double)> Cards = new();

    /// <summary>[S-20766] A new quote's card in <paramref name="style"/>: from there up a quote is never under its own size, whatever the list holds.</summary>
    private static (double Width, double Height) NewCard(QuoteStyle style, Locale locale) => Cards.GetOrAdd((style, locale), static key =>
    {
        var natural = TextRules.Sizing(Own(new QuoteConfig { Style = key.Item1 }, key.Item2)).Natural;
        return (natural.Width, natural.Height);
    });

    private static TextFace Own(QuoteConfig config, Locale locale)
    {
        var author = PartRules.Shows(config, QuotePart.Author);
        var face = new TextFace(LinesOf(config), Lead: false)
        {
            Under = author,
            Mark = config.Style == QuoteStyle.Marks ? Glyphs.Quote : null,
        };

        return TextRules.Set(face, config.EffectiveQuotes.Select(q => (Set(locale, q.Text, config.Style), author ? Attribution(q.Author) : null)));
    }

    /// <summary>
    /// [S-11306] The quote's card: the text base's for its face ([S-14938]: set for its whole list); an empty list's
    /// shows the Set up message in place of the face (WR-44).
    /// </summary>
    public static WidgetSizing Sizing(QuoteConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return TextRules.Sizing(Face(config));
    }

    /// <summary>[S-11306] <see cref="Face(QuoteConfig, Locale)"/> in the language shown.</summary>
    public static TextFace Face(QuoteConfig config) => Face(config, Strings.Current);

    /// <summary>[S-11306] What the face shows of <paramref name="quote"/>: the quote as the style sets it, its attribution the line under.</summary>
    public static TextShown Shown(QuoteLine quote, QuoteStyle style, Locale locale)
        => new(Set(locale, quote.Text, style)) { Under = Attribution(quote.Author) };

    /// <summary>
    /// The quote with the typographic quotation marks around it.
    /// <para>
    /// Added here rather than stored, so that the user's list holds the words and only the words:
    /// a quote that carried its own marks would end up inside a second pair.
    /// </para>
    /// </summary>
    public static string Quoted(string? text) => Quoted(Strings.Current, text);

    /// <summary>
    /// <see cref="Quoted(string?)"/> with the quotation marks of <paramref name="locale"/>:
    /// “…” in English, „…“ in German, « … » in French, 「…」 in Japanese.
    /// </summary>
    public static string Quoted(Locale locale, string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? string.Empty : QuoteStr.WidgetsC_Quote_Quoted.Format(locale, ("text", trimmed));
    }

    /// <summary>
    /// [S-6404] The quote as the style sets it: in the language's own marks for Plain, bare under
    /// the large mark for Marks (a mark at each end as well would say it twice).
    /// </summary>
    public static string Set(Locale locale, string? text, QuoteStyle style)
        => style == QuoteStyle.Marks ? text?.Trim() ?? string.Empty : Quoted(locale, text);

    /// <summary>
    /// The attribution line, em-dashed the way a pull quote is set. An anonymous quote gets no line
    /// at all rather than a dash with nothing after it.
    /// </summary>
    public static string Attribution(string? author)
    {
        var trimmed = author?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? string.Empty : $"— {trimmed}";
    }
}
