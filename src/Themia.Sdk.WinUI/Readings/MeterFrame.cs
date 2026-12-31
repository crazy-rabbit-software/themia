using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-20958] The card of every system meter: the lists' title bar (<see cref="HeadFrame"/>) over the body <see cref="MeterLayout"/> lays, the bars under it ([S-22604]), from
/// the facts it is shown. A kind read through a <c>MeterFeed</c> uses <see cref="MeterCard"/>, which holds one; any other holds it itself.
/// </summary>
public sealed partial class MeterFrame : Grid
{
    private readonly HeadFrame _frame = new();
    private readonly MeterPanel _panel = new();
    private readonly TextRuler _ruler = new();
    private readonly Func<IReadOnlyList<string>> _titles;
    private HeadConfig _head = new();
    private WidgetArea _area;
    private bool _edgeless;
    private readonly OpensLight? _light;
    private IWidgetSurface? _surface;
    private (string From, bool Words)? _sign;
    private MeterFacts? _facts;
    private WidgetGround _ground;
    private ColourRole? _plated;
    private readonly MeterBarsView _bars = new();
    private readonly MeterTrendView _trend = new();
    private readonly MeterMarksView _picture = new();
    private MeterStyle _style;
    private MeterField? _field;

    /// <summary>[S-24835] The lines of added metrics under the graph, and the room they were counted in.</summary>
    private MeterRows _rows;
    private MeterRoom _rowsRoom;

    private MeterRows Rows(MeterRoom room) => MeterRows.Of(_facts, room, Wide);

    /// <summary>[S-22608] Whether the body is the graph alone.</summary>
    private bool _alone;
    private readonly Border _plate = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <param name="host">The widget's host.</param>
    /// <param name="titles">Its name, then its shorter wordings: the title bar says the longest that is whole.</param>
    /// <param name="opens">The kind's view, where a click on the card opens something: the whole card lights under the pointer while it does ([S-15745]). A view never lights itself.</param>
    public MeterFrame(IWidgetHost host, Func<IReadOnlyList<string>> titles, IWidgetOpens? opens = null)
    {
        _titles = titles ?? throw new ArgumentNullException(nameof(titles));
        _frame.Head.Searchable = false;
        _frame.Titled(Title);

        // [S-22601] The area begins one inset under the card's top edge.
        _frame.Least(Body, host);
        _frame.BodySized = Stand;
        _frame.Add(_panel);

        // The plate is the card's ground: up to its top edge, where the bar stands too.
        ListEdge.Apply(_plate);
        ListEdge.Apply(_bars);
        ListEdge.Apply(_trend);
        Children.Add(_plate);
        Children.Add(_bars);
        Children.Add(_trend);
        Children.Add(_frame);

        // [S-22690] Over the title bar's grid, whose body would take the pointer: its things are pointed at.
        ListEdge.Apply(_picture);
        Children.Add(_picture);
        if (opens is not null)
        {
            _light = new OpensLight(opens as FrameworkElement ?? this, () => _surface?.EditMode != true && opens.Opens is not null);
        }
    }

    /// <summary>[S-20164] The title bar's own commands for the card's menu.</summary>
    public IReadOnlyList<WidgetAction> Actions => _frame.Actions;

    /// <summary>The facts, and rolled up the figure in the bar.</summary>
    public void Show(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        Lay(facts.Plate);
        _panel.Show(facts);
        var (words, brief) = MeterLayout.Overview(facts);
        var held = MeterLayout.Overview(MeterLayout.Widest(facts)).Words;
        _frame.Head.Overview(words, brief, held);
        // [S-22608] Let down, the bar says the same at its end; without a reading the body says why.
        if (facts.Bare)
        {
            _frame.Head.Answer([], []);
        }
        else
        {
            _frame.Head.Answer(words, held);
        }

        _frame.Head.AnswerLasts = facts.Lasts;

        // [S-22955] What the bar asks for follows the facts: a reading that says itself in words on a low card has none there.
        var asked = Body();
        _facts = facts;
        Bars();
        if (RollUps.IsUp(_head) || _titled is null || facts.Stale != _sign?.From || facts.Bare != _titled)
        {
            _titled = facts.Bare;
            _frame.Retitle();
        }

        if (_area.IsMeasured && (Body() != asked || Rows(_rowsRoom) != _rows || MeterSize.Alone(_facts, new MeterRoom(_area.Width, _area.Height, 0, _head.Place != HeadPlace.Hidden, Style: _style)) != _alone))
        {
            Stand(_frame.Size(_area));
        }

        Sign();
    }

    private FrameworkElement? _button;

    /// <summary>[S-22724] The kind's one button at the bar's end, there while it is visible; an old reading's sign takes its place.</summary>
    public FrameworkElement? Button
    {
        set
        {
            _button = value;
            if (_sign is null)
            {
                _frame.Head.Trail = value;
            }
        }
    }

    /// <summary>What the title bar asks before it stands.</summary>
    private HeadItem Body() => MeterLayout.Body(_area.Width, _area.Height - ListEdge.Margin.Top, _facts);

    private bool? _titled;
    private ChartType _chart = ChartType.Bars;

    /// <summary>What the title bar remembers: before the kind shows anything, on every attach and config change.</summary>
    /// <param name="style">[S-22600] The bars, the gauge or the bar.</param>
    /// <param name="chart">[S-22966] How its graph over time is drawn.</param>
    public void Use(HeadConfig head, MeterStyle style, ChartType chart = ChartType.Bars)
    {
        _head = head ?? throw new ArgumentNullException(nameof(head));
        _style = style;
        _chart = chart;
        _frame.Show(head);
        Sign();
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

        Bars();
    }

    public void Size(WidgetArea area)
    {
        _area = area;
        _frame.Retitle();
        Sign();
        Stand(_frame.Size(area));
    }

    /// <summary>[S-20056] On its card, or transparent: what is written then reaches the edges.</summary>
    public WidgetGround Ground
    {
        set
        {
            _ground = value;
            Grounded();
        }
    }

    /// <summary>[S-20969] [S-22604] The plate fills the card, so it takes the card's corners ([S-11883]): what the view was told, handed on.</summary>
    public CornerRadius Corners
    {
        set
        {
            _plate.CornerRadius = value;
        }
    }

    /// <summary>[S-20969] A figure that warns on a transparent card brings its own plate; on it everything stands as on a card.</summary>
    private void Lay(ColourRole? plate)
    {
        if (plate != _plated)
        {
            _plated = plate;
            Grounded();
        }
    }

    private void Grounded()
    {
        var bare = _ground == WidgetGround.Transparent;
        _plate.Visibility = bare && _plated is not null ? Visibility.Visible : Visibility.Collapsed;
        if (_plated is { } role)
        {
            _plate.Background = Family.Brush(role);
        }

        _edgeless = bare && _plated is null;
        _frame.Ground = _edgeless ? WidgetGround.Transparent : WidgetGround.Card;
        _frame.Apart = _edgeless;
        if (_area.IsMeasured)
        {
            _frame.Retitle();
            Sign();
            Stand(_frame.Size(_area));
        }

        Bars();
    }

    public void Attach(IWidgetSurface? surface)
    {
        _surface = surface;
        _frame.Attach(surface);
        _light?.Attach();
    }

    public void Detach()
    {
        _light?.Detach();
        _frame.Detach();
    }

    /// <summary>The kind calls itself something else now, or the language changed.</summary>
    public void Relabel() => _frame.Relabel();

    private void Stand(WidgetArea slot)
    {
        var bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        _panel.Stand(bar, _head.Place != HeadPlace.Hidden, _edgeless, _style, _chart);

        // The area's height is the card's less the inset the frame takes back, the slot's with it.
        var room = new MeterRoom(_area.Width, _area.IsMeasured ? _area.Height - ListEdge.Margin.Top : 0, bar, _head.Place != HeadPlace.Hidden, Style: _style);
        _alone = MeterSize.Alone(_facts, room);
        (_rowsRoom, _rows) = (room, Rows(room));
        room = _style == MeterStyle.Values ? room : _rows.Under(room);
        var size = MeterSize.Of(room, _alone);

        var (side, edge) = MeterLayout.Edge(room);
        side = _edgeless ? 0 : side;

        // The bars never go into the header, at the card's top or at its foot, nor on the metrics under them.
        edge += _style == MeterStyle.Values ? 0 : _rows.Taken;
        _field = _style != MeterStyle.Bars || size.Graph is not { } top ? default(MeterField?) : _head.Place == HeadPlace.Bottom ? new(top, bar + edge, side) : new(bar + top, edge, side);
        Bars();
    }

    /// <summary>[S-22604] The bars under the header; of the other two styles none. A rolled-up card is its title bar alone.</summary>
    private void Bars()
    {
        var shown = RollUps.IsUp(_head) || _field is null || _message?.Visibility == Visibility.Visible ? null : _facts;
        _bars.Show(shown is { Trend: null, Picture: null } ? shown : null, _chart, _edgeless, _field ?? default);
        _trend.Show(shown?.Trend, _edgeless, shown?.Stale is not null, _field ?? default, _head.Place == HeadPlace.Hidden);
        _picture.Show(shown is { Bare: false } ? (shown.Picture as MeterMarks ?? (shown.Picture as MeterFramed)?.Round(_chart)) : null, _field ?? default);
    }

    /// <summary>[S-22690] The kind's own graph: how its icons are made, and what the kind does with the things in it that can be pointed at.</summary>
    public MeterMarksView Picture => _picture;

    private FrameworkElement? _message;

    /// <summary>[S-22630] A mark before the name (a company's logo); null: none.</summary>
    public FrameworkElement? Lead
    {
        set
        {
            _frame.Head.Lead = value;
            _frame.Retitle();
        }
    }

    /// <summary>[S-22631] Where the trend stands on the card, without what is written beside it, on the side the card counts from, for the moment the pointer is over; null: none is drawn.</summary>
    public GraphBox? Trend => _facts is { Bare: false, Trend: { } trend } && !RollUps.IsUp(_head) && _field is { } at && _trend.Plot is { Width: > 0 } plot && _message?.Visibility != Visibility.Visible
        ? new(FlowDirection == FlowDirection.RightToLeft ? _trend.ActualWidth - at.Side - (plot.Width * trend.Filled) : at.Side, at.Top, plot.Width * trend.Filled, plot.Height)
        : null;

    /// <summary>[S-18673] The kind's message, which stands in the body's place while it is visible (<see cref="Say"/>).</summary>
    public void Message(FrameworkElement message)
    {
        _message = message ?? throw new ArgumentNullException(nameof(message));
        message.Visibility = Visibility.Collapsed;
        _frame.Message(message);
    }

    /// <summary>[S-18673] The message came or went: with it the bar keeps the name alone.</summary>
    public void Say(bool message)
    {
        _panel.Visibility = message ? Visibility.Collapsed : Visibility.Visible;
        if (message)
        {
            _facts = null;
            _frame.Head.Answer([], []);
            Sign();
            _frame.Retitle();
        }

        Bars();
    }

    /// <summary>[S-20968] An old reading's sign at the bar's end, as much of it as the name leaves room for.</summary>
    private void Sign()
    {
        (string From, bool Words)? sign = _facts?.Stale is { } from ? (from, !_area.IsMeasured || Signed(from).Words) : null;
        if (sign != _sign)
        {
            _sign = sign;
            _frame.Head.Trail = sign is { } said ? AnswerStale.Bar(said.From, said.Words) : _button;
        }
    }

    private (string Title, bool Words) Signed(string from) => MeterStale.Bar(_head.Title.Length > 0 ? [_head.Title] : _titles(), from, Room - Kept, Wide);

    /// <summary>[S-23965] What an old reading's age leaves a figure that is the last to go: its least wording at its widest, and its gaps.</summary>
    private double Kept => _facts is { Lasts: true, Bare: false } facts && !RollUps.IsUp(_head)
        ? HeadForms.PhraseGap + HeadForms.PhraseEnd + MeterLayout.Overview(MeterLayout.Widest(facts)).Words[^1].Sum(r => Wide(r.Text, r.Step))
        : 0;

    /// <summary>The bar's line without the chevron.</summary>
    private double Room => _area.Width - (2 * HeadLayout.SideInset(_edgeless)) - HeadForms.IconRoom(_head) - (_head.RollUp ? FamilyShape.LineButton : 0) - (_sign is null && _button is { Visibility: Visibility.Visible } ? FamilyShape.LineButton : 0);

    private double Wide(string text, MeterStep step) => _ruler.Wide(text, MeterSteps.Of(step));

    private string Title()
    {
        var titles = _titles();
        var line = _area.IsMeasured ? _area.Width - (2 * HeadLayout.SideInset(_edgeless)) - HeadForms.IconRoom(_head) : double.PositiveInfinity;
        if (_facts is { } facts && RollUps.IsUp(_head))
        {
            // [S-20960] The chevron leaves before the figure does.
            return MeterLayout.RolledTitle(titles, facts, line, (2 * HeadLayout.PartGap) - HeadLayout.ButtonOverhang, Wide);
        }

        if (_area.IsMeasured && _facts?.Stale is { } from)
        {
            return Signed(from).Title;
        }

        if (_area.IsMeasured && _facts is { Bare: false } said)
        {
            return MeterLayout.RolledTitle(titles, said, Room, HeadForms.PhraseGap + HeadForms.PhraseEnd, Wide, stays: true);
        }

        var room = _area.IsMeasured ? Room : double.PositiveInfinity;
        return MeterNames.Fit(titles, room, t => _ruler.Wide(t, FamilyType.BodyStrong)) ?? titles[0];
    }
}
