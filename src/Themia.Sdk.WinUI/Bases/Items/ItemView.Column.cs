using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18643] The column item's face (the Row list's column, and a single item in the Column base): its parts on one centred axis
/// where the column's one rule puts them (<see cref="ColumnLayout.Slots"/>): the lead, the hero, at the top; the value's line
/// under it; the title on up to two lines, the subtitle on the lines it leaves, the note; the bar along the foot.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-18643] Whether it is drawn as the column item (the Row list's column on the base's cells).</summary>
    private readonly bool _column;

    /// <summary>[S-18643] The parts its list draws: the column's places follow them.</summary>
    private ItemShape _columnShape;

    /// <summary>[S-18643] The parts the column item's list draws (its panel lays by them).</summary>
    internal ItemShape ColumnShape => _columnShape;

    /// <summary>[S-18643] The column item: every part centred across the column, the texts wrapping before they are cut.</summary>
    private void BuildColumn()
    {
        foreach (var text in new[] { _title, _subtitle, _note })
        {
            text.TextAlignment = TextAlignment.Center;
            text.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextWrapping = TextWrapping.WrapWholeWords;
        }

        _title.MaxLines = ColumnLayout.TitleLines;
        _figure.TextAlignment = TextAlignment.Center;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action, _lead })
        {
            part.HorizontalAlignment = HorizontalAlignment.Center;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        _block.VerticalAlignment = VerticalAlignment.Center;
        _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _bar.Height = FamilyShape.Track;
        _bar.Margin = default;
        Children.Add(new ColumnPanel(this) { Children = { _lead, _block, _title, _subtitle, _note, _bar } });
    }
}

/// <summary>
/// [S-18643] The column item's parts laid by <see cref="ColumnLayout.Slots"/>: the lead and the value's line centred in their
/// boxes, the title measured for its lines (one or two) and the subtitle given the lines it leaves, the note under its last line, the bar
/// along the foot.
/// </summary>
internal sealed partial class ColumnPanel(ItemView owner) : Panel
{
    private int _titleLines = 1;
    private int _subtitleLines = 1;

    protected override Size MeasureOverride(Size availableSize)
    {
        var shape = owner.ColumnShape;
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : ColumnLayout.Width;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : ColumnLayout.Natural(shape);
        if (Children.Count < 6)
        {
            return new Size(width, height);
        }

        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var title = Children[2];
        title.Measure(new Size(inner, ColumnLayout.TitleLines * FamilyType.Body.LineHeight));
        _titleLines = title.DesiredSize.Height > 1.5 * FamilyType.Body.LineHeight ? 2 : 1;
        var slots = ColumnLayout.Slots(shape, width, height, _titleLines);
        if (Children[3] is TextBlock subtitle)
        {
            subtitle.MaxLines = slots.SubtitleLines;
        }

        Children[0].Measure(new Size(inner, slots.Lead.Height));
        Children[1].Measure(new Size(inner, slots.End.Height));
        Children[3].Measure(new Size(slots.Subtitle.Width, slots.Subtitle.Height));
        _subtitleLines = Children[3].DesiredSize.Height > 1.5 * FamilyType.Caption.LineHeight ? 2 : 1;
        slots = ColumnLayout.Slots(shape, width, height, _titleLines, _subtitleLines);
        Children[4].Measure(new Size(slots.Note.Width, slots.Note.Height));
        Children[5].Measure(new Size(slots.Bar.Width, slots.Bar.Height));
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count < 6)
        {
            return finalSize;
        }

        var slots = ColumnLayout.Slots(owner.ColumnShape, finalSize.Width, finalSize.Height, _titleLines, _subtitleLines);
        Centred(Children[0], slots.Lead);
        Centred(Children[1], slots.End);
        Children[2].Arrange(Rect(slots.Title));
        Children[3].Arrange(Rect(slots.Subtitle));
        Children[4].Arrange(Rect(slots.Note));
        Children[5].Arrange(Rect(slots.Bar));
        return finalSize;
    }

    /// <summary>A part centred in its box (no wider, no taller than it).</summary>
    private static void Centred(UIElement part, ColumnBox box)
    {
        var w = Math.Min(part.DesiredSize.Width, box.Width);
        var h = Math.Min(part.DesiredSize.Height, box.Height);
        part.Arrange(new Rect(box.X + ((box.Width - w) / 2), box.Y + ((box.Height - h) / 2), w, h));
    }

    private static Rect Rect(ColumnBox box) => new(box.X, box.Y, box.Width, box.Height);
}
