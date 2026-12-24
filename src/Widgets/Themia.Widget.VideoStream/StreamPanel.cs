using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21345] What the panel draws now.</summary>
/// <param name="Name">What the user calls the stream.</param>
/// <param name="Words">The state's words, the longest first (<see cref="StreamWords.Of"/>).</param>
/// <param name="Age">How old the picture is; null: none is kept.</param>
/// <param name="Aspect">The picture's shape as it is turned; null: not known.</param>
/// <param name="Sentence">Why there is no picture; null: nothing to say in its place.</param>
internal sealed record StreamTold(StreamState State, bool Usable, string Name, IReadOnlyList<string> Words, string? Age, double? Aspect, StreamFit Fit, string? Sentence)
{
    public bool HasPicture => Age is not null;
}

/// <summary>[S-21346] The state's mark: the accent's dot, the caution's glyph or nothing.</summary>
internal sealed partial class StreamMarkView : Grid
{
    /// <summary>The dot, and the box the glyph has.</summary>
    private const double Dot = FamilySpace.S2;

    private readonly Ellipse _dot = new() { Width = Dot, Height = Dot, Fill = Family.Brush(ColourRole.Accent), VerticalAlignment = VerticalAlignment.Center };
    private readonly FontIcon _warning = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);

    public StreamMarkView()
    {
        VerticalAlignment = VerticalAlignment.Center;
        Children.Add(_dot);
        Children.Add(_warning);
    }

    public static double Wide(StreamMark mark) => mark switch
    {
        StreamMark.Dot => Dot,
        StreamMark.Warning => FamilyShape.Icon,
        _ => 0,
    };

    public void Show(StreamMark mark)
    {
        Width = Wide(mark);
        _dot.Visibility = mark == StreamMark.Dot ? Visibility.Visible : Visibility.Collapsed;
        _warning.Visibility = mark == StreamMark.Warning ? Visibility.Visible : Visibility.Collapsed;
    }
}

/// <summary>[S-21345] The stream's picture and what stands beside it, where <see cref="StreamArrangement"/> says.</summary>
internal sealed partial class StreamPanel : PlacedPanel
{
    /// <summary>[S-21347] A picture that is not live: dimmed, and almost gone where its glyph has no plate.</summary>
    private const double Dimmed = 0.45, Faint = 0.2;

    private readonly CropBox _crop = new();
    private readonly TextBlock _name = Family.Text(FamilyType.BodyStrong);
    private readonly TextBlock _words = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _said = Family.Text(FamilyType.Caption);
    private readonly TextBlock _sentence = Family.Text(FamilyType.Body, ColourRole.TextSecondary);
    private readonly StreamMarkView _mark = new();
    private readonly Border _press = new();
    private readonly Border _glyph = new() { CornerRadius = Family.Radius };
    private readonly FactRowsView _facts = new();
    private readonly TextRuler _ruler = new();
    private readonly PicturePlate _plate;

    private StreamTold _told = new(StreamState.Connecting, true, string.Empty, [], null, null, StreamFit.Cover, null);
    private StreamRoom _room;
    private Func<StreamButton, FrameworkElement?> _button = static _ => null;
    private IReadOnlyList<PlateButton> _over = [];
    private GraphBox _picture;

    public StreamPanel()
    {
        Host = new Grid { Background = Family.Brush(ColourRole.Clear) };
        Host.Children.Add(_crop);
        _plate = new PicturePlate(Host);
        Host.Children.Add(_plate);
        foreach (var text in new[] { _name, _words, _said })
        {
            text.TextWrapping = TextWrapping.NoWrap;
            text.TextTrimming = TextTrimming.CharacterEllipsis;
        }

        _said.TextAlignment = TextAlignment.Center;
        _said.VerticalAlignment = VerticalAlignment.Center;
        _sentence.TextAlignment = TextAlignment.Center;
        _sentence.TextWrapping = TextWrapping.Wrap;
        _sentence.VerticalAlignment = VerticalAlignment.Center;
        Family.Figures(_words);
    }

    /// <summary>The picture's box: the picture and the buttons over it.</summary>
    private Grid Host { get; }

    /// <summary>The picture has another box: the frames are decoded for its size.</summary>
    public event Action<GraphBox>? PictureSized;

    /// <summary>What draws the picture.</summary>
    public void Hold(UIElement picture) => _crop.Children.Add(picture);

    /// <summary>What makes the button beside the state, and the buttons over the picture.</summary>
    public void Controls(Func<StreamButton, FrameworkElement?> button, IReadOnlyList<PlateButton> over)
    {
        (_button, _over) = (button, over);
        Again();
    }

    /// <summary>The buttons over the picture as under the pointer (a render), or following it again.</summary>
    public void Reveal(bool revealed) => _plate.Reveal(revealed);

    public void Show(StreamTold told, StreamRoom room)
    {
        (_told, _room) = (told, room);
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var face = StreamArrangement.For(width, height, _room, _told.Aspect ?? StreamArrangement.Usual, _told.Fit, _told.HasPicture);
        if (_picture != face.Picture)
        {
            _picture = face.Picture;
            PictureSized?.Invoke(_picture);
        }

        // Fitted by itself where it is to stand whole or stretched; cropped to the band that matters where it fills.
        _crop.Whole = _told.Fit != StreamFit.Cover;
        _crop.Aspect = _told.Aspect;
        var live = _told.State == StreamState.Live;
        _crop.Visibility = _told.HasPicture ? Visibility.Visible : Visibility.Collapsed;
        _crop.Opacity = live ? 1 : face.Glyph.Width > 0 && !face.Plated ? Faint : Dimmed;
        Put(Host, face.Picture);

        // A row with a button of its own needs none over its small picture.
        _plate.Show(face.Button.Width > 0 || !_told.Usable ? [] : _over);

        LayWords(face);
        LayStanding(face);
        if (face.Facts.Width > 0 && _told.Age is { } age)
        {
            _facts.Show([new FactRow(VideoStreamStr.VideoStream_LastPicture.Text(), FactValue.Plain(age))]);
            Put(_facts, face.Facts);
        }
    }

    /// <summary>The name, the mark, the state's words and the button of a row.</summary>
    private void LayWords(StreamFace face)
    {
        if (face.Name.Width <= 0)
        {
            return;
        }

        var mark = StreamWords.Mark(_told.State);
        var widths = _told.Words.Select(w => _ruler.Wide(w, FamilyType.Caption)).ToList();
        var name = face.Name;
        StreamLine line;
        if (face.State.Width > 0)
        {
            // On a line of its own the state starts where the name does.
            line = StreamArrangement.Split(face.State, 0, StreamMarkView.Wide(mark), widths);
            var wide = StreamMarkView.Wide(mark);
            line = line with
            {
                Mark = line.Mark with { X = face.State.X },
                Words = line.Words with { X = face.State.X + (wide > 0 ? wide + FamilySpace.S2 : 0) },
            };
        }
        else
        {
            line = StreamArrangement.Split(face.Name, _ruler.Wide(_told.Name, FamilyType.BodyStrong), StreamMarkView.Wide(mark), widths);
            name = line.Name;
        }

        _name.Text = _told.Name;
        Put(_name, name);
        _mark.Show(mark);
        Put(_mark, line.Mark);
        if (line.Said >= 0)
        {
            _words.Text = _told.Words[line.Said];
            var high = Math.Min(line.Words.Height, Math.Ceiling(FamilyType.Caption.LineHeight));
            Put(_words, line.Words with { Y = line.Words.Y + Math.Floor((line.Words.Height - high) / 2), Height = high });
        }

        if (face.Button.Width > 0 && _button(StreamWords.Button(_told.State, _told.Usable)) is { } button)
        {
            _press.Child = button;
            Put(_press, face.Button);
        }
    }

    /// <summary>What stands for a picture that is not live, or not there, where no name line says so.</summary>
    private void LayStanding(StreamFace face)
    {
        var state = _told.State;
        if (face.Said.Width > 0 && state == StreamState.Live && _told.Words is [.., var least] && _ruler.Wide(least, FamilyType.Caption) <= face.Said.Width)
        {
            _said.Text = least;
            var high = Math.Min(face.Said.Height, Math.Ceiling(FamilyType.Caption.LineHeight));
            Put(_said, face.Said with { Y = Math.Floor((face.Said.Height - high) / 2), Height = high });
            return;
        }

        if (!_told.HasPicture && _told.Sentence is { } sentence && face.Sentence.Width > 0)
        {
            _sentence.Text = sentence;
            Put(_sentence, face.Sentence);
            return;
        }

        var box = face.Said.Width > 0
            ? new GraphBox(face.Said.X + Math.Floor((face.Said.Width - FamilyShape.Icon) / 2), Math.Floor((face.Said.Height - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon)
            : face.Glyph;
        if (box.Width <= 0 || state == StreamState.Live || (state == StreamState.Connecting && _told.HasPicture))
        {
            return;
        }

        var (glyph, role) = state switch
        {
            StreamState.Paused => (Glyphs.Pause, ColourRole.TextPrimary),
            StreamState.Connecting => (VideoStreamModule.Glyph, ColourRole.TextTertiary),
            _ => (Glyphs.Warning, ColourRole.Caution),
        };
        _glyph.Child = Family.Glyph(glyph, Math.Min(FamilyShape.Icon, box.Width), role);
        _glyph.Background = Family.Brush(face.Said.Width <= 0 && face.Plated && _told.HasPicture ? ColourRole.Scrim : ColourRole.Clear);
        Put(_glyph, box);
    }
}
