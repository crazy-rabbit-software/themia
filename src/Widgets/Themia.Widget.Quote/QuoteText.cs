using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Parts;
using Themia.Widget.Quote;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21290] [S-21294] The quote and the ones to come, in words: the quote in the marks of the language, who said it, and which
/// quote comes when. Pure: the clock and the turn are handed in.
/// </summary>
public static class QuoteText
{
    /// <summary>A mark no quote holds: where it stands in the language's pattern the quote begins.</summary>
    private const string Here = "\u0001";

    /// <summary>
    /// What the card says at <paramref name="now"/> with <paramref name="index"/> up in turn <paramref name="period"/>: that
    /// quote, and the ones the rotation shows after it, or, with those off, when it turns.
    /// </summary>
    public static QuoteWords Said(QuoteConfig config, int index, long period, DateTimeOffset now, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var quotes = config.EffectiveQuotes;
        if (index < 0 || index >= quotes.Count)
        {
            return new QuoteWords(string.Empty, string.Empty, string.Empty, string.Empty);
        }

        var named = PartRules.Shows(config, QuotePart.Author);
        var author = named ? quotes[index].Author : string.Empty;
        var words = new QuoteWords(Quoted(locale, quotes[index].Text), Mark(locale), author, Surname(author));
        if (quotes.Count < 2)
        {
            return words;
        }

        if (!PartRules.Shows(config, QuotePart.Next))
        {
            return words with { Foot = Turns(config.Cadence, now, locale) };
        }

        var next = new List<QuoteNext>();
        for (var ahead = 1; ahead <= Math.Min(QuoteArrangement.Most, quotes.Count - 1); ahead++)
        {
            var quote = quotes[QuoteRotation.Select(quotes.Count, period + ahead, config.Seed, config.Shuffle)];
            var who = named ? quote.Author : string.Empty;
            var when = When(config.Cadence, now, ahead, locale);
            next.Add(new QuoteNext(quote.Text, Line(locale, when, who), Line(locale, when, Surname(who)), when));
        }

        return words with { Next = next };
    }

    private static string Line(Locale locale, string when, string author)
        => author.Length == 0 ? when : when.Length == 0 ? author : QuoteStr.Quote_Day.Format(locale, ("when", when), ("author", author));

    /// <summary>[S-21294] When the quote <paramref name="ahead"/> turns from now is up: a day, an hour, or, turning on a click alone, the next.</summary>
    private static string When(QuoteCadence cadence, DateTimeOffset now, int ahead, Locale locale) => cadence switch
    {
        QuoteCadence.Daily when ahead == 1 => Strings.Get(locale, Str.Common_Tomorrow),
        QuoteCadence.Daily => LocaleFormat.WeekdayName(locale, now.DateTime.AddDays(ahead).DayOfWeek),
        QuoteCadence.Hourly => QuoteStr.Quote_At.Format(locale, ("time", Hour(now, ahead, locale))),
        _ => ahead == 1 ? QuoteStr.Quote_Click.Text(locale) : string.Empty,
    };

    /// <summary>[S-21294] When it turns by itself; null where it does not.</summary>
    private static string? Turns(QuoteCadence cadence, DateTimeOffset now, Locale locale) => cadence switch
    {
        QuoteCadence.Daily => QuoteStr.Quote_Midnight.Text(locale),
        QuoteCadence.Hourly => QuoteStr.Quote_Hour.Format(locale, ("time", Hour(now, 1, locale))),
        _ => null,
    };

    private static string Hour(DateTimeOffset now, int ahead, Locale locale)
        => LocaleFormat.Time(locale, new TimeOnly(now.DateTime.AddHours(ahead).Hour, 0));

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

    /// <summary>[S-21292] Who said it by the last name, with the small words that belong to it ("da Vinci", "Saint-Exupéry"); one word is itself.</summary>
    public static string Surname(string author)
    {
        ArgumentNullException.ThrowIfNull(author);
        var words = author.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var from = words.Length - 1;
        while (from > 1 && char.IsLower(words[from - 1][0]))
        {
            from--;
        }

        return words.Length < 2 ? author : string.Join(' ', words[from..]);
    }
}
