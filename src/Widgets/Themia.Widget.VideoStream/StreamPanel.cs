using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21345] What the panel draws now.</summary>
/// <param name="Name">What the user calls the stream; empty where the plate is not to say it.</param>
/// <param name="Words">The state's words, the longest first (<see cref="StreamWords.Of"/>); none: the title bar says them.</param>
/// <param name="Held">The longest they get (<see cref="StreamWords.Held"/>).</param>
/// <param name="Barred">A title bar stands over the panel.</param>
/// <param name="Asked">The state's button, where it has one.</param>
/// <param name="Ended">The title bar has that button.</param>
/// <param name="Aspect">The picture's shape as it is turned; null: not known.</param>
internal sealed record StreamTold(StreamState State, string Name, IReadOnlyList<string> Words, string Held, double? Aspect, StreamFit Fit, StreamButton Asked = StreamButton.None, bool Ended = true, bool Barred = true);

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

/// <summary>[S-21345] The stream's picture and the plate at its foot, where <see cref="StreamArrangement"/> says.</summary>
internal sealed partial class StreamPanel : PlacedPanel
{
    /// <summary>[S-21347] A picture that is not live: dimmed, and almost gone where its glyph has no plate.</summary>
    private const double Dimmed = 0.45, Faint = 0.2;

    /// <summary>[S-21345] The name where 14 strong does not fit.</summary>
    private static TypeStep Small => FamilyType.Caption with { SemiBold = true };

    private readonly CropBox _crop = new();
    private readonly TextBlock _name = Family.Text(FamilyType.BodyStrong);
    private readonly TextBlock _words = Family.Text(FamilyType.Caption);
    private readonly StreamMarkView _mark = new();
    private readonly StackPanel _line = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S2, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _foot = new() { CornerRadius = Family.Radius, IsHitTestVisible = false, Padding = new Thickness(FamilySpace.S2, 0, FamilySpace.S2, 0) };
    private readonly Border _glyph = new() { CornerRadius = Family.Radius, IsHitTestVisible = false };
    private readonly Border _press = new();
    private readonly TextRuler _ruler = new();
    private readonly PicturePlate _plate;

    private StreamTold _told = new(StreamState.Connecting, string.Empty, [], string.Empty, null, StreamFit.Cover);
    private IReadOnlyDictionary<StreamButton, PlateButton> _over = new Dictionary<StreamButton, PlateButton>();
    private int _stands;
    private StreamFace _face;

    public StreamPanel()
    {
        Host = new Grid { Background = Family.Brush(ColourRole.Clear) };
        Host.Children.Add(_crop);
        _plate = new PicturePlate(Host);
        _plate.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => GiveWay());
        Host.Children.Add(_plate);
        _name.VerticalAlignment = _words.VerticalAlignment = VerticalAlignment.Center;
        _name.TextWrapping = _words.TextWrapping = TextWrapping.NoWrap;
        Family.Figures(_words);
        _line.Children.Add(_name);
        _line.Children.Add(_mark);
        _line.Children.Add(_words);
        _foot.Child = _line;
    }

    /// <summary>The picture's box: the picture and the buttons over it.</summary>
    private Grid Host { get; }

    /// <summary>The picture has another box: the frames are decoded for its size.</summary>
    public event Action<GraphBox>? PictureSized;

    /// <summary>What draws the picture.</summary>
    public void Hold(UIElement picture) => _crop.Children.Add(picture);

    /// <summary>The buttons over the picture as under the pointer (a render), or following it again.</summary>
    public void Reveal(bool revealed) => _plate.Reveal(revealed);

    /// <param name="over">The buttons over the picture under the pointer, in their order.</param>
    /// <param name="button">What the words end in; null: nothing to do about the state, or the title bar has it.</param>
    public void Show(StreamTold told, IReadOnlyDictionary<StreamButton, PlateButton> over, FrameworkElement? button)
    {
        _press.Child = button;
        (_told, _over) = (told, over);
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var mark = StreamWords.Mark(_told.State);
        var face = StreamArrangement.For(width, height, new StreamSay(
            _ruler.Wide(_told.Name, FamilyType.BodyStrong),
            _ruler.Wide(_told.Name, Small),
            StreamMarkView.Wide(mark),
            StreamWords.Least(Strings.Current).Max(w => _ruler.Wide(w, FamilyType.Caption)),
            _ruler.Wide(_told.Held, FamilyType.Caption),
            [.. _told.Words.Select(w => _ruler.Wide(w, FamilyType.Caption))],
            _told.Barred,
            !_told.Ended,
            _press.Child is not null));
        var line = face.Picture.Width <= 0;
        if (!line && _face.Picture != face.Picture)
        {
            PictureSized?.Invoke(face.Picture);
        }

        _face = face;

        // Fitted by itself where it is to stand whole or stretched; cropped to the band that matters where it fills.
        _crop.Whole = _told.Fit != StreamFit.Cover;
        _crop.Aspect = _told.Aspect;
        var live = _told.State == StreamState.Live;
        var small = (line || !live) && face.Glyph.Width > 0;
        _crop.Opacity = live ? 1 : small && !face.Plated ? Faint : Dimmed;

        // Dimmed against a ground of its own: a transparent card's wallpaper never shows through a picture.
        Host.Background = Family.Brush(live ? ColourRole.Clear : ColourRole.Solid);
        Put(Host, face.Picture);
        PlateButton[] over = [.. StreamArrangement.Over(face, [.. _over.Keys], _told.Asked, _told.Ended).Select(b => _over[b])];
        _stands = over.Length;
        _plate.Show(over);
        if (face.Said >= 0)
        {
            Family.Step(_name, face.Large ? FamilyType.BodyStrong : Small);
            _name.Margin = new Thickness(0, 0, face.Large ? FamilySpace.ColumnGap - FamilySpace.S2 : 0, 0);
            _name.Text = _told.Name;
            _name.Visibility = face.Named ? Visibility.Visible : Visibility.Collapsed;
            _mark.Show(mark);
            _words.Text = _told.Words[face.Said];
            _foot.Background = Family.Brush(line ? ColourRole.Clear : ColourRole.Scrim);
            GiveWay();
            Put(_foot, face.Plate);
            if (_press.Child is not null)
            {
                Put(_press, face.Button);
            }
        }
        else if (small)
        {
            // A live picture too small for its word says so itself.
            _glyph.Child = StreamMarkView.Of(mark, Math.Min(FamilyShape.Icon, face.Glyph.Width));
            _glyph.Background = Family.Brush(face.Plated ? ColourRole.Scrim : ColourRole.Clear);
            Put(_glyph, face.Glyph);
        }
    }

    /// <summary>The plate gives way while the buttons stand where it does; one with a button of its own has none there (<see cref="StreamArrangement.Over"/>).</summary>
    private void GiveWay()
        => _foot.Opacity = Shows(Host) && _plate.Visibility == Visibility.Visible && StreamArrangement.Meets(_face, _stands) ? 0 : 1;
}
