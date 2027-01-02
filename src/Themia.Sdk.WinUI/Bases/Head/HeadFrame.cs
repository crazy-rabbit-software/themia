using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-20290]..[S-20295] The head and the body of a widget that has one, laid in one place: the kind's view hands its body in
/// (<see cref="Add"/>, <see cref="Message"/>) and holds this alone. It stands on the card's edges (<see cref="ListEdge"/>, or
/// where the view owns its top edge) with the head on the top edge, on the foot edge or not at all, as
/// <see cref="HeadConfig.Place"/> says, rolls up (<see cref="HeadRoll"/>), renames the title of a kind with no name of its own
/// (<see cref="Titled"/>) and moves the kit's status into the head, or to the list under it while the head is hidden.
/// </summary>
/// <example>
/// A list's view: <c>_frame.Over(list)</c> in the constructor, <c>Children.Add(_frame)</c>, then <c>_status.Place(this)</c>;
/// <c>_frame.Attach(surface)</c>, <c>_frame.Show(config.Head)</c> first in every Attach and ApplyConfig, <c>_frame.Size(area)</c> in
/// ApplySize, <c>_frame.Actions</c> on the card's menu, <c>_frame.Detach()</c>.
/// </example>
public sealed partial class HeadFrame : Grid, IHoldsMessage
{
    private readonly HeadRoll _roll;
    private readonly RowDefinition _first = new();
    private readonly RowDefinition _second = new();

    private IWidgetSurface? _surface;
    private HeadConfig _config = new();
    private ItemList? _items;
    private KitList? _rows;
    private Func<string>? _byDefault;
    private Func<string>? _title;
    private Action<string>? _retitle;
    private double _band = HeadLayout.NaturalBand;

    /// <param name="ownsTopEdge">The kind's view owns the card's top edge (<see cref="IWidgetTopEdge"/>, a fence): the card adds no inset over it to take back.</param>
    /// <param name="trailStays">[S-23302] The kind's part in the head acts on the widget itself, so it stays while the widget is rolled up.</param>
    public HeadFrame(bool ownsTopEdge = false, bool trailStays = false)
    {
        Head = new HeadView { TrailStays = trailStays };
        if (!ownsTopEdge)
        {
            ListEdge.Apply(this);
        }

        RowDefinitions.Add(_first);
        RowDefinitions.Add(_second);
        Children.Add(Body);
        Children.Add(Head);
        Head.OwnRenames = () => (_byDefault is not null && _title is null ? (Action)Rename : RenameOwn)();
        _roll = new HeadRoll(this);
        _roll.BodyChanged += Stand;
        Head.Keys = on => _surface?.RequestTextInput(on);
        Head.BoxChanged += Refit;
        Head.Retold += DrawHeadline;
        Head.Refaced += Refit;
        Place();
    }

    /// <summary>The head: its title, parts, search and overview are the kind's to fill.</summary>
    public HeadView Head { get; }

    /// <summary>Everything beside the head; its rows and columns are the kind's own, a block over a list stands outside it (<see cref="Block"/>).</summary>
    public Grid Body { get; } = new();

    /// <summary>[S-20160] Rolled up and at rest: the body is not drawn.</summary>
    public bool RolledUp => _roll.BodyHidden;

    /// <summary>[S-20164] Whether the widget stands in its head alone now, its card perhaps still gliding there: its body takes no keys.</summary>
    public bool TakesNoKeys => RollUps.IsUp(_config);

    /// <summary>The body went, came back or moved: a view whose items stand on cards of their own tells its grounds again.</summary>
    public event Action? GroundsChanged;

    // ---- what a kind hands in -------------------------------------------------------------------------

    /// <summary>A part of the body: the kind's list, its editor, its grid.</summary>
    public void Add(FrameworkElement part)
    {
        Body.Children.Add(part);
    }

    /// <summary>
    /// [S-21603] A block <paramref name="height"/> tall over the list, under the head, that does not scroll: for a kind whose answer is none of its items (the
    /// forecast's sentence, the bin's size), no other. It stands while one item of the list stands whole under it (<see cref="HeadLayout.Block"/>), and not
    /// beside a message. Null for none.
    /// </summary>
    public void Block(FrameworkElement? block, double height)
    {
        if (!ReferenceEquals(_block, block))
        {
            if (_block is not null)
            {
                Children.Remove(_block);
            }

            _block = block;
            if (block is not null)
            {
                block.VerticalAlignment = VerticalAlignment.Top;
                SetRow(block, GetRow(Body));
                Children.Add(block);
            }
        }

        _blockTall = block is null ? 0 : Math.Max(0, height);
        Refit();
    }

    private FrameworkElement? _block;
    private double _blockTall;

    /// <summary>The room the block takes now, the gap under it with it where the items stand apart; 0 where it does not stand.</summary>
    private double _blockRoom;

    private double BlockGap => Head.EdgeToEdge ? _card.Grid(Raster).Pitch : 0;

    /// <summary>
    /// [S-18801] The kind's message (its state panel, the message base in place of its list) in the body: it lifts itself onto a card's top
    /// edge, which here is the body's (<see cref="HeadView.Under"/>).
    /// </summary>
    public void Message(FrameworkElement state)
    {
        HeadView.Under(state);
        Add(state);
    }

    /// <summary>
    /// The item base's list as the body: under the head it leaves the status to it, and the head follows whether its items stand
    /// apart ([S-20061]).
    /// </summary>
    public void Over(ItemList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _items = list;
        list.Margin = default;
        Head.Over(list);
        Add(list);
        Lists(list);
        GiveStatus();
    }

    /// <summary>
    /// [S-20791] <paramref name="list"/> is what the body lists, wherever in the body it stands (<see cref="Over(ItemList)"/> says it
    /// itself): one of its items is the room the body needs, and with less the card shows the headline.
    /// </summary>
    public void Lists(ItemList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        Least(() => list.Need, list.Host);
        list.NeedChanged += Refit;
    }

    /// <summary>The kit's list as the body.</summary>
    public void Over(KitList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _rows = list;
        list.UnderLine = true;
        Add(list);
        Least(() => list.Need, list.Host);
        list.NeedChanged += Refit;
        GiveStatus();
    }

    /// <summary>
    /// [S-20300] [S-18802] The title is the user's own word for the widget, <paramref name="byDefault"/> (the kind's label) while they gave it none; it
    /// is renamed in place and by the card's menu. <paramref name="title"/> and <paramref name="keep"/>: where the kind's config
    /// holds it; left out, the head's own (<see cref="HeadConfig.Title"/>).
    /// </summary>
    public void Titled(Func<string> byDefault, Func<string>? title = null, Action<string>? keep = null)
    {
        ArgumentNullException.ThrowIfNull(byDefault);
        (_byDefault, _title, _retitle) = (byDefault, title, keep);
        Head.Renames = Rename;
        Retitle();
    }

    /// <summary>[S-18802] Open the title's rename box; Enter or a click elsewhere keeps it, Escape takes it back.</summary>
    public void Rename()
    {
        if (_byDefault is not { } byDefault)
        {
            return;
        }

        var live = _surface is { IsPreview: false };
        Head.Rename(HeadLayout.Title(OwnTitle, byDefault()), kept =>
        {
            if (kept is not null && live)
            {
                var clean = HeadLayout.CleanTitle(kept, byDefault());
                if (_retitle is { } keep)
                {
                    keep(clean);
                }
                else
                {
                    _config.Title = clean;
                }

                _surface?.RequestSave();
            }

            Retitle();
        }, takeKeys: live);
    }

    /// <summary>[S-24837] Rename the words the person gave the bar of a kind that names itself, or keeps its name elsewhere; emptied, the kind says its own again.</summary>
    private void RenameOwn()
    {
        var live = _surface is { IsPreview: false };
        Head.Rename(_config.Title, kept =>
        {
            if (kept is not null && live)
            {
                _config.Title = HeadLayout.CleanTitle(kept, string.Empty);
                _surface?.RequestSave();
            }

            Retitle();
        }, takeKeys: live);
    }

    private string OwnTitle => _title is { } own ? own() : _config.Title;

    /// <summary>The title again: the config was given, the words changed, or what the kind calls itself did (a feed's own name).</summary>
    public void Retitle()
    {
        Head.Own = _config.Title;
        if (_byDefault is { } byDefault)
        {
            Head.Title = HeadLayout.Title(OwnTitle, byDefault());
        }
    }

    /// <summary>[S-20164] The head's own lines for the card's menu: Rename, of a title that is the user's word; none while it is hidden. Rolling up is the title bar's own, its click and its chevron ([S-20162]): no line.</summary>
    public IReadOnlyList<WidgetAction> Actions
        => _config.Place == HeadPlace.Hidden || _byDefault is null ? [] : [new WidgetAction(Glyphs.Rename, Str.Common_Rename.Text(), Rename)];

    // ---- the view's life ------------------------------------------------------------------------------

    /// <summary>[S-25021] What the kind shows asks for attention: kept, and said again on every attach.</summary>
    public bool Asks
    {
        set
        {
            if (_asks != value)
            {
                _asks = value;
                _surface?.AskAttention(value);
            }
        }
    }

    private bool _asks;

    /// <summary>The view is on a card: hear the head's gestures.</summary>
    public void Attach(IWidgetSurface? surface)
    {
        _surface = surface;
        surface?.AskAttention(_asks);
        surface?.StandTitle(Head, stands: true);
        _roll.Attach(surface);
    }

    /// <summary>The view leaves its card: what the head held open is closed, a rename kept as it was.</summary>
    public void Detach()
    {
        _roll.Detach();
        _opening?.Stop();
        Head.EndRename(null);
        Head.CloseSearch();
        _surface?.StandTitle(Head, stands: false);
        _surface = null;
    }

    /// <summary>The head as the config has it now: before the kind draws, on every attach and config change.</summary>
    public void Show(HeadConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var moved = config.Place != _place;
        _config = config;
        Head.Icon = config.Icon;
        if (moved)
        {
            _place = config.Place;
            if (_place == HeadPlace.Hidden)
            {
                Head.EndRename(null);
                Head.CloseSearch();
            }

            Place();
        }

        Retitle();
        var up = RollUps.IsUp(config);
        if (_up && !up)
        {
            Opening();
        }

        _up = up;
        _roll.Show(config);
        Refit();
        if (moved)
        {
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>The words again in the language now current.</summary>
    public void Relabel()
    {
        Head.Relabel();
        Retitle();
    }

    private WidgetGround _ground = WidgetGround.Card;

    /// <summary>[S-20167] [S-20054] What the widget stands on: the head's hairline, the item list's cards and the small face ([S-21610]) follow.</summary>
    public WidgetGround Ground
    {
        set
        {
            _ground = value;
            Head.Ground = value;
            (_small as IWidgetGroundAware)?.ApplyGround(value);
            if (_items is { } items)
            {
                items.Ground = value;
            }

            if (_block is not null)
            {
                Refit();
            }
        }
    }

    /// <summary>
    /// [S-19904] [S-20217] Whether the body's items stand on cards of their own: the head then runs edge to edge. An item list handed to
    /// <see cref="Over(ItemList)"/> says so itself; a kind whose items are no such list (a fence) tells it here.
    /// </summary>
    public bool Apart
    {
        set => Head.EdgeToEdge = value;
    }

    // ---- the layout ([S-20290]) ------------------------------------------------------------------------

    private HeadPlace _place;

    /// <summary>[S-20290] The head's row first, last or none; the body has the rest.</summary>
    private void Place()
    {
        var foot = _place == HeadPlace.Bottom;
        (_first.Height, _second.Height) = foot ? (new GridLength(1, GridUnitType.Star), GridLength.Auto) : (GridLength.Auto, new GridLength(1, GridUnitType.Star));
        SetRow(Head, foot ? 1 : 0);
        SetRow(Body, foot ? 0 : 1);
        if (_block is { } block)
        {
            SetRow(block, foot ? 0 : 1);
        }

        Head.AtFoot = foot;
        Stand();
    }

    /// <summary>[S-20294] The status stands in the head; with none shown, at the list's top end, as every list without a head has it.</summary>
    private void GiveStatus()
    {
        var hidden = Head.Visibility != Visibility.Visible;
        if (hidden)
        {
            KitStatus.Before(Head, null);
        }

        var body = hidden && !_alone;
        if (_items is { } items)
        {
            items.TakesStatus = body;
        }

        // [S-20791] A row down to its name or its mark has no room for the status, nor has a headline that is not a row.
        if (_face is { } face)
        {
            face.List.TakesStatus = _alone;
        }

        // A list's small face says itself whether the mark stands on it ([S-22111]).
        if (hidden && !(_alone && _small is Lists.ListFaceView))
        {
            KitStatus.Holds(this, !(_alone ? CardHeight < HeadLayout.NaturalBand || _card.Width < 8 * FamilySpace.Inset : _least is { } least && _card.IsMeasured && _card.Width < least().Width));
        }

        if (_rows is { } rows)
        {
            rows.TakesStatus = body;
            KitStatus.Ask(rows);
        }

        KitStatus.Ask(Head);
    }

    /// <summary>[S-18801] The card's slot <paramref name="card"/>: the head's band laid in its whole cells, and the slot left to the body, what the kind plans on.</summary>
    public WidgetArea Size(WidgetArea card)
    {
        _card = card;
        Band = HeadLayout.Height(card.Grid(Raster));
        Head.Across = card.IsMeasured ? card.Width : double.PositiveInfinity;
        Fit();
        return _body = Slot;
    }

    /// <summary>The head's height; a fence's its display's title rows.</summary>
    public double Band
    {
        set
        {
            if (double.IsFinite(value) && value > 0)
            {
                _band = value;
                Head.Band = Math.Min(value, _room);
            }
        }
    }

    /// <summary>[S-14315] The height the card gives, as the last measure was given it: the head is never cut by its own card.</summary>
    private double _room = double.PositiveInfinity;

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        _room = availableSize.Height > 0 ? availableSize.Height : double.PositiveInfinity;
        Head.Band = Math.Min(_band, _room);
        return base.MeasureOverride(availableSize);
    }

    /// <summary>[S-20290] Whether the card is down to its head.</summary>
    internal bool AtHead => ActualHeight <= Head.Height + 1;

    /// <summary>
    /// [S-16640] The boxes <paramref name="body"/> draws of its own cards, in the view's DIPs: under the head where that stands on
    /// top, none while the widget is rolled up.
    /// </summary>
    public IReadOnlyList<DipRect>? Grounds(IReadOnlyList<DipRect>? body)
    {
        if (body is null || RolledUp)
        {
            return body is null ? null : [];
        }

        // [S-20791] The headline is the whole card's one item.
        if (_alone)
        {
            return [new DipRect(0, Margin.Top, ActualWidth, Math.Max(0, ActualHeight))];
        }

        var top = Margin.Top + (_place == HeadPlace.Top && Head.Visibility == Visibility.Visible ? Head.Height : 0);
        var under = body.Select(r => new DipRect(r.X, r.Y + top + _blockRoom, r.Width, r.Height));
        return _blockRoom > 0 ? [new DipRect(0, top, ActualWidth, _blockTall), .. under] : [.. under];
    }
}
