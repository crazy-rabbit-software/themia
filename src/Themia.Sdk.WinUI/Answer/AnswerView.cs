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
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21180] [S-21188] A card of the weather group (the weather, the rain, the air, the sun, the moon): the lists' title bar over an
/// <see cref="AnswerFace"/>, the message in place of both. A kind derives its view from it, reads its data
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
            () =>
            {
                var least = AnswerPlan.Least(HeadLayout.NaturalBand);
                return new HeadItem(least.Width, least.Height, Own: true);
            },
            host);
        Body.Children.Add(Face);
        _frame.Add(Body);
        _frame.Message(_message);
        _frame.BodySized = Lay;
        Children.Add(_frame);
    }

    /// <summary>What the card draws; the kind hands it what only it can draw.</summary>
    protected AnswerFace Face { get; } = new();

    /// <summary>What stands beside the title bar: the <see cref="Face"/>, and over it what a kind draws itself (a list of days). A message takes its place.</summary>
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

    /// <summary>[S-21187] What the card is about, longest first, for a card that has nothing to say and no title bar.</summary>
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
    /// face, its subject and why (<see cref="AnswerSheet.Nothing"/>).
    /// </summary>
    protected void ShowNothing(FetchStatus status, Action retry)
    {
        if (OnlineParts.Fault(status, retry) is { } fault)
        {
            ToolTipService.SetToolTip(this, null);
            Stale(null);
            Body.Visibility = Visibility.Collapsed;
            _message.Show(fault);
            return;
        }

        var why = OnlineParts.Caption(status);
        IReadOnlyList<AnswerText> reasons = why.Length == 0 ? [] : status == FetchStatus.Offline ? [why, Str.WidgetsB_Ping_Offline.Text()] : [why];
        Show(AnswerSheet.Nothing([.. Subject.Select(name => (AnswerText)name)], reasons), why);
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
