using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21346] The state's mark: the accent's dot, the caution's glyph, the pause or the camera.</summary>
internal sealed partial class StreamMarkView : Grid
{
    /// <summary>The dot; a glyph has the family's small box.</summary>
    private const double Dot = FamilySpace.S2;

    public StreamMarkView()
    {
        VerticalAlignment = VerticalAlignment.Center;
    }

    public static double Wide(StreamMark mark) => mark == StreamMark.Dot ? Dot : FamilyShape.Icon;

    /// <param name="held">Every mark has a glyph's room, so what stands before it stays as the state changes.</param>
    public void Show(StreamMark mark, bool held = false)
    {
        Width = held ? FamilyShape.Icon : Wide(mark);
        Children.Clear();
        Children.Add(Of(mark, FamilyShape.Icon));
    }

    public static FrameworkElement Of(StreamMark mark, double size) => mark switch
    {
        StreamMark.Dot => new Ellipse { Width = Dot, Height = Dot, Fill = Family.Brush(ColourRole.Accent), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center },
        StreamMark.Warning => Family.Glyph(Glyphs.Warning, size, ColourRole.Caution),
        StreamMark.Pause => Family.Glyph(Glyphs.Pause, size, ColourRole.TextPrimary),
        _ => Family.Glyph(VideoStreamModule.Glyph, size, ColourRole.TextTertiary),
    };
}

/// <summary>[S-21345] The stream's picture, and nothing on it: framed under the title bar, else to the card's edges.</summary>
internal sealed partial class StreamPanel : Grid
{
    /// <summary>[S-21347] A picture that is not live is dimmed.</summary>
    private const double Dimmed = 0.45;

    private readonly CropBox _crop = new();

    public StreamPanel()
    {
        Children.Add(_crop);
        SizeChanged += (_, args) => PictureSized?.Invoke(new GraphBox(0, 0, args.NewSize.Width, args.NewSize.Height));
    }

    /// <summary>The picture has another box: the frames are decoded for its size.</summary>
    public event Action<GraphBox>? PictureSized;

    /// <summary>What draws the picture.</summary>
    public void Hold(UIElement picture) => _crop.Children.Add(picture);

    /// <summary>[S-22843] Its margins and corners; <paramref name="card"/>: the card's own, where no title bar stands.</summary>
    public void Stand(PictureFrame frame, CornerRadius card)
    {
        Margin = new Thickness(frame.Side, frame.End, frame.Side, frame.End);
        CornerRadius = frame.Radius is { } radius ? new CornerRadius(radius) : card;
    }

    /// <param name="aspect">The picture's shape as it is turned; null: not known.</param>
    public void Show(bool live, double? aspect, StreamFit fit)
    {
        // Fitted by itself where it is to stand whole or stretched; cropped to the band that matters where it fills.
        _crop.Whole = fit != StreamFit.Cover;
        _crop.Aspect = aspect;
        _crop.Opacity = live ? 1 : Dimmed;

        // Dimmed against a ground of its own: a transparent card's wallpaper never shows through a picture.
        Background = Family.Brush(live ? ColourRole.Clear : ColourRole.Solid);
    }
}
