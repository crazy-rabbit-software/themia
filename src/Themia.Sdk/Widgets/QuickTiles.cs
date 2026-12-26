using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>[S-24520] A search's quick picks: tiles of one size where its results stand, while nothing is typed.</summary>
public static class QuickTiles
{
    /// <summary>The most a search offers.</summary>
    public const int Most = 12;

    /// <summary>The rows that stand in a lookup's room, under the line of what is chosen by default.</summary>
    public const int Rows = 4;

    /// <summary>How many tiles at least <paramref name="least"/> wide, <paramref name="gap"/> apart, stand across <paramref name="room"/>.</summary>
    public static int Columns(double room, double least, double gap) => Math.Max(1, (int)Math.Floor((room + gap) / (least + gap)));

    /// <summary>How many of <paramref name="count"/> are shown <paramref name="columns"/> across: whole tiles, no more than the room holds.</summary>
    public static int Shown(int count, int columns) => Math.Min(count, Math.Max(1, columns) * Rows);

    /// <summary>
    /// The tile a key goes to from the one at <paramref name="at"/>; -1 up from the first row (to what stands over the tiles), null for a key that
    /// is not the tiles'. Down onto a shorter last row lands on its last tile.
    /// </summary>
    public static int? Next(WidgetKey key, int at, int count, int columns) => key switch
    {
        WidgetKey.Left => Math.Max(0, at - 1),
        WidgetKey.Right => Math.Min(count - 1, at + 1),
        WidgetKey.Up => at < columns ? -1 : at - columns,
        WidgetKey.Down => at / columns < (count - 1) / columns ? Math.Min(count - 1, at + columns) : at,
        WidgetKey.Home => 0,
        WidgetKey.End => count - 1,
        _ => null,
    };
}

/// <summary>[S-24522] A well-known instrument to pick with one click: what a search would find for it, and what its tile says.</summary>
/// <param name="Ticker">What people call it by: "NESN", "SPX", "BTC".</param>
/// <param name="Name">Its short name.</param>
public sealed record QuickSymbol(string Ticker, string Name, SymbolHit Hit)
{
    /// <summary>The symbol search's quick picks, large companies from several markets, an index and a coin.</summary>
    public static IReadOnlyList<QuickSymbol> All { get; } =
    [
        Share("NVDA", "NVIDIA", "NVDA", "NVIDIA Corporation"),
        Share("AAPL", "Apple", "AAPL", "Apple Inc."),
        Share("MSFT", "Microsoft", "MSFT", "Microsoft Corporation"),
        Share("GOOGL", "Alphabet", "GOOGL", "Alphabet Inc."),
        Share("AMZN", "Amazon", "AMZN", "Amazon.com, Inc."),
        Share("META", "Meta", "META", "Meta Platforms, Inc."),
        Share("TSLA", "Tesla", "TSLA", "Tesla, Inc."),
        Share("NESN", "Nestlé", "NESN.SW", "Nestlé S.A."),
        Share("ASML", "ASML", "ASML.AS", "ASML Holding N.V."),
        Share("SAP", "SAP", "SAP.DE", "SAP SE"),
        new("SPX", "S&P 500", new SymbolHit("^GSPC", "S&P 500", QuoteMarket.Listed, AssetClass.Index, string.Empty)),
        new("BTC", "Bitcoin", new SymbolHit("bitcoin", "Bitcoin (BTC)", QuoteMarket.Crypto, AssetClass.Crypto, string.Empty)),
    ];

    private static QuickSymbol Share(string ticker, string name, string symbol, string full)
        => new(ticker, name, new SymbolHit(symbol, full, QuoteMarket.Listed, AssetClass.Equity, string.Empty));
}
