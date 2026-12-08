using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Stock;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11160] One instrument's price as one item of the item base (<see cref="ItemFace"/>, as the battery's; <see cref="StockLayout"/>):
/// the markets glyph, the instrument's name, the day's change as its line (secondary while the price rises or holds, Critical
/// while it falls, no green, [S-6706]; the session after it where the config asks, [S-11800]) and the price with its currency
/// at its end. The holding and the extended-hours print are fact rows under the item where the config has them ([S-2777],
/// [S-1308]). With no quote the face stays, "--" and why ([S-12813]). The chart is the history atom's; both read one quote
/// through <see cref="SkyFeed{TWant, T}"/>.
/// </summary>
internal sealed partial class StockView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions
{
    /// <inheritdoc />
    public CardOpen? Opens => _config.Page();

    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end: the one stale rule, no age.</summary>
    private readonly KitStatus _mark;
    private readonly ItemFace _face;
    private readonly OpensLight _opensLight;

    /// <summary>[S-2777] [S-1308] The holding and the extended print: fact rows under the item, each at its optimal.</summary>
    private readonly StackPanel _facts = new();
    private readonly RowBlock _holdingRow = new(RowKind.Fact, lead: 0);
    private readonly RowBlock _extendedRow = new(RowKind.Fact, lead: 0);

    private readonly SkyFeed<QuoteInterest, TickerQuote> _feed;
    private StockConfig _config = new();
    private IWidgetSurface? _surface;
    private WidgetArea _area;

    public StockView(IWidgetHost host)
    {
        FollowInstants();
        _mark = new KitStatus(host);
        _feed = new(
            () => new(h => host.Quotes.Updated += h, h => host.Quotes.Updated -= h, host.Quotes.Key, host.Quotes.Quote, host.Quotes.Show),
            () => _config.Interest(),
            Render);
        _face = new ItemFace(host);
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        _holdingRow.Height = row;
        _extendedRow.Height = row;
        _facts.Children.Add(_holdingRow);
        _facts.Children.Add(_extendedRow);

        // [S-11161] The item at its one height from the card's top edge (the card gives the inset over the view, the list reaches
        // back over it), the rows from right under it.
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(StockLayout.Sizing(new StockConfig()).Natural.Height - FamilySpace.Inset) });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        SetRow(_facts, 1);
        Children.Add(_face);
        Children.Add(_facts);
        _mark.Place(this);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true && Opens is not null);
    }

    /// <summary>[S-1311] Refresh: the network now, past the cache and any back-off.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        _config.EffectiveSymbol.Length == 0 ? [] : [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();

        // [S-1311] The session follows the clock, not the refresh: with a 30-minute refresh it must still
        // say "Market closed" at the bell. A render, never a fetch.
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        _opensLight.Attach();
        ApplyConfig(config);
        _links.Join(_surface?.Links);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>The box: the item keeps its one size; the holding's row says its move from 300 wide.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _face.Size(area with { Height = RowDefinitions[0].Height.Value });
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as StockConfig ?? new StockConfig();
        _feed.Reload();
    }

    public void Detach()
    {
        _links.Leave();
        _standsAt = null;
        _opensLight.Detach();
        _feed.Detach();
    }

    private void Render()
    {
        var name = StockLayout.Name(_config);
        if (name.Length == 0)
        {
            name = StockStr.Widget_Stocks_Label.Text();
        }

        // [S-11161] A row each the config has, the same with or without a value to show in it.
        _holdingRow.Visibility = _config.SharesOwned is not null ? Visibility.Visible : Visibility.Collapsed;
        _extendedRow.Visibility = _config.WantsPrePost ? Visibility.Visible : Visibility.Collapsed;

        if (_feed.Held is not { Value: { } quote } held)
        {
            // [S-12813] The face stays: "--", why its line (not set up says nothing: the card's Set up row says it).
            _mark.Clear();
            var status = _feed.Want is null ? StockQuoteLines.Unasked(_config) : _feed.Status;
            var nothing = StockLayout.Nothing(name, StockQuoteLines.Caption(status, _config.Symbol));
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            _face.Show(nothing, new ItemDraw([], StockLayout.Shape));
            if (_config.SharesOwned is { } owned)
            {
                _holdingRow.Show(StockHolding.Held(Strings.Current, owned), "—");
            }

            _extendedRow.Show(Str.Stocks_ExtendedHours.Text(), "—");
            return;
        }

        _mark.Show(OnlineParts.Problems(held), busy: false);
        var now = DateTimeOffset.Now;
        var price = MarketQuote.Price(quote.Price, quote.PriceHint);
        var phase = MarketQuote.Phase(quote.Sessions, now);
        var extended = _config.WantsPrePost
            ? MarketQuote.CurrentExtended(MarketQuote.ExtendedQuotesOf(quote.Bars, quote.Sessions, quote.Price), phase)
            : null;
        ShowHolding(quote);
        var extendedShown = ShowExtended(quote, extended, phase, now);

        // [S-11800] The session after the change where the config asks for it, unless the extended print's row names it already.
        var session = !_config.ShowsSession || extendedShown ? string.Empty : MarketQuote.SessionLine(phase);

        // [S-11912] At a moment pointed at on a history of this symbol: the price then, the moment its line.
        var item = StockLayout.Item(name, price, quote.Currency, quote.ChangePercent, session, PriceAtInstant(quote));

        // [S-1309] The session names the exchange's zone, so "closed" reads against its clock.
        var label = MarketQuote.PhaseLabel(phase);
        var tip = label.Length == 0 ? item.Tooltip : StockStr.WidgetsC_Stocks_PhaseTooltip.Format(("phase", label), ("zone", ExchangeTime.ZoneNote(quote.ZoneName)));
        var full = _config.DisplayName.Trim();
        ToolTipService.SetToolTip(this, full.Length > 0 && full != name ? $"{full} · {tip}" : tip);
        _face.Show(item, new ItemDraw([], StockLayout.Shape));
    }

    /// <summary>
    /// [S-2777] The holding's row: "10 held" and what they are worth now with how much that moved over the
    /// period, in the quote's currency ("4,202.68 USD +82.68"; the move from 300 wide). The dash where
    /// there is nothing to price it.
    /// </summary>
    private bool ShowHolding(TickerQuote quote)
    {
        var locale = Strings.Current;
        if (_config.SharesOwned is not { } owned)
        {
            return false;
        }

        if (StockHolding.Worth(owned, quote.Price, quote.Currency) is not { } worth)
        {
            _holdingRow.Show(StockHolding.Held(locale, owned), "—");
            return false;
        }

        var move = StockHolding.Change(owned, quote.Price, quote.ChangePercent, quote.Currency);
        _holdingRow.Show(StockHolding.Held(locale, owned), StockHolding.Value(locale, worth, move, _area.IsMeasured ? _area.Width : 0));
        return true;
    }

    /// <summary>[S-1308] The extended print's row: "After hours · 16:42" and "412.10 −0.36%"; the dash while there is none.</summary>
    private bool ShowExtended(TickerQuote quote, ExtendedPrint? print, MarketPhase phase, DateTimeOffset now)
    {
        if (print is not { } p)
        {
            _extendedRow.Show(Str.Stocks_ExtendedHours.Text(), "—");
            return false;
        }

        var name = phase == MarketPhase.Pre || (phase != MarketPhase.Post && quote.Sessions.Pre is { } pre && p.At >= pre.Start && p.At < pre.End)
            ? Str.Stocks_PreMarket.Text()
            : Str.Stocks_AfterHours.Text();
        var at = ExchangeTime.Label(p.At, quote.ExchangeOffset, QuoteRange.Day, now.Offset);
        _extendedRow.Show($"{name} · {at}", $"{MarketQuote.Price(p.Price, quote.PriceHint)} {MarketQuote.ChangePercent(p.ChangePercent)}");
        return true;
    }
}
