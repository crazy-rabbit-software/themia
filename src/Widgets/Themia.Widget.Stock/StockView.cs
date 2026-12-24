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
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Stock;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17700] [S-21100] A stock's price or a pair's rate under the lists' title bar (<see cref="HeadFrame"/>): the facts
/// (<see cref="StockFactRules"/>) of its quote (<c>IWidgetHost.Quotes</c>) or of the one rates table (<c>IWidgetHost.Rates</c>),
/// drawn for the card's size (<see cref="StockFace"/>). Only the subject's feed asks anything. With no answer the name and
/// "--" with why stand, no graph ([S-21106]); a service that failed with nothing held says so with Retry ([S-18673]).
/// </summary>
internal sealed partial class StockView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        _frame.Apart = ground == WidgetGround.Transparent;
        _face.Bare = ground == WidgetGround.Transparent;
    }

    /// <inheritdoc />
    public CardOpen? Opens => _config.Shows == StockShows.Stock ? _config.Page() : null;

    private readonly IWidgetHost _host;

    private readonly HeadFrame _frame = new();
    private readonly StockFace _face = new();
    private readonly OpensLight _opensLight;

    private readonly SkyFeed<QuoteInterest, TickerQuote> _quote;

    /// <summary>[S-11171] The rates table every pair reads.</summary>
    private readonly SkyFeed<RatesInterest, RateTable> _rates;

    private StockConfig _config = new();
    private IWidgetSurface? _surface;
    private WidgetArea _area;

    /// <summary>What is shown now; the bar's end is drawn from it again as the card's width changes.</summary>
    private StockFacts? _facts;

    public StockView(IWidgetHost host)
    {
        _host = host;
        _quote = new(
            () => new(h => host.Quotes.Updated += h, h => host.Quotes.Updated -= h, host.Quotes.Key, host.Quotes.Quote, host.Quotes.Show),
            () => _config.Shows == StockShows.Stock ? _config.Interest() : null,
            Render);
        _rates = new(
            () => SkyFeeds.Rates(host.Rates),
            () => _config.Shows == StockShows.ExchangeRate ? new RatesInterest(OnlineCadence.Rates) : null,
            Render);
        _frame.Head.Searchable = false;
        _frame.Head.Trail = _old;
        _frame.Titled(BarName);
        _frame.Least(static () => new HeadItem(StockForms.Least.Width, StockForms.Least.Height, Own: true), host);
        _frame.BodySized = Stand;
        _frame.Add(_face);
        _frame.Message(_fault);
        Children.Add(_frame);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true && Opens is not null);
        JoinInstants();
    }

    /// <summary>[S-20164] The title bar's own commands, then Refresh.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. Refresh];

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
        // at the bell; a rate's day and the problem glyph move between fetches. A render, never a fetch.
        _quote.Attach(ticker, TimeSpan.FromMinutes(1));
        _rates.Attach(ticker, TimeSpan.FromMinutes(1));
        _opensLight.Attach();
        ApplyConfig(config);
        _links.Join(_surface?.Links);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
        DrawBar();
    }

    /// <summary>[S-21120] The body's slot: the whole card where the title bar gave way in a small one, and the body then says the name.</summary>
    private void Stand(WidgetArea slot)
    {
        _face.Hidden = _config.Head.Place == HeadPlace.Hidden;
        _face.Named = _config.Head.Place == HeadPlace.Hidden || (_area.IsMeasured && slot.Height < _area.Height);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();
        _frame.Show(_config.Head);
        _quote.Reload();
        _rates.Reload();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _links.Leave();
        _standsAt = null;
        _opensLight.Detach();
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
    /// [S-18673] Nothing held: a real error (by the one rule, <see cref="OnlineParts.Fault"/>) is the message with Retry in place of
    /// the face; loading, offline and no quote keep the face with "--" (WR-53). True when the message shows.
    /// </summary>
    private bool Fault(FetchStatus status, Action retry)
    {
        var shown = OnlineParts.ShowFault(_fault, status, Glyphs.Stocks, retry);
        _face.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
        if (shown)
        {
            // The bar keeps the name alone.
            _facts = null;
            _old.Visibility = Visibility.Collapsed;
            _frame.Head.Phrase = null;
            _frame.Head.More = string.Empty;
            _frame.Retitle();
        }

        return shown;
    }

    /// <summary>The facts in the body and the bar, <paramref name="problems"/> why an old answer still stands.</summary>
    private void Show(StockFacts facts, IReadOnlyList<string> problems)
    {
        Fault(FetchStatus.Ok, static () => { });
        ToolTipService.SetToolTip(this, facts.Tooltip.Length > 0 ? facts.Tooltip : null);
        _facts = facts;
        _face.Show(facts, problems);
        ToolTipService.SetToolTip(_old, problems.Count > 0 ? string.Join('\n', problems) : null);
        DrawBar();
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
        if (rate is null || held?.Value is not { } shown)
        {
            if (held is null && Fault(_rates.Status, _rates.Refresh))
            {
                return;
            }

            _history = [];
            Show(
                StockFactRules.Nothing(
                    StockStr.Stocks_Rate_One.Format(("code", basis)),
                    StockStr.Stocks_Rate_OneIn.Format(("code", basis), ("quote", quote)),
                    StockFactRules.Pair(locale, basis, quote),
                    string.Empty,
                    held is null ? OnlineParts.Caption(_rates.Status) : Str.Online_Rates_Missing.Text()) with { Pair = true },
                []);
            return;
        }

        var problems = OnlineParts.Problems(held);
        var offset = Now.Offset;
        _history = rate.Days is { } days && days.Count == rate.History.Count
            ? [.. rate.History.Select((v, i) => (PairRate.Noon(days[i], offset), ExchangeRules.Format(v), string.Empty))]
            : [];
        Show(AtInstant(StockFactRules.Rate(locale, rate, shown, Age(held, problems)), InstantCaption.Day), problems);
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
            var company = _config.DisplayName.Trim();
            Show(StockFactRules.Nothing(name, name, name, string.Equals(company, name, StringComparison.OrdinalIgnoreCase) ? string.Empty : company, StockQuoteLines.Caption(status, _config.Symbol)), []);
            return;
        }

        var problems = OnlineParts.Problems(held);
        _ = ShowLogoAsync(_host.IsPreview ? null : quote.Logo);
        var owned = _config.SharesOwned;
        _history = [.. quote.Bars.Select(b =>
        {
            var then = MarketQuote.Price(b.Close, quote.PriceHint);
            var at = DateTimeOffset.FromUnixTimeSeconds(b.Time);
            return StockHolding.Worth(owned, b.Close, quote.Currency) is { } sum
                ? (at, StockHolding.Sum(locale, sum with { Currency = string.Empty }), then)
                : (at, then, string.Empty);
        })];
        Show(AtInstant(StockFactRules.Stock(locale, _config, name, quote, Now, TimeZoneInfo.Local, Age(held, problems)), InstantCaption.DayAndTime), problems);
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
