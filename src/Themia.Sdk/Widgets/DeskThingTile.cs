using Themia.Core.Geometry;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.App.Services.SystemData;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk;

/// <summary>[S-24021] A line of text on a tile: a figure, its unit small beside it, the two on one foot.</summary>
/// <param name="Size">The figure's type size; <paramref name="UnitSize"/> the unit's.</param>
/// <param name="X">Where it begins, or its middle where it is <paramref name="Centred"/>.</param>
/// <param name="Middle">The middle of its digits.</param>
public sealed record TileText(string Text, double Size, string Unit, double UnitSize, double X, double Middle, bool Centred, ColourRole Role)
{
    /// <summary>How tall its digits are.</summary>
    public double Ink => LineInk.FaceCap * Size;
}

/// <summary>[S-24021] One column of a strength; one that is not lit is faint.</summary>
public readonly record struct TileStep(DipRect Box, bool On);

/// <summary>[S-24021] Where the parts of a live thing's tile stand, in the icon's square, in DIPs from its top-left. A part it has none of is null or empty.</summary>
/// <param name="Face">The tile itself, its corners <paramref name="Radius"/>: the picture runs to its edges.</param>
/// <param name="Glyph">What the thing is, or the user's own picture of it.</param>
/// <param name="Texts">Its number, or a clock's two, or a leaf's word and number.</param>
/// <param name="Fill">A level: the tile from its foot up to it.</param>
/// <param name="Plot">A course, from edge to edge down to the foot.</param>
/// <param name="Steps">A strength's columns.</param>
/// <param name="Head">A leaf's coloured head.</param>
/// <param name="Art">The square a sky's shapes are drawn on, over its number.</param>
/// <param name="Mark">The one thing more to know of it.</param>
public sealed record DeskTilePlaces(
    DipRect Face, double Radius, DipRect? Glyph, IReadOnlyList<TileText> Texts, DipRect? Fill = null, DipRect? Plot = null, IReadOnlyList<TileStep>? Steps = null, DipRect? Head = null, DipRect? Art = null, DipRect? Mark = null);

/// <summary>
/// [S-24021] The picture of a desktop icon that stands for a live thing, laid out (owner, 2026-12-26: "dont do the gauge look, the general layout
/// is just not good", and of the directions drawn: "A, live tiles"): a tile as large as a file's icon whose whole face is the
/// picture. Its level fills it from its foot, its course runs from edge to edge, a switch lights all of it, its number is
/// large. Pure; <c>ThingTile</c> draws it.
/// </summary>
public static class DeskThingTile
{
    /// <summary>The square its measures are of: a large icon's.</summary>
    private const double Board = 96;

    /// <summary>[S-24022] The icon on which a reading's number stands in the picture; on a smaller one it is a speck, and the label's.</summary>
    public const double NumberFrom = FamilyShape.IconHuge;

    /// <summary>[S-24022] The icon on which a thing's number stands beside its glyph.</summary>
    public const double BothFrom = Board;

    /// <summary>[S-24021] How strong a level's fill is over the tile's ground: any accent, and what stands on it still reads (3 to 1 at the least, as large text needs).</summary>
    public const double Fill = 0.4;

    /// <summary>The same of a fill that warns, whose colours are the tile's own.</summary>
    public const double Warning = 0.7;

    /// <summary>How strong a step is that is not lit, on the ground.</summary>
    public const double Unlit = 0.14;

    /// <summary>[S-21762] The strength of what is the last that could be read.</summary>
    public const double Old = 0.5;

    /// <summary>The least fill of a level that warns: an empty battery is seen to be a level.</summary>
    private const double LeastWarning = 0.08;

    /// <summary>[S-24022] The unit goes where it would make the figure smaller than this much of its best.</summary>
    private const double UnitWorth = 0.7;

    /// <summary>[S-23772] The most updates a course shows: a minute of them; how many a tile has room for is the graph's ([S-24120]).</summary>
    public static int GraphSlots => 60 / SystemCadence.PeriodSeconds(SystemSource.Network);

    /// <summary>[S-23772] An adapter's traffic as the tile draws it: what goes out on what comes in, never scaled up under the network graphs' floor.</summary>
    /// <param name="points">Its series, oldest first; <paramref name="added"/> how many it ever had.</param>
    public static ItemGraph Course(IReadOnlyList<SeriesPoint> points, long added)
    {
        ArgumentNullException.ThrowIfNull(points);
        static double Up(SeriesPoint p) => double.IsFinite(p.Second) ? p.Second : 0;
        return new ItemGraph([.. points.Select(p => p.First + Up(p))], [.. points.Select(Up)], High: Sources.NetworkChartFloor, Scale: ItemGraphScale.Peak, Slots: GraphSlots, Added: added);
    }

    /// <summary>
    /// [S-24022] Whether the picture says the thing's number (or, of a switch, a clock and a date, all there is to say) at this size: the
    /// label is then its name alone, so nothing is said twice.
    /// </summary>
    public static bool Says(double side, DeskThingFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.State == DeskThingState.Here && face.Tile switch
        {
            LitTile or LinesTile or LeafTile => true,
            GraphTile { Reading: false } => false,
            { Number: not null } tile => side >= (tile.Reading || tile is SkyTile ? NumberFrom : BothFrom),
            _ => false,
        };
    }

    /// <summary>The places on an icon of <paramref name="side"/> for what <paramref name="face"/> is a picture of now.</summary>
    public static DeskTilePlaces Of(double side, DeskThingFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        var inset = Math.Round(side / 24);
        var tile = new DipRect(inset, inset, side - (2 * inset), side - (2 * inset));
        var places = new DeskTilePlaces(tile, tile.Width * 0.225, null, []);
        var large = side >= BothFrom;
        var says = Says(side, face);
        return face.Tile switch
        {
            LevelTile level => Level(places, side, level, large, says) with { Mark = says && !large ? null : Mark(places, side, level) },
            GraphTile graph => Graph(places, side, graph, says),
            StepsTile steps => Steps(places, side, steps),
            LinesTile lines => places with { Texts = [Line(tile, lines.First, 0.29, ColourRole.TextPrimary), Line(tile, lines.Second, 0.71, ColourRole.Accent)] },
            LeafTile leaf => Leaf(places, side, leaf),
            SkyTile sky => Sky(places, side, sky, says),
            PictureTile { Initials: { } initials } => places with { Texts = [Line(tile, initials, 0.5, ColourRole.TextSecondary, 0.4)] },
            PictureTile picture => places with { Glyph = Centred(tile, Alone(side)), Mark = Mark(places, side, picture) },
            var plain => places with { Glyph = Centred(tile, Alone(side)), Mark = Mark(places, side, plain) },
        };
    }

    /// <summary>
    /// A level: the glyph over the number on a large tile, else the one of them that is the thing. [S-24021] A number never stands across the
    /// level's edge: whole in the fill, or whole over it.
    /// </summary>
    private static DeskTilePlaces Level(DeskTilePlaces places, double side, LevelTile level, bool large, bool says)
    {
        var tile = places.Face;
        var share = Math.Clamp(double.IsFinite(level.Share) ? level.Share : 0, 0, 1);
        share = share > 0 && level.Role != ColourRole.Accent ? Math.Max(share, LeastWarning) : share;
        var edge = Math.Round(tile.Bottom - (tile.Height * share), 1);
        places = places with { Fill = share > 0 ? new DipRect(tile.X, edge, tile.Width, tile.Bottom - edge) : null };
        if (!says)
        {
            return places with { Glyph = large ? Lead(tile, side) : Centred(tile, Alone(side)) };
        }

        var number = level.Number!;
        if (large)
        {
            var text = Number(number, tile.X + Margin(side), Room(tile, side), Paired(side), 0, false, ColourRole.TextPrimary);
            var foot = Foot(tile, Paired(side), side);
            var clear = Margin(side) * 0.4;
            var over = Math.Min(foot, edge - clear - (text.Ink / 2));
            return places with { Glyph = Lead(tile, side), Texts = [text with { Middle = foot - (text.Ink / 2) - clear >= edge ? foot : over }] };
        }

        // The number alone stands in the middle of the larger part.
        var middle = Math.Round(tile.Bottom - edge >= tile.Height / 2 ? (edge + tile.Bottom) / 2 : (tile.Y + edge) / 2);
        return places with { Texts = [Number(number, tile.X + (tile.Width / 2), tile.Width - Margin(side), Best(side), middle, true, ColourRole.TextPrimary)] };
    }

    /// <summary>A course under the number, or under what the thing is.</summary>
    private static DeskTilePlaces Graph(DeskTilePlaces places, double side, GraphTile graph, bool says)
    {
        var tile = places.Face;
        var top = tile.Y + (tile.Height * (graph.Reading && !says ? 0.16 : 0.42));
        places = places with { Plot = new DipRect(tile.X, top, tile.Width, tile.Bottom - top) };
        return says
            ? places with { Texts = [Number(graph.Number!, tile.X + Margin(side), Room(tile, side), Best(side), tile.Y + Margin(side) + (LineInk.FaceCap * Best(side) / 2), false, ColourRole.TextPrimary)] }
            : graph.Reading ? places : places with { Glyph = Lead(tile, side) };
    }

    /// <summary>A strength: columns from edge to edge, the shorter ones under what the thing is.</summary>
    private static DeskTilePlaces Steps(DeskTilePlaces places, double side, StepsTile steps)
    {
        const double First = 0.24, Last = 0.94;
        var tile = places.Face;
        var of = Math.Max(1, steps.Of);
        var gap = Math.Max(FamilyShape.Hairline, side / 32);
        var pitch = (tile.Width + gap) / of;
        return places with
        {
            Glyph = Lead(tile, side),
            Steps = [.. Enumerable.Range(0, of).Select(i =>
            {
                var height = tile.Height * (of == 1 ? Last : First + ((Last - First) * i / (of - 1)));
                return new TileStep(new DipRect(tile.X + (i * pitch), tile.Bottom - height, pitch - gap, height), i < steps.On);
            })],
        };
    }

    /// <summary>A sky: its shapes at the top end, shrunk so far that they end over the number.</summary>
    private static DeskTilePlaces Sky(DeskTilePlaces places, double side, SkyTile sky, bool says)
    {
        var tile = places.Face;
        if (!says)
        {
            return places with { Art = new DipRect(0, 0, side, side) };
        }

        var number = Number(sky.Number!, tile.X + Margin(side), Room(tile, side), Best(side), Foot(tile, Best(side), side), false, ColourRole.OnWallpaper);
        var art = Math.Min(side, (number.Middle - (number.Ink / 2) - (Margin(side) / 4)) * SkyArt.Box / SkyArt.Reach);
        return places with { Texts = [number], Art = new DipRect(side - art, 0, art, art) };
    }

    private static DeskTilePlaces Leaf(DeskTilePlaces places, double side, LeafTile leaf)
    {
        var tile = places.Face;
        var head = new DipRect(tile.X, tile.Y, tile.Width, Math.Round(tile.Height * 0.3));
        var body = Line(tile, leaf.Body, 0.5, ColourRole.TextPrimary, 0.56) with { Middle = (head.Bottom + tile.Bottom) / 2 };
        // On a small icon the word would be a speck: its head says it is a date.
        return places with
        {
            Head = head,
            Texts = side < NumberFrom ? [body] : [Line(head, leaf.Head, 0.5, ColourRole.OnWallpaper, side >= BothFrom ? 0.56 : 0.72), body],
        };
    }

    /// <summary>A text alone on its line, as large as <paramref name="of"/> the box's height and as its width lets it.</summary>
    private static TileText Line(DipRect box, string text, double at, ColourRole role, double of = 0.46)
        => new(text, Math.Min(box.Height * of, box.Width * 0.86 / Math.Max(0.1, HeroFit.Ems(text))), string.Empty, 0, box.X + (box.Width / 2), box.Y + (box.Height * at), true, role);

    /// <summary>[S-24022] A figure with its unit as large as <paramref name="best"/> and <paramref name="room"/> let it, measured at the widest it gets; the unit goes where it would shrink the figure much.</summary>
    private static TileText Number(TileNumber number, double x, double room, double best, double middle, bool centred, ColourRole role)
    {
        const double UnitShare = 0.5;
        var figure = Math.Max(HeroFit.Ems(number.Value), HeroFit.Ems(number.Widest ?? string.Empty));
        var alone = Math.Min(best, room / Math.Max(0.1, figure));
        var both = Math.Min(best, room / Math.Max(0.1, figure + (UnitShare * (HeroFit.Ems(number.Unit) + UnitGap))));
        var unit = number.Unit.Length > 0 && both >= best * UnitWorth;
        var size = unit ? both : alone;
        return new(number.Value, size, unit ? number.Unit : string.Empty, unit ? size * UnitShare : 0, x, middle, centred, role);
    }

    /// <summary>What stands between a figure and its unit, in ems of the unit: a thin space.</summary>
    private const double UnitGap = 0.2;

    /// <summary>[S-23771] The mark at the top end; on a small tile it is a speck, and there is none, nor beside a number that has the tile to itself.</summary>
    private static DipRect? Mark(DeskTilePlaces places, double side, DeskTile tile)
    {
        if ((tile.Mark is null && !tile.Busy) || side < NumberFrom)
        {
            return null;
        }

        var large = side >= BothFrom;
        var size = large ? 16 : 11;
        var margin = large ? Margin(side) + 2 : 4;
        return new DipRect(places.Face.Right - margin - size, places.Face.Y + margin, size, size);
    }

    private static double Margin(double side) => Math.Round(side * 10 / Board);

    private static double Room(DipRect tile, double side) => tile.Width - (2 * Margin(side));

    /// <summary>The figure's best size: 30 on a large tile, 20 on a medium one.</summary>
    private static double Best(double side) => side >= BothFrom ? side * 30 / Board : side * 0.42;

    /// <summary>The figure's best size under a glyph: so large that it stands over a level's edge and still under the glyph, whatever the level is.</summary>
    private static double Paired(double side) => side * 26 / Board;

    /// <summary>The middle of a number that stands at the foot.</summary>
    private static double Foot(DipRect tile, double size, double side) => tile.Bottom - Margin(side) - (LineInk.FaceCap * size / 2);

    /// <summary>The glyph that has the tile to itself.</summary>
    private static double Alone(double side) => Math.Round(side >= BothFrom ? side * 0.48 : side * 0.56);

    /// <summary>The glyph over a number, a course or a strength, at the top start.</summary>
    private static DipRect Lead(DipRect tile, double side)
    {
        var large = side >= BothFrom;
        var margin = large ? Margin(side) - 1 : Math.Round(side / 12);
        var size = Math.Round(side * (large ? 0.25 : 0.36));
        return new DipRect(tile.X + margin, tile.Y + margin, size, size);
    }

    private static DipRect Centred(DipRect tile, double size) => new(tile.X + ((tile.Width - size) / 2), tile.Y + ((tile.Height - size) / 2), size, size);
}
