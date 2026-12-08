namespace Themia.Core.Widgets;

/// <summary>
/// [S-17708] A listed company's logo, as Yahoo's symbol search sends it (<c>v1/finance/search</c> with
/// <c>enableLogoUrl=true</c>: a hit's <c>logoUrl</c>, "https://s.yimg.com/lb/brands/150x150_microsoft.png"). The search is the
/// one Yahoo endpoint the quotes already use that names a logo; the chart answer has none. Only a few large companies
/// have one: everything else (an ETF, an index, a currency, most exchanges' shares, a coin) is the glyph.
/// </summary>
public static class StockLogos
{
    /// <summary>Yahoo's image host: the only place a logo is fetched from.</summary>
    public const string ImageHost = "yimg.com";

    /// <summary>
    /// [S-17708] The logo's address from the reply's <paramref name="raw"/> text, or null: an absolute https address on Yahoo's
    /// image host (<c>yimg.com</c> or a host under it), on the default port, with no user info. Anything else (http, another
    /// host, a relative path, a blank) is no logo; the caller says so in the log.
    /// </summary>
    public static Uri? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        var host = uri.IdnHost;
        var onYahoo = string.Equals(host, ImageHost, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + ImageHost, StringComparison.OrdinalIgnoreCase);

        return uri.Scheme == Uri.UriSchemeHttps && onYahoo && uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo)
            ? uri
            : null;
    }

    /// <summary>
    /// [S-17708] The search hit that is <paramref name="symbol"/> itself (the search also answers near names: "MSFT" finds
    /// "MSFU"), compared without case; null when none is. Its logo is then <see cref="Parse"/> of its text.
    /// </summary>
    public static LogoCandidate? Match(IEnumerable<LogoCandidate> hits, string symbol)
    {
        ArgumentNullException.ThrowIfNull(hits);
        var wanted = symbol?.Trim() ?? string.Empty;
        if (wanted.Length == 0)
        {
            return null;
        }

        foreach (var hit in hits)
        {
            if (string.Equals(hit.Symbol?.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return hit;
            }
        }

        return null;
    }
}

/// <summary>[S-17708] A search hit as far as its logo goes: its symbol and the logo text it sent (null for none).</summary>
public readonly record struct LogoCandidate(string? Symbol, string? LogoUrl);
