using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-24020]..[S-24025] The picture of a desktop icon that stands for a live thing, drawn as <see cref="DeskThingTile"/> lays it: a tile of the
/// theme's own ground, so it reads on any wallpaper, its picture from edge to edge under its round corners. It stands in the icon's
/// slot as its placeholder, so a drag shows it too. What only counted on is drawn on the parts that stand (<see cref="Show"/>).
/// </summary>
public sealed partial class ThingTile : Canvas
{
    /// <summary>[S-24021] The strength of the shadow under the tile, which keeps a light one apart from a light wallpaper.</summary>
    private const double ShadowStrength = 0.4;

    private const string ThinSpace = "\u2009";

    private readonly double _side;
    private readonly Canvas _face = new();

    /// <summary>What the parts that stand are of: another is built anew.</summary>
    private object? _built;

    /// <summary>What was last laid, and on what scale.</summary>
    private (DeskThingFace Face, DeskTilePlaces Places)? _followed;
    private double _scale;

    private Rectangle? _fill;
    private Rectangle? _edge;
    private ItemGraphView? _graph;
    private readonly List<Rectangle> _steps = [];
    private readonly List<TextBlock> _texts = [];

    public ThingTile(double side)
    {
        _side = side;
        (Width, Height) = (side, side);
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        var places = DeskThingTile.Of(side, new DeskThingFace(DeskThingState.Reading, string.Empty, new DeskThingPicture(string.Empty), [], []));
        var (at, round) = (places.Face, new CornerRadius(places.Radius));
        var shadow = new Border { CornerRadius = round, Background = Family.Brush(ColourRole.OnWallpaperShadow), Opacity = ShadowStrength };
        Put(shadow, at with { Y = at.Y + FamilyShape.Hairline });
        Put(_face, new DipRect(-at.X, -at.Y, side, side));
        var clip = new Border { CornerRadius = round, Background = Family.Brush(ColourRole.Solid), Child = new Canvas { Children = { _face } } };
        Put(clip, at);
        var edge = new Border { CornerRadius = round, BorderBrush = Family.Brush(ColourRole.ControlStroke), BorderThickness = new Thickness(FamilyShape.Hairline) };
        Put(edge, at);
        Children.Add(shadow);
        Children.Add(clip);
        Children.Add(edge);
    }

    /// <summary>
    /// Draw <paramref name="face"/>. [S-24025] Where only its figures are others (a level, a course, a number), the parts that stand are changed
    /// where they are; true: they were built anew.
    /// </summary>
    /// <param name="own">The user's own picture or emoji in the glyph's place, made for a side; null: none.</param>
    /// <param name="cover">What a <see cref="PictureTile"/> is of, once it is read.</param>
    public bool Show(DeskThingFace face, Func<double, FrameworkElement>? own = null, ImageSource? cover = null)
    {
        ArgumentNullException.ThrowIfNull(face);
        var tile = face.Tile;
        var places = DeskThingTile.Of(_side, face);
        var shape = (tile.GetType(), tile.Glyph, tile.Mark, tile.Busy, face.State, own, cover,
            (tile as LitTile)?.On, (tile as SkyTile)?.Look, (tile as SkyTile)?.Night, (tile as PictureTile)?.Key, (tile as PictureTile)?.Initials, places.Glyph, places.Texts.Count, places.Steps?.Count, places.Fill is null);
        var anew = !shape.Equals(_built);
        if (anew)
        {
            _built = shape;
            Build(face, places, own, cover);
        }

        Follow(face, places);
        return anew;
    }

    /// <summary>Make the parts of <paramref name="face"/>, the farthest first.</summary>
    private void Build(DeskThingFace face, DeskTilePlaces places, Func<double, FrameworkElement>? own, ImageSource? cover)
    {
        var tile = face.Tile;
        _face.Children.Clear();
        _steps.Clear();
        _texts.Clear();
        (_fill, _edge, _graph) = (null, null, null);
        switch (tile)
        {
            case LevelTile when places.Fill is not null:
                _face.Children.Add(_fill = new Rectangle());
                _face.Children.Add(_edge = new Rectangle());
                break;

            case GraphTile:
                _graph = new ItemGraphView(ItemGraphAt.Under) { Wash = DeskThingTile.Fill };
                _face.Children.Add(_graph);
                break;

            case StepsTile:
                foreach (var step in places.Steps!)
                {
                    var column = new Rectangle();
                    _steps.Add(column);
                    _face.Children.Add(column);
                }

                break;

            case LitTile { On: true }:
                Ground(Family.Brush(ColourRole.Accent), places.Face);
                break;

            case LeafTile:
                Ground(Family.Brush(ColourRole.PaperMark), places.Head!.Value);
                break;

            case SkyTile sky:
                Sky(sky, places.Face, places.Art!.Value);
                break;

            case PictureTile when cover is not null:
                Ground(new ImageBrush { ImageSource = cover, Stretch = Stretch.UniformToFill }, places.Face);
                break;
        }

        var away = face.State == DeskThingState.Away;
        var ink = tile is LitTile { On: true } ? ColourRole.TextOnAccent : away || tile is LitTile ? ColourRole.TextSecondary : ColourRole.TextPrimary;
        if (places.Glyph is { } glyph && (tile is not PictureTile || cover is null))
        {
            Part(own?.Invoke(glyph.Width) ?? Drawn(tile.Glyph, glyph.Width, ink), glyph);
        }

        if (places.Mark is { } mark)
        {
            Mark(tile, mark);
        }

        // [S-24162] A picture stands in its initials' place.
        foreach (var text in tile is PictureTile && cover is not null ? [] : places.Texts)
        {
            var block = Family.Text(Step(text.Size), text.Role);
            block.TextTrimming = TextTrimming.None;
            Family.Figures(block);
            _texts.Add(block);
            _face.Children.Add(block);
        }
    }

    /// <summary>Lay the figures of <paramref name="face"/> on the parts that stand.</summary>
    private void Follow(DeskThingFace face, DeskTilePlaces places)
    {
        (_followed, _scale) = ((face, places), XamlRoot?.RasterizationScale ?? 1);
        var worth = face.Dim ? DeskThingTile.Old : 1;
        if (_fill is not null && _edge is not null && places.Fill is { } fill)
        {
            var role = face.LevelRole switch { ColourRole.Critical => ColourRole.LevelBad, ColourRole.Caution => ColourRole.LevelPoor, var plain => plain };
            _fill.Fill = _edge.Fill = Family.Brush(role);
            _fill.Opacity = worth * (role == ColourRole.Accent ? DeskThingTile.Fill : DeskThingTile.Warning);
            _edge.Opacity = worth;
            Stand(_fill, fill);
            Stand(_edge, fill with { Height = Math.Min(fill.Height, FamilyShape.Stroke) });
        }

        if (_graph is not null && places.Plot is { } plot && face.Tile is GraphTile graph)
        {
            Stand(_graph, plot);
            _graph.Opacity = worth;
            _graph.Show(graph.Course);
        }

        for (var i = 0; i < _steps.Count; i++)
        {
            var step = places.Steps![i];
            _steps[i].Fill = Family.Brush(step.On ? ColourRole.Accent : ColourRole.TextPrimary);
            _steps[i].Opacity = worth * (step.On ? 1 : DeskThingTile.Unlit);
            Stand(_steps[i], step.Box);
        }

        for (var i = 0; i < _texts.Count; i++)
        {
            Write(_texts[i], places.Texts[i]);
        }
    }

    /// <summary>[S-24202] A display of another scale than the picture was laid for: a level, a course and a strength's columns stand on its pixels.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_followed is var (face, places) && _scale != (XamlRoot?.RasterizationScale ?? 1))
        {
            Follow(face, places);
        }

        return base.ArrangeOverride(finalSize);
    }

    /// <summary>[S-24202] A part of a picture with its edges on whole pixels, so columns end on one foot and a level on the tile's.</summary>
    private void Stand(FrameworkElement part, DipRect at)
    {
        var box = CardPixels.Edges(new(at.X, at.Y, at.Width, at.Height), _scale);
        Put(part, new DipRect(box.X, box.Y, box.Width, box.Height));
    }

    /// <summary>A figure and its unit, its digits' middle where the plan has it.</summary>
    private static void Write(TextBlock block, TileText text)
    {
        if (block.FontSize != text.Size)
        {
            Family.Step(block, Step(text.Size));
        }

        // A letter unit stands a thin space off its figure, a sign close to it.
        var unit = text.Unit.Length > 0 && char.IsLetter(text.Unit[0]) ? ThinSpace + text.Unit : text.Unit;
        if (block.Text != text.Text + unit)
        {
            block.Inlines.Clear();
            block.Inlines.Add(new Run { Text = text.Text });
            if (unit.Length > 0)
            {
                block.Inlines.Add(new Run { Text = unit, FontSize = text.UnitSize });
            }

            Family.Weigh(block);
        }

        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        SetLeft(block, text.Centred ? text.X - (block.DesiredSize.Width / 2) : text.X);
        SetTop(block, text.Middle + (text.Ink / 2) - block.BaselineOffset);
    }

    private static TypeStep Step(double size) => new(size, Math.Ceiling(size * 4 / 3), SemiBold: true);

    /// <summary>[S-24023] The solid shape of a drive or a device, or the icon font's glyph.</summary>
    private static FrameworkElement Drawn(string glyph, double side, ColourRole ink)
    {
        if (SolidGlyphs.Of(glyph) is not { } data)
        {
            return Family.Glyph(glyph, side, ink);
        }

        return Shaped(data, side / SolidGlyphs.Box, Family.Brush(ink));
    }

    private static Path Shaped(string data, double scale, Brush fill)
    {
        var drawn = new DrawnPath();
        drawn.Show(data);
        drawn.Shape.Fill = fill;
        if (scale != 1)
        {
            // An outline handed a transform that changes nothing is not drawn.
            drawn.Shape.Data.Transform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
        }

        return drawn.Shape;
    }

    /// <summary>[S-23771] The mark; while a drive works, a light in its place.</summary>
    private void Mark(DeskTile tile, DipRect at)
    {
        if (tile.Busy)
        {
            const double Lamp = 0.5;
            var size = at.Width * Lamp;
            Part(new Ellipse { Fill = Family.Brush(ColourRole.TextPrimary) }, new DipRect(at.X + ((at.Width - size) / 2), at.Y + ((at.Height - size) / 2), size, size));
        }
        else if (tile.Mark is { } mark)
        {
            Part(Drawn(mark, at.Width, ColourRole.TextPrimary), at);
        }
    }

    /// <summary>[S-24024] The sky: its colour down to the horizon and what stands in it.</summary>
    private void Sky(SkyTile sky, DipRect face, DipRect at)
    {
        var art = SkyArt.Of(sky.Look, sky.Night);
        var (top, foot) = (Colour(art.Top), Colour(art.Foot));
        Ground(new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops = { new GradientStop { Color = top, Offset = 0 }, new GradientStop { Color = foot, Offset = 1 } },
        }, face);
        foreach (var shape in art.Shapes)
        {
            var part = Shaped(shape.Path, at.Width / SkyArt.Box, Family.Data(shape.Fill));
            SetLeft(part, at.X);
            SetTop(part, at.Y);
            _face.Children.Add(part);
        }

        static Windows.UI.Color Colour(string hex) => ((SolidColorBrush)Family.Data(hex)).Color;
    }

    private void Ground(Brush fill, DipRect at) => Part(new Rectangle { Fill = fill }, at);

    private void Part(FrameworkElement part, DipRect at)
    {
        Put(part, at);
        _face.Children.Add(part);
    }

    private static void Put(FrameworkElement part, DipRect at)
    {
        SetLeft(part, at.X);
        SetTop(part, at.Y);
        (part.Width, part.Height) = (at.Width, at.Height);
    }
}
