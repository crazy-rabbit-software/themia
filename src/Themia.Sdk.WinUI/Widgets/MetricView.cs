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
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-14602] [S-14603] [S-19400]..[S-19404] Every single-metric widget's view (owner, 2026-12-14, WR-89: "Yes, move them"):
/// one item of the item bases, laid out by them and nothing else. Its style picks the base (<see cref="MetricRules.Base"/>: the
/// thin row, the row, the tile; <see cref="ItemFace"/>), the row item with its graph behind or below it
/// (<see cref="ItemGraphFace"/>) or the gauge (<see cref="ItemFace.InGauge"/>); each read is mapped to the base's records by the
/// pure rules (<see cref="MetricRules.Item"/>, <see cref="MetricRules.Graph"/>, <see cref="MetricRules.Gauge"/>). Without a
/// reading the value is "--" and why the item's subtitle ([S-14602]); a reading kept through a failed refresh, or a failure
/// with none, is the status's problem glyph's ([S-15711]); a real failure of an online reading the message base
/// (<see cref="PresentFault"/>). The whole card is one item that lights and opens its kind's source ([S-14705]..[S-14707]).
/// A family subclasses it for its data and hands each read to <see cref="Present"/>; what is drawn, the readings an arrow
/// compares and what a click opens are this base's alone.
/// </summary>
public abstract partial class MetricView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetCorners, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] Its fill reaches the card's edges, its face stands inside it, by its base; [S-20056] a graph keeps the card's box.</summary>
    public ContentInset Inset => DrawnStyle == MetricStyle.Gauge || MetricRules.GraphAt(DrawnStyle) is not null ? ContentInset.None : ContentInset.Of(MetricRules.Base(DrawnStyle));

    private WidgetGround _ground;

    /// <summary>[S-20056] The words over a graph move out to the edges of a transparent card.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        _face?.ApplyGround(ground);
        if (_area.IsMeasured)
        {
            ApplySize(_area);
        }
    }

    private const string Scope = "metrics";

    private readonly IWidgetHost _host;
    private readonly MetricKind _kind;
    private readonly KitStatus _status;

    /// <summary>[S-14705] The card's one item, edge to edge ([S-20520] a row its own height): what lights under the pointer, the base's face inside it.</summary>
    private readonly Border _item = new();
    private readonly ItemLight _light;

    /// <summary>[S-18673] The message in place of the face, for an online reading that failed with nothing held.</summary>
    private readonly MessageView _fault = new() { Margin = default };

    private readonly MetricReadings _readings = new();

    // The face its style draws: a base's (or the gauge) or the row item with its graph; built for the style drawn.
    private ItemFace? _face;
    private ItemGraphFace? _graphed;
    private MetricStyle? _built;

    private MetricShown? _shown;
    private WidgetConfig? _config;

    /// <summary>[S-15712] The config a click opens for in place of the card's: a preview's sample place; null for the card's.</summary>
    private WidgetConfig? _openFor;
    private WidgetArea _area;

    /// <param name="host">The card's host: the status glyph's account link, the launcher a click opens through.</param>
    /// <param name="kind">The kind: its glyph, its history, its name, its gauge and what it opens.</param>
    protected MetricView(IWidgetHost host, MetricKind kind)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _kind = kind ?? throw new ArgumentNullException(nameof(kind));
        _status = new KitStatus(host);
        _light = new ItemLight(_item);
        SizeChanged += (_, _) => Round();
        _item.SizeChanged += (_, _) => Round();
        Children.Add(_item);
        Children.Add(_fault);
        _status.Place(this);
    }

    /// <summary>
    /// [S-18673] An online reading with nothing held: a real error (<see cref="OnlineParts.Fault"/>, by the one rule) is the
    /// message in the problem tone with Retry running <paramref name="retry"/>, in place of the face; loading, offline and no data
    /// keep the face with "--" (owner, 2026-12-10, WR-53). True when the message shows.
    /// </summary>
    protected bool PresentFault(FetchStatus status, Action retry)
    {
        var shown = OnlineParts.ShowFault(_fault, status, _kind.Glyph, retry);
        _item.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
        return shown;
    }

    /// <summary>
    /// [S-5700] The view owns the card's top edge: its one item (the hover fill's border, which clips to its box) is the card's
    /// box, the base's face in it from its top edge as a list's first item stands; the gauge keeps the card's top inset.
    /// </summary>
    public bool OwnsTopEdge => true;

    /// <summary>[S-14603] What history the kind's metric has.</summary>
    protected MetricHistory History => _kind.History;

    /// <summary>
    /// [S-14705] The metric's one item, the card edge to edge: what a family lights as a whole (a drive's card while its
    /// drive is pointed at elsewhere on the view, [S-11903]), so one fill lights it, never two over each other.
    /// </summary>
    protected FrameworkElement Item => _item;

    /// <summary>[S-14603] The trend drawn now (the config's, as the kind can draw it; none on the gauge).</summary>
    protected MetricTrend Trend => _config is IMetricTrend trend && DrawnStyle != MetricStyle.Gauge ? MetricRules.Effective(trend) : MetricTrend.None;

    /// <summary>[S-19400] The style drawn now: the config's, as the kind offers it.</summary>
    protected MetricStyle DrawnStyle => _config is IMetricStyle styled ? MetricRules.Effective(styled) : MetricStyle.ThinRow;

    /// <summary>The metric's name in the current language: the kind's row name unless the family says it otherwise.</summary>
    protected virtual string MetricName => _kind.Name.Text();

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
        _light.Set(false);
        OnDetach();
    }

    /// <summary>The card's box: the base lays its item in it.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        if (_short is { } drawn && drawn != Short(DrawnStyle))
        {
            Draw();
        }

        _face?.Size(area);
        if (_graphed is not null)
        {
            GraphEdges.Size(_graphed, area, _ground);
        }
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        _corners = corners;
        Round();
    }

    private CornerRadius _corners;

    /// <summary>[S-20520] The item's foot takes the card's corners only where it is the card's foot.</summary>
    private void Round()
        => _item.CornerRadius = _item.ActualHeight < ActualHeight - LayoutMath.Tolerance ? new CornerRadius(_corners.TopLeft, _corners.TopRight, 0, 0) : _corners;

    /// <summary>[S-14707] Enter opens the source while the card has the keyboard; nothing else is the metric's.</summary>
    public bool HandleKey(WidgetKey key) => key == WidgetKey.Enter && Open();

    /// <summary>Hold the family's data for <paramref name="config"/>, presenting what it holds at once.</summary>
    protected abstract void OnAttach(Ticker ticker, WidgetConfig config);

    /// <summary>A changed config: what the data is about may differ (another place, drive, host).</summary>
    protected abstract void OnApply(WidgetConfig config);

    /// <summary>Let go of the data. Safe twice.</summary>
    protected abstract void OnDetach();

    /// <summary>
    /// [S-14603] The readings an arrow compares are this metric's: another place, drive, adapter or host starts them again.
    /// A family calls it when what its data is about changes.
    /// </summary>
    protected void Restart() => _readings.Clear();

    /// <summary>
    /// [S-15712] A preview's sample stands somewhere the card's config does not say (the sample place): a click opens, and the
    /// item lights, for <paramref name="config"/> until the card's config changes.
    /// </summary>
    protected void OpenFor(WidgetConfig config)
    {
        _openFor = config ?? throw new ArgumentNullException(nameof(config));
        Draw();
    }

    /// <summary>[S-19401] Put one read on the item: its value, its trend and its state.</summary>
    protected void Present(MetricShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        _shown = shown;
        if (shown.Value.Number is not null)
        {
            _readings.Add(shown.Reading, shown.Value);
        }

        Draw();
    }

    /// <summary>Another language: the family writes its value again, the item its name.</summary>
    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            OnApply(config);
        }

        Draw();
    }

    /// <summary>Debug renders: a preview's made-up history and arrow over the read shown ([S-14605]); nothing in a release.</summary>
    partial void PreviewTrend(ref MetricShown shown, ref MetricStyle style, ref MetricTrend trend);

    /// <summary>[S-19401] Map the read to its base's records and hand them to the base; it lays them out.</summary>
    private void Draw()
    {
        var shown = _shown ?? new MetricShown(MetricValue.Unread);
        var style = DrawnStyle;
        var trend = Trend;
        PreviewTrend(ref shown, ref style, ref trend);
        Build(style);

        // [S-19846] The tile: its short title where the read states one, and no detail (its 110 would cut both).
        // [S-20749] Nor does any other card narrower than the one its sentence stands whole in.
        _short = shown.TileName is null ? null : Short(style);
        var name = (_short == true ? shown.TileName : null) ?? shown.Name ?? MetricName;
        var direction = shown.Direction ?? MetricRules.Direction(_readings.Previous, shown.Value);
        // [S-19844] The thin row is one line: its title and value, never a reading's detail (why still stands there without one).
        var item = MetricRules.Item(_kind, style is MetricStyle.ThinRow or MetricStyle.Tile ? shown with { Detail = null } : shown, name, MetricRules.Arrow(trend, direction));
        // [S-19407] A reading's room held to the kind's widest (WR-15): the arrow and the figure never move as it runs; "--" and
        // why take their own (the least width holds them, not both at once).
        var draw = new ItemDraw([], MetricRules.Shape) { Held = shown.Value.Available ? MetricRules.Widest(_kind) : null };
        if (_graphed is not null)
        {
            var (type, slots) = Looks(shown);
            _graphed.Show([item], draw, [MetricRules.Graph(_kind, shown, type, slots)]);
        }
        else if (_face is not null)
        {
            // The gauge stands one inset under the card's top edge, as on a card that gives it the inset.
            _item.Padding = new Thickness(0, style == MetricStyle.Gauge ? FamilySpace.Inset : 0, 0, 0);
            if (style == MetricStyle.Gauge)
            {
                _face.InGauge(MetricRules.Gauge(_kind));
                _face.ShowGauge(MetricRules.Gauge(_kind, shown, name), []);
                ToolTipService.SetToolTip(_face, item.Tooltip);
            }
            else if (_config is IMetricStyle styled)
            {
                _face.In(styled);
                _face.Show(item, draw);
                ToolTipService.SetToolTip(_face, null);
            }
        }

        // [S-14602] A reading kept through a failed refresh stays, and the status's problem glyph says so.
        _status.Show(shown.Problems, busy: false);
        _light.Set(Opens is not null);
    }

    /// <summary>[S-20749] Whether the title drawn is the read's short one; null where it has none, so no size changes it.</summary>
    private bool? _short;

    private bool Short(MetricStyle style)
        => style == MetricStyle.Tile
            || (_area.IsMeasured && _config is { } config && _area.Width + LayoutMath.Tolerance < MetricRules.SizingOf(config).Natural.Width);

    /// <summary>[S-14703] [S-14711] The graph's chart type (the config's, as its kind offers it) and the points its span holds.</summary>
    private (ChartType Type, int Slots) Looks(MetricShown shown)
        => (_config is IChartLooks looks ? ChartLooks.Effective(looks) : ChartType.Area, shown.Slots ?? MetricRules.LinePoints);

    /// <summary>[S-19400] The face <paramref name="style"/> draws, built when the style changes: the base's, or the row item with its graph.</summary>
    private void Build(MetricStyle style)
    {
        if (_built == style)
        {
            return;
        }

        _built = style;

        if (MetricRules.GraphAt(style) is { } at)
        {
            _face = null;
            _graphed = new ItemGraphFace(_host, at);
            _graphed.List.LightsItems = false;
            _graphed.Margin = default;
            _item.Child = _graphed;
        }
        else if (_face is null)
        {
            _graphed = null;
            _face = new ItemFace(_host);
            _face.ApplyGround(_ground);
            _face.List.Margin = default;
            _item.Child = _face;
        }

        if (_area.IsMeasured)
        {
            ApplySize(_area);
        }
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
