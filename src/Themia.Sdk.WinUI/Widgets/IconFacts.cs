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

    /// <summary>[S-21762] The answer a text level quieter still: an old one on a fence's ground.</summary>
    private const double Quieter = 0.55;

    /// <summary>[S-21771] The strength of the warning on the level's whole track.</summary>
    private const double Tint = 0.4;

    private readonly Grid _line = new();
    private readonly StackPanel _words = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Spacing = FamilySpace.S1 };
    private readonly WallpaperLabel _answer = new(FamilyType.Caption) { Wraps = false };
    private readonly WallpaperGlyph _bolt = new(Glyphs.ChargingBolt, FamilyType.CaptionSize) { Visibility = Visibility.Collapsed };

    // [S-21772] The level's own ground on the wallpaper: a dark bed one wider all round, in a hairline of light.
    private readonly Border _bed = new()
    {
        Background = Family.Brush(ColourRole.OnWallpaperBed),
        BorderBrush = Family.Brush(ColourRole.OnWallpaperEdge),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = new CornerRadius(FamilyShape.Track),
    };

    /// <summary>[S-21771] A level that warns has its whole track in the warning's colour, so a nearly empty one is seen.</summary>
    private readonly Border _tint = new() { CornerRadius = Family.Round(FamilyShape.Track, FamilyShape.Track), Opacity = Tint };

    private readonly ChartBar _bar = new();
    private bool _alarm;

    /// <summary>[S-21762] What stands is the last that could be read.</summary>
    private bool _dim;

    /// <summary>The thing has a level and the cell a place for it.</summary>
    private bool _leveled;

    private bool _onGround;
    private bool _renaming;

    public IconFacts()
    {
        IsHitTestVisible = false;
        _words.Children.Add(_answer);
        _words.Children.Add(_bolt);
        _line.Children.Add(_words);
        Children.Add(_line);
        Children.Add(_bed);
        Children.Add(_tint);
        Children.Add(_bar);
    }

    /// <summary>Draw <paramref name="face"/> at <paramref name="places"/>, its answer as <paramref name="word"/> or not at all.</summary>
    /// <param name="fromStart">The answer stands from its line's start; else centred, in a one-line row (<paramref name="atEnd"/>) at its end.</param>
    public void Show(DeskThingFace face, DeskThingPlaces places, DeskThingWord? word, bool fromStart, bool atEnd)
    {
        ArgumentNullException.ThrowIfNull(face);
        (_alarm, _dim) = (face.Alarm, face.Dim);
        _line.Visibility = word is { Text.Length: > 0 } && places.Answer is not null ? Visibility.Visible : Visibility.Collapsed;
        if (word is { } said && places.Answer is { } line)
        {
            _answer.Text = said.Text;
            _answer.Step(Step(said, _alarm));
            _bolt.Visibility = said.Bolt ? Visibility.Visible : Visibility.Collapsed;
            _words.HorizontalAlignment = atEnd ? HorizontalAlignment.Right : fromStart ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            Put(_line, line);
        }

        _leveled = places.Level is not null && face.Level is not null;
        if (places.Level is { } level && face.Level is { } share)
        {
            Put(_bar, level);
            const double Out = 2 * FamilyShape.Hairline;
            Put(_bed, new DipRect(level.X - Out, level.Y - Out, level.Width + (2 * Out), level.Height + (2 * Out)));
            Put(_tint, level);
            _bar.Show(DeskThingCell.Fill(share, level.Width, _alarm));
        }

        Reveal();
    }

    /// <summary>[S-23774] Draw the level where there is one: said again with the places, for a row laid at its real width has a level the first one had no room for.</summary>
    private void Reveal()
    {
        _bar.Visibility = _leveled && !_renaming ? Visibility.Visible : Visibility.Collapsed;
        _bed.Visibility = !_onGround ? _bar.Visibility : Visibility.Collapsed;
        _tint.Visibility = _alarm ? _bar.Visibility : Visibility.Collapsed;
    }

    /// <summary>
    /// [S-21772] [S-21774] The ink on what the icon stands on: on the wallpaper the label's own and the level on its bed in the
    /// dark theme's colours; on a fence's ground the name's ink, and the level in the theme's, in a List's row as the lists' bar.
    /// </summary>
    /// <param name="onGround">Whether a surface of Themia's is under the icon.</param>
    /// <param name="ink">The ground's words' brush the name is drawn in, or null: the wallpaper label's own.</param>
    /// <param name="renaming">[S-21770] The rename box stands over the facts: none of them is drawn.</param>
    public void Ink(bool onGround, Brush? ink, ColourRole role, bool row, bool renaming)
    {
        _words.Visibility = renaming ? Visibility.Collapsed : Visibility.Visible;
        (_onGround, _renaming) = (onGround, renaming);
        Reveal();
        _answer.Ground(ink);
        _bolt.Ground(ink);
        _line.Opacity = (onGround && !_alarm, _dim) switch { (true, true) => Quieter, (false, false) => 1, _ => Quiet };
        _bar.Opacity = _dim ? Quiet : 1;
        var drawn = onGround ? role : role switch
        {
            ColourRole.Critical => ColourRole.OnWallpaperCritical,
            ColourRole.Caution => ColourRole.OnWallpaperCaution,
            _ => ColourRole.OnWallpaperAccent,
        };
        _bar.Bare(!onGround || _alarm);
        _bar.Role(drawn);
        _tint.Background = Family.Brush(drawn);
        _bar.Strength(row && onGround && role == ColourRole.Accent ? FamilyShape.SecondShade : 1);
    }

    /// <summary>[S-21765] [S-21771] The type of a wording: the cell's own, the least size for a small one, semibold where it warns.</summary>
    public static TypeStep Step(DeskThingWord word, bool alarm)
        => word.Small ? FamilyType.Fitted(ScaleFloor.Text, alarm) : FamilyType.Caption with { SemiBold = alarm };

    private static void Put(FrameworkElement part, DipRect at)
    {
        SetLeft(part, at.X);
        SetTop(part, at.Y);
        part.Width = Math.Max(0, at.Width);
        part.Height = Math.Max(0, at.Height);
    }
}
