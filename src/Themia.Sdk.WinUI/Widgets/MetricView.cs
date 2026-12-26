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
/// [S-21960] Every single-metric widget's view: the meters' card (<see cref="MeterFrame"/>). A family subclasses it for its data and hands each read to <see cref="Present"/> as a record (<see cref="FactCard"/>);
/// what of it stands, and where, is that card's alone. <see cref="Reach"/> says what the card may show at most, so a family asks its feeds for
/// that and nothing else ([S-21971]). Without a reading the figure is "--" and why the context; a real failure of an online reading is the
/// message base (<see cref="PresentFault"/>). The whole card is one item that lights and opens its kind's source ([S-14705]..[S-14707]).
/// </summary>
public abstract partial class MetricView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetCorners, IWidgetInset, IWidgetGroundAware, IWidgetSurfaceAware
{
    private const string Scope = "metrics";

    private readonly IWidgetHost _host;
    private readonly MetricKind _kind;

    /// <summary>[S-22611] The meters' own card.</summary>
    private readonly MeterFrame _frame;
    private readonly HeadConfig _head = new();

    /// <summary>[S-18673] The message in place of the face, for an online reading that failed with nothing held.</summary>
    private readonly MessageView _fault = new();

    private FactCard? _card;
    private WidgetConfig? _config;

    /// <summary>[S-15712] The config a click opens for in place of the card's: a preview's sample place; null for the card's.</summary>
    private WidgetConfig? _openFor;

    /// <summary>[S-24303] The names the frame was last laid with; null: lay it again (a config, a language, a message came or went).</summary>
    private IReadOnlyList<string>? _laid;

    /// <param name="host">The card's host: the launcher a click opens through.</param>
    /// <param name="kind">The kind: its class, its names, its style and what it opens.</param>
    protected MetricView(IWidgetHost host, MetricKind kind)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _kind = kind ?? throw new ArgumentNullException(nameof(kind));
        _frame = new MeterFrame(host, () => Titles, this);
        _frame.Message(_fault);
        Children.Add(_frame);
    }

    /// <summary>[S-21960] The card keeps its own inset and draws to the card's edges, so nothing is given back.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-21971] What the card may show, the same at every size, so its first box asks for nothing new (that dropped a sample shown before it, [S-23981]).</summary>
    protected static FactReach Reach => FactReach.Card;

    /// <summary>
    /// [S-14705] The metric's one item, the card edge to edge: what a family lights as a whole, so one fill lights it, never two
    /// over each other.
    /// </summary>
    protected FrameworkElement Item => _frame;

    /// <summary>[S-24540] The card's place on the links, made by a family that has one (its place, its day); null: it takes no part, or by its feed.</summary>
    protected CardLinks? Linked { get; init; }

    /// <summary>The card it stands on; null off one.</summary>
    protected IWidgetSurface? Surface { get; private set; }

    public void Bind(IWidgetSurface surface) => Surface = surface;

    private IReadOnlyList<string> Titles => _card is { } card ? [.. FactMeter.Names(card)] : [_kind.Label.Text()];

    /// <summary>The kind it is.</summary>
    protected MetricKind Kind => _kind;

    /// <summary>[S-14706] What a click opens: the kind's source for the card's config; null for a kind with none or none now.</summary>
    public CardOpen? Opens => (_openFor ?? _config) is { } config && _kind.Opens is { } open ? open.Target(config) : null;

    /// <summary>[S-14707] The card menu's own lines, the family's (Refresh, where the source has one). A click opens the source: no line says it again ([S-23694]).</summary>
    public virtual IReadOnlyList<WidgetAction> ContextActions => [];

    /// <summary>[S-14707] A click takes the keyboard only where Enter opens something.</summary>
    public bool WantsKeys => Opens is not null;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _config = config;
        _frame.Attach(null);
        Linked?.Join(Surface);
        _laid = null;
        Draw();
        OnAttach(ticker, config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config;
        _openFor = null;
        OnApply(config);
        _laid = null;
        Draw();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        Linked?.Leave();
        OnDetach();
    }

    /// <summary>The card's box.</summary>
    public void ApplySize(WidgetArea area)
    {
        if (area.IsMeasured)
        {
            _frame.Size(area);
        }
    }

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20969] The plate under a figure that warns takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    /// <summary>[S-14707] Enter opens the source while the card has the keyboard; nothing else is the metric's.</summary>
    public bool HandleKey(WidgetKey key) => key == WidgetKey.Enter && Open();

    /// <summary>Hold the family's data for <paramref name="config"/>, presenting what it holds at once.</summary>
    protected abstract void OnAttach(Ticker ticker, WidgetConfig config);

    /// <summary>
    /// A changed config (another place, drive, host) or another language: hold the data the card shows now, let go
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
        _laid = null;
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
        var shown = OnlineParts.ShowFault(_fault, status, retry);
        if (shown != _saying)
        {
            _saying = shown;
            _laid = null;
            _frame.Say(shown);
        }

        return shown;
    }

    private bool _saying;

    /// <summary>Another language: the family says its fact again.</summary>
    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            OnApply(config);
        }

        _laid = null;
        Draw();
    }

    private void Draw()
    {
        // [S-21969] Before the first read of a source that is always there: "--", and nothing is said yet.
        var card = _card ?? MetricRules.Unread(_kind, null);

        // [S-24303] A reading moves no part of the card: its title bar and its rooms are laid for a config and a name, not every second.
        var names = Titles;
        if (_laid is null || !_laid.SequenceEqual(names))
        {
            _laid = names;
            _frame.Use(_head, (_config as IMeterStyle)?.Style ?? MeterStyle.Bars, ChartLooks.Drawn(_config));
        }

        _frame.Show(FactMeter.Of(card, _config is IMetricStyle));
        Linked?.Say();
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
