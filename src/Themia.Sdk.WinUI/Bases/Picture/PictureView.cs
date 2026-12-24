using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI.Bases.Picture;

/// <summary>
/// [S-18710]..[S-18715] The picture base's view (owner, 2026-12-16, WR-101): a widget whose content is a picture draws it here
/// and lays nothing out. The picture (<see cref="Picture"/>, a <see cref="PicturePart"/>) fills the card edge to edge, in the
/// card's corners (<see cref="Corners"/>, [S-11883]); the chip (<see cref="Chip"/>) stands at its top start on the scrim; the foot
/// item (<see cref="ShowItem"/>) is an <see cref="Item"/> drawn by the item base's own view (<see cref="ItemView"/> in the thin
/// row or the row: its title, subtitle, value, lead and its icon-button controls, every part the row has or gains), over the
/// picture's foot on the scrim (<see cref="ColourRole.Scrim"/>) or under it on the card's ground, always or only under the
/// pointer and with the keyboard focus, its room never changing (WR-12). Its states are the message base
/// (<see cref="Say(ItemListState)"/>) in place of the picture. Where the parts stand is <see cref="PictureLayout"/>'s.
/// </summary>
public sealed partial class PictureView : Grid
{
    private readonly IWidgetHost _host;
    private readonly Border _ground = new();
    private readonly Grid _body = new();
    private readonly PicturePart _picture = new();
    private readonly Border _chip;
    private readonly Ellipse _chipDot;
    private readonly FontIcon _chipGlyph;
    private readonly TextBlock _chipText;
    private readonly PictureFoot _foot = new() { VerticalAlignment = VerticalAlignment.Bottom };

    /// <summary>[S-18721] The foot item's light: the item layer's fill over the scrim and under the item, its band edge to edge.</summary>
    private readonly Border _footLight = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private readonly MessageView _message = new() { Margin = default };

    private PictureSpec _spec = PictureSpec.Bare;
    private ItemView? _item;
    private ItemBase? _itemBase;
    private Item? _shown;

    /// <summary>[S-20872] How many of the item's controls the card's width holds; -1: not laid yet.</summary>
    private int _controls = -1;

    /// <summary>[S-18719] How the widget draws its item (its held value, [S-19407]); null: the spec's parts.</summary>
    private ItemDraw? _draw;
    private PictureChip? _chipShown;
    private bool _pointer;
    private bool _focus;
    private bool _revealed;

    public PictureView(IWidgetHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;

        // Hit-testable everywhere, so the pointer over a letterbox shows a hover item too.
        Background = Family.Brush(ColourRole.Clear);

        _body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0) });
        _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });

        // [S-18712] The chip: a dot (or a glyph) and its words on the scrim, the family's radius, 8 and 4 inside.
        _chipDot = new Ellipse { Width = PictureLayout.ChipDot, Height = PictureLayout.ChipDot, VerticalAlignment = VerticalAlignment.Center };
        _chipGlyph = Family.Glyph(string.Empty, FamilyShape.Icon, ColourRole.TextSecondary);
        _chipGlyph.VerticalAlignment = VerticalAlignment.Center;
        _chipText = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        _chipText.VerticalAlignment = VerticalAlignment.Center;
        _chipText.TextWrapping = TextWrapping.NoWrap;
        _chipText.TextTrimming = TextTrimming.CharacterEllipsis;
        _chip = new Border
        {
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, Children = { _chipDot, _chipGlyph, _chipText } },
            Background = Family.Brush(ColourRole.Scrim),
            CornerRadius = Family.Radius,
            Height = PictureLayout.ChipHeight,
            Padding = new Thickness(PictureLayout.ChipPadding, 0, PictureLayout.ChipPadding, 0),
            Margin = new Thickness(PictureLayout.ChipInset, PictureLayout.ChipInset, PictureLayout.ChipInset, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
        };

        _foot.Visibility = Visibility.Collapsed;
        _foot.Children.Add(_footLight);

        // [S-18720] The picture is the card's face filling it: the layout dump names it (`pictures`), so the checks judge the card
        // by its picture, never by its kind's name.
        PictureMark.Mark(_picture);
        _body.Children.Add(_picture);
        _body.Children.Add(_chip);
        _body.Children.Add(_foot);
        _ground.Child = _body;
        Children.Add(_ground);
        Children.Add(_message);

        SizeChanged += (_, _) => Lay();
        PointerEntered += OnPointerEntered;
        PointerExited += OnPointerExited;
        PointerCanceled += OnPointerGone;
        PointerCaptureLost += OnPointerGone;
        GotFocus += (_, _) => Focused(true);
        LostFocus += (_, _) => Focused(false);
    }

    /// <summary>[S-18711] The picture part: the widget hands it its source or its own drawing and its fit.</summary>
    public PicturePart Picture => _picture;

    /// <summary>[S-18714] The message base in place of the picture (its tooltip is the widget's to set).</summary>
    public MessageView Message => _message;

    /// <summary>[S-18720] The chip's box (shown or not), for the layout dump: a mark over the picture, never over the item's text.</summary>
    public FrameworkElement ChipPart => _chip;

    /// <summary>[S-18720] The foot item's room (the scrim when over the picture), for the layout dump: the item's text stands in it.</summary>
    public FrameworkElement FootPart => _foot;

    /// <summary>The parts it draws now.</summary>
    public PictureSpec Spec => _spec;

    /// <summary>[S-18713] The foot item's view (null: none): its controls part (<see cref="ItemView.ControlsPart"/>) for a render's checks.</summary>
    public ItemView? ItemPart => _item;

    /// <summary>[S-18713] Whether a hover item shows now: the pointer over the card, its keyboard focus, or a widget's <see cref="Reveal"/>.</summary>
    public bool Revealed => _pointer || _focus || _revealed;

    /// <summary>[S-11883] The card's corners: the picture and the scrim run into them.</summary>
    public void Corners(CornerRadius corners) => _ground.CornerRadius = corners;

    /// <summary>
    /// [S-18710] Draw <paramref name="spec"/>'s parts: the foot item's base, place and when it shows, the chip's room. The item's
    /// view is made again only when its base changes, or when it stood in a lone row's form and is a list's now (that form does not go back).
    /// </summary>
    public void Use(PictureSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        _spec = spec;
        if (spec.Item != _itemBase || (spec.ItemFit is { Listed: true } && _item?.Fitted is not null))
        {
            if (_item is not null)
            {
                _foot.Take(null);
            }

            _item = spec.Item is { } itemBase && itemBase != ItemBase.Tile ? new ItemView(_host, ItemBases.Style(itemBase)) : null;
            _itemBase = _item is null ? null : spec.Item;
            if (_item is not null)
            {
                _foot.Take(_item);
                ShowShown();
            }
        }

        // [S-18713] Over the picture on the scrim; under it on the card's ground.
        var over = spec.At == PictureItemAt.Over;
        _foot.Background = over ? Family.Brush(ColourRole.Scrim) : null;
        Grid.SetRow(_foot, spec.At == PictureItemAt.Under ? 1 : 0);
        Grid.SetColumn(_foot, spec.At == PictureItemAt.Beside ? 1 : 0);
        Lay();
    }

    /// <summary>[S-18712] The chip to show (null: none). Shown only while the spec draws one and the card holds it.</summary>
    public void Chip(PictureChip? chip)
    {
        _chipShown = chip;
        if (chip is not null)
        {
            _chipText.Text = chip.Text;
            var glyph = chip.Glyph is { Length: > 0 };
            _chipDot.Visibility = glyph ? Visibility.Collapsed : Visibility.Visible;
            _chipDot.Fill = Family.Brush(chip.Role);
            _chipGlyph.Visibility = glyph ? Visibility.Visible : Visibility.Collapsed;
            _chipGlyph.Glyph = chip.Glyph ?? string.Empty;
            _chipGlyph.Foreground = Family.Brush(chip.Role);
            ToolTipService.SetToolTip(_chip, chip.Text);
        }

        Lay();
    }

    /// <summary>[S-18713] The foot item to show (null: none), in the spec's base, its controls the item's.</summary>
    public void ShowItem(Item? item) => ShowItem(item, null);

    /// <summary>
    /// [S-18719] The foot item to show (null: none), drawn as <paramref name="draw"/> says (its parts, its held value: now
    /// playing's times, [S-19407]); null: the spec's parts.
    /// </summary>
    public void ShowItem(Item? item, ItemDraw? draw)
    {
        _shown = item;
        _draw = draw;
        ShowShown();
        Lay();
    }

    /// <summary>[S-20872] Draw the item in hand with the controls the card's width holds.</summary>
    private void ShowShown()
    {
        if (_shown is not { } item || _item is null)
        {
            return;
        }

        var fewer = _controls >= 0 && _controls < item.Controls.Count && _spec.ItemRoom is null;
        _foot.Renew();
        _item.Show(fewer ? item with { Controls = ItemControls.Kept(item.Controls, _controls) } : item, Draw());
        _foot.InvalidateMeasure();
    }

    /// <summary>[S-18713] Show a hover item as under the pointer (a widget's preview of it), or let it follow the pointer again.</summary>
    public void Reveal(bool revealed)
    {
        _revealed = revealed;
        Lay();
    }

    /// <summary>
    /// [S-18721] Light the foot item as the item a click on the card acts on (<paramref name="state"/>: under the pointer, pressed
    /// or at rest): the item layer's fill over its whole band, edge to edge, under its parts; nothing moves or changes size
    /// (WR-12). A widget whose picture covers the card's own light calls it (its <c>OpensLight</c>'s paint).
    /// </summary>
    public void LightItem(ItemState state)
    {
        var lit = state != ItemState.Rest;
        if (lit)
        {
            ItemFill.Paint(_footLight, ItemRole.Row, state);
        }

        _footLight.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>[S-18714] Say <paramref name="state"/> in place of the picture, the chip and the item.</summary>
    public void Say(ItemListState state)
    {
        _message.Show(state);
        _ground.Visibility = Visibility.Collapsed;
    }

    /// <summary>[S-18714] Say a <paramref name="kind"/> message led by <paramref name="glyph"/>, with its one action where it has one; <paramref name="shorter"/>: the sentence said shorter, longest first.</summary>
    public void Say(StatusKind kind, string glyph, string sentence, string? action = null, Action? run = null, IReadOnlyList<string>? shorter = null)
    {
        _message.Show(kind, glyph, sentence, action, run, shorter: shorter);
        _ground.Visibility = Visibility.Collapsed;
    }

    /// <summary>[S-18714] Nothing to say: the picture again.</summary>
    public void Unsay()
    {
        _message.Hide();
        ToolTipService.SetToolTip(_message, null);
        _ground.Visibility = Visibility.Visible;
    }

    /// <summary>Whether a message stands in place of the picture.</summary>
    public bool Saying => _message.Shown;

    private ItemDraw Draw() => _draw ?? new([], _spec.Shape with { Controls = _spec.Controls });

    /// <summary>[S-18715] The parts where <see cref="PictureLayout.Lay"/> puts them in the card's box now.</summary>
    private void Lay()
    {
        var lay = PictureLayout.Lay(_spec, ActualWidth, ActualHeight);
        var under = _spec.At == PictureItemAt.Under && lay.Item is not null;
        _body.RowDefinitions[1].Height = new GridLength(under ? lay.Item!.Value.Height : 0);
        _body.ColumnDefinitions[1].Width = new GridLength(_spec.At == PictureItemAt.Beside && lay.Item is { } beside ? beside.Width : 0);
        _chip.Visibility = _chipShown is not null && lay.Chip is not null && PictureLayout.HoldsChip(ActualWidth, ChipWidth()) ? Visibility.Visible : Visibility.Collapsed;
        if (lay.Item is { } at)
        {
            _foot.Fits = _spec.ItemRoom is not null;
            _foot.At = _spec.ItemFit;
            _foot.Height = at.Height;
            if (lay.Controls != _controls)
            {
                _controls = lay.Controls;
                ShowShown();
            }
        }

        var item = _item is not null && _shown is not null && lay.Item is not null
            && (_spec.Shown == PictureItemShown.Always || Revealed);
        _foot.Visibility = item ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>The chip's width with its words whole, its insets not counted.</summary>
    private double ChipWidth()
    {
        if (_chipShown is null)
        {
            return 0;
        }

        _chip.Child.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return _chip.Child.DesiredSize.Width + (2 * PictureLayout.ChipPadding);
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _pointer = true;
        Lay();
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        // Exited bubbles up from every part inside (the item's buttons): only leaving this view's own box counts.
        var at = e.GetCurrentPoint(this).Position;
        if (at.X >= 0 && at.Y >= 0 && at.X < ActualWidth && at.Y < ActualHeight)
        {
            return;
        }

        _pointer = false;
        Lay();
    }

    private void OnPointerGone(object sender, PointerRoutedEventArgs e)
    {
        _pointer = false;
        Lay();
    }

    private void Focused(bool focus)
    {
        _focus = focus;
        Lay();
    }
}
