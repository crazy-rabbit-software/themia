using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.ExchangeRate;

namespace Themia.App.Widgets;

/// <summary>
/// [S-5140] [S-11150] The ECB's reference rate of one pair as one item of the item base (<see cref="ItemFace"/>, as the
/// battery's; <see cref="RatesLayout"/>): the exchange glyph, the pair, the day's change (Critical while the rate falls, no
/// green, [S-6706]) and the rate at its end. Which day's rate it is stands on its hover ([S-12481]). Its 90 days are the
/// history atom's. With no rate the face stays, "--" and why ([S-12813]).
/// </summary>
internal sealed partial class ExchangeRateView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetContextActions
{
    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end: the one stale rule, no age.</summary>
    private readonly KitStatus _mark;

    private readonly ItemFace _face;

    /// <summary>[S-11171] The rates table the background sync keeps, followed as every sky and money atom follows its answer.</summary>
    private readonly SkyFeed<RatesInterest, RateTable> _feed;

    private IWidgetSurface? _surface;
    private ExchangeRateConfig _config = new();
    private bool _detached;

    public ExchangeRateView(IWidgetHost host)
    {
        FollowInstants();
        _mark = new KitStatus(host);
        _feed = new(() => SkyFeeds.Rates(host.Rates), () => new RatesInterest(OnlineCadence.Rates), Render);
        _face = new ItemFace(host);
        Children.Add(_face);
        _mark.Place(this);
    }

    public IReadOnlyList<WidgetAction> ContextActions =>
        [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;

        // Only the rate's day and the problem glyph move between fetches; a minute is fine enough for them.
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        ApplyConfig(config);
        _links.Join(_surface?.Links);
    }

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
    }

    /// <summary>The base or the quote: drawn from the one table in hand.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ExchangeRateConfig ?? new ExchangeRateConfig();
        _feed.Reload();
    }

    /// <summary>The box only: the item keeps its one size.</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var held = _feed.Held;
        var rate = held?.Value is { } table ? ExchangeRules.Cross(table, _config.EffectiveBase, _config.EffectiveQuote) : null;

        // [S-5145] [S-12813] No table yet: how the sync went; the latest day lacks one of the two: said. The face stays.
        if (rate is null || held?.Value is not { } shown)
        {
            _mark.Clear();
            var why = held is null ? OnlineParts.Caption(_feed.Status) : Str.Online_Rates_Missing.Text();
            var nothing = RatesLayout.Nothing(_config.EffectiveBase, _config.EffectiveQuote, why);
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            _face.Show(nothing, new ItemDraw([], RatesLayout.Shape));
            return;
        }

        // [S-5146] [S-12481] Which day's rate this is: the line where there is no change, and the hover.
        _mark.Show(OnlineParts.Problems(held), busy: false);
        var day = ExchangeRateStr.Online_Rates_Fix.Format(("date", LocaleFormat.Date(shown.Latest.Date, DateStyle.MonthDay)));

        // [S-11912] At a moment pointed at on a history of this pair: that day's rate, the day its line.
        var item = RatesLayout.Item(rate, day, RateAtInstant(rate));
        ToolTipService.SetToolTip(this, ExchangeRateStr.Online_Rates_FixTooltip.Format(("date", LocaleFormat.Date(shown.Latest.Date, DateStyle.Long))));
        _face.Show(item, new ItemDraw([], RatesLayout.Shape));
    }

    public void Detach()
    {
        _detached = true;
        _links.Leave();
        _standsAt = null;
        _feed.Detach();
    }
}
