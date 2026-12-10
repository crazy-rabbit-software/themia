using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18646] The tile's face of an item (the Grid's cell, and a single item in the Tile base): its parts placed where the tile's
/// one rule puts them (<see cref="TileLayout.Slots"/>): the lead at the top left, the end at the top right, the title over the
/// subtitle under them, the bar along the foot. A part the kind draws keeps its place, empty on an item without it.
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

    /// <summary>[S-18646] The title on two lines where the item has no subtitle (<see cref="TileLayout.TitleLines"/>), else one.</summary>
    private void TileTitle()
    {
        var lines = TileLayout.TitleLines(_subtitle.Text.Length > 0);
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

    /// <summary>[S-18676] Whether the head band holds the end whole with <paramref name="room"/> taken at its end.</summary>
    public bool HoldsEnd(double room)
        => Children.Count >= 5 && Children[1].DesiredSize.Width <= EndRoom(ActualWidth > 0 ? ActualWidth : TileLayout.Width) - room;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : TileLayout.Width;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : TileLayout.Natural;
        var slots = TileLayout.Slots(width, height);
        if (Children.Count < 5)
        {
            return new Size(width, height);
        }

        Children[0].Measure(new Size(slots.Lead.Width, slots.Lead.Height));
        Children[1].Measure(new Size(EndRoom(width), slots.Band.Height));
        var title = TitleBox(slots);
        Children[2].Measure(new Size(title.Width, title.Height));
        Children[3].Measure(new Size(slots.Subtitle.Width, slots.Subtitle.Height));
        Children[4].Measure(new Size(slots.Bar.Width, slots.Bar.Height));
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count < 5)
        {
            return finalSize;
        }

        var slots = TileLayout.Slots(finalSize.Width, finalSize.Height);
        var (lead, end, title, subtitle, bar) = (Children[0], Children[1], Children[2], Children[3], Children[4]);
        var leadSize = lead.DesiredSize;
        lead.Arrange(new Rect(slots.Lead.X + ((slots.Lead.Width - leadSize.Width) / 2), slots.Lead.Y + ((slots.Lead.Height - leadSize.Height) / 2), leadSize.Width, leadSize.Height));
        var endWidth = Math.Min(end.DesiredSize.Width, EndRoom(finalSize.Width) - _mark);
        var endHeight = Math.Min(end.DesiredSize.Height, slots.Band.Height);
        end.Arrange(new Rect(slots.Band.X + slots.Band.Width - _mark - endWidth, slots.Band.Y + ((slots.Band.Height - endHeight) / 2), endWidth, endHeight));
        title.Arrange(Rect(TitleBox(slots)));
        subtitle.Arrange(Rect(slots.Subtitle));
        bar.Arrange(Rect(slots.Bar));
        return finalSize;
    }

    /// <summary>The title's box: its line, or the texts' whole room where it takes two lines.</summary>
    private TileBox TitleBox(TileSlots slots) => Children[2] is TextBlock { MaxLines: > 1 } ? slots.Texts : slots.Title;

    /// <summary>The head band's room for the end: right of the lead (and its gap) where a lead is drawn.</summary>
    private double EndRoom(double width) => TileLayout.EndRoom(width, Children[0].Visibility == Visibility.Visible);

    private static Rect Rect(TileBox box) => new(box.X, box.Y, box.Width, box.Height);
}
