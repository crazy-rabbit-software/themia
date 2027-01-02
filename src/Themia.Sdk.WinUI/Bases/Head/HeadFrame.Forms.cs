using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-20791] [S-20793] What the frame draws in a card too small for its head and its body (<see cref="HeadForms"/>): the body alone,
/// then the kind's headline, one lone item drawn by the row's own forms. A message in the body is shown in the whole card instead
/// of the headline. A rolled-up widget, an open search and a rename keep the head.
/// </summary>
public sealed partial class HeadFrame
{
    /// <summary>A body nobody stated an item of (a page, a month): one thin row high, any width.</summary>
    private static readonly HeadItem AnyBody = new(0, FamilyShape.Row1 + FamilySpace.LeastInset, Own: true);

    private WidgetArea _card;
    private WidgetArea _body;
    private HeadForm _form;
    private bool _alone;
    private bool _up;
    private Func<HeadItem>? _least;
    private IWidgetHost? _host;
    private ItemFace? _face;
    private readonly HashSet<MessageView> _messages = [];

    /// <summary>A card opening from its head glides through every height on the way: it keeps the head until it has landed.</summary>
    private HeldTimer? _opening;

    /// <summary>Longer than the host glides a card (its page reveal).</summary>
    private const double OpeningMs = 500;

    /// <summary>
    /// [S-20791] The room the body needs under a head, for a kind whose body is no list the frame knows, read at every size: a card
    /// with less gives the head's room to the body. A body with smaller forms of its own says so (<see cref="HeadItem.Own"/>) and
    /// is drawn at every size; for any other a card under it shows the headline, which needs the <paramref name="host"/>.
    /// </summary>
    public void Least(Func<HeadItem> item, IWidgetHost? host = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        (_least, _host) = (item, host ?? _host);
    }

    /// <summary>
    /// [S-21610] The kind's <paramref name="face"/> for a small card: where <paramref name="takes"/> says so of the card's size, it stands over the whole
    /// card in place of the head, the block and the body, with insets of its own. A message, a rolled-up widget, an open search and a rename win over it.
    /// A kind with one never shows the frame's own headline, and where its face does not stand its title bar and its body do, the bar only where
    /// <paramref name="barred"/> says so of the card's size (null: always).
    /// </summary>
    public void SmallFace(FrameworkElement face, Func<SizeDip, bool> takes, Func<SizeDip, bool>? barred = null)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(takes);
        if (_small is not null)
        {
            Children.Remove(_small);
        }

        // [S-25021] It is told the list's first reading at every size, standing or not.
        if (face is Lists.ListFaceView list)
        {
            list.Told = said => Asks = Attention.Asks(said);
        }

        (_small, _takes, _barred) = (face, takes, barred);
        (face as IWidgetGroundAware)?.ApplyGround(_ground);
        SetRowSpan(face, 2);
        Children.Add(face);
        Refit();
    }

    /// <summary>
    /// [S-24471] The small <paramref name="face"/> of a list: it stands only where the title bar and one item of the body do not (<see cref="HeadForms.IsList"/>).
    /// <paramref name="across"/>: whether the items stand beside one another now.
    /// </summary>
    public void SmallList(FrameworkElement face, Func<bool>? across = null)
        => SmallFace(face, size => !HeadForms.IsList(size.Width, size.Height, across?.Invoke() ?? false, ListLeast));

    /// <summary>[S-24471] How tall the title bar, where it is to stand, and one whole item under it are on the card's grid.</summary>
    public double ListLeast => HeadLayout.Height(_card.Grid(Raster), _place) + (_least?.Invoke().Height ?? double.PositiveInfinity);

    /// <summary>[S-24471] Whether its body is a list.</summary>
    internal bool OfList => _items is not null || _rows is not null;

    private FrameworkElement? _small;
    private Func<SizeDip, bool>? _takes;
    private Func<SizeDip, bool>? _barred;

    /// <summary>
    /// [S-20793] The kind's own headline (the next meeting, today's temperature), read as the overview is told; null, or null
    /// from it: the title with the overview's number.
    /// </summary>
    public Func<Item?>? Headline { get; set; }

    /// <summary>[S-20793] A picture only the widget draws for the headline's lead (an app's icon).</summary>
    public Func<ItemLead, double, FrameworkElement?>? HeadlineLead { get; set; }

    /// <summary>
    /// [S-20791] The body's slot changed without the card's: a row of another height was chosen, a message came or went. A list handed to
    /// <see cref="Over(ItemList)"/> follows by itself; a kind that plans on the slot plans again.
    /// </summary>
    public Action<WidgetArea>? BodySized { get; set; }

    /// <summary>[S-22528] A message came or went in the body: the bar stays as the box has it, the headline and the block over a list give way.</summary>
    void IHoldsMessage.Message(MessageView message, bool shown)
    {
        if (shown ? _messages.Add(message) : _messages.Remove(message))
        {
            Refit();
        }
    }

    private double Raster => XamlRoot?.RasterizationScale ?? 1;

    /// <summary>The card's whole height: the area begins one inset under the card's top edge, which the frame takes back.</summary>
    private double CardHeight => _card.Height - Margin.Top;

    /// <summary>The slot the head's form leaves to the body.</summary>
    private WidgetArea Slot => Under is var slot && slot.IsMeasured && _blockRoom > 0 ? slot with { Height = Math.Max(0, slot.Height - _blockRoom) } : slot;

    /// <summary>The slot under the head, the block over the list still in it.</summary>
    private WidgetArea Under => HeadLayout.Body(_card, Raster, _form == HeadForm.Bar ? _place : HeadPlace.Hidden);

    /// <summary>[S-21603] The block over the list stands or gives its room to the items.</summary>
    private void FitBlock()
    {
        var stands = _block is not null && _card.IsMeasured && _messages.Count == 0 && _form != HeadForm.Headline
            && HeadLayout.Block(Under.Height - Margin.Top, _blockTall + BlockGap, _least?.Invoke().Height ?? 0) > 0;
        _blockRoom = stands ? _blockTall + BlockGap : 0;
        if (Body.Margin.Top != _blockRoom)
        {
            Body.Margin = new Thickness(0, _blockRoom, 0, 0);
        }

        if (_block is { } block)
        {
            block.Height = _blockTall;
        }
    }

    /// <summary>The form of the card as last sized.</summary>
    private void Fit()
    {
        var keeps = !_card.IsMeasured || _up || _opening is { IsRunning: true } || _config.RolledUp || Head.Searching || Head.Renaming;
        var size = new SizeDip(_card.Width, CardHeight);
        _form = keeps ? HeadForm.Bar
            : _takes is { } takes
            ? takes(size) ? HeadForm.Headline : _place == HeadPlace.Hidden || _barred?.Invoke(size) == false ? HeadForm.Body : HeadForm.Bar
            : HeadForms.Fit(
                _card.Width,
                CardHeight,
                HeadLayout.Height(_card.Grid(Raster), _place),
                Head.TitleRoom,
                _least?.Invoke() ?? AnyBody);
        Head.Mute = _messages.Count > 0;
        FitBlock();
        Stand();
    }

    /// <summary>The form again for what changed in the card, its body told where its slot did.</summary>
    private void Refit()
    {
        if (!_card.IsMeasured)
        {
            Stand();
            return;
        }

        Fit();
        if (Slot is var slot && slot != _body)
        {
            _body = slot;
            if (BodySized is { } sized)
            {
                sized(slot);
            }
            else
            {
                _items?.Size(slot);
            }
        }
    }

    /// <summary>The head, the body and the headline shown or not, by the form, the head's place and the roll-up.</summary>
    private void Stand()
    {
        var was = (Head.Visibility, Body.Visibility, _alone);
        var bar = _place != HeadPlace.Hidden && _form == HeadForm.Bar;
        _alone = _form == HeadForm.Headline && (_small ?? (object?)_host) is not null && _messages.Count == 0;
        Show(Head, bar);
        foreach (var message in _messages)
        {
            // [S-22530] Without the bar nothing else says which widget it is.
            message.Subject = bar ? null : Head.Title;
        }

        Show(Body, !_alone && !_roll.BodyHidden);
        if (_block is { } block)
        {
            Show(block, _blockRoom > 0 && Body.Visibility == Visibility.Visible);
        }

        if (_alone && _small is null)
        {
            BuildHeadline();
            DrawHeadline();
            _face!.Size(_card);
        }

        if (_face is { } face)
        {
            Show(face, _alone && _small is null);
        }

        if (_small is { } small)
        {
            Show(small, _alone);
        }

        GiveStatus();
        if (was != (Head.Visibility, Body.Visibility, _alone))
        {
            GroundsChanged?.Invoke();
        }
    }

    private static void Show(UIElement part, bool shown)
    {
        var visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (part.Visibility != visibility)
        {
            part.Visibility = visibility;
        }
    }

    private void Opening()
    {
        if (DispatcherQueue is not { } queue || _surface is not { IsPreview: false })
        {
            return;
        }

        _opening ??= new HeldTimer(queue, Refit);
        _opening.Start(TimeSpan.FromMilliseconds(OpeningMs));
    }

    // ---- the headline ([S-20793]) ----------------------------------------------------------------------

    private void BuildHeadline()
    {
        if (_face is not null)
        {
            return;
        }

        _face = new ItemFace(_host!);
        _face.List.Margin = default;
        _face.List.Arrangement = ItemStyle.ColumnList;
        _face.List.Alone = true;
        _face.List.Lead = (lead, side) => HeadlineLead?.Invoke(lead, side);
        SetRowSpan(_face, 2);
        Children.Add(_face);
    }

    /// <summary>The headline as the kind has it now; nothing while the card shows more than it.</summary>
    private void DrawHeadline()
    {
        if (_alone && _face is { } face)
        {
            var item = Headline?.Invoke() ?? HeadlineItem.Of(Head.Title, Head.Told?.Glyph, Head.Told?.Number, Head.Told?.Words);
            face.Show(item, new ItemDraw([], ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End], [], reading: item.End is { Kind: ItemEndKind.Reading })));
        }
    }
}
