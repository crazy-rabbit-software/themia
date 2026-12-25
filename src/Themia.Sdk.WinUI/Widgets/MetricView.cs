using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Facts;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21960] Every single-metric widget's view: the one card (<see cref="FactPanel"/>) in the widget's whole box, no title bar and no glyph
/// before the name. A family subclasses it for its data and hands each read to <see cref="Present"/> as a record (<see cref="FactCard"/>);
/// what of it stands, and where, is the plan's alone. <see cref="Reach"/> says what this box may show at most, so a family asks its feeds for
/// that and nothing else ([S-21971]). Without a reading the figure is "--" and why the context; a real failure of an online reading is the
/// message base (<see cref="PresentFault"/>). The whole card is one item that lights and opens its kind's source ([S-14705]..[S-14707]).
/// </summary>
public abstract partial class MetricView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetCorners, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware
{
    private const string Scope = "metrics";

    private readonly IWidgetHost _host;
    private readonly MetricKind _kind;

    /// <summary>[S-14705] The card's one item, edge to edge: what lights under the pointer, the card's parts inside it.</summary>
    private readonly Border _item = new();
    private readonly ItemLight _light;
    private readonly FactPanel _panel = new();

    /// <summary>[S-22611] A system family's card: the meters' own, in place of the panel; null: the panel's.</summary>
    private readonly MeterFrame? _meter;
    private readonly HeadConfig _head = new();

    /// <summary>[S-21978] The ground a figure that warns brings on a transparent card, under everything.</summary>
    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius), IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <summary>[S-18673] The message in place of the face, for an online reading that failed with nothing held.</summary>
    private readonly MessageView _fault = new() { Margin = default };

    private FactCard? _card;
    private WidgetConfig? _config;

    /// <summary>[S-15712] The config a click opens for in place of the card's: a preview's sample place; null for the card's.</summary>
    private WidgetConfig? _openFor;
    private WidgetGround _ground;
    private bool _attached;

    /// <param name="host">The card's host: the launcher a click opens through.</param>
    /// <param name="kind">The kind: its class, its names, its style and what it opens.</param>
    /// <param name="meter">[S-22611] Whether it is a system fact, on the meters' card.</param>
    protected MetricView(IWidgetHost host, MetricKind kind, bool meter = false)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _kind = kind ?? throw new ArgumentNullException(nameof(kind));
        if (meter)
        {
            _meter = new MeterFrame(host, () => Titles, this);
        }

        _item.Child = _panel;
        _light = new ItemLight(_item);
        Children.Add(_plate);
        Children.Add(_item);
        if (_meter is not null)
        {
            _item.Visibility = Visibility.Collapsed;
            Children.Add(_meter);
        }

        Children.Add(_fault);
    }

    /// <summary>[S-21960] The plan keeps its own inset and draws to the card's edges, so nothing is given back.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] The card's top edge is the view's: the plan is laid in the whole box.</summary>
    public bool OwnsTopEdge => _meter is null;

    /// <summary>[S-21971] What a card this large may show at most; nothing before its size is known.</summary>
    protected FactReach Reach { get; private set; }

    /// <summary>
    /// [S-14705] The metric's one item, the card edge to edge: what a family lights as a whole (a drive's card while its
    /// drive is pointed at elsewhere on the view, [S-11903]), so one fill lights it, never two over each other.
    /// </summary>
    protected FrameworkElement Item => _meter is { } frame ? frame : _item;

    private IReadOnlyList<string> Titles => _card is { } card ? [.. FactMeter.Names(card)] : [_kind.Label.Text()];

    /// <summary>The kind it is.</summary>
    protected MetricKind Kind => _kind;

    /// <summary>[S-14706] What a click opens: the kind's source for the card's config; null for a kind with none or none now.</summary>
    public CardOpen? Opens => (_openFor ?? _config) is { } config && _kind.Opens is { } open ? open.Target(config) : null;

    /// <summary>[S-14707] The card menu's own lines: the line that opens the source first, then the family's.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => _kind.Opens is { } open && Opens is not null
            ? [new WidgetAction(Glyphs.Open, open.Label.Text(), () => Open()), .. OwnActions]
            : OwnActions;

    /// <summary>The family's own lines on the card menu (Refresh, where the source has one).</summary>
    protected virtual IReadOnlyList<WidgetAction> OwnActions => [];

    /// <summary>[S-14707] A click takes the keyboard only where Enter opens something.</summary>
    public bool WantsKeys => Opens is not null;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _config = config;
        _attached = true;
        _meter?.Attach(null);
        Draw();
        OnAttach(ticker, config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config;
        _openFor = null;
        OnApply(config);
        Draw();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _attached = false;
        _light.Set(false);
        _meter?.Detach();
        OnDetach();
    }

    /// <summary>[S-21971] The card's box: what it may show changes with it, and the family asks for more or lets go.</summary>
    public void ApplySize(WidgetArea area)
    {
        if (!area.IsMeasured)
        {
            return;
        }

        _meter?.Size(area);
        
            // A system fact says one line and its own graph, so it asks nothing else of the hub (WR-181).
            var reach = _meter is null ? FactReach.Of(_kind.Class, area.Width, area.Height) : new FactReach(Context: true, Rows: false, Causes: false, Graph: true, Other: false, Wide: false);
        if (reach != Reach)
        {
            Reach = reach;
            if (_attached && _config is { } config)
            {
                OnApply(config);
            }
        }
    }

    /// <summary>[S-20056] On a transparent card the plan keeps no inset at the sides.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        Draw();
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        _item.CornerRadius = corners;
        if (_meter is { } frame)
        {
            frame.Corners = corners;
        }
    }

    /// <summary>[S-14707] Enter opens the source while the card has the keyboard; nothing else is the metric's.</summary>
    public bool HandleKey(WidgetKey key) => key == WidgetKey.Enter && Open();

    /// <summary>Hold the family's data for <paramref name="config"/>, presenting what it holds at once.</summary>
    protected abstract void OnAttach(Ticker ticker, WidgetConfig config);

    /// <summary>
    /// A changed config (another place, drive, host), another language or another <see cref="Reach"/>: hold the data the card shows now, let go
    /// of what it does not, and present what is held.
    /// </summary>
    protected abstract void OnApply(WidgetConfig config);

    /// <summary>Let go of the data. Safe twice.</summary>
    protected abstract void OnDetach();

    /// <summary>
    /// [S-15712] A preview's sample stands somewhere the card's config does not say (the sample place): a click opens, and the
    /// item lights, for <paramref name="config"/> until the card's config changes.
    /// </summary>
    protected void OpenFor(WidgetConfig config)
    {
        _openFor = config ?? throw new ArgumentNullException(nameof(config));
        Draw();
    }

    /// <summary>[S-21960] Put one read on the card.</summary>
    protected void Present(FactCard card)
    {
        _card = card ?? throw new ArgumentNullException(nameof(card));
        Draw();
    }

    /// <summary>
    /// [S-18673] An online reading with nothing held: a real error (<see cref="OnlineParts.Fault"/>, by the one rule) is the
    /// message in the problem tone with Retry running <paramref name="retry"/>, in place of the face; loading, offline and no data
    /// keep the face with "--" (owner, 2026-12-10, WR-53). True when the message shows.
    /// </summary>
    protected bool PresentFault(FetchStatus status, Action retry)
    {
        // [S-22530] The card has no title bar.
        _fault.Subject = _kind.Label.Text();
        var shown = OnlineParts.ShowFault(_fault, status, retry);
        var item = shown ? Visibility.Collapsed : Visibility.Visible;
        if (item != _item.Visibility)
        {
            // The plate goes and comes with the face.
            _item.Visibility = item;
            Draw();
        }

        return shown;
    }

    /// <summary>Another language: the family says its fact again.</summary>
    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            OnApply(config);
        }

        Draw();
    }

    private void Draw()
    {
        // [S-21969] Before the first read of a source that is always there: "--", and nothing is said yet.
        var card = _card ?? MetricRules.Unread(_kind, null);

        if (_meter is { } frame)
        {
            frame.Ground = _ground;
            frame.Use(_head, (_config as IMeterStyle)?.Style ?? MeterStyle.Bars);
            frame.Show(FactMeter.Of(card, _config is IMetricStyle));
            return;
        }

        // On its plate everything stands as on a card.
        var bare = _ground == WidgetGround.Transparent;
        var plate = bare && _item.Visibility == Visibility.Visible ? card.Plate : null;
        _plate.Visibility = plate is null ? Visibility.Collapsed : Visibility.Visible;
        if (plate is { } role)
        {
            _plate.Background = Family.Brush(role);
        }

        _panel.Show(card with { Sign = _kind.Glyph }, bare && plate is null, MetricRules.IsGauge(_config));
        var tip = card.Tooltip;
        if (!string.Equals(ToolTipService.GetToolTip(_item) as string, tip, StringComparison.Ordinal))
        {
            ToolTipService.SetToolTip(_item, tip);
        }

        _light.Set(Opens is not null);
    }

    /// <summary>[S-14706] [S-14707] Open the source through the host's launcher; said in the log where nothing opened.</summary>
    private bool Open()
    {
        if (Opens is not { } target)
        {
            return false;
        }

        var outcome = _host.Launcher.OpenCard(target);
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn(Scope, $"{_kind.Id}: opening its source opened nothing ({outcome})");
        }

        return true;
    }
}
