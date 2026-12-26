using Themia.Core.Geometry;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.App.Services.SystemData;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk;

/// <summary>[S-23770] Where the parts of a live thing's tile stand, in the tile's square, in DIPs from its top-left.</summary>
/// <param name="Radius">The tile's corners.</param>
/// <param name="Glyph">What the thing is.</param>
/// <param name="Band">The gauge's band round the glyph, or null: the thing has no level now.</param>
/// <param name="Graph">The plot under the glyph, or null: the thing has no traffic of its own.</param>
/// <param name="Mark">The small mark in the band's open foot, or null: there is none, or no room for it.</param>
public readonly record struct DeskThingTilePlaces(double Radius, DipRect Glyph, MeterArch? Band, DipRect? Graph, DipRect? Mark);

/// <summary>
/// [S-23770] The picture of a desktop icon that stands for a live thing (owner, 2026-12-25: "right now the "device icon" widget looks exactly
/// like the normal folder icon or file icon, this does not have to be the case … you are allowed to add progress bars, graphs"): a small
/// card as large as a file's icon, on which the thing's share runs round its glyph in the gauge's own band
/// (<see cref="MeterArches"/>), or an adapter's traffic stands under it. Pure.
/// </summary>
public static class DeskThingTile
{
    /// <summary>The least tile a mark is told on; on a smaller one it is a speck.</summary>
    public const double MarkFrom = FamilyShape.IconHuge;

    /// <summary>[S-23772] The slots of an adapter's plot: its last minute, as the adapters' list draws it.</summary>
    public static int GraphSlots => 60 / SystemCadence.PeriodSeconds(SystemSource.Network);

    /// <summary>[S-23772] An adapter's traffic as the tile draws it: a column a slot, what goes out on what comes in, never scaled up under the network graphs' floor.</summary>
    /// <param name="points">Its series, oldest first; <paramref name="added"/> how many it ever had.</param>
    public static ItemGraph Course(IReadOnlyList<SeriesPoint> points, long added)
    {
        ArgumentNullException.ThrowIfNull(points);
        static double Up(SeriesPoint p) => double.IsFinite(p.Second) ? p.Second : 0;
        return new ItemGraph([.. points.Select(p => p.First + Up(p))], [.. points.Select(Up)], High: Sources.NetworkChartFloor, Scale: ItemGraphScale.Peak, Slots: GraphSlots, Added: added, Type: ChartType.Bars) { Flush = true };
    }

    /// <summary>The places in a tile of <paramref name="side"/> for what <paramref name="face"/> has now.</summary>
    public static DeskThingTilePlaces Of(double side, DeskThingFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        var radius = side / 4;
        var inset = Math.Round(side / 12);
        if (face.Shows is GraphTile)
        {
            var small = Math.Round(side * 0.34);
            var top = Math.Round(side * 0.5);
            return new(radius, Centred(side, inset + (small / 2), small), null, new(inset, top, side - (2 * inset), side - inset - top), null);
        }

        if (face.Level is not { } share)
        {
            return new(radius, Centred(side, side / 2, Math.Round(side / 2)), null, null, null);
        }

        // The band is concentric with the tile's corners.
        var stroke = Math.Max(FamilyShape.Track, Math.Round(side / 10));
        var inner = side - (2 * inset);
        var band = new MeterArch(new GraphBox(inset, inset, inner, inner), Math.Clamp(share, 0, 1), face.LevelRole, stroke, Math.Max(stroke / 2, radius - inset - (stroke / 2)), []);
        var glyph = Math.Round(side * 0.375);
        if (face.Tile.Mark is null || side < MarkFrom)
        {
            return new(radius, Centred(side, (side + stroke) / 2, glyph), band, null, null);
        }

        var mark = Math.Round(side * 0.2);
        var foot = side - inset - mark;
        return new(radius, Centred(side, (inset + stroke + foot) / 2, glyph), band, null, new(Math.Round((side - mark) / 2), foot, mark, mark));
    }

    /// <summary>A square of <paramref name="size"/> in the tile's middle, its own middle at <paramref name="y"/>.</summary>
    private static DipRect Centred(double side, double y, double size) => new((side - size) / 2, Math.Round(y - (size / 2)), size, size);
}
