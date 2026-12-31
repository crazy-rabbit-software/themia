using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;

namespace Themia.Widget.Battery;

/// <summary>
/// [S-21446] This PC's battery on the meters' card (<see cref="MeterFrame"/>): how long it lasts, its hour behind and its way ahead, mapped by
/// <see cref="BatteryFacts"/> from the hub's battery, its series and its pack. A click opens Windows' Power &amp; battery page ([S-2022]).
/// </summary>
internal sealed partial class BatteryView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetContextActions, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => BatteryModule.Opens;

    private readonly IWidgetHost _host;
    private readonly MeterFrame _frame;
    private readonly WatchSlot<BatteryPower?> _power = new();
    private readonly WatchSlot<BatteryPack?> _pack = new();
    private ISeriesWatch? _series;
    private MeterSpanTrack? _track;
    private IWidgetSurface? _surface;
    private BatteryConfig _config = new();
    private bool _attached;

    /// <summary>[S-11850] A render's battery in place of the hub's, and its charge a reading a second, oldest first.</summary>
    private (bool Read, BatteryPower? Power, BatteryPack? Pack, IReadOnlyList<double> Charge, DateTimeOffset Now)? _held;

    public BatteryView(IWidgetHost host)
    {
        _host = host;
        _frame = new MeterFrame(host, () => BatteryFacts.Titles(Strings.Current), this);
        Children.Add(_frame);
    }

    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, DeskThingLines.Action(_host, DeskThings.Of(Strings.Current, DeskReading.Battery))];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20969] The plate under a figure that warns takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        if (_held is null && _host.System is { } hub)
        {
            // The series is the same reading's history ([S-21442]): the battery's own delivery shows both, so nothing is drawn twice a second.
            _series?.Dispose();
            _series = hub.WatchSeries(SystemInterests.Chart(SystemSource.Battery).Series[0], static _ => { });
            _power.Hold(hub, Sources.Battery, _ => Show());
        }

        ApplyConfig(config);
        _frame.Relabel();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as BatteryConfig ?? new BatteryConfig();
        _track = null;
        _frame.Use(_config.Head, _config.Style, ChartLooks.Drawn(_config));
        Show();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void Detach()
    {
        _attached = false;
        Strings.Changed -= OnLanguage;
        _series?.Dispose();
        _series = null;
        _track = null;
        _pack.Release();
        _power.Release();
        _frame.Detach();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>The battery as its facts; the pack is held only while there is a battery to ask ([S-2506]).</summary>
    private void Show()
    {
        if (!_attached)
        {
            return;
        }

        bool read;
        BatteryPower? power;
        BatteryPack? pack;
        var now = DateTimeOffset.Now;
        if (_held is { } held)
        {
            (read, power, pack, now) = (held.Read, held.Power, held.Pack, held.Now);
        }
        else
        {
            read = _power.HasValue || _host.System is null;
            power = _power.HasValue ? _power.Value : null;
            if (power is { HasBattery: true } && _host.System is { } hub)
            {
                _pack.Hold(hub, Sources.BatteryPack, _ => Show());
            }
            else
            {
                _pack.Release();
            }

            pack = _pack.HasValue ? _pack.Value : null;
        }

        var answer = BatteryAnswer.Of(read, power, pack);
        var facts = BatteryFacts.Of(Strings.Current, answer, new BatteryWords(Strings.Current, answer, now, TimeZoneInfo.Local), Span());
        facts = facts.With(_config, m => BatteryPackRows.Of(Strings.Current, m, pack));
        _frame.Show(facts with { Tooltip = MeterWords.With(facts.Tooltip, facts.Extra) });
    }

    /// <summary>What the charge did over the config's span, only the readings come in since the last time folded.</summary>
    private MeterSpan Span()
    {
        var period = SystemInterests.Chart(SystemSource.Battery).Series[0].Key.PeriodSeconds;
        if (_track?.PeriodSeconds != period)
        {
            // None yet, or [S-24830] read at another cadence.
            _track = null;
        }

        var track = _track ??= new MeterSpanTrack(((ITimeSpan)_config).SpanInForce, period, barSeconds: MeterTiming.ChargeBarSeconds);
        if (_held is { } held)
        {
            track.Take([.. held.Charge], held.Charge.Count);
        }
        else if (_series is { } series && series.Added != track.Added)
        {
            var missing = series.Added < track.Added ? series.Added : series.Added - track.Added;
            track.Take([.. series.History((int)Math.Min(track.Wanted, missing)).Select(p => p.First)], series.Added);
        }

        return track.Read();
    }
}
