using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-5143] One pair of the ECB's reference rates, what one unit of the base currency buys of the quote: the contract a
/// config holds it by (the Stocks widget showing a rate, [S-17700]), its shared setting's (<c>SharedSettings.ExchangePair</c>)
/// and its lines' (<c>ExchangePairLines</c>). What it means in force is <see cref="ExchangePairs"/>'.
/// </summary>
public interface IExchangePair
{
    /// <summary>[S-5143] The base currency, an ISO 4217 code the ECB publishes; empty follows the Windows region.</summary>
    string BaseCurrency { get; set; }

    /// <summary>[S-5143] The currency priced in the base; empty is the euro, or the dollar for a euro base.</summary>
    string QuoteCurrency { get; set; }
}

/// <summary>[S-5143] [S-5144] A pair's rules: the base and the quote in force, and the repair of a stored one.</summary>
public static class ExchangePairs
{
    /// <summary>The base in force: the stored one, or the Windows region's currency ([S-5143]).</summary>
    public static string EffectiveBase(IExchangePair pair)
    {
        ArgumentNullException.ThrowIfNull(pair);
        return pair.BaseCurrency.Length > 0 ? pair.BaseCurrency : RegionCurrency.Current;
    }

    /// <summary>
    /// [S-5143] The quote in force: the stored one, unless it is empty or the base itself (one CHF is
    /// one CHF), then <see cref="ExchangeRules.DefaultQuote"/> for the base.
    /// </summary>
    public static string EffectiveQuote(IExchangePair pair)
    {
        var basis = EffectiveBase(pair);
        return pair.QuoteCurrency.Length > 0 && !string.Equals(pair.QuoteCurrency, basis, StringComparison.Ordinal)
            ? pair.QuoteCurrency
            : ExchangeRules.DefaultQuote(basis);
    }

    /// <summary>
    /// [S-24514] The base picked (empty: the region's). The currency the pair already prices becomes the base by changing places with it: a pick
    /// is always what the pair then says, never one currency against itself.
    /// </summary>
    public static void SetBase(IExchangePair pair, string code)
    {
        var (basis, quote) = (EffectiveBase(pair), EffectiveQuote(pair));
        var chosen = pair.QuoteCurrency.Length > 0;
        pair.BaseCurrency = code;
        if (chosen && EffectiveBase(pair) == quote)
        {
            pair.QuoteCurrency = basis;
        }
    }

    /// <summary>[S-24514] The currency priced picked (empty: the default); the base itself changes places with it.</summary>
    public static void SetQuote(IExchangePair pair, string code)
    {
        var (basis, quote) = (EffectiveBase(pair), EffectiveQuote(pair));
        pair.QuoteCurrency = code;
        if (code == basis)
        {
            pair.BaseCurrency = quote;
        }
    }

    /// <summary>[S-5144] A base or quote the ECB does not publish follows the default, loudly.</summary>
    public static IReadOnlyList<string> Repair(IExchangePair pair)
    {
        ArgumentNullException.ThrowIfNull(pair);
        var repairs = new List<string>();
        pair.BaseCurrency = Code(pair.BaseCurrency, "base", "following the region", repairs);
        pair.QuoteCurrency = Code(pair.QuoteCurrency, "quote", "the default", repairs);
        return repairs;
    }

    private static string Code(string? code, string what, string instead, List<string> repairs)
    {
        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }

        if (ExchangeRules.Normalise(code) is { } known)
        {
            return known;
        }

        repairs.Add($"exchange rates: {what} '{Clip(code)}' is not a published currency; {instead}");
        return string.Empty;
    }

    private static string Clip(string? text) => text is null ? "null" : text.Length <= 8 ? text : text[..8];
}
