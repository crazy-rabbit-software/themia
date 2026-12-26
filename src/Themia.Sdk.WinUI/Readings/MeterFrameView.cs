using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Message;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22957] A widget of the weather group on the system widgets' card (<see cref="MeterFrame"/>): a kind reads its data (<see cref="Start"/>,
/// <see cref="Apply"/>, <see cref="Stop"/>) and says what the card shows with <see cref="Show"/>, or with <see cref="ShowNothing"/> why it shows nothing.
/// </summary>
public abstract partial class MeterFrameView : Grid, IWidgetView, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware, IWidgetCorners,
    IWidgetSurfaceAware, IWidgetOpens, IWidgetContextActions
{
    private readonly MeterFrame _frame;
    private readonly MessageView _fault = new();
    private IWidgetSurface? _surface;

    protected MeterFrameView(IWidgetHost host)
    {
        _frame = new MeterFrame(host, () => Titles, this);
        _frame.Message(_fault);
        Children.Add(_frame);
    }

    /// <summary>[S-24540] The card's place on the links, made by a kind that has one (its place, its day); null: it takes no part.</summary>
    protected CardLinks? Linked { get; init; }

    /// <summary>What the title bar says while the user gave no title, the longest first; it may follow the reading.</summary>
    protected abstract IReadOnlyList<string> Titles { get; }

    /// <summary>[S-20056] The body keeps the card's box and stands its parts in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public virtual CardOpen? Opens => null;

    /// <summary>The kind's own lines, then the title bar's.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. Lines, .. _frame.Actions];

    /// <summary>The kind's own lines of the card's menu (Refresh).</summary>
    protected virtual IReadOnlyList<WidgetAction> Lines => [];

    /// <summary>The view is on a card: hear the data. <see cref="Apply"/> follows.</summary>
    protected abstract void Start(Ticker ticker, WidgetConfig config);

    /// <summary>The config as it is now, or another language: read the data by it and <see cref="Show"/>.</summary>
    protected abstract void Apply(WidgetConfig config);

    /// <summary>Let go of what <see cref="Start"/> took; safe to call more than once.</summary>
    protected abstract void Stop();

    /// <summary>[S-21191] What stands before the title (the sky); null: nothing.</summary>
    protected FrameworkElement? Lead { set => _frame.Lead = value; }

    /// <summary>[S-22967] How the icons of the kind's picture are made, by what the kind calls each.</summary>
    protected Func<string?, double, FrameworkElement>? Icons { set => _frame.Picture.Icons = value; }

    /// <param name="problems">Why an old answer still stands, said under the pointer.</param>
    protected void Show(MeterFacts facts, params IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(problems);
        _fault.Hide();
        _frame.Say(false);
        Tip(string.Join('\n', new[] { facts.Tooltip }.Concat(problems).Where(t => t.Length > 0)));
        _frame.Show(facts with { Tooltip = string.Empty });
        Linked?.Say();
    }

    /// <summary>[S-18673] Nothing is held: a real error is the message in the body's place, with its Retry; loading, offline and not set up keep the card, "--" and why.</summary>
    protected void ShowNothing(FetchStatus status, Action retry)
    {
        if (OnlineParts.ShowFault(_fault, status, retry))
        {
            Tip(string.Empty);
            _frame.Say(true);
            return;
        }

        ShowNothing(OnlineParts.Caption(status));
    }

    /// <summary>"--" and <paramref name="why"/>.</summary>
    protected void ShowNothing(string why)
    {
        ArgumentNullException.ThrowIfNull(why);
        var titles = Titles;
        Show(new MeterFacts(titles[0], new MeterWord("--")) { ShortTitles = [.. titles.Skip(1)], Bare = true, Role = ColourRole.TextSecondary, Contexts = why.Length > 0 ? [why] : [], Tooltip = why });
    }

    private void Tip(string tip) => ToolTipService.SetToolTip(this, tip.Length > 0 ? tip : null);

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _config = config;
        _frame.Attach(_surface);
        Linked?.Join(_surface);
        Use(config);
        Start(ticker, config);
        Apply(config);
        _frame.Relabel();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config;
        Use(config);
        Apply(config);
        _frame.Relabel();
    }

    private WidgetConfig? _config;

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        Stop();
        Linked?.Leave();
        _frame.Detach();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <inheritdoc />
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    private void Use(WidgetConfig config)
    {
        if (config is not IHeaded { Head: { } head })
        {
            throw new InvalidOperationException($"{config.GetType().Name} has no title bar (IHeaded)");
        }

        _frame.Use(head, MeterStyle.Bars, ChartLooks.Drawn(config));
    }

    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            Apply(config);
        }

        _frame.Relabel();
    }
}
