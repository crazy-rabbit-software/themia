using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-21770]..[S-21774] What a desktop icon of a live thing draws beside its name, laid over the cell's stack in the icon's
/// box: the answer's one line, in the name's own drawing (<see cref="WallpaperLabel"/>), and the level. It takes no pointer.
/// </summary>
public sealed partial class IconFacts : Canvas
{
    /// <summary>[S-21774] The answer beside the name on a fence's ground: the same ink, as quiet as a secondary text; full where it warns.</summary>
    private const double Quiet = 0.77;

    private readonly Grid _line = new();
    private readonly StackPanel _words = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1 };
    private readonly WallpaperLabel _answer = new(FamilyType.Caption) { Wraps = false };
    private readonly FontIcon _boltShadow = Family.Glyph(Glyphs.ChargingBolt, FamilyType.CaptionSize, ColourRole.OnWallpaperShadow);
    private readonly FontIcon _boltInk = Family.Glyph(Glyphs.ChargingBolt, FamilyType.CaptionSize, ColourRole.OnWallpaper);
    private readonly Grid _bolt = new() { Visibility = Visibility.Collapsed };

    // [S-21772] The level's own ground on the wallpaper: a dark bed one wider all round, in a hairline of light.
    private readonly Border _bed = new()
    {
        Background = Family.Brush(ColourRole.OnWallpaperBed),
        BorderBrush = Family.Brush(ColourRole.OnWallpaperEdge),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = new CornerRadius(FamilyShape.Track),
    };

    private readonly ChartBar _bar = new();
    private bool _alarm;

    public IconFacts()
    {
        IsHitTestVisible = false;
        _boltShadow.RenderTransform = new TranslateTransform { X = FamilyShape.TextShadowOffset, Y = FamilyShape.TextShadowOffset };
        _bolt.Children.Add(_boltShadow);
        _bolt.Children.Add(_boltInk);
        _words.Children.Add(_answer);
        _words.Children.Add(_bolt);
        _line.Children.Add(_words);
        Children.Add(_line);
        Children.Add(_bed);
        Children.Add(_bar);
    }

    /// <summary>Draw <paramref name="face"/> at <paramref name="places"/>, its answer as <paramref name="word"/> or not at all.</summary>
    /// <param name="fromStart">The answer stands from its line's start; else centred, in a one-line row (<paramref name="atEnd"/>) at its end.</param>
    public void Show(DeskThingFace face, DeskThingPlaces places, DeskThingWord? word, bool fromStart, bool atEnd)
    {
        ArgumentNullException.ThrowIfNull(face);
        _alarm = face.Alarm;
        _line.Visibility = word is { Text.Length: > 0 } && places.Answer is not null ? Visibility.Visible : Visibility.Collapsed;
        if (word is { } said && places.Answer is { } line)
        {
            _answer.Text = said.Text;
            _answer.Step(_alarm ? FamilyType.Caption with { SemiBold = true } : FamilyType.Caption);
            _bolt.Visibility = said.Bolt ? Visibility.Visible : Visibility.Collapsed;
            _words.HorizontalAlignment = atEnd ? HorizontalAlignment.Right : fromStart ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            Put(_line, line);
        }

        var shows = places.Level is not null && face.Level is not null;
        _bar.Visibility = shows ? Visibility.Visible : Visibility.Collapsed;
        if (places.Level is { } level && face.Level is { } share)
        {
            Put(_bar, level);
            const double Out = 2 * FamilyShape.Hairline;
            Put(_bed, new DipRect(level.X - Out, level.Y - Out, level.Width + (2 * Out), level.Height + (2 * Out)));
            _bar.Show(share);
        }
    }

    /// <summary>
    /// [S-21772] [S-21774] The ink on what the icon stands on: on the wallpaper the label's own and the level on its bed in the
    /// dark theme's colours; on a fence's ground the name's ink, and the level in the theme's, in a List's row as the lists' bar.
    /// </summary>
    /// <param name="onGround">Whether a surface of Themia's is under the icon.</param>
    /// <param name="ink">The ground's words' brush the name is drawn in, or null: the wallpaper label's own.</param>
    public void Ink(bool onGround, Brush? ink, ColourRole role, bool row)
    {
        _answer.Ground(ink);
        _boltInk.Foreground = ink ?? Family.Brush(ColourRole.OnWallpaper);
        _boltShadow.Visibility = ink is null ? Visibility.Visible : Visibility.Collapsed;
        _line.Opacity = onGround && !_alarm ? Quiet : 1;
        _bed.Visibility = !onGround && _bar.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
        _bar.Bare(!onGround);
        _bar.Role(onGround ? role : role switch
        {
            ColourRole.Critical => ColourRole.OnWallpaperCritical,
            ColourRole.Caution => ColourRole.OnWallpaperCaution,
            _ => ColourRole.OnWallpaperAccent,
        });
        _bar.Strength(row && onGround && role == ColourRole.Accent ? FamilyShape.SecondShade : 1);
    }

    /// <summary>[S-21770] While the icon is renamed the box stands over the answer; the level stays.</summary>
    public void Hide(bool answer) => _words.Visibility = answer ? Visibility.Collapsed : Visibility.Visible;

    private static void Put(FrameworkElement part, DipRect at)
    {
        SetLeft(part, at.X);
        SetTop(part, at.Y);
        part.Width = Math.Max(0, at.Width);
        part.Height = Math.Max(0, at.Height);
    }
}
