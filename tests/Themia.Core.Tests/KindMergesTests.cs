using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-14713] [S-16230] The load's kind passes over made-up kinds: a removed graph one kind stands in for keeps its spot and id
/// with its graph shown; the parts of a widget that is back fold into it.
/// </summary>
public sealed class KindMergesTests
{
    private sealed class Part : WidgetConfig
    {
        public override WidgetConfig Clone() => new Part();
    }

    private static WidgetDescriptor Kind(string id, params MergeFrom[] merges) => new()
    {
        Id = new(id),
        ConfigType = typeof(Part),
        CreateDefault = () => new Part(),
        Json = new DefaultJsonTypeInfoResolver(),
        Label = LocalText.Fixed(id),
        Description = LocalText.Fixed(id),
        Glyph = "",
        Sizing = _ => WidgetSizing.Fixed(new(64, 64)),
        Add = new(AddFolderId.More, 0, 0),
        Traits = WidgetTraits.None,
        Merges = merges,
    };

    private static JsonObject Document(string config) => JsonNode.Parse($$"""
        { "views": [ { "name": "Main", "widgets": [
            { "id": "w01", "config": {{config}} },
            { "id": "w02", "config": { "kind": "other" } }
        ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "w01", "column": 200, "row": 400, "columns": 400, "rows": 200 }, { "id": "w02", "column": 0, "row": 0, "columns": 100, "rows": 100 } ] } ] } ] }
        """)!.AsObject();

    private static JsonArray Widgets(JsonObject document) => document["views"]![0]!["widgets"]!.AsArray();

    [Fact]
    public void S14713_a_graph_merge_shows_its_graph_and_its_window_is_the_span()
    {
        var document = Document("""{ "kind": "windGraph", "hours": 48 }""");

        KindMerges.Replace(document, [Kind("weatherWind", new MergeFrom("windGraph") { Writes = """{ "trend": "Line" }""" })]);

        var config = Widgets(document)[0]!["config"]!;
        Assert.Equal(("weatherWind", "Line", 48), ((string)config["kind"]!, (string)config["trend"]!, (int)config["span"]!));
        Assert.Null(config["hours"]);
    }

    /// <summary>
    /// [S-16638] A replaced kind takes the keys its merge sets over what it held (the drives list showing the removable drives
    /// the old list showed), its own keys kept; a merge that sets nothing sets nothing; one whose keys are no JSON object
    /// sets none and says so.
    /// </summary>
    [Fact]
    public void S16638_a_replaced_kind_takes_the_keys_its_merge_sets()
    {
        var document = Document("""{ "kind": "removableDrives", "rows": 5, "kinds": ["Local"] }""");
        KindMerges.Replace(document, [Kind("drives", new MergeFrom("removableDrives") { Writes = """{ "kinds": ["External", "Optical"] }""" })]);
        var config = Widgets(document)[0]!["config"]!;
        Assert.Equal(("drives", 5, "External,Optical"), ((string)config["kind"]!, (int)config["rows"]!, string.Join(',', config["kinds"]!.AsArray().Select(k => (string)k!))));

        var plain = Document("""{ "kind": "windGraph" }""");
        KindMerges.Replace(plain, [Kind("weatherWind", new MergeFrom("windGraph"))]);
        Assert.Null(Widgets(plain)[0]!["config"]!["trend"]);

        var bad = Document("""{ "kind": "windGraph" }""");
        var notes = KindMerges.Replace(bad, [Kind("weatherWind", new MergeFrom("windGraph") { Writes = "[1]" })]);
        Assert.Equal("weatherWind", (string)Widgets(bad)[0]!["config"]!["kind"]!);
        Assert.Contains(notes, n => n.Contains("not a JSON object", StringComparison.Ordinal));
    }

    /// <summary>[S-16230] A track that is back and the parts it was split into: texts and buttons fold into it where they touch.</summary>
    private static readonly WidgetDescriptor[] Back =
    [
        Kind("track", new MergeFrom("artist") { Fold = MergeFold.Touching }, new MergeFrom("button") { Fold = MergeFold.Touching }),
        Kind("progress", new MergeFrom("elapsed") { Fold = MergeFold.Touching }),
        Kind("month", new MergeFrom("monthHeader") { Fold = MergeFold.Under }),
        Kind("cover"),
    ];

    private static JsonObject Placed(params (string Id, string Kind, double X, double Y, double W, double H)[] widgets)
    {
        var placed = new JsonArray();
        foreach (var (id, kind, x, y, w, h) in widgets)
        {
            placed.Add(new JsonObject { ["id"] = id, ["x"] = x, ["y"] = y, ["w"] = w, ["h"] = h, ["config"] = new JsonObject { ["kind"] = kind, ["hideWhenIdle"] = "never" } });
        }

        return new JsonObject { ["views"] = new JsonArray(new JsonObject { ["name"] = "Main", ["widgets"] = placed }) };
    }

    private static (string, string, double, double, double, double) Row(JsonNode? w)
        => ((string)w!["id"]!, (string)w["config"]!["kind"]!, Math.Round((double)w["x"]!, 6), Math.Round((double)w["y"]!, 6), Math.Round((double)w["w"]!, 6), Math.Round((double)w["h"]!, 6));

    [Fact]
    public void S16230_touching_parts_fold_into_the_card_they_touch_at_the_union_of_their_boxes()
    {
        // The owner's desktop of 2026-11-22: a cover, the title over the artist, three buttons right of them; the
        // progress's bar and its length under all of them (touching the buttons, but a part of another widget).
        var document = Placed(
            ("c", "cover", 0.10, 0.20, 0.03, 0.05),
            ("t", "track", 0.13, 0.20, 0.10, 0.02),
            ("p", "progress", 0.10, 0.25, 0.15, 0.02),
            ("a", "artist", 0.13, 0.22, 0.10, 0.03),
            ("b1", "button", 0.23, 0.20, 0.01, 0.05),
            ("b2", "button", 0.24, 0.20, 0.01, 0.05),
            ("e", "elapsed", 0.25, 0.25, 0.02, 0.02),
            ("x", "track", 0.80, 0.80, 0.10, 0.02));

        var notes = KindMerges.Replace(document, Back);

        Assert.Equal(
        [
            ("c", "cover", 0.10, 0.20, 0.03, 0.05),
            ("t", "track", 0.13, 0.20, 0.12, 0.05),
            ("p", "progress", 0.10, 0.25, 0.17, 0.02),
            ("x", "track", 0.80, 0.80, 0.10, 0.02),
        ], Widgets(document).Select(Row));
        Assert.All(Widgets(document), w => Assert.Equal("never", (string)w!["config"]!["hideWhenIdle"]!));
        Assert.Equal(
        [
            "folded artist 'a', button 'b1', button 'b2' in view 'Main' into the widget track 't' over their boxes",
            "folded elapsed 'e' in view 'Main' into the widget progress 'p' over their boxes",
        ], notes);
    }

    [Fact]
    public void S16230_parts_with_no_card_of_their_kind_become_one_where_the_first_stood()
    {
        var document = Placed(("b1", "button", 0.5, 0.5, 0.01, 0.05), ("a", "artist", 0.4, 0.5, 0.1, 0.03), ("b2", "button", 0.7, 0.5, 0.01, 0.05));

        KindMerges.Replace(document, Back);

        // b1 and a touch: one track over both, at b1's place in the drawing order; b2 stands alone and becomes a track.
        Assert.Equal([("b1", "track", 0.4, 0.5, 0.11, 0.05), ("b2", "track", 0.7, 0.5, 0.01, 0.05)], Widgets(document).Select(Row));
    }

    [Fact]
    public void S16230_a_header_folds_into_every_card_right_under_it_and_alone_becomes_one()
    {
        var document = Placed(
            ("h", "monthHeader", 0.30, 0.03, 0.24, 0.03),
            ("m1", "month", 0.30, 0.06, 0.12, 0.15),
            ("m2", "month", 0.42, 0.06, 0.12, 0.15),
            ("m3", "month", 0.60, 0.06, 0.12, 0.15),
            ("h2", "monthHeader", 0.80, 0.50, 0.10, 0.03));

        var notes = KindMerges.Replace(document, Back);

        Assert.Equal(
        [
            ("m1", "month", 0.30, 0.03, 0.12, 0.18),
            ("m2", "month", 0.42, 0.03, 0.12, 0.18),
            ("m3", "month", 0.60, 0.06, 0.12, 0.15),
            ("h2", "month", 0.80, 0.50, 0.10, 0.03),
        ], Widgets(document).Select(Row));
        Assert.Equal(
        [
            "folded monthHeader 'h' in view 'Main' into the month under it: 'm1', 'm2'",
            "folded monthHeader 'h2' in view 'Main' into the widget month in its own box",
        ], notes);
    }

    [Fact]
    public void S16230_a_part_whose_kind_is_still_in_the_catalog_never_folds()
    {
        var document = Placed(("t", "track", 0.1, 0.1, 0.1, 0.02), ("a", "artist", 0.1, 0.12, 0.1, 0.02));

        var notes = KindMerges.Replace(document, [.. Back, Kind("artist")]);

        Assert.Empty(notes);
        Assert.Equal(2, Widgets(document).Count);
    }

    /// <summary>[S-16511] A player that shows a set of its elements, and the parts it takes back with what each showed.</summary>
    private static readonly WidgetDescriptor[] Player =
    [
        Kind("player",
            new MergeFrom("player") { Fold = MergeFold.Touching, Shows = new(["title", "next"], PlayerParts) },
            new MergeFrom("art") { Fold = MergeFold.Touching, Shows = new(["cover"], PlayerParts) },
            new MergeFrom("bar") { Fold = MergeFold.Touching, Shows = new(["elapsed", "bar", "length"], PlayerParts) }),
    ];

    /// <summary>Every part of the player, in its order.</summary>
    private static string[] PlayerParts => ["cover", "title", "next", "elapsed", "bar", "length"];

    /// <summary>[S-19000] What a card shows: every part it does not hide.</summary>
    private static List<string>? Shown(JsonNode? widget)
        => widget!["config"]![MergeParts.Key] is JsonArray hidden ? [.. PlayerParts.Except(hidden.Select(v => (string)v!))] : null;

    [Fact]
    public void S16511_the_card_a_group_becomes_shows_what_its_members_showed()
    {
        // A player with no set of its own (what a card of it showed then), its art left of it and its bar under both.
        var document = Placed(("a", "art", 0.10, 0.20, 0.03, 0.05), ("p", "player", 0.13, 0.20, 0.10, 0.05), ("b", "bar", 0.10, 0.25, 0.13, 0.02));

        KindMerges.Replace(document, Player);

        var card = Assert.Single(Widgets(document));
        Assert.Equal(("p", "player", 0.10, 0.20, 0.13, 0.07), Row(card));
        Assert.Equal(["cover", "title", "next", "elapsed", "bar", "length"], Shown(card));
    }

    [Fact]
    public void S16511_a_lone_part_becomes_the_widget_showing_just_its_elements_and_a_stored_set_is_kept()
    {
        var document = Placed(("a", "art", 0.10, 0.20, 0.03, 0.05), ("b", "bar", 0.50, 0.50, 0.13, 0.02), ("p", "player", 0.80, 0.80, 0.10, 0.05),
            ("b2", "bar", 0.80, 0.85, 0.10, 0.02));
        Widgets(document)[2]!["config"]![MergeParts.Key] = new JsonArray("cover", "next", "elapsed", "bar", "length");

        KindMerges.Replace(document, Player);

        Assert.Equal([["cover"], ["elapsed", "bar", "length"], ["title", "elapsed", "bar", "length"]], Widgets(document).Select(Shown));
        Assert.All(Widgets(document), w => Assert.Equal("player", (string)w!["config"]!["kind"]!));
    }

    [Fact]
    public void S16511_a_player_no_part_touches_keeps_its_config_as_it_is()
    {
        var document = Placed(("p", "player", 0.80, 0.80, 0.10, 0.05), ("a", "art", 0.10, 0.20, 0.03, 0.05));

        KindMerges.Replace(document, Player);

        Assert.Null(Shown(Widgets(document)[0]));
        Assert.Equal(["cover"], Shown(Widgets(document)[1]));
    }

    /// <summary>[S-16200] A summary that is back, its two removed parts and the single metric that stood with them.</summary>
    private static readonly WidgetDescriptor[] Summary =
    [
        Kind("summary", new MergeFrom("sky") { Fold = MergeFold.Touching }, new MergeFrom("condition") { Fold = MergeFold.Touching },
            new MergeFrom("temperature") { Fold = MergeFold.Joins }),
        Kind("temperature"),
        Kind("forecast"),
    ];

    [Fact]
    public void S16200_a_metric_that_stays_joins_the_parts_it_touches_and_the_first_part_keeps_its_id()
    {
        var document = Placed(
            ("t", "temperature", 0.15, 0.1, 0.1, 0.02),
            ("s", "sky", 0.1, 0.1, 0.05, 0.04),
            ("c", "condition", 0.15, 0.12, 0.1, 0.02),
            ("f", "forecast", 0.1, 0.14, 0.15, 0.1));

        var notes = KindMerges.Replace(document, Summary);

        Assert.Equal([("s", "summary", 0.1, 0.1, 0.15, 0.04), ("f", "forecast", 0.1, 0.14, 0.15, 0.1)], Widgets(document).Select(Row));
        Assert.Equal("folded sky 's', temperature 't', condition 'c' in view 'Main' into the widget summary 's' over their boxes", Assert.Single(notes));
    }

    [Fact]
    public void S16200_a_metric_that_stays_never_starts_a_fold_nor_links_two_and_alone_stays()
    {
        // A temperature alone; another touching it but no part; a third between two skies it does not join them by.
        var document = Placed(
            ("t1", "temperature", 0.5, 0.5, 0.1, 0.02),
            ("t2", "temperature", 0.5, 0.52, 0.1, 0.02),
            ("s1", "sky", 0.1, 0.1, 0.05, 0.04),
            ("t3", "temperature", 0.15, 0.1, 0.1, 0.04),
            ("s2", "sky", 0.25, 0.1, 0.05, 0.04));

        KindMerges.Replace(document, Summary);

        var rows = Widgets(document).Select(Row).ToList();
        Assert.Contains(("t1", "temperature", 0.5, 0.5, 0.1, 0.02), rows);
        Assert.Contains(("t2", "temperature", 0.5, 0.52, 0.1, 0.02), rows);

        // The temperature between the skies joins the first; the second sky is a summary of its own.
        Assert.Contains(("s1", "summary", 0.1, 0.1, 0.15, 0.04), rows);
        Assert.Contains(("s2", "summary", 0.25, 0.1, 0.05, 0.04), rows);
        Assert.Equal(4, rows.Count);
    }

    /// <summary>[S-16690] Kinds merged into one kind of presets: each placed one becomes it alone, its preset set.</summary>
    private static readonly WidgetDescriptor[] Merged =
    [
        Kind("setting",
            new MergeFrom("lampToggle") { Fold = MergeFold.Alone, Sets = ("target", "lamp") },
            new MergeFrom("fanToggle") { Fold = MergeFold.Alone, Sets = ("target", "fan") }),
    ];

    [Fact]
    public void S16690_each_placed_one_becomes_the_kind_alone_in_its_box_with_its_id_settings_and_preset()
    {
        // Two lamps and a fan side by side, touching: they stay three cards ("Toggles should stay apart").
        var document = Placed(
            ("l1", "lampToggle", 0.10, 0.10, 0.05, 0.05),
            ("f1", "fanToggle", 0.15, 0.10, 0.05, 0.05),
            ("l2", "lampToggle", 0.20, 0.10, 0.05, 0.05),
            ("o", "other", 0.5, 0.5, 0.1, 0.1));
        Widgets(document)[0]!["config"]!["style"] = "round";

        var notes = KindMerges.Replace(document, Merged);

        Assert.Equal(
        [
            ("l1", "setting", 0.10, 0.10, 0.05, 0.05),
            ("f1", "setting", 0.15, 0.10, 0.05, 0.05),
            ("l2", "setting", 0.20, 0.10, 0.05, 0.05),
            ("o", "other", 0.5, 0.5, 0.1, 0.1),
        ], Widgets(document).Select(Row));
        Assert.Equal(["lamp", "fan", "lamp"], Widgets(document).Take(3).Select(w => (string)w!["config"]!["target"]!));
        Assert.Equal("round", (string)Widgets(document)[0]!["config"]!["style"]!);
        Assert.All(Widgets(document), w => Assert.Equal("never", (string)w!["config"]!["hideWhenIdle"]!));
        Assert.Equal(
        [
            "folded lampToggle 'l1' in view 'Main' into the widget setting with target lamp in its own box",
            "folded fanToggle 'f1' in view 'Main' into the widget setting with target fan in its own box",
            "folded lampToggle 'l2' in view 'Main' into the widget setting with target lamp in its own box",
        ], notes);
    }

    [Fact]
    public void S16690_a_kind_still_installed_is_never_folded()
    {
        var document = Placed(("l1", "lampToggle", 0.10, 0.10, 0.05, 0.05));

        var notes = KindMerges.Replace(document, [.. Merged, Kind("lampToggle")]);

        Assert.Equal("lampToggle", (string)Widgets(document)[0]!["config"]!["kind"]!);
        Assert.Empty(notes);
    }
}
