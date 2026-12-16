using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Picture;

/// <summary>
/// [S-18711] The picture base's picture part: one picture filling its box as its fit says (whole, cropped, stretched), centred,
/// clipped to its corners. The widget hands in the source (<see cref="Source"/>) or, for a picture it draws itself (a stream's
/// turned frame and its video player, a gallery's turned sticker), that drawing (<see cref="Hold"/>); the part loads nothing.
/// The base's one picture is one (<see cref="PictureView.Picture"/>); a widget's arrangement of many (the gallery's grid and
/// mosaic, its scatter's prints) lays several, each in its own box, the arrangement the widget's (WR-26: many is no base).
/// </summary>
public sealed partial class PicturePart : Grid
{
    /// <summary>The frame the picture stands in: its corners clip it, its ground is the placeholder.</summary>
    private readonly Border _frame = new();

    private readonly Image _image = new()
    {
        Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };

    public PicturePart()
    {
        _frame.Child = _image;
        Children.Add(_frame);
    }

    /// <summary>The corners the picture is clipped to (the card's, a tile's, none).</summary>
    public CornerRadius Corners
    {
        get => _frame.CornerRadius;
        set => _frame.CornerRadius = value;
    }

    /// <summary>An edge round the picture (a print's hairline): its brush and thickness.</summary>
    public void Edge(Microsoft.UI.Xaml.Media.Brush? brush, double thickness)
    {
        _frame.BorderBrush = brush;
        _frame.BorderThickness = new Thickness(thickness);
    }

    /// <summary>What it holds now: the image or the widget's own drawing (<see cref="Hold"/>).</summary>
    public UIElement? Held => _frame.Child;

    /// <summary>The image it draws the source with (a widget reads its decoded shape from it).</summary>
    public Image Image => _image;

    /// <summary>The picture: the widget's, decoded at the size it is drawn; null for none.</summary>
    public ImageSource? Source
    {
        get => _image.Source;
        set => _image.Source = value;
    }

    /// <summary>How the picture fills the box.</summary>
    public PictureFill Fit
    {
        get => FitOf(_image.Stretch);
        set => _image.Stretch = StretchOf(value);
    }

    /// <summary>
    /// [S-18711] Hold <paramref name="drawing"/> (a picture the widget draws itself) in place of the image; null: the image
    /// again. The image is let go of first, so a drawing may hold it.
    /// </summary>
    public void Hold(UIElement? drawing)
    {
        _frame.Child = null;
        _frame.Child = drawing ?? _image;
    }

    /// <summary>[S-18711] The picture's placeholder while it decodes: the family's subtle fill; false: none (a cut-out picture shows the card).</summary>
    public void Backed(bool backed) => _frame.Background = backed ? Family.Brush(ColourRole.Subtle) : null;

    /// <summary>The XAML stretch of a fit.</summary>
    public static Stretch StretchOf(PictureFill fit) => fit switch
    {
        PictureFill.Cover => Stretch.UniformToFill,
        PictureFill.Stretch => Stretch.Fill,
        _ => Stretch.Uniform,
    };

    private static PictureFill FitOf(Stretch stretch) => stretch switch
    {
        Stretch.UniformToFill => PictureFill.Cover,
        Stretch.Fill => PictureFill.Stretch,
        _ => PictureFill.Fit,
    };
}
