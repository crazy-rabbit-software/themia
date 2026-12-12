using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Sdk.Items;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-19000]..[S-19007] [S-19010] The parts: one contract, one wire shape, one set of rules for every kind and both sets.</summary>
public sealed class PartsTests
{
    public enum ProbePart
    {
        Cover = 0,
        Title = 1,
        Seconds = 2,
        Next = 3,
    }

    /// <summary>A face that is its parts: the last one shown stays; seconds start hidden.</summary>
    public sealed class ProbeParts : IPartTable<ProbePart>
    {
        private ProbeParts()
        {
        }

        public static bool KeepsOne => true;

        public static PartGroup Group(ProbePart part) => part switch
        {
            ProbePart.Cover => PartGroup.Content,
            ProbePart.Title => PartGroup.Content,
            ProbePart.Seconds => PartGroup.Details,
            ProbePart.Next => PartGroup.Controls,
        };

        public static string Name(ProbePart part) => part.ToString();

        public static bool StartsHidden(ProbePart part) => part == ProbePart.Seconds;
    }

    /// <summary>The same parts on a face that stands without them.</summary>
    public sealed class LooseParts : IPartTable<ProbePart>
    {
        private LooseParts()
        {
        }

        public static PartGroup Group(ProbePart part) => ProbeParts.Group(part);

        public static string Name(ProbePart part) => ProbeParts.Name(part);
    }

    public sealed class Probe : IHasParts<ProbePart>
    {
        [JsonConverter(typeof(PartsJsonConverter<ProbePart>))]
        public List<ProbePart> HiddenParts { get; set; } = PartRules.Initial<ProbePart, ProbeParts>();

        /// <summary>A look without a cover (Now playing's strip).</summary>
        public bool Strip { get; set; }

        bool IHasParts<ProbePart>.Offers(ProbePart part) => !(Strip && part == ProbePart.Cover);
    }

    [Fact]
    public void S19000_a_new_card_hides_only_what_its_table_starts_hidden()
    {
        Assert.Equal([ProbePart.Seconds], new Probe().HiddenParts);
        Assert.Empty(PartRules.Initial<ProbePart, LooseParts>());
    }

    [Fact]
    public void S19002_a_part_shows_where_the_look_offers_it_and_it_is_not_hidden()
    {
        var probe = new Probe();
        Assert.Equal([ProbePart.Cover, ProbePart.Title, ProbePart.Next], PartRules.Shown(probe));
        probe.Strip = true;
        Assert.False(PartRules.Shows(probe, ProbePart.Cover));
        Assert.Equal([ProbePart.Title, ProbePart.Next], PartRules.Shown(probe));
    }

    [Fact]
    public void S19004_set_turns_a_part_on_or_off_in_the_enums_order_and_keeps_the_last_one_where_the_face_is_its_parts()
    {
        var probe = new Probe { HiddenParts = [] };
        Assert.True(PartRules.Set<ProbePart, ProbeParts>(probe, ProbePart.Next, on: false));
        Assert.True(PartRules.Set<ProbePart, ProbeParts>(probe, ProbePart.Cover, on: false));
        Assert.Equal([ProbePart.Cover, ProbePart.Next], probe.HiddenParts);
        Assert.False(PartRules.Set<ProbePart, ProbeParts>(probe, ProbePart.Cover, on: false));

        Assert.True(PartRules.Set<ProbePart, ProbeParts>(probe, ProbePart.Seconds, on: false));
        Assert.False(PartRules.Set<ProbePart, ProbeParts>(probe, ProbePart.Title, on: false));
        Assert.Equal([ProbePart.Title], PartRules.Shown(probe));

        // A strip offers no cover: the title is the last part it draws, though the cover is not hidden.
        var strip = new Probe { Strip = true, HiddenParts = [ProbePart.Seconds, ProbePart.Next] };
        Assert.False(PartRules.Set<ProbePart, ProbeParts>(strip, ProbePart.Title, on: false));

        // A face that stands without its parts may leave every one out.
        var loose = new Probe { HiddenParts = [ProbePart.Cover, ProbePart.Seconds, ProbePart.Next] };
        Assert.True(PartRules.Set<ProbePart, LooseParts>(loose, ProbePart.Title, on: false));
        Assert.Empty(PartRules.Shown(loose));

        Assert.True(PartRules.Set<ProbePart, ProbeParts>(loose, ProbePart.Next, on: true));
        Assert.Equal([ProbePart.Cover, ProbePart.Title, ProbePart.Seconds], loose.HiddenParts);
    }

    [Fact]
    public void S19005_parts_go_on_the_wire_as_camel_case_names_and_a_bad_entry_never_throws()
    {
        var json = JsonSerializer.Serialize(new Probe { HiddenParts = [ProbePart.Cover, ProbePart.Next] }, ProbeJson.Default.Probe);
        Assert.Contains("\"hiddenParts\":[\"cover\",\"next\"]", json, StringComparison.Ordinal);

        var read = JsonSerializer.Deserialize("""{"hiddenParts":["next","lyrics",3,"Title",{"a":1},"next"]}""", ProbeJson.Default.Probe)!;
        Assert.Equal(3, read.HiddenParts.Count(p => !Enum.IsDefined(p)));
        Assert.Equal([ProbePart.Next, ProbePart.Title, ProbePart.Next], read.HiddenParts.Where(Enum.IsDefined));

        var notAList = JsonSerializer.Deserialize("""{"hiddenParts":"next"}""", ProbeJson.Default.Probe)!;
        Assert.False(Enum.IsDefined(Assert.Single(notAList.HiddenParts)));
        Assert.Single(PartRules.Repair<ProbePart, ProbeParts>(notAList, "probe"));
        Assert.Empty(notAList.HiddenParts);
    }

    [Fact]
    public void S19006_repair_drops_unknown_and_repeated_parts_and_shows_every_part_of_a_face_of_nothing()
    {
        var probe = new Probe { HiddenParts = [ProbePart.Next, (ProbePart)(-1), ProbePart.Cover, ProbePart.Next] };
        var notes = PartRules.Repair<ProbePart, ProbeParts>(probe, "probe");
        Assert.Equal([ProbePart.Cover, ProbePart.Next], probe.HiddenParts);
        Assert.Equal(["probe: 2 unknown or repeated hidden part(s) dropped"], notes);

        var nothing = new Probe { HiddenParts = [.. PartRules.All<ProbePart>()] };
        Assert.Equal(["probe showed no part; it shows every one again"], PartRules.Repair<ProbePart, ProbeParts>(nothing, "probe"));
        Assert.Empty(nothing.HiddenParts);

        var loose = new Probe { HiddenParts = [.. PartRules.All<ProbePart>()] };
        Assert.Empty(PartRules.Repair<ProbePart, LooseParts>(loose, "probe"));
        Assert.Equal(PartRules.All<ProbePart>(), loose.HiddenParts);
    }

    [Fact]
    public void S19007_the_item_base_is_on_the_contract_its_lists_on_the_one_wire_shape()
    {
        var notes = new List<string>();
        Assert.Equal([ItemPart.Bar], ItemOrder.Repaired([ItemPart.Bar, ItemPart.Bar, (ItemPart)42], "x", notes));
        Assert.All(Enum.GetValues<ItemPart>(), part => Assert.False(string.IsNullOrEmpty(ItemParts.Name(part))));
        var converter = new PartsJsonConverter<ItemPart>();
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            converter.Write(writer, [ItemPart.Lead, ItemPart.Note], JsonSerializerOptions.Default);
        }

        Assert.Equal("[\"lead\",\"note\"]", System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    public enum ProbeDetail
    {
        Place = 0,
        Signal = 1,
    }

    /// <summary>A kind's details: the signal starts hidden; the face stands without them.</summary>
    public sealed class ProbeDetails : IPartTable<ProbeDetail>
    {
        private ProbeDetails()
        {
        }

        public static PartGroup Group(ProbeDetail detail) => detail switch
        {
            ProbeDetail.Place => PartGroup.Details,
            ProbeDetail.Signal => PartGroup.Details,
        };

        public static string Name(ProbeDetail detail) => detail.ToString();

        public static bool StartsHidden(ProbeDetail detail) => detail == ProbeDetail.Signal;
    }

    /// <summary>An item base's kind: the base's parts and its own details beside them, each on its own key.</summary>
    public sealed class ItemProbe : IItemParts, IHasDetails<ProbeDetail>
    {
        [JsonConverter(typeof(PartsJsonConverter<ItemPart>))]
        public List<ItemPart> HiddenParts { get; set; } = [ItemPart.Bar];

        [JsonConverter(typeof(PartsJsonConverter<ItemPart>))]
        public List<ItemPart> PartOrder { get; set; } = [];

        [JsonConverter(typeof(PartsJsonConverter<ProbeDetail>))]
        public List<ProbeDetail> HiddenDetails { get; set; } = PartRules.Initial<ProbeDetail, ProbeDetails>();

        /// <summary>Only connected items listed: no place to say.</summary>
        public bool Narrow { get; set; }

        bool IHasDetails<ProbeDetail>.Offers(ProbeDetail detail) => !(Narrow && detail == ProbeDetail.Place);
    }

    [Fact]
    public void S19010_details_stand_beside_the_base_parts_on_the_same_rules_each_set_its_own_list()
    {
        var probe = new ItemProbe();
        Assert.Equal([ProbeDetail.Signal], probe.HiddenDetails);
        Assert.True(PartRules.Shows(probe, ProbeDetail.Place));
        Assert.False(PartRules.Shows(probe, ItemPart.Bar));

        // One rule set: turning a detail on writes the details' list alone, in the enum's order.
        Assert.True(PartRules.Set<ProbeDetail, ProbeDetails>(probe, ProbeDetail.Place, false));
        Assert.True(PartRules.Set<ProbeDetail, ProbeDetails>(probe, ProbeDetail.Signal, true));
        Assert.Equal([ProbeDetail.Place], probe.HiddenDetails);
        Assert.Equal([ItemPart.Bar], probe.HiddenParts);
        Assert.False(PartRules.Set<ProbeDetail, ProbeDetails>(probe, ProbeDetail.Signal, true));

        // What the look does not offer is not drawn, whatever is stored.
        probe.HiddenDetails = [];
        probe.Narrow = true;
        Assert.Equal([ProbeDetail.Signal], PartRules.Shown<ProbeDetail>(probe));

        // The same repair: unknown and repeated details dropped with one note; a face that stands without them keeps none shown.
        probe.HiddenDetails = [ProbeDetail.Signal, (ProbeDetail)9, ProbeDetail.Signal, ProbeDetail.Place];
        Assert.Equal(["probe: 2 unknown or repeated hidden part(s) dropped"], PartRules.Repair<ProbeDetail, ProbeDetails>(probe, "probe"));
        Assert.Equal([ProbeDetail.Place, ProbeDetail.Signal], probe.HiddenDetails);
    }

    [Fact]
    public void S19010_details_go_on_the_wire_as_hidden_details_beside_hidden_parts_and_come_back()
    {
        var json = JsonSerializer.Serialize(new ItemProbe { HiddenDetails = [ProbeDetail.Place] }, ProbeJson.Default.ItemProbe);
        Assert.Contains("\"hiddenParts\":[\"bar\"]", json, StringComparison.Ordinal);
        Assert.Contains("\"hiddenDetails\":[\"place\"]", json, StringComparison.Ordinal);

        var read = JsonSerializer.Deserialize(json, ProbeJson.Default.ItemProbe)!;
        Assert.Equal([ProbeDetail.Place], read.HiddenDetails);
        Assert.Equal([ItemPart.Bar], read.HiddenParts);

        // A retired switch's key is no key of the config's: nothing reads it, and the details keep a new card's.
        var old = JsonSerializer.Deserialize("""{"showSignal":true,"hiddenDetails":["lyrics"]}""", ProbeJson.Default.ItemProbe)!;
        Assert.Single(PartRules.Repair<ProbeDetail, ProbeDetails>(old, "probe"));
        Assert.Empty(old.HiddenDetails);
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PartsTests.Probe))]
[JsonSerializable(typeof(PartsTests.ItemProbe))]
internal sealed partial class ProbeJson : JsonSerializerContext;
