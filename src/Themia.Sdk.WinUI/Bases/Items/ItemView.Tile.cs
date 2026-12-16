using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18646] The tile's face of an item (the Grid's cell, and a single item in the Tile base): its parts placed where the tile's
/// one rule puts them (<see cref="TileLayout.Slots"/>): the lead at the top left, the end at the top right, the title over the
/// subtitle under them, the bar along the foot. [S-18693] An item with a control has it at the top right and its value under the
/// title (WR-68). A part the kind draws keeps its place, empty on an item without it.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-18646] Whether it is drawn as the tile (the Grid's cell on the base's cells).</summary>
    private bool _tile;

    /// <summary>[S-18646] The tile: every part from its top-left, nothing centred.</summary>
    private void BuildTile()
    {
        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextAlignment = TextAlignment.Left;
        }

        _figure.TextAlignment = TextAlignment.Right;

        // [S-18649] A value wider than its kind's one size allows (a kind whose widest does not fit at the smallest step) is cut
        // with its ellipsis, its size kept.
        _figure.TextTrimming = TextTrimming.CharacterEllipsis;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = HorizontalAlignment.Right;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        _block.VerticalAlignment = VerticalAlignment.Center;
        _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _bar.Height = Themia.Sdk.Kit.FamilyShape.Track;
        _bar.Margin = default;
        Children.Add(new TilePanel { Children = { _lead, _block, _title, _subtitle, _bar } });
    }

    /// <summary>
    /// [S-18685] Whether its tile is a single item's drawn alone, scaled as one to its box (WR-60); a list's tile keeps its cell.
    /// No effect on another face.
    /// </summary>
    internal bool ScalesTile
    {
        set
        {
            if (Children.OfType<TilePanel>().FirstOrDefault() is { } panel)
            {
                panel.Scales = value;
            }
        }
    }

    /// <summary>[S-18646] The title on two lines where the item has no subtitle (<see cref="TileLayout.TitleLines"/>), else one.</summary>
    private void TileTitle(bool control)
    {
        // [S-18693] A tile with a control has its value under the title: the title keeps its one line.
        var lines = control ? 1 : TileLayout.TitleLines(_subtitle.Text.Length > 0);
        _title.MaxLines = lines;
        _title.TextWrapping = lines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
    }
}

/// <summary>
/// [S-18646] The tile's parts laid by <see cref="TileLayout.Slots"/>: the lead centred in its slot, the end's block right-aligned
/// in the head band and centred down it (no wider than the band left of the lead), the title and the subtitle across (a
/// two-line title over both their lines), the bar along the foot.
/// </summary>
internal sealed partial class TilePanel : Panel
{
    /// <summary>[S-18676] The status mark's room at the head band's end: the end stands that much further in (0: none).</summary>
    public double Mark
    {
        get => _mark;
        set
        {
            if (!_mark.Equals(value))
            {
                _mark = value;
                InvalidateArrange();
            }
        }
    }

    private double _mark;

    /// <summary>
    /// [S-18685] Whether the tile is a single item's, drawn alone (WR-60): it scales as one to its box
    /// (<see cref="TileLayout.Scale"/>), the inset kept, centred in it ([S-19408]); a list's tile never does (its cell is fixed).
    /// </summary>
    public bool Scales
    {
        get => _scales;
        set
        {
            if (value != _scales)
            {
                _scales = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _scales;
    private double _scale = 1;
    private double _laidWidth = TileLayout.Width;
    private readonly Microsoft.UI.Xaml.Media.CompositeTransform _transform = new();

    public TilePanel() => RenderTransform = _transform;

    /// <summary>
    /// [S-19847] Where a mark of <paramref name="room"/> (card DIPs) stands in the head band and whether the lead stays
    /// (<see cref="TileLayout.MarkPlace"/>), from the end's width as laid beside the lead.
    /// </summary>
    public TileMarkPlace Place(double room)
        => Children.Count < 5 ? new TileMarkPlace(Leads, Corner: false)
            : Controls ? new TileMarkPlace(Leads, Corner: room > 0 && Children[1].DesiredSize.Width <= EndRoom(_laidWidth) - (room / _scale))
            : TileLayout.MarkPlace(_laidWidth, Children[1].DesiredSize.Width, room / _scale, Leads);

    /// <summary>Whether the tile draws a lead (its item has one).</summary>
    public bool Leads => Children.Count >= 5 && Children[0].Visibility == Visibility.Visible;

    /// <summary>[S-19847] Whether the lead gives way to the mark: not drawn, its room the end's.</summary>
    public bool LeadGives
    {
        get => _leadGives;
        set
        {
            if (value != _leadGives)
            {
                _leadGives = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _leadGives;

    /// <summary>[S-18685] The box the parts are laid in and the scale they are drawn at, for a box of <paramref name="size"/>.</summary>
    private (double Width, double Height, double Scale) Laid(Size size)
    {
        var width = double.IsFinite(size.Width) ? size.Width : TileLayout.Width;
        var height = double.IsFinite(size.Height) ? size.Height : TileLayout.Natural;
        if (!_scales)
        {
            return (width, height, 1);
        }

        // [S-19408] WR-90: the tile's own box, scaled as one and centred in the card (TileLayout.Centred).
        return (TileLayout.Width, TileLayout.Natural, TileLayout.Scale(width, height));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (width, height, _) = Laid(availableSize);
        var outer = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : width, double.IsFinite(availableSize.Height) ? availableSize.Height : height);
        var slots = TileLayout.Slots(width, height);
        if (Children.Count < 5)
        {
            return outer;
        }

        if (Controls)
        {
            Children[5].Measure(new Size(EndRoom(width), slots.Band.Height));
        }

        Children[0].Measure(new Size(slots.Lead.Width, slots.Lead.Height));
        Children[1].Measure(Controls ? new Size(slots.Value.Width, slots.Value.Height) : new Size(EndRoom(width), slots.Band.Height));
        var title = TitleBox(slots);
        Children[2].Measure(new Size(title.Width, title.Height));
        Children[3].Measure(new Size(slots.Subtitle.Width, slots.Subtitle.Height));
        Children[4].Measure(new Size(slots.Bar.Width, slots.Bar.Height));
        return outer;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (width, height, scale) = Laid(finalSize);
        (_scale, _laidWidth) = (scale, width);

        // [S-18685] Drawn scale times larger from the inset's corner: the inset stays the family's; [S-19408] the whole face
        // centred in the card where the card is wider or taller than its shape (WR-90, WR-88).
        var shift = Themia.Sdk.Kit.FamilySpace.Inset * (1 - scale);
        var (x, y) = _scales ? TileLayout.Centred(finalSize.Width, finalSize.Height, scale) : (0, 0);
        (_transform.ScaleX, _transform.ScaleY, _transform.TranslateX, _transform.TranslateY) = (scale, scale, shift + x, shift + y);
        if (Children.Count < 5)
        {
            return finalSize;
        }

        var mark = _mark / scale;
        var slots = TileLayout.Slots(width, height);
        var (lead, end, title, subtitle, bar) = (Children[0], Children[1], Children[2], Children[3], Children[4]);
        // [S-19847] A lead that gives way to the mark is not drawn.
        lead.Opacity = _leadGives ? 0 : 1;
        var leadSize = lead.DesiredSize;
        lead.Arrange(new Rect(slots.Lead.X + ((slots.Lead.Width - leadSize.Width) / 2), slots.Lead.Y + ((slots.Lead.Height - leadSize.Height) / 2), leadSize.Width, leadSize.Height));
        if (Controls)
        {
            // [S-18693] WR-68: the one control at the top right, where the end stood; the value on the texts' second line, from
            // the inset's start, in the subtitle's place.
            var control = Children[5];
            var controlWidth = Math.Min(control.DesiredSize.Width, EndRoom(width));
            var controlHeight = Math.Min(control.DesiredSize.Height, slots.Band.Height);
            control.Arrange(new Rect(slots.Band.X + slots.Band.Width - controlWidth, slots.Band.Y + ((slots.Band.Height - controlHeight) / 2), controlWidth, controlHeight));
            var valueWidth = Math.Min(end.DesiredSize.Width, slots.Value.Width);
            var valueHeight = Math.Min(end.DesiredSize.Height, slots.Value.Height);
            end.Arrange(new Rect(slots.Value.X, slots.Value.Y + ((slots.Value.Height - valueHeight) / 2), valueWidth, valueHeight));
            title.Arrange(Rect(slots.Title));
            subtitle.Arrange(new Rect(slots.Subtitle.X, slots.Subtitle.Y, 0, 0));
            bar.Arrange(Rect(slots.Bar));
            return finalSize;
        }

        var endWidth = Math.Max(0, Math.Min(end.DesiredSize.Width, EndRoom(width) - mark));
        var endHeight = Math.Min(end.DesiredSize.Height, slots.Band.Height);
        end.Arrange(new Rect(slots.Band.X + slots.Band.Width - mark - endWidth, slots.Band.Y + ((slots.Band.Height - endHeight) / 2), endWidth, endHeight));
        title.Arrange(Rect(TitleBox(slots)));
        subtitle.Arrange(Rect(slots.Subtitle));
        bar.Arrange(Rect(slots.Bar));
        return finalSize;
    }

    /// <summary>The title's box: its line, or the texts' whole room where it takes two lines.</summary>
    private TileBox TitleBox(TileSlots slots) => !Controls && Children[2] is TextBlock { MaxLines: > 1 } ? slots.Texts : slots.Title;

    /// <summary>The head band's room for the end: right of the lead (and its gap) where a lead is drawn ([S-19847]: and kept).</summary>
    private double EndRoom(double width) => TileLayout.EndRoom(width, Leads && !_leadGives);

    private static Rect Rect(TileBox box) => new(box.X, box.Y, box.Width, box.Height);

    /// <summary>[S-18693] Whether the tile has a control (its sixth part), at its top right (WR-68).</summary>
    private bool Controls => Children.Count > 5;
}
