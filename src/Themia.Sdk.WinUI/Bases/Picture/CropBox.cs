using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Picture;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Picture;

/// <summary>
/// [S-21340] A picture filling its box, cropped where <see cref="PictureCrop"/> says; its one child draws the picture. Until the picture's
/// shape is known (<see cref="Aspect"/>), and where it is to stand whole (<see cref="Whole"/>), the child has the box itself.
/// </summary>
public sealed partial class CropBox : Panel
{
    private readonly RectangleGeometry _clip = new();

    public CropBox()
    {
        Clip = _clip;
    }

    /// <summary>The picture's width over its height; null while it is not known.</summary>
    public double? Aspect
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

    /// <summary>Whether the picture stands whole in the box: the child fits itself in it.</summary>
    public bool Whole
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

    protected override Size MeasureOverride(Size availableSize)
    {
        var room = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
        var box = Box(room);
        foreach (var child in Children)
        {
            child.Measure(new Size(box.Width, box.Height));
        }

        return room;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var box = Box(finalSize);
        foreach (var child in Children)
        {
            child.Arrange(box);
        }

        _clip.Rect = new Rect(0, 0, finalSize.Width, finalSize.Height);
        return finalSize;
    }

    private Rect Box(Size room)
    {
        if (Whole || Aspect is not { } aspect)
        {
            return new Rect(0, 0, room.Width, room.Height);
        }

        var box = PictureCrop.Of(room.Width, room.Height, aspect);
        return new Rect(box.X, box.Y, box.Width, box.Height);
    }
}
