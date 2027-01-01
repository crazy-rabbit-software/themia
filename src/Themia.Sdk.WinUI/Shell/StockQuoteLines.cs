using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-2778] What a stock widget's page holds ([S-3719]): the instrument as
/// a search ([S-1307], [S-3722]; the line Set up opens), the period (Timeframe) and Extended hours
/// where they exist and fit ([S-1308]).
/// </summary>
public static class StockQuoteLines
{
    private const string Scope = "stocks-menu";

    /// <summary>How long typing has to pause before the search asks. Rate limiting for two free services, not timing.</summary>
    private static readonly TimeSpan SearchPause = TimeSpan.FromMilliseconds(300);

    /// <summary>[S-1307] The symbol's line, the line Set up opens.</summary>
    public static SettingsLine Symbol(WidgetMenuLines menu, StockQuoteConfig config, Func<string, CancellationToken, Task<IReadOnlyList<SymbolHit>>> lookup)
        => WidgetMenuLines.Shared(SharedSettings.StockSymbol, WidgetMenuLines.SetsUp(SymbolOf(menu, config, lookup)));

    /// <summary>[S-2778] The period and what depends on it: Timeframe, [S-20392] a slider whose steps are the periods, then Extended hours where they apply.</summary>
    public static IEnumerable<SettingsLine> Period(WidgetMenuLines menu, StockQuoteConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        yield return WidgetMenuLines.Shared(SharedSettings.StockTimeframe, menu.Steps(Glyphs.Hours, Str.Stocks_Timeframe.Text(),
            [
                (QuoteRange.Day, Str.WidgetsC_Stocks_Period_Days.Plural(1)),
                (QuoteRange.FiveDays, Str.WidgetsC_Stocks_Period_Days.Plural(5)),
                (QuoteRange.Month, Str.WidgetsC_Stocks_Period_Months.Plural(1)),
                (QuoteRange.ThreeMonths, Str.WidgetsC_Stocks_Period_Months.Plural(3)),
                (QuoteRange.SixMonths, Str.WidgetsC_Stocks_Period_Months.Plural(6)),
                (QuoteRange.Year, Str.WidgetsC_Stocks_Period_Years.Plural(1)),
                (QuoteRange.TwoYears, Str.WidgetsC_Stocks_Period_Years.Plural(2)),
                (QuoteRange.FiveYears, Str.WidgetsC_Stocks_Period_Years.Plural(5)),
                (QuoteRange.TenYears, Str.WidgetsC_Stocks_Period_Years.Plural(10)),
            ],
            config.Range, value => config.Range = value));

        // [S-6074] Only where extended hours exist and fit the period.
        if (config.OffersExtendedHours)
        {
            yield return WidgetMenuLines.Shared(SharedSettings.StockTimeframe, menu.Toggle(Glyphs.Sun, Str.Stocks_ExtendedHours.Text(), config.ShowExtendedHours, on => config.ShowExtendedHours = on));
        }
    }

    /// <summary>[S-6753] The same sentence as a chart's caption, written with the chart at its baseline; not set up says nothing.</summary>
    public static string Caption(FetchStatus status, string symbol) => status switch
    {
        FetchStatus.Refused => Str.WidgetsC_Stocks_NotSymbol.Format(("symbol", symbol)),
        FetchStatus.Empty => Str.WidgetsC_Stocks_NoQuote.Text(),
        _ => OnlineParts.Caption(status),
    };

    /// <summary>[S-6734] The state to say without a quote: nothing typed is not set up, something typed that is not a symbol refused.</summary>
    public static FetchStatus Unasked(StockQuoteConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return string.IsNullOrWhiteSpace(config.Symbol) ? FetchStatus.NotConfigured : FetchStatus.Refused;
    }

    /// <summary>
    /// [S-1307] [S-13606] The symbol: a search asking Yahoo and CoinGecko together once typing pauses; a pick sets the
    /// symbol, its market and its name in one go. What is typed, if it is a plausible symbol, is offered
    /// first as itself ([S-3790]); when no service answered, the status line says why (the answer's note, never a
    /// row among the answers). A symbol with characters no symbol has is said to be one, never stripped. Its line
    /// leads with the kind's glyph and its answers are every search's rows (<see cref="WidgetMenuLines.Found"/>: the
    /// symbol in force dotted), as the place's, the currency's and the zone's.
    /// </summary>
    public static SettingsLine SymbolOf(WidgetMenuLines menu, IQuotedSymbol config, Func<string, CancellationToken, Task<IReadOnlyList<SymbolHit>>> lookup)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(lookup);

        async Task<SettingsSearchAnswer> Find(string typed, CancellationToken cancel)
        {
            var query = typed.Trim();
            if (query.Length == 0)
            {
                // [S-24520] [S-24522] Nothing typed asks no service: the well-known ones, a click each.
                return new SettingsSearchAnswer([])
                {
                    Tiles = [.. QuickSymbol.All.Select(quick => WidgetMenuLines.Tile(quick.Ticker, quick.Name, Holds(config, quick.Hit), () =>
                    {
                        if (!Holds(config, quick.Hit))
                        {
                            config.Choose(quick.Hit);
                            menu.Save();
                        }
                    }))],
                };
            }

            if (!MarketSearch.IsQuery(query))
            {
                return new SettingsSearchAnswer([]);
            }

            IReadOnlyList<SymbolHit> hits;
            string? unanswered = null;
            try
            {
                hits = await lookup(query, cancel).ConfigureAwait(true);
            }
            catch (SymbolSearchFailedException ex)
            {
                // [S-1307] No service answered (blocked, offline): say why, never "no matches".
                Log.Info(Scope, ex.Message);
                hits = [];
                unanswered = FetchState.Message(ex.Status);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A symbol typed in full still works without the search.
                Log.Warn(Scope, $"symbol search failed: {ex.GetType().Name}");
                hits = [];
                unanswered = FetchState.Message(FetchStatus.Unreachable);
            }

            // [S-24513] A pair typed by its codes is known without a service, as the services write it, and stands first.
            // [S-24897] So is a metal by its code, which no service has a price under.
            var known = Currencies.Exact(query) is var (basis, quote)
                ? new SymbolHit($"{basis}{quote}=X", $"{basis}/{quote}", QuoteMarket.Listed, AssetClass.Currency, string.Empty)
                : Metals.Find(query);
            if (known is not null)
            {
                hits = [known, .. hits.Where(hit => !string.Equals(hit.Symbol, known.Symbol, StringComparison.OrdinalIgnoreCase))];
            }

            var lines = new List<SettingsLine>();
            if (known is null && WebInput.IsPlausibleSymbol(query))
            {
                // One row dotted: the typed symbol only where no hit is the instrument in force.
                var holds = string.Equals(query, config.Symbol, StringComparison.Ordinal) && !hits.Any(hit => Holds(config, hit));
                lines.Add(WidgetMenuLines.Found(Str.Stocks_Menu_UseTyped.Format(("symbol", query)), holds, () =>
                {
                    if (!holds)
                    {
                        config.ChooseTyped(query);
                        menu.Save();
                    }
                }));
            }

            lines.AddRange(hits.Select(hit => WidgetMenuLines.Found(Describe(hit), Holds(config, hit), () =>
            {
                config.Choose(hit);
                menu.Save();
            })));

            // [S-13608] Why no service answered is the status line's, under the typed symbol that still works.
            if (unanswered is not null)
            {
                return new SettingsSearchAnswer(lines, unanswered);
            }

            return lines.Count > 0
                ? new SettingsSearchAnswer(lines)
                : new SettingsSearchAnswer([], Str.WidgetsC_Stocks_Settings_SymbolRefused.Text());
        }

        var shown = config.EffectiveSymbol is { Length: > 0 } symbol ? symbol.ToUpperInvariant() : null;
        return WidgetMenuLines.Search(Glyphs.Stocks, Str.Stocks_Tab_Symbols.Text(), shown,
            "AAPL, ^GSPC, EURUSD=X, BTC-USD", Find, [], SearchPause);
    }

    /// <summary>[S-13606] Whether <paramref name="hit"/> is the instrument in force: its symbol on its market.</summary>
    public static bool Holds(IQuotedSymbol config, SymbolHit hit)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(hit);
        return config.Market == hit.Market && string.Equals(config.Symbol, hit.Symbol, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>One answer: "Microsoft Corporation — MSFT · NASDAQ · Shares".</summary>
    public static string Describe(SymbolHit hit)
    {
        ArgumentNullException.ThrowIfNull(hit);
        var parts = new List<string> { hit.Symbol.ToUpperInvariant() };
        if (hit.Exchange.Length > 0)
        {
            parts.Add(hit.Exchange);
        }

        parts.Add(MarketSearch.Label(hit.Asset));
        return $"{hit.Name} — {string.Join(" · ", parts)}";
    }
}
