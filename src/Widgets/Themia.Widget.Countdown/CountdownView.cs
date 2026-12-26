using Themia.Core.Links;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Timers;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// Time left until one date the user cares about ([S-6036]): one widget, one target. [C-01]
/// [S-21530] On the timers' frame (<see cref="TimeFrameView"/>, <see cref="CountdownShown"/>), its name in the title bar; no controls.
/// Without a target the card asks to be set up ([S-1862]) and the face is not drawn.
/// </summary>
internal sealed partial class CountdownView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The frame keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20164] The title bar's own commands.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Head.Actions;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    private readonly TimeFrameView _frame;

    /// <summary>[S-24530] The card is the day it counts to.</summary>
    private readonly CardLinks _linked;
    private IWidgetSurface? _surface;

    private Ticker? _ticker;
    private CountdownConfig _config = new();

    /// <summary>[S-2050] The clock the countdown reads: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private bool _detached;

    public CountdownView(IWidgetHost host)
    {
        _frame = new TimeFrameView(host, () => _config.Label, Rename);
        Children.Add(_frame);
        _linked = new CardLinks(
            this, () => [LinkTie.It(LinkTopics.HoveredDate, _config.Target is { } target ? LinkKeys.Day(target) : null)], LinkTopics.HoveredDate);
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _linked.Join(_surface);
        ApplyConfig(config);
    }

    /// <summary>[S-1109] The reading and the date are worded again in the new language.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Head.Relabel();
        Rebuild();
    }

    /// <summary>[S-6037] A title typed in the bar is the countdown's name, as long as one may be.</summary>
    private void Rename(string title) => _config.Label = title.Length <= CountdownConfig.MostLabel ? title : title[..CountdownConfig.MostLabel].TrimEnd();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as CountdownConfig ?? new CountdownConfig();
        Rebuild();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    /// <summary>The target, its format or the title bar changed.</summary>
    private void Rebuild()
    {
        if (_detached)
        {
            return;
        }

        _frame.Use(_config.Head);
        _linked.Say();
        Refresh();
    }

    private void OnTick()
    {
        if (!_detached)
        {
            Refresh();
        }
    }

    /// <summary>[S-6330] Word it again on every tick, and tick as often as what it says then changes.</summary>
    private void Refresh()
    {
        var now = _clock();

        // [S-142] Nothing to re-letter means nothing to wake for.
        _ = _tick.Set(_ticker, CountdownShown.Tick(_config, now), OnTick);

        // [S-1862] No target: the card shows its Set up message in this view's place.
        if (CountdownShown.Of(_config, now, TimeZoneInfo.Local, Strings.Current) is { } shown)
        {
            _frame.Show(shown);
            AutomationProperties.SetName(this, shown.Tooltip);
        }
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _linked.Leave();
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _tick.Dispose();
    }
}
