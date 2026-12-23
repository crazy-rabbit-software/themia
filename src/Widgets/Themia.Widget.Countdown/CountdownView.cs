using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// Time left until one date the user cares about ([S-6036]): one widget, one target. [C-01]
/// [S-18703] Its one item on the base its Style picks (<see cref="CountdownLayout.Item"/>), or the gauge; no controls.
/// Without a target the card asks to be set up ([S-1862]) and the face is not drawn.
/// </summary>
internal sealed partial class CountdownView : Grid, IWidgetView, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item keeps its base's inset; [S-20720] the gauge its form's, in the card's whole box.</summary>
    public ContentInset Inset => _config.OnBase is null ? ContentInset.None : ContentInset.Of(_config);

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _face.ApplyGround(ground);

    private readonly ItemFace _face;

    private Ticker? _ticker;
    private CountdownConfig _config = new();

    /// <summary>[S-2050] The clock the countdown reads: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private bool _detached;

    public CountdownView(IWidgetHost host)
    {
        _face = new ItemFace(host);
        Children.Add(_face);
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    /// <summary>[S-1109] The reading and the date are worded again in the new language.</summary>
    private void OnLanguage(Locale locale) => Rebuild();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as CountdownConfig ?? new CountdownConfig();
        Rebuild();
    }

    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>The target, its format or the style changed: cadence, base and letters.</summary>
    private void Rebuild()
    {
        if (_detached)
        {
            return;
        }

        // [S-142] Nothing to re-letter means nothing to wake for.
        _ = _tick.Set(_ticker, _config.Target is null ? TimeSpan.Zero : _config.TickInterval, OnTick);
        if (_config.OnBase is null)
        {
            _face.InGauge(CountdownLayout.Gauge(_config, Strings.Current));
        }
        else
        {
            _face.In(_config);
        }

        Refresh();
    }

    private void OnTick()
    {
        if (!_detached)
        {
            Refresh();
        }
    }

    /// <summary>[S-6330] Re-letter the item on every tick.</summary>
    private void Refresh()
    {
        // [S-1862] No target: the card shows its Set up row over this, so draw nothing.
        _face.Visibility = _config.Target is null ? Visibility.Collapsed : Visibility.Visible;
        var now = _clock();
        var locale = Strings.Current;
        if (_config.OnBase is null)
        {
            if (CountdownLayout.Fill(_config, now, locale) is { } fill)
            {
                _face.ShowGauge(fill, []);
            }
        }
        else if (CountdownLayout.Item(_config, now, TimeZoneInfo.Local, locale) is { } item)
        {
            _face.Show(item, new ItemDraw([], CountdownLayout.ItemShape) { Held = CountdownLayout.Held(item) });
        }
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        Strings.Changed -= OnLanguage;
        _tick.Dispose();
    }
}
