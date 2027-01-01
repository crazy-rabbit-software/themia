using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24897] The precious metals by the codes the markets write them with ("XAU", "XAU/USD"). The quote service has no price under those codes, only
/// the metal's future in dollars an ounce, and its search does not lead there; so the code is known here, without a request.
/// </summary>
public static class Metals
{
    private static readonly (string Code, SymbolHit Hit)[] Known =
    [
        ("XAU", Future("GC=F", "Gold")),
        ("XAG", Future("SI=F", "Silver")),
        ("XPT", Future("PL=F", "Platinum")),
        ("XPD", Future("PA=F", "Palladium")),
    ];

    /// <summary>The metal <paramref name="typed"/> says by its code, alone or against a currency ("xau", "XAU/USD", "xaueur", "XAUUSD=X"); null for anything else.</summary>
    public static SymbolHit? Find(string? typed)
    {
        var text = (typed ?? string.Empty).Trim().ToUpperInvariant();
        text = text.EndsWith("=X", StringComparison.Ordinal) ? text[..^2] : text;
        foreach (var (code, hit) in Known)
        {
            if (text.StartsWith(code, StringComparison.Ordinal) && (text.Length == code.Length || Currencies.All.Contains(text[code.Length..].TrimStart('/', '-', ':', ' '))))
            {
                return hit;
            }
        }

        return null;
    }

    private static SymbolHit Future(string symbol, string name) => new(symbol, $"{name} (USD)", QuoteMarket.Listed, AssetClass.Commodity, string.Empty);
}
