using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.RainNextHour.Tests;

/// <summary>[S-19850] [S-19851] Rain in the next two hours as a single metric: its kind, its styles and its words.</summary>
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
    public void S19850_rain_is_a_single_metric_with_a_series_its_graph_below_first_and_a_new_card_s()
    {
        var kind = RainKind.Kind;
        Assert.Equal(("rainNextHour", MetricHistory.Series), (kind.Id, kind.History));
        Assert.Equal((GraphSeries.Minutes, ChartType.Bars, true), (kind.Graph!.Series, kind.Graph.Default, kind.Graph.Shares));

        // Every style a metric with a series offers, Graph below first (it was a chart widget): a new card draws it.
        Assert.Equal(["graphBelow", "thinRow", "row", "tile", "graphBehind"], MetricRules.Styles(kind).Select(s => s.Name));
        var config = new RainNextHourConfig();
        Assert.Equal(MetricStyle.GraphBelow, config.Style);
        Assert.Equal(kind.DefaultStyle, config.Style);
        Assert.Equal(MetricStyle.GraphBelow, MetricRules.Effective((IMetricStyle)config));

        // Its sizing is the base's: the row item over a plot (60 + 30..180), no layout of its own.
        var sizing = MetricRules.SizingOf(config);
        var row = MetricRules.Sizing(kind, MetricStyle.Row, MetricTrend.None);
        Assert.Equal(ItemGraphs.Sizing(row, ItemGraphAt.Under), sizing);
        Assert.Equal(row.Natural.Height + ItemGraphs.UnderNatural, sizing.Natural.Height);
    }

    [Fact]
    public void S19850_a_thin_row_picked_is_kept_through_a_save_and_a_clone()
    {
        // The thin row is the enum's own default, not the rain's: written, read back as itself.
        var config = new RainNextHourConfig { Latitude = 47.4, Longitude = 8.5, Style = MetricStyle.ThinRow };
        var json = JsonSerializer.Serialize(config, RainNextHourJsonContext.Default.RainNextHourConfig);
        Assert.Contains("\"style\"", json, StringComparison.Ordinal);
        Assert.Equal(MetricStyle.ThinRow, JsonSerializer.Deserialize(json, RainNextHourJsonContext.Default.RainNextHourConfig)!.Style);
        Assert.Equal(MetricStyle.ThinRow, ((RainNextHourConfig)config.Clone()).Style);

        // A style it does not offer (the gauge) is repaired to its default, loudly.
        var gauge = new RainNextHourConfig { Style = MetricStyle.Gauge };
        Assert.NotNull(WidgetStyles.Repair(gauge));
        Assert.Equal(MetricStyle.GraphBelow, gauge.Style);
    }

    [Fact]
    public void S19851_the_sentence_is_the_title_the_intensity_and_chance_the_detail_the_total_the_value()
    {
        var starts = Outlook(75, 0, 0, 0.2, 0.5, 0.6, 0.6, 0.5, 0.2);
        Assert.Equal(RainHeadline.StartsIn, starts.Headline);
        Assert.Equal("Rain in 30 min", RainText.Headline(starts));
        Assert.Equal("Light rain · 75% chance", RainText.Detail(starts));
        Assert.Equal(new MetricValue("2.6 mm", 2.6), RainText.Amount(starts));

        // A dry window: "0 mm" its value, the chance its detail while there is one; none, no detail.
        var dry = Outlook(10, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.Equal("No rain in the next 2 hours", RainText.Headline(dry));
        Assert.Equal("10% chance", RainText.Detail(dry));
        Assert.Equal(new MetricValue("0 mm", 0), RainText.Amount(dry));
        Assert.Equal(string.Empty, RainText.Detail(Outlook(0, 0, 0, 0, 0, 0, 0, 0, 0)));

        // A window too short to speak for the hour has no value: "--", unavailable.
        Assert.False(RainText.Amount(Outlook(null, 0.3, 0.3)).Available);
    }

    [Fact]
    public void S19851_every_quarter_is_a_share_of_the_fixed_scale_a_dry_one_nothing_always_eight()
    {
        var quarters = RainText.Quarters(Outlook(null, 0, 0.05, 0.2, 2.0, 0, 0, 0, 0));
        Assert.Equal(RainRules.WindowSteps, quarters.Count);
        Assert.Equal(new double?[] { 0, 0, RainRules.BarShare(0.2), 1, 0, 0, 0, 0 }, quarters);

        // No nowcast: every quarter at its rest (WR-10, WR-48).
        Assert.Equal(Enumerable.Repeat<double?>(0, RainRules.WindowSteps), RainText.Quarters(null));
    }

    [Fact]
    public void S19851_S19846_the_tile_s_short_titles_hold_on_its_two_title_lines_uncut()
    {
        // The tile's title lines: its 110 less the inset either side, in the Body type, two of them without a detail.
        var room = TileLayout.Width - (2 * FamilySpace.Inset);
        int Lines(string text)
        {
            var lines = 1;
            var used = 0.0;
            foreach (var word in text.Split(' '))
            {
                var width = HeroFit.Ems(word) * FamilyType.Body.FontSize;
                Assert.True(width <= room, $"\"{word}\" is wider than the tile");
                var with = used == 0 ? width : used + (HeroFit.Ems(" ") * FamilyType.Body.FontSize) + width;
                (lines, used) = with <= room ? (lines, with) : (lines + 1, width);
            }

            return lines;
        }

        var shorts = RainText.TileSentences(Locale.En).ToList();
        Assert.Equal(["Rain in 105 min", "Stops in 105 min", "Rain for 2 hours", "Dry for 2 hours"], shorts);
        Assert.All(shorts, s => Assert.True(Lines(s) <= TileLayout.TitleLines(subtitle: false), $"{s}: {Lines(s)} lines"));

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
            ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "o", "column": 100, "row": 100, "columns": 200, "rows": 50 }, { "id": "g", "column": 100, "row": 150, "columns": 200, "rows": 80 }, { "id": "t", "column": 100, "row": 230, "columns": 200, "rows": 30 }, { "id": "lone", "column": 600, "row": 600, "columns": 200, "rows": 30 } ] } ] } ] }
            """)!;

        var notes = KindMerges.Replace(document);

        var widgets = document["views"]![0]!["widgets"]!.AsArray();
        var boxes = document["views"]![0]!["layouts"]![0]!["boxes"]!.AsArray();
        (string, string, double, double, double, double) Row(JsonNode? w)
        {
            var b = boxes.Single(b => (string)b!["id"]! == (string)w!["id"]!)!;
            return ((string)w!["id"]!, (string)w["config"]!["kind"]!, (int)b["column"]! / 1000.0, (int)b["row"]! / 1000.0, (int)b["columns"]! / 1000.0, (int)b["rows"]! / 1000.0);
        }

        Assert.Equal([("g", "rainNextHour", 0.1, 0.1, 0.2, 0.16), ("lone", "rainNextHour", 0.6, 0.6, 0.2, 0.03)], widgets.Select(Row));
        Assert.Equal(2, notes.Count);
    }
}
