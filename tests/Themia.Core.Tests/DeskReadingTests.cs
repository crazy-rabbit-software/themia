using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24064]..[S-24067] A reading of this PC as a desktop icon.</summary>
public sealed class DeskReadingTests
{
    private static DeskThingFace Face(DeskReading reading, DeskReadingRead read, string? which = null) => DeskThings.Reading(Locale.En, DeskThings.Of(Locale.En, reading, which), read);

    [Fact]
    public void S24065_every_reading_has_an_id_a_name_a_glyph_a_place_and_a_feed()
        => Assert.All(Enum.GetValues<DeskReading>(), reading =>
        {
            var thing = DeskThings.Of(Locale.En, reading);
            Assert.Equal(reading, DeskThings.ReadingOf(thing.Id));
            Assert.NotEmpty(thing.Name);
            Assert.NotEmpty(DeskThings.Remembered(thing).Glyph);
            Assert.NotEmpty(DeskThings.Target(thing));
            Assert.NotEmpty(DeskThings.ReadingWants(thing).Feeds);
            var face = Face(reading, DeskThings.SampleRead(reading));
            Assert.Equal(DeskThingState.Here, face.State);
            Assert.NotEmpty(face.Words);
            Assert.Equal(DeskThingState.Reading, Face(reading, DeskReadingRead.None).State);
        });

    [Fact]
    public void S24064_a_ping_of_another_host_is_another_thing_and_the_default_host_is_none()
    {
        var (own, other) = (DeskThings.Of(Locale.En, DeskReading.Ping), DeskThings.Of(Locale.En, DeskReading.Ping, "Example.com"));

        Assert.False(DeskThings.Same(own, other));
        Assert.True(DeskThings.Same(other, DeskThings.Of(Locale.En, DeskReading.Ping, "example.com")));
        Assert.NotEqual(DeskThings.OfferId(own), DeskThings.OfferId(other));
        Assert.Null(DeskThings.Of(Locale.En, DeskReading.Ping, HostAddress.DefaultPingHost).Which);
        Assert.Equal("Example.com", other.Name);
        Assert.Contains(FeedKey.Create(SystemSource.Ping, "Example.com"), DeskThings.ReadingWants(other).Feeds);
        Assert.Contains(FeedKey.Create(SystemSource.Ping, HostAddress.DefaultPingHost), DeskThings.ReadingWants(own).Feeds);
    }

    [Theory]
    [InlineData(DeskReading.Ping, "-n 5", null)]
    [InlineData(DeskReading.Ping, "a b", null)]
    [InlineData(DeskReading.Gpu, "1", "1")]
    [InlineData(DeskReading.Gpu, "0", null)]
    [InlineData(DeskReading.Gpu, "-1", null)]
    [InlineData(DeskReading.Network, "{lan}", "{lan}")]
    [InlineData(DeskReading.Memory, "1", null)]
    public void S24064_a_stored_part_that_is_none_of_the_reading_falls_back_to_its_own_choice(DeskReading reading, string stored, string? kept)
    {
        var thing = new DeskThing { Kind = DeskThingKind.Reading, Id = DeskThings.ReadingId(reading), Which = stored };
        List<string> notes = [];

        Assert.True(thing.Repair(notes));
        Assert.Equal(kept, thing.Which);
        Assert.Equal(kept == stored ? 0 : 1, notes.Count);
        Assert.Equal(kept, thing.Clone().Which);
    }

    [Fact]
    public void S24064_an_unknown_reading_is_no_choice()
    {
        var thing = new DeskThing { Kind = DeskThingKind.Reading, Id = "fanSpeed" };
        List<string> notes = [];

        Assert.True(thing.Repair(notes));
        Assert.False(thing.Chosen);
        Assert.Single(notes);
    }

    [Fact]
    public void S24066_a_load_is_its_last_minute_with_its_figure_in_the_meters_colour()
    {
        var face = Face(DeskReading.Cpu, new DeskReadingRead(true) { Cpu = new MeterReading(0.94, "94%", true), Points = [new(0.5), new(0.94)], Added = 2 });

        var tile = Assert.IsType<GraphTile>(face.Shows);
        Assert.Equal(new TileNumber("94", "%", "100"), tile.Number);
        Assert.Equal([0.5, 0.94], tile.Course.Values);
        Assert.Equal(ColourRole.Critical, tile.Course.Role);
        Assert.Equal("94%", face.Fact);
        Assert.True(tile.Reading);
    }

    [Fact]
    public void S24066_what_this_pc_does_not_have_is_away_and_says_so()
    {
        Assert.Equal((DeskThingState.Away, "No battery"), Said(Face(DeskReading.Battery, new DeskReadingRead(true) { Battery = new(false, null, true, false, null) })));
        Assert.Equal((DeskThingState.Away, "Not reported"), Said(Face(DeskReading.CpuTemperature, new DeskReadingRead(true) { Processor = new() })));
        Assert.Equal((DeskThingState.Away, "Not connected"), Said(Face(DeskReading.Network, new DeskReadingRead(true) { Network = new(0, 0, [], 0, 0) })));
        Assert.Equal(DeskThingState.Away, Face(DeskReading.Gpu, DeskThings.SampleRead(DeskReading.Gpu), "3").State);

        static (DeskThingState, string?) Said(DeskThingFace face) => (face.State, face.Fact);
    }

    [Fact]
    public void S24066_a_ping_asks_until_it_knows_and_an_unanswered_one_is_offline()
    {
        DeskThingFace Of(MeterReading reading) => Face(DeskReading.Ping, new DeskReadingRead(true) { Ping = new PingOutcome(reading, null) });

        Assert.Equal(DeskThingState.Reading, Of(new MeterReading(null, "--", false)).State);
        Assert.Equal(DeskThingState.Away, Of(new MeterReading(0, "--", false, Value: 0)).State);
        Assert.Equal("24", Of(new MeterReading(0.1, "24 ms", true, Value: 24)).Tile.Number!.Value);
    }

    [Fact]
    public void S24066_a_battery_is_low_only_while_it_runs_the_pc_and_wears_the_bolt_while_it_charges()
    {
        DeskThingFace Of(bool mains, bool charging) => Face(DeskReading.Battery, new DeskReadingRead(true) { Battery = new(true, 8, mains, charging, null) });

        Assert.True(Of(false, false).Alarm);
        Assert.False(Of(true, false).Alarm);
        Assert.NotNull(Of(true, true).Tile.Mark);
        Assert.Null(Of(true, false).Tile.Mark);
    }
}
