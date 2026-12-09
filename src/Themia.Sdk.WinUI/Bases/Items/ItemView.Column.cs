using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18643] [S-18647] The column item's face (the Row list's column, and a single item in the Column base) and the narrow column
/// item's (a single item in the Narrow column base): the parts where the column's one rule puts them
/// (<see cref="ColumnLayout.Slots"/>, <see cref="NarrowLayout.Slots"/>): the lead upright at the top, the title (and the column's
/// subtitle) turned along the column beside a standing bar, the value at the foot.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-18643] Whether it is drawn as the column item or the narrow one (the Row list's column on the base's cells).</summary>
    private readonly bool _column;

    /// <summary>[S-18647] Whether it is drawn as the narrow column item.</summary>
    private readonly bool _narrow;

    /// <summary>[S-18643] The parts its list draws: the column's places follow them.</summary>
    private ItemShape _columnShape;

    /// <summary>[S-18643] The parts the column item's list draws (its panel lays by them).</summary>
    internal ItemShape ColumnShape => _columnShape;

    /// <summary>[S-18647] Whether it is the narrow column item.</summary>
    internal bool Narrow => _narrow;

    /// <summary>[S-18643] The column item: turned texts start at the column's foot end of their run; the lead and the value centred.</summary>
    private void BuildColumn()
    {
        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextAlignment = TextAlignment.Left;
            text.HorizontalAlignment = HorizontalAlignment.Stretch;
            text.VerticalAlignment = VerticalAlignment.Stretch;
        }

        _figure.TextAlignment = TextAlignment.Center;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action, _lead })
        {
            part.HorizontalAlignment = HorizontalAlignment.Center;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        _block.HorizontalAlignment = HorizontalAlignment.Stretch;
        _block.VerticalAlignment = VerticalAlignment.Stretch;
        _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _bar.VerticalAlignment = VerticalAlignment.Stretch;
        _bar.Width = double.NaN;
        _bar.Margin = default;
        Children.Add(new ColumnPanel(this) { Children = { _lead, _block, _title, _subtitle, _bar } });
    }
}

/// <summary>
/// [S-18643] [S-18647] The column item's parts laid by its rule: an upright part centred in its box, a turned one laid along its
/// box's length and turned by <see cref="ColumnLayout.Turn"/> about the box's centre (so the box is what it draws, the layout dump's
/// and the checks' box too). The narrow column's value stands upright where its line fits the column, else turned along the foot.
/// </summary>
internal sealed partial class ColumnPanel(ItemView owner) : Panel
{
    private bool _endTurned;

    protected override Size MeasureOverride(Size availableSize)
    {
        var narrow = owner.Narrow;
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : narrow ? NarrowLayout.Width : ColumnLayout.Width;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : narrow ? NarrowLayout.Height : ColumnLayout.Height;
        if (Children.Count < 5)
        {
            return new Size(width, height);
        }

        var end = Children[1];
        if (narrow)
        {
            // Upright where the whole line fits the column; else along the foot, its unit kept while the foot holds it.
            owner.FitEnd(double.PositiveInfinity);
            end.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _endTurned = !NarrowLayout.Upright(end.DesiredSize.Width, width);
            owner.FitEnd(_endTurned ? NarrowLayout.Foot : NarrowLayout.Inner);
        }
        else
        {
            owner.FitEnd(Math.Max(0, width - (2 * Themia.Sdk.Kit.FamilySpace.Inset)));
        }

        var slots = Slots(width, height);
        Measure(Children[0], slots.Lead);
        Measure(end, slots.End);
        Measure(Children[2], slots.Title);
        Measure(Children[3], slots.Subtitle);
        Measure(Children[4], slots.Bar);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count < 5)
        {
            return finalSize;
        }

        var slots = Slots(finalSize.Width, finalSize.Height);
        Centred(Children[0], slots.Lead);
        if (slots.End.Turned)
        {
            Along(Children[1], slots.End);
        }
        else
        {
            Centred(Children[1], slots.End);
        }

        Along(Children[2], slots.Title);
        Along(Children[3], slots.Subtitle);
        Upright(Children[4]);
        Children[4].Arrange(new Rect(slots.Bar.X, slots.Bar.Y, slots.Bar.Width, slots.Bar.Height));
        return finalSize;
    }

    private ColumnSlots Slots(double width, double height)
        => owner.Narrow ? NarrowLayout.Slots(owner.ColumnShape, width, height, _endTurned) : ColumnLayout.Slots(owner.ColumnShape, width, height);

    /// <summary>A part measured for its box: along its length where it is turned.</summary>
    private static void Measure(UIElement part, ColumnBox box)
        => part.Measure(box.Turned ? new Size(box.Height, box.Width) : new Size(box.Width, box.Height));

    /// <summary>An upright part centred in its box (no wider, no taller than it).</summary>
    private static void Centred(UIElement part, ColumnBox box)
    {
        Upright(part);
        var w = Math.Min(part.DesiredSize.Width, box.Width);
        var h = Math.Min(part.DesiredSize.Height, box.Height);
        part.Arrange(new Rect(box.X + ((box.Width - w) / 2), box.Y + ((box.Height - h) / 2), w, h));
    }

    /// <summary>A turned part: laid as a line as long as the box is tall, turned about the box's centre into it.</summary>
    private static void Along(UIElement part, ColumnBox box)
    {
        var (cx, cy) = (box.X + (box.Width / 2), box.Y + (box.Height / 2));
        part.RenderTransformOrigin = new Point(0.5, 0.5);
        if (part.RenderTransform is not RotateTransform turn)
        {
            // One transform per part: a transform is not shared between elements.
            turn = new RotateTransform();
            part.RenderTransform = turn;
        }

        turn.Angle = ColumnLayout.Turn;
        part.Arrange(new Rect(cx - (box.Height / 2), cy - (box.Width / 2), box.Height, box.Width));
    }

    private static void Upright(UIElement part)
    {
        if (part.RenderTransform is RotateTransform)
        {
            part.RenderTransform = null;
        }
    }
}
