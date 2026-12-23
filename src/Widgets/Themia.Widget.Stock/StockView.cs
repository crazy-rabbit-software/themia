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
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Stock;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17700] [S-17701] [S-17702] A stock's price or a pair's rate as the item base's item, as a reading draws it
/// (<see cref="StockLayout"/>; the meters' <c>ItemReading</c>): the item list from the card's top edge, alone (Value) or on
/// the item base's graphed face (<see cref="ItemGraphFace"/>: the history behind the item or under it). A stock reads its
/// quote (<c>IWidgetHost.Quotes</c>), its bars the history; a rate the one rates table (<c>IWidgetHost.Rates</c>), its 90
/// days the history. Only the subject's feed asks anything. With no answer the face stays, "--" and why ([S-12813]); the
/// graph at its baseline (WR-10).
/// </summary>
internal sealed partial class StockView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item's by its base; [S-20056] with its graph, the graph keeps the card's box and the words move out.</summary>
    public ContentInset Inset => _config.GraphAt is null ? ContentInset.Of(_config) : ContentInset.None;

    private WidgetGround _ground;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        if (_area.IsMeasured)
        {
            ApplySize(_area);
        }
    }

    /// <inheritdoc />
    public CardOpen? Opens => _config.Shows == StockShows.Stock ? _config.Page() : null;

    private readonly IWidgetHost _host;

    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end: the one stale rule, no age.</summary>
    private readonly KitStatus _mark;
    private readonly OpensLight _opensLight;

    private readonly SkyFeed<QuoteInterest, TickerQuote> _quote;

    /// <summary>[S-11171] The rates table every pair reads.</summary>
    private readonly SkyFeed<RatesInterest, RateTable> _rates;

    private StockConfig _config = new();
    private IWidgetSurface? _surface;
    private WidgetArea _area;

    /// <summary>The face drawn now: the list alone, or the graphed face; remade when the style changes.</summary>
    private ItemList? _plain;
    private ItemGraphFace? _graphed;
    private ItemGraphAt? _builtAt;
    private bool _built;

    public StockView(IWidgetHost host)
    {
        _host = host;
        _mark = new KitStatus(host);
        _quote = new(
            () => new(h => host.Quotes.Updated += h, h => host.Quotes.Updated -= h, host.Quotes.Key, host.Quotes.Quote, host.Quotes.Show),
            () => _config.Shows == StockShows.Stock ? _config.Interest() : null,
            Render);
        _rates = new(
            () => SkyFeeds.Rates(host.Rates),
            () => _config.Shows == StockShows.ExchangeRate ? new RatesInterest(OnlineCadence.Rates) : null,
            Render);
        Children.Add(_fault);
        _mark.Place(this);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true && Opens is not null);
        JoinInstants();
    }

    /// <summary>[S-1311] Refresh: the network now, past the cache and any back-off.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _config.Shows == StockShows.ExchangeRate
        ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_rates.Held), _rates.Refresh)]
        : _config.EffectiveSymbol.Length == 0 ? [] : [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_quote.Held), _quote.Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();

        // [S-1311] The session follows the clock, not the refresh: with a 30-minute refresh it must still say "Market closed"
        // at the bell; a rate's day and the problem glyph move between fetches. A render, never a fetch.
        _quote.Attach(ticker, TimeSpan.FromMinutes(1));
        _rates.Attach(ticker, TimeSpan.FromMinutes(1));
        _opensLight.Attach();
        ApplyConfig(config);
        _links.Join(_surface?.Links);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>The box: the items keep their one size; a graph takes what the card has.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        if (_graphed is not null)
        {
            GraphEdges.Size(_graphed, area, _ground);
        }

        _plain?.Size(area);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();
        Build();
        _quote.Reload();
        _rates.Reload();
    }

    public void Detach()
    {
        _links.Leave();
        _standsAt = null;
        _opensLight.Detach();
        _quote.Detach();
        _rates.Detach();
    }

    /// <summary>[S-17702] The face of the style: built again only when where its graph stands changed ([S-6005]).</summary>
    private void Build()
    {
        var at = _config.GraphAt;
        if (_built && at == _builtAt)
        {
            return;
        }

        if (_graphed is not null)
        {
            Children.Remove(_graphed);
        }

        if (_plain is not null)
        {
            Children.Remove(_plain);
        }

        (_graphed, _plain, _builtAt, _built) = (null, null, at, true);
        FrameworkElement face;
        if (at is { } where)
        {
            _graphed = new ItemGraphFace(_host, where);
            _graphed.List.LightsItems = false;
            _graphed.List.Lead = LogoLead;
            face = _graphed;
        }
        else
        {
            _plain = new ItemList(_host) { LightsItems = false, Lead = LogoLead };
            face = _plain;
        }

        // Under the status mark: the face first.
        Children.Insert(0, face);
        if (_area.IsMeasured)
        {
            ApplySize(_area);
        }
    }

    /// <summary>[S-18673] The message in place of the face: a quote or a table that failed with nothing held.</summary>
    private readonly MessageView _fault = new();

    /// <summary>
    /// [S-18673] Nothing held: a real error (by the one rule, <see cref="OnlineParts.Fault"/>) is the message with Retry in place of
    /// the face; loading, offline and no quote keep the face with "--" (owner, 2026-12-10, WR-53). True when the message shows.
    /// </summary>
    private bool Fault(FetchStatus status, Action retry)
    {
        var shown = OnlineParts.ShowFault(_fault, status, Glyphs.Stocks, retry);
        foreach (var face in new FrameworkElement?[] { _graphed, _plain })
        {
            if (face is not null)
            {
                face.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        return shown;
    }

    /// <summary>[S-20090] The one item, over its graph where the style has one.</summary>
    private void Show(Item item, ItemGraph graph)
    {
        Fault(FetchStatus.Ok, static () => { });
        var draw = new ItemDraw([], StockLayout.Shape) { Held = StockLayout.Held(item) };
        if (_graphed is not null)
        {
            // [S-17720] In the graph type the config says.
            _graphed.Show([item], draw, [graph with { Type = ChartLooks.Effective(_config) }]);
        }
        else
        {
            if (_plain is not null)
            {
                // [S-18645] The Number style in the item base the config names.
                Themia.Sdk.WinUI.Items.ItemFace.InBase(_plain, _config);
                _plain.Show([item], draw);
            }
        }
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

    /// <summary>[S-5146] The pair's rate, its day on the hover; its 90 days the graph.</summary>
    private void RenderRate()
    {
        var held = _rates.Held;
        var (basis, quote) = (_config.EffectiveBase, _config.EffectiveQuote);
        var rate = held?.Value is { } table ? ExchangeRules.Cross(table, basis, quote) : null;

        // [S-5145] [S-12813] No table yet: how the sync went; the latest day lacks one of the two: said. The face stays.
        if (rate is null || held?.Value is not { } shown)
        {
            _mark.Clear();
            if (held is null && Fault(_rates.Status, _rates.Refresh))
            {
                return;
            }

            var why = held is null ? OnlineParts.Caption(_rates.Status) : Str.Online_Rates_Missing.Text();
            _history = [];
            var nothing = StockLayout.Nothing(StockShows.ExchangeRate, StockLayout.Pair(basis, quote), quote, why);
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            Show(nothing, ItemGraph.Empty);
            return;
        }

        _mark.Show(OnlineParts.Problems(held), busy: false);
        var day = StockStr.Online_Rates_Fix.Format(("date", LocaleFormat.Date(shown.Latest.Date, DateStyle.MonthDay)));
        ToolTipService.SetToolTip(this, StockStr.Online_Rates_FixTooltip.Format(("date", LocaleFormat.Date(shown.Latest.Date, DateStyle.Long))));
        var offset = DateTimeOffset.Now.Offset;
        _history = rate.Days is { } days && days.Count == rate.History.Count
            ? [.. rate.History.Select((v, i) => (PairRate.Noon(days[i], offset), ExchangeRules.Format(v), string.Empty))]
            : [];
        Show(AtInstant(StockLayout.Rate(rate, day), InstantCaption.Day), StockLayout.Graph(rate.History, rate.ChangePercent));
    }

    /// <summary>[S-1311] [S-20090] The price, or what the shares owned are worth with the price in its line; the period's bars the graph.</summary>
    private void RenderStock()
    {
        var locale = Strings.Current;
        var name = StockLayout.Name(_config);
        if (name.Length == 0)
        {
            name = StockStr.Widget_Stocks_Label.Text();
        }

        if (_quote.Held is not { Value: { } quote } held)
        {
            // [S-12813] The face stays: "--", why its line (not set up says nothing: the card's Set up row says it).
            _mark.Clear();
            var status = _quote.Want is null ? StockQuoteLines.Unasked(_config) : _quote.Status;
            if (Fault(status, _quote.Refresh))
            {
                return;
            }

            _history = [];
            var nothing = StockLayout.Nothing(StockShows.Stock, name, string.Empty, StockQuoteLines.Caption(status, _config.Symbol));
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            Show(nothing, ItemGraph.Empty);
            return;
        }

        _mark.Show(OnlineParts.Problems(held), busy: false);
        var now = DateTimeOffset.Now;
        var phase = MarketQuote.Phase(quote.Sessions, now);
        var extended = _config.WantsPrePost
            ? MarketQuote.CurrentExtended(MarketQuote.ExtendedQuotesOf(quote.Bars, quote.Sessions, quote.Price), phase)
            : null;

        // [S-11800] The session after the change where the config asks for it; [S-20093] an extended print names it itself.
        var session = _config.ShowsSession ? MarketQuote.SessionLine(phase) : string.Empty;
        var print = extended is { } printed ? PrintOf(quote, printed, phase, now) : null;
        var price = MarketQuote.Price(quote.Price, quote.PriceHint);
        var logo = StockLayout.Logo(quote, _host.IsPreview);
        var brief = StockLayout.IsBrief(_config);

        // [S-20091] Shares owned: what they are worth is the reading, the price in its line.
        var owned = _config.SharesOwned;
        var shares = StockHolding.Worth(owned, quote.Price, quote.Currency) is { } worth
            ? new StockHeld(owned!.Value, worth, StockHolding.Change(owned, quote.Price, quote.ChangePercent, quote.Currency))
            : null;
        var item = shares is not null
            ? StockLayout.Holding(locale, shares, name, price, quote.Currency, quote.ChangePercent, session, logo, print, brief)
            : StockLayout.Price(name, price, quote.Currency, quote.ChangePercent, session, logo, print, brief);

        // [S-1309] The session names the exchange's zone, so "closed" reads against its clock.
        var label = MarketQuote.PhaseLabel(phase);
        var tip = label.Length == 0 ? item.Tooltip : StockStr.WidgetsC_Stocks_PhaseTooltip.Format(("phase", label), ("zone", ExchangeTime.ZoneNote(quote.ZoneName)));
        var full = _config.DisplayName.Trim();
        ToolTipService.SetToolTip(this, full.Length > 0 && full != name ? $"{full} · {tip}" : tip);
        _history = [.. quote.Bars.Select(b =>
        {
            var then = MarketQuote.Price(b.Close, quote.PriceHint);
            var at = DateTimeOffset.FromUnixTimeSeconds(b.Time);
            return shares is not null && StockHolding.Worth(owned, b.Close, quote.Currency) is { } sum
                ? (at, StockHolding.Sum(locale, sum with { Currency = string.Empty }), then)
                : (at, then, string.Empty);
        })];
        Show(AtInstant(item, InstantCaption.DayAndTime), StockLayout.Graph([.. quote.Bars.Select(b => b.Close)], quote.ChangePercent, [.. quote.Bars.Select(b => b.Ohlc ?? Candle.Point(b.Close))]));
    }

    /// <summary>[S-1308] [S-20093] The extended print as the item says it: its session, its time in the exchange's zone, its price and its move.</summary>
    private static StockPrint PrintOf(TickerQuote quote, ExtendedPrint p, MarketPhase phase, DateTimeOffset now)
    {
        var session = phase == MarketPhase.Pre || (phase != MarketPhase.Post && quote.Sessions.Pre is { } pre && p.At >= pre.Start && p.At < pre.End)
            ? Str.Stocks_PreMarket.Text()
            : Str.Stocks_AfterHours.Text();
        var at = ExchangeTime.Label(p.At, quote.ExchangeOffset, QuoteRange.Day, now.Offset);
        return new StockPrint(session, at, MarketQuote.Price(p.Price, quote.PriceHint), p.ChangePercent);
    }
}
