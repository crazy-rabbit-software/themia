namespace Themia.Core.Widgets;

/// <summary>
/// [S-23961] The currency a stock's figures are shown in: what one unit of its own buys of the chosen one today. One rate, the latest of the
/// ECB's reference rates, for every figure on the card, so no two of them are ever in different currencies; nothing is converted at a past rate.
/// </summary>
/// <param name="Code">The currency shown.</param>
/// <param name="Rate">What one of its own currency is in <paramref name="Code"/>; 1 where that is the same.</param>
/// <param name="Day">The day of the rate; null: nothing is converted.</param>
public readonly record struct StockCurrency(string Code, double Rate, DateOnly? Day)
{
    /// <summary>
    /// The chosen currency at today's rate; <paramref name="own"/>, unconverted, while none is chosen, no table is in, or the table has no rate
    /// today for one of the two ([S-23963]).
    /// </summary>
    public static StockCurrency Of(string chosen, string own, RateTable? table)
    {
        own = (own ?? string.Empty).Trim();
        return !string.IsNullOrEmpty(chosen) && !string.Equals(chosen, own, StringComparison.OrdinalIgnoreCase) && table is not null
            && ExchangeRules.Cross(table, own.ToUpperInvariant(), chosen) is { Rate: > 0 } pair && double.IsFinite(pair.Rate)
                ? new(chosen, pair.Rate, pair.Date)
                : new(own, 1, null);
    }

    /// <summary>A figure of its own currency in the one shown.</summary>
    public double? In(double? value) => Day is null ? value : value * Rate;

    /// <summary>The venue's decimals, which are its own currency's; a converted price has those of its size.</summary>
    public int? Hint(int? own) => Day is null ? own : null;

    /// <summary>[S-23960] The code after a figure, as the app writes every sum: "418.62 USD"; empty without one.</summary>
    public string Unit => Code.Length == 0 ? string.Empty : " " + Code;
}
