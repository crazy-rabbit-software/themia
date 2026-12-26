using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Geometry;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-23770]..[S-23773] The picture of a desktop icon that stands for a live thing, drawn as <see cref="DeskThingTile"/> lays it: a card's ground of the
/// theme's own, so it reads on any wallpaper, the thing's glyph (or the user's own picture), the gauge's band or an adapter's
/// traffic, and a mark. It stands in the icon's slot as its placeholder, so a drag shows it too.
/// </summary>
public sealed partial class ThingTile : Canvas
{
    /// <summary>[S-21762] The band's strength while it shows the last figure that could be read.</summary>
    private const double Old = 0.5;

    private readonly double _side;
    private readonly Border _ground;
    private readonly ItemGraphView _graph = new(ItemGraphAt.Under);
    private readonly MeterArchView _band = new();
    private FontIcon? _glyph;
    private FontIcon? _mark;
    private FrameworkElement? _own;
    private DeskThingFace? _face;

    public ThingTile(double side)
    {
        _side = side;
        (Width, Height) = (side, side);
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        _ground = new Border
        {
            Width = side,
            Height = side,
            Background = Family.Brush(ColourRole.Scrim),
            BorderBrush = Family.Brush(ColourRole.ControlStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
        };
        Children.Add(_ground);
        Children.Add(_graph);
        Children.Add(_band);
    }

    /// <summary>Draw <paramref name="face"/>, its glyph replaced by <paramref name="own"/> where the user gave the icon a picture or an emoji (made for a side).</summary>
    public void Show(DeskThingFace face, Func<double, FrameworkElement>? own)
    {
        ArgumentNullException.ThrowIfNull(face);
        _face = face;
        var places = DeskThingTile.Of(_side, face);
        _ground.CornerRadius = new CornerRadius(places.Radius);

        Children.Remove(_glyph);
        Children.Remove(_own);
        (_glyph, _own) = (null, own?.Invoke(places.Glyph.Width));
        if (_own is null)
        {
            // [S-23771] A drive's glyph is lit while it reads or writes, as the light on a drive.
            _glyph = Family.Glyph(face.Picture.Glyph, places.Glyph.Width, face.Tile.Busy ? ColourRole.Accent : ColourRole.TextPrimary);
        }

        Put(_own ?? _glyph!, places.Glyph);
        Children.Add(_own ?? _glyph!);

        Children.Remove(_mark);
        _mark = null;
        if (places.Mark is { } at && face.Tile.Mark is { } mark)
        {
            _mark = Family.Glyph(mark, at.Width, ColourRole.TextSecondary);
            Put(_mark, at);
            Children.Add(_mark);
        }

        _band.Visibility = places.Band is null ? Visibility.Collapsed : Visibility.Visible;
        _band.Opacity = face.Dim ? Old : 1;
        if (places.Band is { } band)
        {
            Put(_band, new DipRect(band.Box.X, band.Box.Y, band.Box.Width, band.Box.Height));
            _band.Show(band);
        }

        _graph.Visibility = places.Graph is null ? Visibility.Collapsed : Visibility.Visible;
        if (places.Graph is { } plot)
        {
            Put(_graph, plot);
        }
    }

    /// <summary>[S-23772] An adapter's traffic as it is now; drawn only where the face has a plot.</summary>
    public void Course(ItemGraph graph)
    {
        if (_face?.Shows is GraphTile)
        {
            _graph.Show(graph);
        }
    }

    private static void Put(FrameworkElement part, DipRect at)
    {
        SetLeft(part, at.X);
        SetTop(part, at.Y);
        (part.Width, part.Height) = (at.Width, at.Height);
    }
}
