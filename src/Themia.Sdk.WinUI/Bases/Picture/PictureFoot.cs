using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.WinUI.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Picture;

/// <summary>
/// [S-20873] The foot item's room on the picture base: its light and the item over it, both filling it. The item stands as a
/// list draws it, or (<see cref="Fits"/>) as a lone row in the form and at the scale its room holds ([S-20604]).
/// </summary>
internal sealed partial class PictureFoot : Panel
{
    private ItemView? _item;

    /// <summary>Whether the item is fitted to the room.</summary>
    public bool Fits
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                InvalidateMeasure();
            }
        }
    }

    /// <summary>[S-20880] The box and the scale the widget's own forms give the fitted item; null: the room is its box.</summary>
    public PictureItemFit? At
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                InvalidateMeasure();
            }
        }
    }

    private readonly CompositeTransform _drawn = new();

    /// <summary>Hold <paramref name="item"/> in place of the one before; null: none.</summary>
    public void Take(ItemView? item)
    {
        if (_item is not null)
        {
            Children.Remove(_item);
        }

        _item = item;
        if (item is not null)
        {
            Children.Add(item);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var room = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
        foreach (var child in Children)
        {
            child.Measure(ReferenceEquals(child, _item) ? Of(room) : room);
        }

        return room;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (Fits && ReferenceEquals(child, _item))
            {
                child.Measure(Of(finalSize));
                var box = Box(finalSize);
                var own = 1.0;
                if (At is { Listed: true })
                {
                    _item!.Arrange(new Rect(0, 0, box.Width, box.Height));
                }
                else
                {
                    _item!.ArrangeRow(box.Width, box.Height);
                    own = Fit(box);
                }

                if (At is { } at)
                {
                    // One transform for the row's own scale and the widget's, about the box's top left.
                    _drawn.ScaleX = _drawn.ScaleY = at.Scale * own;
                    _drawn.TranslateX = ((finalSize.Width - (at.Width * at.Scale)) / 2) + (at.Shift * at.Scale);
                    _drawn.TranslateY = (finalSize.Height - (at.Height * at.Scale)) / 2;
                    _item.RenderTransform = _drawn;
                }
            }
            else
            {
                child.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            }
        }

        return finalSize;
    }

    /// <summary>The form the item takes in <paramref name="box"/>; the whole line ([S-20884]) is the one of a box wide enough for any text.</summary>
    private double Fit(Size box) => _item!.FitRow(At is { Whole: true } ? Math.Max(box.Width, AnyWidth) : box.Width, box.Height);

    private const double AnyWidth = 1000;

    /// <summary>
    /// Before the item is shown anew: lay it on its line. A stack's controls keep a gap over them that the row counts as their own height
    /// when it measures the next item, and the stack would change its form with every track.
    /// </summary>
    public void Renew()
    {
        if (Fits && At is not { Listed: true } && _item?.Item is not null)
        {
            _item.FitRow(AnyWidth, PictureLayout.Band);
        }
    }

    private Size Box(Size room) => At is { } at ? new Size(at.Width, at.Height) : room;

    /// <summary>The room the item is laid in: this one over the scale of the form it takes in it.</summary>
    private Size Of(Size room)
    {
        if (!Fits || room.Width <= 0 || room.Height <= 0)
        {
            return room;
        }

        room = Box(room);
        if (At is { Listed: true })
        {
            return room;
        }

        var scale = Fit(room);
        return new Size(room.Width / scale, room.Height / scale);
    }
}
