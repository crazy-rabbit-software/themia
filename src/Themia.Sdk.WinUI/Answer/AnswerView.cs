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
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21180] [S-21188] A card of the weather group (the weather, the rain, the air, the sun, the moon): the lists' title bar over an
/// the kind's own drawing (<see cref="Body"/>), the message in its place. A kind derives its view from it, reads its data
/// (<see cref="Start"/>, <see cref="Apply"/>, <see cref="Stop"/>) and says what the card shows with <see cref="Show"/>. The frame lights
/// the card as the one item it is while <see cref="Opens"/> names something ([S-15745]); a kind lights only rows of its own.
/// </summary>
public abstract partial class AnswerView : Grid, IWidgetView, IWidgetSizeAware, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware,
    IWidgetSurfaceAware, IWidgetOpens, IWidgetContextActions
{
    private readonly HeadFrame _frame = new(ownsTopEdge: true);
    private readonly MessageView _message = new();
    private readonly OpensLight _light;
    private readonly Func<string> _title;
    private WidgetArea _area;
    private WidgetGround _ground;
    private readonly TextRuler _ruler = new();
    private string? _stale;
    private (string From, bool Words)? _sign;

    /// <param name="host">The widget's host.</param>
    /// <param name="title">The bar's title while the user gave none: the subject, never the reading.</param>
    protected AnswerView(IWidgetHost host, Func<string> title)
    {
        _title = title ?? throw new ArgumentNullException(nameof(title));
        _light = new OpensLight(this, () => Surface?.EditMode != true && Opens is not null && LightsWhole);
        _frame.Titled(title);

        // [S-22484] The subject's shortest name stands in a bar too narrow for the title; asked when the head is measured, never here.
        _frame.Head.ShortTitle = said => said == _title() && Subject is { Count: > 1 } names ? names[^1] : null;
        _frame.Head.Searchable = false;
        _frame.Least(
            () => new HeadItem(CardForms.Of(AnswerBox.PanelWidth), LeastBody, Own: true),
            host);
        _frame.Add(Body);
        _frame.Message(_message);
        _frame.BodySized = Lay;
        Children.Add(_frame);
    }

    /// <summary>[S-24471] The height what the card says needs under its title bar: with less the bar gives way.</summary>
    protected abstract double LeastBody { get; }

    /// <summary>What stands beside the title bar: what a kind draws. A message takes its place.</summary>
    protected Grid Body { get; } = new();

    /// <summary>The title bar's frame, for a kind whose bar rolls up to an overview.</summary>
    protected HeadFrame Frame => _frame;

    /// <summary>The card, or null off one.</summary>
    protected IWidgetSurface? Surface { get; private set; }

    /// <inheritdoc />
    public bool OwnsTopEdge => true;

    /// <summary>It keeps its inset itself, by its ground: the graph stands at the card's edges on both.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public virtual CardOpen? Opens => null;

    /// <summary>[S-21188] Whether the card is one item now: false while rows of the kind's own open and light one by one.</summary>
    protected virtual bool LightsWhole => true;

    /// <summary>How wide a text is, as a plan asks it.</summary>
    protected AnswerMeasure Measured => (text, step) => AnswerWords.Width(_ruler, text, step);

    /// <summary>[S-22484] What the card is about, longest first, for a bar too narrow for its title.</summary>
    protected virtual IReadOnlyList<string> Subject => [_title()];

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

    /// <summary>The card's box, its ground or its bar is another; the kind plans in it.</summary>
    protected abstract void Sized(AnswerBox box);

    /// <summary>The card shows what the kind drew; <paramref name="stale"/>: since when an old reading holds; <paramref name="tooltip"/>: what the card says under the pointer.</summary>
    protected void Show(string? stale, string? tooltip)
    {
        _message.Hide();
        Body.Visibility = Visibility.Visible;
        ToolTipService.SetToolTip(this, tooltip);
        Stale(stale);
    }

    /// <summary>
    /// [S-21187] Nothing is held: a list says why in the message's place, in the middle of its card, whatever the reason (WR-46, WR-52); one that is not set
    /// up says nothing, the card's own message does.
    /// </summary>
    protected void ShowNothing(FetchStatus status, Action retry)
    {
        ToolTipService.SetToolTip(this, null);
        Stale(null);
        Body.Visibility = Visibility.Collapsed;
        if (OnlineParts.State(status, retry) is { } state)
        {
            _message.Show(state);
        }
        else
        {
            _message.Hide();
        }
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
        (_chevron, _iconRoom) = (headed.Head.RollUp, HeadForms.IconRoom(headed.Head));
        Sign();
    }

    private void Lay(WidgetArea body)
    {
        Sign();
        if (_area.IsMeasured && body.IsMeasured)
        {
            Sized(new AnswerBox(_area.Width, _area.Height, Math.Max(0, _area.Height - body.Height), _ground == WidgetGround.Transparent));
        }
    }

    /// <summary>[S-21186] The bar says since when the reading holds; without a bar the face does.</summary>
    private void Stale(string? from)
    {
        _stale = from;
        Sign();
    }

    /// <summary>The name outlasts the words, by the meters' own rule ([S-20968]); a name without room beside the mark is the head's to shorten.</summary>
    private void Sign()
    {
        (string From, bool Words)? sign = _stale is { } from ? (from, !_area.IsMeasured || Signed(from)) : null;
        if (sign != _sign)
        {
            _sign = sign;
            _frame.Head.Trail = sign is { } said ? AnswerStale.Bar(said.From, said.Words) : null;
        }
    }

    private bool Signed(string from)
    {
        var room = _area.Width - (2 * HeadLayout.SideInset(_ground == WidgetGround.Transparent)) - _iconRoom - (_chevron ? FamilyShape.LineButton : 0);
        return MeterStale.Bar([_frame.Head.Title], from, room, (text, step) => _ruler.Wide(text, MeterSteps.Of(step))).Words;
    }

    private bool _chevron;
    private double _iconRoom;
}
