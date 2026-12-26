using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23770]..[S-23772] The tile that is the picture of a live thing's desktop icon.</summary>
public sealed class DeskThingTileTests
{
    private static DeskThingFace Face(double? level = null, string? mark = null, bool graphed = false)
        => new(DeskThingState.Here, "Thing", new DeskThingPicture(Glyphs.Disk), [], [], Shows: graphed ? new GraphTile(Glyphs.Disk, ItemGraph.Empty)
            : level is { } share ? new LevelTile(Glyphs.Disk, share) { Mark = mark } : null);

    public static TheoryData<double> Sides => [.. Enum.GetValues<DesktopIconSize>().Select(DesktopCell.Icon)];

    private static void Inside(DipRect part, DipRect of)
    {
        Assert.True(part.X >= of.X && part.Y >= of.Y && part.Right <= of.Right && part.Bottom <= of.Bottom, $"{part} is not inside {of}");
    }

    [Theory]
    [MemberData(nameof(Sides))]
    public void S23770_the_band_runs_round_the_glyph_and_never_over_it(double side)
    {
        foreach (var mark in new[] { null, Glyphs.Eject })
        {
            var places = DeskThingTile.Of(side, Face(0.55, mark));
            var band = places.Band!;
            Assert.Equal(0.55, band.Share);
            Inside(new(band.Box.X, band.Box.Y, band.Box.Width, band.Box.Height), new(0, 0, side, side));

            var room = new DipRect(band.Box.X + band.Stroke, band.Box.Y + band.Stroke, band.Box.Width - (2 * band.Stroke), band.Box.Height - band.Stroke);
            Inside(places.Glyph, room);
            Assert.Equal(mark is not null && side >= DeskThingTile.MarkFrom, places.Mark is not null);
            if (places.Mark is { } at)
            {
                Inside(at, room);
                Assert.True(places.Glyph.Bottom <= at.Y);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sides))]
    public void S23772_an_adapters_traffic_stands_under_its_glyph(double side)
    {
        var places = DeskThingTile.Of(side, Face(graphed: true));
        Assert.Null(places.Band);
        Inside(places.Graph!.Value, new(0, 0, side, side));
        Inside(places.Glyph, new(0, 0, side, places.Graph.Value.Y));
    }

    [Theory]
    [MemberData(nameof(Sides))]
    public void S23770_no_level_is_no_band_never_an_empty_one(double side)
    {
        var places = DeskThingTile.Of(side, Face());
        Assert.Null(places.Band);
        Assert.Null(places.Graph);
        Assert.Equal(side / 2, places.Glyph.X + (places.Glyph.Width / 2));
        Assert.True(places.Glyph.Width > DeskThingTile.Of(side, Face(0.5)).Glyph.Width);
    }

    [Fact]
    public void S23772_a_column_is_both_ways_with_the_uploads_part_told_apart()
    {
        var graph = DeskThingTile.Course([new SeriesPoint(100, 20), new SeriesPoint(50), new SeriesPoint(double.NaN)], 3);
        Assert.Equal([120, 50, double.NaN], graph.Values);
        Assert.Equal([20, 0, 0], graph.Second);
        Assert.Equal((DeskThingTile.GraphSlots, 3L), (graph.Slots, graph.Added));
    }

    [Theory]
    [InlineData("38 GB", "38", "GB")]
    [InlineData("2.8 TB", "2.8", "TB")]
    [InlineData("80%", "80", "%")]
    [InlineData("%80", "%80", "")]
    [InlineData("2:40", "2:40", "")]
    public void S24020_a_number_is_its_figure_and_its_unit(string text, string value, string unit)
    {
        Assert.Equal(new TileNumber(value, unit), TileNumber.Of(text));
        Assert.Equal("100", TileNumber.Of("7%", "100%").Widest);
    }

    [Fact]
    public void S24020_a_level_and_a_strength_are_a_rows_bar_and_nothing_else_is()
    {
        Assert.Equal(0.5, Face(0.5).Level);
        Assert.Equal(0.8, (Face() with { Shows = new StepsTile(Glyphs.Wifi, 4, 5) }).Level);
        Assert.All(new DeskTile?[] { null, new GraphTile(Glyphs.Wifi, ItemGraph.Empty), new LitTile(Glyphs.Wifi, On: true) }, t => Assert.Null((Face() with { Shows = t }).Level));
    }
}
