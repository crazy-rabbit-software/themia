using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Stock;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17700] [S-22630] A stock's price or a pair's rate on the system widgets' card (<see cref="MeterFrame"/>): the facts
/// (<see cref="StockFactRules"/>) of its quote (<c>IWidgetHost.Quotes</c>) or of the one rates table (<c>IWidgetHost.Rates</c>). Only the subject's feed asks anything. With no answer the name and
/// "--" with why stand, no graph ([S-21106]); a service that failed with nothing held says so with Retry ([S-18673]).
/// </summary>
internal sealed partial class StockView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <inheritdoc />
    public CardOpen? Opens => _config.Shows == StockShows.Stock ? _config.Page() : null;

    private readonly IWidgetHost _host;

    private readonly MeterFrame _frame;

    private readonly SkyFeed<QuoteInterest, TickerQuote> _quote;

    /// <summary>[S-11171] The rates table every pair reads, and a stock shown in a chosen currency ([S-23964]).</summary>
    private readonly SkyFeed<RatesInterest, RateTable> _rates;

    private StockConfig _config = new();
    private IWidgetSurface? _surface;

    public StockView(IWidgetHost host)
    {
        _host = host;
        _quote = new(
            () => new(h => host.Quotes.Updated += h, h => host.Quotes.Updated -= h, host.Quotes.Key, host.Quotes.Quote, host.Quotes.Show),
            () => _config.Shows == StockShows.Stock ? _config.Interest() : null,
            Render);
        _rates = new(
            () => SkyFeeds.Rates(host.Rates),
            () => _config.WantsRates ? new RatesInterest(OnlineCadence.Rates) : null,
            Render);
        _frame = new MeterFrame(host, Titles, this);
        _frame.Message(_fault);
        Children.Add(_frame);
        JoinInstants();
    }

    /// <summary>[S-20164] The title bar's own commands, then Refresh.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. Refresh, .. Icon];

    /// <summary>[S-24078] The same stock, coin or rate as a desktop icon.</summary>
    private IReadOnlyList<WidgetAction> Icon => _config.Shows == StockShows.ExchangeRate ? [DeskThingLines.Action(_host, DeskThings.Pair(_config.EffectiveBase, _config.EffectiveQuote))]
        : _config.EffectiveSymbol.Length == 0 ? [] : [DeskThingLines.Action(_host, DeskThings.Stock(_config.EffectiveSymbol, _config.Market, _config.DisplayName))];

    /// <summary>[S-1311] Refresh: the network now, past the cache and any back-off.</summary>
    private IReadOnlyList<WidgetAction> Refresh => _config.Shows == StockShows.ExchangeRate
        ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_rates.Held), _rates.Refresh)]
        : _config.EffectiveSymbol.Length == 0 ? [] : [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_quote.Held), _quote.Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);

        // [S-1311] The session follows the clock, not the refresh: with a 30-minute refresh it must still say "Market closed"
        // at the bell; a rate's age and the problem mark move between fetches. A render, never a fetch.
        _quote.Attach(ticker, TimeSpan.FromMinutes(1));
        _rates.Attach(ticker, TimeSpan.FromMinutes(1));
        ApplyConfig(config);
        _links.Join(_surface?.Links);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();
        _frame.Use(_config.Head, MeterStyle.Bars);
        _quote.Reload();
        _rates.Reload();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _links.Leave();
        _standsAt = null;
        _quote.Detach();
        _rates.Detach();
    }

    private void OnLanguage(Locale locale)
    {
        Render();
        _frame.Relabel();
    }

    /// <summary>[S-18673] The message in place of the face: a quote or a table that failed with nothing held.</summary>
    private readonly MessageView _fault = new();

    /// <summary>
    /// [S-18673] Nothing held: a real error (by the one rule, <see cref="OnlineParts.Fault"/>) is the message with Retry in the body's
    /// place; loading, offline and no quote keep the card with "--" (WR-53). True when the message shows.
    /// </summary>
    private bool Fault(FetchStatus status, Action retry)
    {
        var shown = OnlineParts.ShowFault(_fault, status, retry);
        _frame.Say(shown);
        return shown;
    }

    /// <summary>The facts on the card, <paramref name="problems"/> why an old answer still stands.</summary>
    private void Show(MeterFacts facts, IReadOnlyList<string> problems)
    {
        Fault(FetchStatus.Ok, static () => { });
        var tooltip = string.Join('\n', new[] { facts.Tooltip }.Concat(problems).Where(t => t.Length > 0));
        ToolTipService.SetToolTip(this, tooltip.Length > 0 ? tooltip : null);
        _frame.Show(facts with { Tooltip = string.Empty });
    }

    private void Render()
    {
        if (_config.Shows == StockShows.ExchangeRate)
        {
            RenderRate();
        }
        else
        {
            RenderStock();
        }
    }

    /// <summary>Now; a picture's is the sample day's.</summary>
    private DateTimeOffset Now => _host.IsPreview ? SampleDay.Now : DateTimeOffset.Now;

    /// <summary>[S-21107] How old the answer shown is, while its refresh fails; empty while it is fresh.</summary>
    private string Age<T>(Fetched<T> held, IReadOnlyList<string> problems)
        where T : class
        => problems.Count > 0 ? LocaleFormat.Relative(held.At, Now, RelativeStyle.Short) : string.Empty;

    /// <summary>[S-21109] The pair's rate over the table's days.</summary>
    private void RenderRate()
    {
        var held = _rates.Held;
        var locale = Strings.Current;
        var (basis, quote) = (_config.EffectiveBase, _config.EffectiveQuote);
        var rate = held?.Value is { } table ? ExchangeRules.Cross(table, basis, quote) : null;

        // [S-5145] No table yet: how the sync went; the latest day lacks one of the two: said.
        if (rate is null || held?.Value is null)
        {
            if (held is null && Fault(_rates.Status, _rates.Refresh))
            {
                return;
            }

            _history = [];
            Show(
                StockFactRules.Nothing(Titles(), held is null ? OnlineParts.Caption(_rates.Status) : Str.Online_Rates_Missing.Text()),
                []);
            return;
        }

        var problems = OnlineParts.Problems(held);
        _history = [.. StockHistory.Of(_config, rate, Now.Offset).Select(s => (s, ExchangeRules.Format(s.Candle.Close), string.Empty))];
        Show(AtInstant(StockFactRules.Rate(locale, _config, rate, Age(held, problems))), problems);
    }

    /// <summary>[S-1311] [S-20091] The price, or what the shares owned are worth; the period's bars the graph.</summary>
    private void RenderStock()
    {
        var locale = Strings.Current;
        var name = Symbol();
        if (_quote.Held is not { Value: { } quote } held)
        {
            // [S-12813] "--" and why (not set up says nothing: the card's Set up row says it).
            var status = _config.Interest() is null ? StockQuoteLines.Unasked(_config) : _quote.Status;
            if (Fault(status, _quote.Refresh))
            {
                return;
            }

            _history = [];
            _ = ShowLogoAsync(null);
            Show(StockFactRules.Nothing(Titles(), StockQuoteLines.Caption(status, _config.Symbol)), []);
            return;
        }

        var problems = OnlineParts.Problems(held);
        _ = ShowLogoAsync(_host.IsPreview ? null : quote.Logo);
        var owned = _config.SharesOwned;
        var rates = _rates.Held?.Value;
        var shown = StockCurrency.Of(_config.Currency, quote.Currency, rates);
        _history = [.. StockHistory.Of(_config, quote, TimeZoneInfo.Local).Select(s =>
        {
            var (value, price) = StockFactRules.Said(locale, owned, s.Candle.Close, quote, shown);
            return (s, value, price);
        })];
        Show(AtInstant(StockFactRules.Stock(locale, _config, name, quote, Now, TimeZoneInfo.Local, Age(held, problems), rates)), problems);
    }

    /// <summary>
    /// [S-12481] What the price is of: a listed symbol ("MSFT"); a coin, whose id is no ticker ("bitcoin"), by its name from the
    /// search pick, else its id; the kind's own name while neither is chosen.
    /// </summary>
    private string Symbol()
    {
        var symbol = _config.EffectiveSymbol;
        var named = _config.DisplayName.Trim();
        return (_config.Market == QuoteMarket.Crypto || symbol.Length == 0) && named.Length > 0 ? named
            : symbol.Length > 0 ? symbol
            : StockStr.Widget_Stocks_Label.Text();
    }
}
