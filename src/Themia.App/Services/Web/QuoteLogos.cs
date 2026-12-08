using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services.Web;

/// <summary>
/// [S-17708] A listed company's logo: its address from Yahoo's symbol search (the quote's own provider, keyless) and its
/// picture from Yahoo's image host, both through the one web layer (<see cref="WebFetch"/>, the network guard) and both held
/// app-wide, so a symbol is searched once a day and a picture fetched once a session however many cards show it. A failure
/// is no logo (logged), never a failed quote: the glyph stays.
/// </summary>
internal static class QuoteLogos
{
    private const string Scope = "stocks";

    private const string SearchEndpoint = "https://query2.finance.yahoo.com/v1/finance/search";

    /// <summary>Yahoo's logos are 150 px PNGs of a few KB: past this the reply is not one.</summary>
    private const int MaxBytes = 256 * 1024;

    /// <summary>How many symbols and pictures to remember. A desktop's stocks are a handful.</summary>
    private const int MaxEntries = 128;

    private static readonly TimeSpan KeepFound = TimeSpan.FromDays(1);

    private static readonly TimeSpan RetryMissingAfter = TimeSpan.FromHours(6);

    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, Entry<Uri>> Addresses = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Entry<byte[]>> Pictures = new(StringComparer.Ordinal);

    private sealed record Entry<T>(Task<T?> Value, DateTimeOffset Started)
        where T : class;

    /// <summary>The logo's address for <paramref name="symbol"/>, or null; the shared answer, awaited until <paramref name="token"/>.</summary>
    public static Task<Uri?> AddressAsync(string symbol, CancellationToken token)
        => Held(Addresses, symbol, () => SearchAsync(symbol)).WaitAsync(token);

    /// <summary>The picture at <paramref name="logo"/> (checked again: a restored quote's address is a file's), or null.</summary>
    public static Task<byte[]?> PictureAsync(Uri logo)
    {
        if (logo is null || StockLogos.Parse(logo.AbsoluteUri) is not { } checkedLogo)
        {
            Log.Info(Scope, "a logo address off Yahoo's image host was not fetched");
            return Task.FromResult<byte[]?>(null);
        }

        return Held(Pictures, checkedLogo.AbsoluteUri, () => FetchAsync(checkedLogo));
    }

    /// <summary>The held answer for <paramref name="key"/>, or a new one; a found one kept a day, a missing one six hours.</summary>
    private static Task<T?> Held<T>(Dictionary<string, Entry<T>> entries, string key, Func<Task<T?>> load)
        where T : class
    {
        var now = DateTimeOffset.Now;
        lock (Gate)
        {
            if (entries.TryGetValue(key, out var held))
            {
                var done = held.Value.IsCompletedSuccessfully;
                var stale = done && now - held.Started > (held.Value.Result is null ? RetryMissingAfter : KeepFound);
                if (!stale)
                {
                    return held.Value;
                }
            }

            if (entries.Count >= MaxEntries)
            {
                entries.Remove(entries.MinBy(pair => pair.Value.Started).Key);
            }

            // Not cancellable by one caller: every card of the symbol awaits the same answer.
            var task = Task.Run(load);
            entries[key] = new Entry<T>(task, now);
            return task;
        }
    }

    private static async Task<Uri?> SearchAsync(string symbol)
    {
        try
        {
            var uri = new Uri($"{SearchEndpoint}?q={Uri.EscapeDataString(symbol)}&quotesCount=5&newsCount=0&enableLogoUrl=true");
            var (status, reply, detail, _) = await WebFetch
                .GetJsonAsync(uri, WebJsonContext.Default.YahooSearchReply, CancellationToken.None)
                .ConfigureAwait(false);

            if (status != FetchStatus.Ok || reply is null)
            {
                Log.Info(Scope, $"no logo for {symbol}: {FetchState.Message(status)} {detail}".TrimEnd());
                return null;
            }

            var hit = StockLogos.Match((reply.Quotes ?? []).Select(q => new LogoCandidate(q.Symbol, q.LogoUrl)), symbol);
            if (hit?.LogoUrl is not { Length: > 0 } raw)
            {
                return null;
            }

            if (StockLogos.Parse(raw) is not { } logo)
            {
                Log.Info(Scope, $"the logo Yahoo named for {symbol} is not an https address on its image host: no logo");
                return null;
            }

            return logo;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // WebFetch reports network failures as statuses; anything thrown here is a bug, logged rather than left to
            // fault a task every card of the symbol awaits.
            Log.Error(Scope, $"looking up {symbol}'s logo threw", ex);
            return null;
        }
    }

    private static async Task<byte[]?> FetchAsync(Uri logo)
    {
        try
        {
            var (status, body, detail) = await WebFetch
                .GetBytesAsync(logo, "image/png, image/*;q=0.8", MaxBytes, CancellationToken.None)
                .ConfigureAwait(false);

            if (status != FetchStatus.Ok || body is null)
            {
                Log.Info(Scope, $"no logo picture at {logo.AbsolutePath}: {FetchState.Message(status)} {detail}".TrimEnd());
                return null;
            }

            if (!SiteIcons.LooksLikeIcon(body))
            {
                Log.Info(Scope, $"{logo.AbsolutePath} is not a picture: no logo");
                return null;
            }

            return body;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Error(Scope, "fetching a logo threw", ex);
            return null;
        }
    }
}
