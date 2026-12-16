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
        var author = PartRules.Shows(config, QuotePart.Author);
        var face = new TextFace(LinesOf(config), Lead: false)
        {
            Under = author,
            Mark = config.Style == QuoteStyle.Marks ? Glyphs.Quote : null,
        };

        return TextRules.Set(face, config.EffectiveQuotes.Select(q => (Set(locale, q.Text, config.Style), author ? Attribution(q.Author) : null)));
    }

    /// <summary>
    /// [S-11306] The quote's card: the text base's for its face ([S-14938]: set for its whole list); an empty list's, which
    /// shows the Set up message in place of the face (WR-44), held so that stands whole in it ([S-18674]).
    /// </summary>
    public static WidgetSizing Sizing(QuoteConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var sizing = TextRules.Sizing(Face(config));

        // The message never scales: held at the face's natural height, as wide as it stands whole there. So the card states
        // no shape of a face that scales as one ([S-19682] would hold such a face in its shape, not widen its least).
        return config.EffectiveQuotes.Count == 0
            ? MessageLayout.Holding(sizing with
            {
                Min = new SizeDip(sizing.Min.Width, sizing.Natural.Height),
                Shape = null,
                Room = StretchRoom.Standard,
            })
            : sizing;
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
