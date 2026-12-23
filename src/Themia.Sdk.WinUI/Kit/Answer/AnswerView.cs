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
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21180] [S-21188] A card of the weather group (the weather, the rain, the air, the sun, the moon): the lists' title bar over an
/// <see cref="AnswerFace"/>, the message in place of both, the card's light. A kind derives its view from it, reads its data
/// (<see cref="Start"/>, <see cref="Apply"/>, <see cref="Stop"/>) and says what the card shows with <see cref="Show"/>.
/// </summary>
public abstract partial class AnswerView : Grid, IWidgetView, IWidgetSizeAware, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware,
    IWidgetSurfaceAware, IWidgetOpens, IWidgetContextActions
{
    private readonly HeadFrame _frame = new(ownsTopEdge: true);
    private readonly MessageView _message = new();
    private readonly OpensLight _light;
    private WidgetArea _area;
    private WidgetGround _ground;
    private string? _stale;

    /// <param name="host">The widget's host.</param>
    /// <param name="title">The bar's title while the user gave none: the subject, never the reading.</param>
    protected AnswerView(IWidgetHost host, Func<string> title)
    {
        _frame.Titled(title);
        _frame.Head.Searchable = false;
        _frame.Least(
            () =>
            {
                var least = AnswerPlan.Least(HeadLayout.NaturalBand);
                return new HeadItem(least.Width, least.Height, Own: true);
            },
            host,
            always: true);
        Body.Children.Add(Face);
        _frame.Add(Body);
        _frame.Message(_message);
        _frame.BodySized = Lay;
        Children.Add(_frame);
        _light = new OpensLight(this, () => Surface?.EditMode != true && Opens is not null && LightsWhole);
    }

    /// <summary>What the card draws; the kind hands it what only it can draw.</summary>
    protected AnswerFace Face { get; } = new();

    /// <summary>What stands beside the title bar: the <see cref="Face"/>, and over it what a kind draws itself (a list of days). A message takes its place.</summary>
    protected Grid Body { get; } = new();

    /// <summary>The title bar's frame, for a kind whose bar rolls up to an overview.</summary>
    protected HeadFrame Frame => _frame;

    /// <summary>Whether the card lights as one item under the pointer; not where its parts are items of their own.</summary>
    protected virtual bool LightsWhole => true;

    /// <summary>The card, or null off one.</summary>
    protected IWidgetSurface? Surface { get; private set; }

    /// <inheritdoc />
    public bool OwnsTopEdge => true;

    /// <summary>It keeps its inset itself, by its ground: the graph stands at the card's edges on both.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public virtual CardOpen? Opens => null;

    /// <summary>The kind's own lines, then the title bar's.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. Lines, .. _frame.Actions];

    /// <summary>The kind's own lines of the card's menu (Refresh).</summary>
    protected virtual IReadOnlyList<WidgetAction> Lines => [];

    // ---- what a kind does -----------------------------------------------------------------------------

    /// <summary>The view is on a card: hear the data. <see cref="Apply"/> follows.</summary>
    protected abstract void Start(Ticker ticker, WidgetConfig config);

    /// <summary>The config as it is now: read the data by it and <see cref="Show"/>.</summary>
    protected abstract void Apply(WidgetConfig config);

    /// <summary>Let go of what <see cref="Start"/> took; safe to call more than once.</summary>
    protected abstract void Stop();

    /// <summary>The card's box, its ground or its bar is another; the face is planned in it.</summary>
    protected virtual void Sized(AnswerBox box) => Face.Size(box);

    /// <summary>The card shows <paramref name="sheet"/>; <paramref name="tooltip"/>: what a card too small for it says under the pointer.</summary>
    protected void Show(AnswerSheet sheet, string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        _message.Hide();
        Body.Visibility = Visibility.Visible;
        ToolTipService.SetToolTip(this, tooltip);
        Stale(sheet.Stale);
        Face.Show(sheet);
    }

    /// <summary>
    /// [S-21187] Nothing is held: a real error is the message in place of the face, with its Retry; loading, offline and not set up keep the
    /// face, "--" and why (<see cref="AnswerSheet.Nothing"/>).
    /// </summary>
    protected void ShowNothing(FetchStatus status, string glyph, Action retry)
    {
        if (OnlineParts.Fault(status, glyph, retry) is { } fault)
        {
            ToolTipService.SetToolTip(this, null);
            Stale(null);
            Body.Visibility = Visibility.Collapsed;
            _message.Show(fault);
            return;
        }

        var why = OnlineParts.Caption(status);
        Show(AnswerSheet.Nothing(why), why);
    }

    // ---- the card -------------------------------------------------------------------------------------

    public void Bind(IWidgetSurface surface) => Surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _frame.Attach(Surface);
        _light.Attach();
        Head(config);
        Start(ticker, config);
        Apply(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Head(config);
        Apply(config);
    }

    public void Detach()
    {
        Stop();
        _light.Detach();
        _frame.Detach();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay(_frame.Size(area));
    }

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        _frame.Ground = ground;
        _frame.Apart = ground == WidgetGround.Transparent;
        if (_area.IsMeasured)
        {
            Lay(_frame.Size(_area));
        }
    }

    /// <summary>The title bar again: its words follow the language, its place the config.</summary>
    private void Head(WidgetConfig config)
    {
        if (config is not IHeaded headed)
        {
            throw new InvalidOperationException($"{config.GetType().Name} has no title bar (IHeaded)");
        }

        _frame.Relabel();
        _frame.Show(headed.Head);
    }

    private void Lay(WidgetArea body)
    {
        if (_area.IsMeasured && body.IsMeasured)
        {
            Sized(new AnswerBox(_area.Width, _area.Height, Math.Max(0, _area.Height - body.Height), _ground == WidgetGround.Transparent));
        }
    }

    /// <summary>[S-21186] The bar says since when the reading holds; without a bar the face does.</summary>
    private void Stale(string? from)
    {
        if (from != _stale)
        {
            _stale = from;
            _frame.Head.Trail = from is null ? null : AnswerStale.Bar(from);
        }
    }
}
