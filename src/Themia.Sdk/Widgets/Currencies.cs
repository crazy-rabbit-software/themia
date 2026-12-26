using Themia.Core.Localization;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24511] The currencies a widget can show, found by what one types for them: the code, the name, the sign or a country, in the
/// user's language and in English. All in hand: no request.
/// </summary>
public static class Currencies
{
    /// <summary>How well what is typed names a currency, best first.</summary>
    private enum Match
    {
        Code,
        CodeStart,
        Name,
        Country,
        Part,
    }

    /// <summary>One currency: its texts and what else it goes by (its sign, a short name).</summary>
    private sealed record Entry(string Code, Str Name, Str Where, string[] Signs);

    /// <summary>Every published currency, the most traded first: the order of what is found alike, and of the quick picks.</summary>
    private static readonly Entry[] Known =
    [
        new("USD", Str.Currency_Name_Usd, Str.Currency_Where_Usd, ["$", "US$", "USA"]),
        new("EUR", Str.Currency_Name_Eur, Str.Currency_Where_Eur, ["€"]),
        new("CHF", Str.Currency_Name_Chf, Str.Currency_Where_Chf, ["Fr", "SFr", "Fr."]),
        new("GBP", Str.Currency_Name_Gbp, Str.Currency_Where_Gbp, ["£", "Sterling"]),
        new("JPY", Str.Currency_Name_Jpy, Str.Currency_Where_Jpy, ["¥", "円"]),
        new("CNY", Str.Currency_Name_Cny, Str.Currency_Where_Cny, ["¥", "元", "RMB", "Renminbi"]),
        new("CAD", Str.Currency_Name_Cad, Str.Currency_Where_Cad, ["$", "C$", "CA$"]),
        new("AUD", Str.Currency_Name_Aud, Str.Currency_Where_Aud, ["$", "A$", "AU$"]),
        new("SEK", Str.Currency_Name_Sek, Str.Currency_Where_Sek, ["kr"]),
        new("NOK", Str.Currency_Name_Nok, Str.Currency_Where_Nok, ["kr"]),
        new("INR", Str.Currency_Name_Inr, Str.Currency_Where_Inr, ["₹"]),
        new("SGD", Str.Currency_Name_Sgd, Str.Currency_Where_Sgd, ["$", "S$"]),
        new("HKD", Str.Currency_Name_Hkd, Str.Currency_Where_Hkd, ["$", "HK$"]),
        new("KRW", Str.Currency_Name_Krw, Str.Currency_Where_Krw, ["₩"]),
        new("NZD", Str.Currency_Name_Nzd, Str.Currency_Where_Nzd, ["$", "NZ$"]),
        new("MXN", Str.Currency_Name_Mxn, Str.Currency_Where_Mxn, ["$", "MX$"]),
        new("TRY", Str.Currency_Name_Try, Str.Currency_Where_Try, ["₺", "TL"]),
        new("PLN", Str.Currency_Name_Pln, Str.Currency_Where_Pln, ["zł"]),
        new("DKK", Str.Currency_Name_Dkk, Str.Currency_Where_Dkk, ["kr"]),
        new("ZAR", Str.Currency_Name_Zar, Str.Currency_Where_Zar, ["R"]),
        new("BRL", Str.Currency_Name_Brl, Str.Currency_Where_Brl, ["R$"]),
        new("CZK", Str.Currency_Name_Czk, Str.Currency_Where_Czk, ["Kč"]),
        new("HUF", Str.Currency_Name_Huf, Str.Currency_Where_Huf, ["Ft"]),
        new("THB", Str.Currency_Name_Thb, Str.Currency_Where_Thb, ["฿"]),
        new("ILS", Str.Currency_Name_Ils, Str.Currency_Where_Ils, ["₪", "NIS"]),
        new("IDR", Str.Currency_Name_Idr, Str.Currency_Where_Idr, ["Rp"]),
        new("MYR", Str.Currency_Name_Myr, Str.Currency_Where_Myr, ["RM"]),
        new("PHP", Str.Currency_Name_Php, Str.Currency_Where_Php, ["₱"]),
        new("RON", Str.Currency_Name_Ron, Str.Currency_Where_Ron, ["lei"]),
        new("ISK", Str.Currency_Name_Isk, Str.Currency_Where_Isk, ["kr"]),
    ];

    /// <summary>The published codes, the most traded first.</summary>
    public static IReadOnlyList<string> All { get; } = [.. Known.Select(k => k.Code)];

    /// <summary>"Swiss Franc"; the code itself for one that is not published.</summary>
    public static string Name(string code) => Name(Strings.Current, code);

    public static string Name(Locale locale, string code)
        => Known.FirstOrDefault(k => k.Code == code) is { } known ? Strings.Get(locale, known.Name) : code;

    /// <summary>The currencies <paramref name="typed"/> names, best first; every one for nothing typed.</summary>
    public static IReadOnlyList<string> Find(string? typed) => Find(Strings.Current, typed);

    public static IReadOnlyList<string> Find(Locale locale, string? typed)
    {
        var query = SearchText.Normalize(typed);
        return query.Length == 0
            ? All
            : [.. Known.Select(k => (k.Code, Match: Of(locale, k, query))).Where(k => k.Match is not null).OrderBy(k => k.Match).Select(k => k.Code)];
    }

    /// <summary>
    /// [S-24513] The pairs <paramref name="typed"/> names ("eur/chf", "eurchf", "euro franken", "eur/" with its second still to come): the
    /// first's best currency against what the second finds, then the best pair the other way round. Empty where it names no two.
    /// </summary>
    public static IReadOnlyList<(string Base, string Quote)> Pairs(string? typed) => Pairs(Strings.Current, typed);

    public static IReadOnlyList<(string Base, string Quote)> Pairs(Locale locale, string? typed)
    {
        foreach (var (first, second) in Halves(typed))
        {
            if (Find(locale, first) is not [var basis, ..])
            {
                continue;
            }

            List<(string Base, string Quote)> pairs = [.. Find(locale, second).Where(quote => quote != basis).Select(quote => (basis, quote))];
            if (pairs.Count > 0)
            {
                pairs.Insert(1, (pairs[0].Quote, basis));
                return pairs;
            }
        }

        return [];
    }

    /// <summary>[S-24513] The one pair <paramref name="typed"/> says by its codes or signs ("eur/chf", "EURCHF", "€ $"); null for anything else.</summary>
    public static (string Base, string Quote)? Exact(string? typed)
    {
        static string? Said(string half) => SearchText.Normalize(half) is { Length: > 0 } query ? Known.FirstOrDefault(k => Of(Locale.En, k, query) == Match.Code)?.Code : null;

        foreach (var (first, second) in Halves(typed))
        {
            if (Said(first) is { } basis && Said(second) is { } quote && basis != quote)
            {
                return (basis, quote);
            }
        }

        return null;
    }

    /// <summary>[S-24521] The currencies picked with one click: <paramref name="own"/> first, then the most traded.</summary>
    public static IReadOnlyList<string> Quick(string own) => [.. All.OrderBy(code => code != own).Take(QuickTiles.Most)];

    /// <summary>The pairs most people look for, as the markets write them.</summary>
    private static readonly (string Base, string Quote)[] Common =
    [
        ("EUR", "USD"), ("USD", "CHF"), ("EUR", "CHF"), ("GBP", "USD"), ("USD", "JPY"), ("EUR", "GBP"),
        ("EUR", "JPY"), ("GBP", "CHF"), ("USD", "CAD"), ("AUD", "USD"), ("USD", "CNY"), ("USD", "INR"),
    ];

    /// <summary>[S-24521] The pairs picked with one click: those with <paramref name="own"/> first, its rates against the euro, the dollar and the pound among them.</summary>
    public static IReadOnlyList<(string Base, string Quote)> QuickPairs(string own)
    {
        List<(string Base, string Quote)> pairs = [.. Common.Where(p => p.Base == own || p.Quote == own)];
        if (All.Contains(own))
        {
            foreach (var against in (string[])["EUR", "USD", "GBP"])
            {
                if (against != own && !pairs.Contains((against, own)) && !pairs.Contains((own, against)))
                {
                    pairs.Add((against, own));
                }
            }
        }

        return [.. pairs.Concat(Common.Except(pairs)).Take(QuickTiles.Most)];
    }

    /// <summary>What is typed as two: cut at a sign between them, else a code's three letters each, else at each space.</summary>
    private static IEnumerable<(string First, string Second)> Halves(string? typed)
    {
        var text = (typed ?? string.Empty).Trim();

        // The quote services' own spelling of a pair: "EURUSD=X".
        text = text.EndsWith("=X", StringComparison.OrdinalIgnoreCase) ? text[..^2] : text;
        var cut = text.IndexOfAny(['/', '-', '→', '>', ':', ',', '+']);
        if (cut > 0)
        {
            yield return (text[..cut], text[(cut + 1)..].Trim('>', ' '));
            yield break;
        }

        if (text.Length == 6 && ExchangeRules.Normalise(text[..3]) is { } basis && ExchangeRules.Normalise(text[3..]) is { } quote)
        {
            yield return (basis, quote);
        }

        for (var at = text.IndexOf(' '); at > 0; at = text.IndexOf(' ', at + 1))
        {
            yield return (text[..at], text[(at + 1)..]);
        }
    }

    private static Match? Of(Locale locale, Entry entry, string query)
    {
        var code = entry.Code.ToLowerInvariant();
        if (query == code || entry.Signs.Any(sign => SearchText.Normalize(sign) == query))
        {
            return Match.Code;
        }

        if (code.StartsWith(query, StringComparison.Ordinal))
        {
            return Match.CodeStart;
        }

        var tokens = SearchText.Words(query);
        if (tokens.Count == 0)
        {
            return null;
        }

        string[] names = [Strings.Get(locale, entry.Name), Strings.Get(Locale.En, entry.Name)];
        if (names.Any(name => Starts([.. SearchText.Words(name), code], tokens)))
        {
            return Match.Name;
        }

        if (Starts(SearchText.Words(Strings.Get(locale, entry.Where)), tokens) || Starts(SearchText.Words(Strings.Get(Locale.En, entry.Where)), tokens))
        {
            return Match.Country;
        }

        // A word inside another, and the scripts that write none apart.
        return query.Length > 1 && names.Any(name => SearchText.Normalize(name).Contains(query, StringComparison.Ordinal)) ? Match.Part : null;
    }

    /// <summary>Whether every one of <paramref name="tokens"/> starts one of <paramref name="words"/>.</summary>
    private static bool Starts(IReadOnlyList<string> words, IReadOnlyList<string> tokens)
        => tokens.All(token => words.Any(word => word.StartsWith(token, StringComparison.Ordinal)));
}
