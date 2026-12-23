using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.RainNextHour.Tests;

/// <summary>[S-19850] [S-19851] Rain in the next two hours as a single metric: its kind and its words.</summary>
public sealed class RainNextHourTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 11, 20, 0, TimeSpan.Zero);

    /// <summary>The window from the quarter under way, <paramref name="amounts"/> a quarter each.</summary>
    private static RainOutlook Outlook(double? chance, params double[] amounts)
    {
        var start = new DateTimeOffset(2026, 6, 1, 11, 15, 0, TimeSpan.Zero);
        var steps = amounts.Select((mm, i) => new RainStep(start.AddMinutes(15 * (i + 1)), mm)).ToList();
        var chances = chance is { } c ? new[] { new RainChance(new DateTimeOffset(2026, 6, 1, 11, 0, 0, TimeSpan.Zero), c) } : [];
        return RainRules.Outlook(new RainNowcast(steps, chances), Now);
    }

    [Fact]
    public void S19850_rain_is_the_one_card_at_a_size_that_holds_its_graph_without_a_style()
    {
        var sizing = MetricRules.SizingOf(new RainNextHourConfig());
        Assert.Equal((300d, 120d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(RainNextHourConfig)));
    }

    [Fact]
    public void S19851_the_sentence_is_the_name_the_intensity_and_chance_the_context_the_total_the_figure()
    {
        var starts = Outlook(75, 0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0.2);
        Assert.Equal(RainHeadline.StartsIn, starts.Headline);
        Assert.Equal("Rain in 30 min", RainText.Headline(starts));
        Assert.Equal("Light rain · 75% chance", RainText.Detail(starts));
        Assert.Equal("2.6 mm", RainText.Amount(starts));

        // A dry window: "0 mm" its figure, the chance its context while there is one; none, no context.
        var dry = Outlook(10, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.Equal("No rain in the next 2 hours", RainText.Headline(dry));
        Assert.Equal("10% chance", RainText.Detail(dry));
        Assert.Equal("0 mm", RainText.Amount(dry));
        Assert.Equal(string.Empty, RainText.Detail(Outlook(0, 0, 0, 0, 0, 0, 0, 0, 0)));

        // A window too short to speak for the hour has no figure.
        Assert.Null(RainText.Amount(Outlook(null, 0.3, 0.3)));
    }

    [Fact]
    public void S19851_every_quarter_is_a_share_of_the_fixed_scale_a_dry_one_nothing_always_eight()
    {
        var quarters = RainText.Quarters(Outlook(null, 0, 0.05, 0.2, 2.0, 0, 0, 0, 0));

        // One before now and one after the window, both off the card, so "now" stands on the inset.
        Assert.Equal([0, 0, 0, RainRules.BarShare(0.2), 1, 0, 0, 0, 0, 0], quarters.Values);
        Assert.Equal((0, 1), (quarters.Low, quarters.High));
        Assert.Equal([Formatting.Duration(TimeSpan.FromMinutes(30)), Formatting.Duration(TimeSpan.FromMinutes(60)), Formatting.Duration(TimeSpan.FromMinutes(90))], quarters.Hours.Select(h => h.Label));
    }

    [Fact]
    public void S19851_the_sentence_has_a_short_form_and_none_for_an_outdated_window()
    {
        // The read carries it: "Stops in … min" where the row says "Rain stops in … min"; none for an outdated window.
        var stops = Outlook(null, 0.5, 0.5, 0.5, 0, 0, 0, 0, 0);
        Assert.Equal(RainHeadline.StopsIn, stops.Headline);
        Assert.Equal(RainText.Headline(stops).Replace("Rain stops", "Stops", StringComparison.Ordinal), RainText.TileHeadline(stops));
        Assert.Null(RainText.TileHeadline(Outlook(null, 0.3, 0.3)));
    }

    [Fact]
    public void S16201_the_sentence_and_the_total_fold_into_the_graph_they_touch_over_their_boxes()
    {
        // The Rain group as the split placed it: the sentence over the graph over the total; a total elsewhere alone.
        var document = JsonNode.Parse("""
            { "views": [ { "name": "Home", "widgets": [
                { "id": "o", "config": { "kind": "rainOutlook", "latitude": 47.4, "longitude": 8.5 } },
                { "id": "g", "config": { "kind": "rainNextHour", "latitude": 47.4, "longitude": 8.5 } },
                { "id": "t", "config": { "kind": "rainTotal", "latitude": 47.4, "longitude": 8.5, "trend": "None" } },
                { "id": "lone", "config": { "kind": "rainTotal" } }
            ], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "o", "column": 100, "row": 100, "columns": 200, "rows": 50 }, { "id": "g", "column": 100, "row": 150, "columns": 200, "rows": 80 }, { "id": "t", "column": 100, "row": 230, "columns": 200, "rows": 30 }, { "id": "lone", "column": 600, "row": 600, "columns": 200, "rows": 30 } ] } } ] }
            """)!;

        var notes = KindMerges.Replace(document);

        var widgets = document["views"]![0]!["widgets"]!.AsArray();
        var boxes = document["views"]![0]!["arrangement"]!["boxes"]!.AsArray();
        (string, string, double, double, double, double) Row(JsonNode? w)
        {
            var b = boxes.Single(b => (string)b!["id"]! == (string)w!["id"]!)!;
            return ((string)w!["id"]!, (string)w["config"]!["kind"]!, (int)b["column"]! / 1000.0, (int)b["row"]! / 1000.0, (int)b["columns"]! / 1000.0, (int)b["rows"]! / 1000.0);
        }

        Assert.Equal([("g", "rainNextHour", 0.1, 0.1, 0.2, 0.16), ("lone", "rainNextHour", 0.6, 0.6, 0.2, 0.03)], widgets.Select(Row));
        Assert.Equal(2, notes.Count);
    }
}
