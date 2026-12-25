using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Widget.Quote;

namespace Themia.Core.Widgets;

/// <summary>[S-21290] What a quote's card says: the quote in the marks of the language, the mark it opens with and who said it; empty with none to say.</summary>
public sealed record QuoteWords(string Quote, string Mark, string Author);

/// <summary>[S-21290] The quote in words. Pure: which one is handed in.</summary>
public static class QuoteText
{
    /// <summary>A mark no quote holds: where it stands in the language's pattern the quote begins.</summary>
    private const string Here = "\u0001";

    /// <summary>What the card says with <paramref name="index"/> up.</summary>
    public static QuoteWords Said(QuoteConfig config, int index, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var quotes = config.EffectiveQuotes;
        return index < 0 || index >= quotes.Count
            ? new QuoteWords(string.Empty, string.Empty, string.Empty)
            : new QuoteWords(Quoted(locale, quotes[index].Text), Mark(locale), quotes[index].Author);
    }

    /// <summary>
    /// The quote in the quotation marks of <paramref name="locale"/>: “…” in English, „…“ in German, « … » in French, 「…」 in
    /// Japanese. Added here rather than stored, so the person's list holds the words and only the words.
    /// </summary>
    public static string Quoted(Locale locale, string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return trimmed.Length == 0 ? string.Empty : QuoteStr.WidgetsC_Quote_Quoted.Format(locale, ("text", trimmed));
    }

    /// <summary>[S-21290] The mark a quote opens with in <paramref name="locale"/>: what a card with no room for words shows.</summary>
    public static string Mark(Locale locale) => QuoteStr.WidgetsC_Quote_Quoted.Format(locale, ("text", Here)).Split(Here)[0].Trim();
}
