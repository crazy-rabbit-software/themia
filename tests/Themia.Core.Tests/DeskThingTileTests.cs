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

/// <summary>[S-24020]..[S-24024] The tile that is the picture of a live thing's desktop icon.</summary>
public sealed class DeskThingTileTests
{
    private static DeskThingFace Face(double? level = null)
        => new(DeskThingState.Here, "Thing", new DeskThingPicture(Glyphs.Disk), [], [], Shows: level is { } share ? new LevelTile(Glyphs.Disk, share) : null);

    public static TheoryData<double> Sides => [.. Enum.GetValues<DesktopIconSize>().Select(DesktopCell.Icon)];

    private static void Inside(DipRect part, DipRect of)
    {
        Assert.True(part.X >= of.X && part.Y >= of.Y && part.Right <= of.Right && part.Bottom <= of.Bottom, $"{part} is not inside {of}");
    }

    private static DeskThingFace Of(DeskTile tile, DeskThingState state = DeskThingState.Here) => Face() with { Shows = tile, State = state };

    /// <summary>Every picture there is, with the widest it says.</summary>
    private static IEnumerable<DeskTile> Tiles()
    {
        string[] numbers = ["9%", "100%", "38 GB", "1023 MB", "2.81 TB", "1:02:40", "-12\u00B0"];
        foreach (var number in numbers.Select(n => TileNumber.Of(n)))
        {
            foreach (var reading in new[] { false, true })
            {
                for (var share = 0.0; share <= 1; share += 0.01)
                {
                    yield return new LevelTile(Glyphs.Disk, share, share > 0.9 ? ColourRole.Critical : ColourRole.Accent) { Number = number, Reading = reading, Mark = Glyphs.Eject };
                }

                yield return new GraphTile(Glyphs.Cpu, ItemGraph.Empty) { Number = number, Reading = reading };
            }

            yield return new SkyTile(Glyphs.Weather, WeatherLook.Rain) { Number = number };
        }

        yield return new PlainTile(Glyphs.Phone);
        yield return new StepsTile(Glyphs.Wifi, 2, 5);
        yield return new LitTile(Glyphs.Wifi, On: true);
        yield return new LinesTile(Glyphs.Clock, "22", "58");
        yield return new LeafTile(Glyphs.Calendar, "Wed", "28");
    }

    private static DipRect Ink(TileText text)
    {
        var width = (HeroFit.Ems(text.Text) * text.Size) + (HeroFit.Ems(text.Unit) * text.UnitSize);
        return new(text.Centred ? text.X - (width / 2) : text.X, text.Middle - (text.Ink / 2), width, text.Ink);
    }

    [Theory]
    [MemberData(nameof(Sides))]
    public void S24021_every_part_stands_inside_the_tile_and_no_two_that_are_read_meet(double side)
    {
        foreach (var tile in Tiles())
        {
            var places = DeskThingTile.Of(side, Of(tile));
            Inside(places.Face, new(0, 0, side, side));
            List<DipRect> read = [.. places.Texts.Select(Ink), .. new[] { places.Glyph, places.Mark }.OfType<DipRect>()];
            Assert.All([.. read, .. new[] { places.Fill, places.Plot, places.Head }.OfType<DipRect>()], p => Inside(p, places.Face));
            if (side < DeskThingTile.BothFrom && places.Texts.Count == 0)
            {
                continue; // The mark stands at the shoulder of a glyph that has the tile to itself.
            }

            for (var i = 0; i < read.Count; i++)
            {
                for (var j = i + 1; j < read.Count; j++)
                {
                    Assert.False(read[i].X < read[j].Right && read[j].X < read[i].Right && read[i].Y < read[j].Bottom && read[j].Y < read[i].Bottom, $"{tile}: {read[i]} over {read[j]} at {side}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sides))]
    public void S24022_a_number_never_stands_across_the_levels_edge(double side)
    {
        foreach (var tile in Tiles().OfType<LevelTile>())
        {
            var places = DeskThingTile.Of(side, Of(tile));
            if (places.Fill is { } fill && places.Texts is [var number])
            {
                Assert.True(Ink(number).Y > fill.Y + FamilyShape.Stroke || Ink(number).Bottom < fill.Y, $"{tile.Share}: {Ink(number)} across {fill.Y} at {side}");
            }
        }
    }

    [Fact]
    public void S24022_a_number_is_in_the_picture_or_in_the_label_by_the_icons_size()
    {
        var (thing, reading, sky) = (Of(new LevelTile(Glyphs.Disk, 0.5) { Number = TileNumber.Of("38 GB") }), Of(new LevelTile(Glyphs.Memory, 0.5) { Number = TileNumber.Of("50%"), Reading = true }), Of(new SkyTile(Glyphs.Weather, WeatherLook.Clear) { Number = TileNumber.Of("8\u00B0") }));
        bool[] Says(double side) => [.. new[] { thing, reading, sky }.Select(f => DeskThingTile.Says(side, f))];
        Assert.Equal([false, false, false], Says(32));
        Assert.Equal([false, true, true], Says(48));
        Assert.Equal([true, true, true], Says(96));

        foreach (var side in new[] { 32.0, 48, 96 })
        {
            foreach (var tile in Tiles())
            {
                // What is not there says no number, and a picture shows its number exactly where it says it does.
                Assert.False(DeskThingTile.Says(side, Of(tile, DeskThingState.Away)));
                Assert.Equal(DeskThingTile.Says(side, Of(tile)) && tile is not LitTile, tile is LinesTile or LeafTile || DeskThingTile.Of(side, Of(tile)).Texts.Count > 0);
            }
        }
    }

    [Fact]
    public void S24021_what_stands_on_a_fill_reads_whatever_the_accent_is()
    {
        static double Contrast((double, double, double) a, (double, double, double) b)
        {
            var (x, y) = (Light(a), Light(b));
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        static double Light((double R, double G, double B) c) => (0.2126 * Linear(c.R)) + (0.7152 * Linear(c.G)) + (0.0722 * Linear(c.B));
        static double Linear(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        static (double, double, double) Over((double R, double G, double B) c, double ground) => (Mix(c.R, ground), Mix(c.G, ground), Mix(c.B, ground));
        static double Mix(double c, double ground) => (c * DeskThingTile.Fill) + (ground * (1 - DeskThingTile.Fill));

        const double Dark = 0x45 / 255.0;
        double[] steps = [0, 0.25, 0.5, 0.75, 1];
        foreach (var accent in steps.SelectMany(r => steps.SelectMany(g => steps.Select(b => (r, g, b)))))
        {
            Assert.True(Contrast((1, 1, 1), Over(accent, Dark)) >= 3, $"white on {accent}");
            Assert.True(Contrast((0.1, 0.1, 0.1), Over(accent, 1)) >= 4.5, $"black on {accent}");
        }
    }

    [Fact]
    public void S24021_no_level_is_no_fill_and_a_warning_is_always_seen()
    {
        Assert.Null(DeskThingTile.Of(96, Of(new LevelTile(Glyphs.Mouse, 0))).Fill);
        Assert.Null(DeskThingTile.Of(96, Of(new LevelTile(Glyphs.Mouse, double.NaN))).Fill);
        Assert.True(DeskThingTile.Of(48, Of(new LevelTile(Glyphs.Mouse, 0.01, ColourRole.Critical))).Fill!.Value.Height > 3);
        var full = DeskThingTile.Of(96, Of(new LevelTile(Glyphs.Mouse, 1)));
        Assert.Equal(full.Face, full.Fill);
    }

    [Fact]
    public void S24021_a_strengths_columns_rise_from_edge_to_edge()
    {
        var places = DeskThingTile.Of(96, Of(new StepsTile(Glyphs.Wifi, 2, 5)));
        Assert.Equal([true, true, false, false, false], places.Steps!.Select(s => s.On));
        Assert.Equal((places.Face.X, places.Face.Right), (places.Steps![0].Box.X, Math.Round(places.Steps[^1].Box.Right, 6)));
        Assert.Equal(places.Steps.Select(s => s.Box.Height).Order(), places.Steps.Select(s => s.Box.Height));
    }

    [Fact]
    public void S24022_a_unit_goes_where_it_would_make_the_figure_small()
    {
        string Unit(string number) => DeskThingTile.Of(48, Of(new LevelTile(Glyphs.Disk, 0.5) { Number = TileNumber.Of(number), Reading = true })).Texts[0].Unit;
        Assert.Equal("%", Unit("62%"));
        Assert.Equal("", Unit("1023 GB"));
    }

    [Fact]
    public void S24023_every_kind_of_thing_has_a_solid_shape()
    {
        string[] kinds = [Glyphs.Disk, Glyphs.Usb, Glyphs.NetworkDrive, Glyphs.Disc, Glyphs.Headphone, Glyphs.Mouse, Glyphs.Keyboard, Glyphs.Phone, Glyphs.Game, Glyphs.Pen, Glyphs.Watch, Glyphs.Devices, Glyphs.Ethernet, Glyphs.Signal, Glyphs.Network, Glyphs.Wifi];
        Assert.All(kinds, k => Assert.NotNull(SolidGlyphs.Of(k)));
        Assert.Null(SolidGlyphs.Of(Glyphs.Memory));
    }

    [Fact]
    public void S24024_every_weather_has_a_sky_and_the_night_its_own()
    {
        foreach (var look in Enum.GetValues<WeatherLook>())
        {
            var (day, night) = (SkyArt.Of(look, night: false), SkyArt.Of(look, night: true));
            Assert.Equal(look == WeatherLook.Unknown, day.Shapes.Count == 0);
            Assert.True(day.Top != night.Top || look == WeatherLook.Thunderstorm);
        }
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
