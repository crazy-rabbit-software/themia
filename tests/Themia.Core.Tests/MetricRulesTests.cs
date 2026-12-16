using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-14602]..[S-14605] [S-19400]..[S-19405] The single metric's rules: one item of the item bases (its styles, its sizing the
/// base's own, its read mapped to the base's records), its default, its trends and the arrow.
/// </summary>
public sealed class MetricRulesTests
{
    /// <summary>A metric of <paramref name="history"/>: a series' kind draws the hub's graph (<see cref="MetricGraph.Hub"/>).</summary>
    private sealed class Probe(MetricHistory history, MetricGraph? graph = null, MetricGauge? gauge = null) : MetricConfig
    {
        private MetricKind? _kind;

        protected override MetricKind Metric => _kind ??= new MetricKind("probe", "probe", "", history, default, default, default, [], () => new Probe(history, graph, gauge))
        {
            Graph = graph ?? (history == MetricHistory.Series ? MetricGraph.Hub() : null),
            Gauge = gauge,
        };

        public MetricKind OwnKind => ((IMetricStyle)this).Kind;

        public override WidgetConfig Clone()
        {
            var copy = new Probe(history, graph, gauge);
            CopyTo(copy);
            return copy;
        }
    }

    // ---- [S-19400] the styles ------------------------------------------------------------------------------

    [Fact]
    public void S19841_a_kind_s_own_default_style_stands_first_and_is_what_an_unoffered_style_draws()
    {
        MetricKind Kind(MetricStyle style) => new("probe", "probe", "", MetricHistory.Series, default, default, default, [], () => new Probe(MetricHistory.Series))
        {
            Graph = MetricGraph.Minutes(),
            DefaultStyle = style,
        };

        // A chart widget that became a metric keeps its graph first; every other order stays.
        Assert.Equal(["graphBelow", "thinRow", "row", "tile", "graphBehind"], MetricRules.Styles(Kind(MetricStyle.GraphBelow)).Select(s => s.Name));
        Assert.Equal(["thinRow", "row", "tile", "graphBehind", "graphBelow"], MetricRules.Styles(Kind(MetricStyle.ThinRow)).Select(s => s.Name));

        // A default it does not offer (no gauge) leaves the thin row first.
        Assert.Equal("thinRow", MetricRules.Styles(Kind(MetricStyle.Gauge))[0].Name);

        // The same list every time it is asked (the registry and the picker agree).
        var kind = Kind(MetricStyle.GraphBelow);
        Assert.Same(MetricRules.Styles(kind), MetricRules.Styles(kind));
    }

    [Fact]
    public void S19843_a_series_of_shares_stands_on_the_fixed_scale_and_every_slot_rests()
    {
        var rain = new MetricKind("probe", "probe", "", MetricHistory.Series, default, default, default, [], () => new Probe(MetricHistory.Series)) { Graph = MetricGraph.Minutes() };
        var dry = new MetricShown(new MetricValue("0 mm", 0)) { Series = [0, 0, 0, 0, 0, 0, 0, 0] };

        var graph = MetricRules.Graph(rain, dry, ChartType.Bars, 8);
        Assert.Equal((0.0, 1.0, ItemGraphScale.Fixed, true), (graph.Low, graph.High, graph.Scale, graph.Rests));

        // Every quarter is a sample, a dry one at nothing (drawn as its rest), on the fixed scale, not the values' own.
        var model = ItemGraphs.Model(graph, 300);
        Assert.True(model.Rests);
        Assert.Equal(8, model.Series.Count);
        Assert.Equal((0.0, 1.0), (model.Low, model.High));
        var wet = ItemGraphs.Model(MetricRules.Graph(rain, dry with { Series = [0, 0, 0.2, 0.5, 0.5, 0.2, 0, 0] }, ChartType.Bars, 8), 300);
        Assert.Equal((0.0, 1.0), (wet.Low, wet.High));

        // Its rests and its columns' feet stand clear of the card's foot; another graph keeps its foot on the band's.
        Assert.Equal((ItemGraphs.RestRoom, ItemGraphs.RestRoom), (model.FootRoom, wet.FootRoom));

        // A series of the hub's keeps its own range and draws no rests.
        var hub = MetricRules.Graph(new Probe(MetricHistory.Series).OwnKind, dry with { Series = [1, 2, 3] }, ChartType.Area, 3);
        Assert.Equal((ItemGraphScale.Values, false), (hub.Scale, hub.Rests));
        Assert.Equal(0, ItemGraphs.Model(hub, 300).FootRoom);
    }

    [Fact]
    public void S19400_every_metric_offers_the_thin_row_first_the_row_and_the_tile_a_series_the_graphs_a_gauge_kind_the_gauge()
    {
        string[] Names(Probe probe) => [.. ((IStyled)probe).Styles.Select(s => s.Name)];

        Assert.Equal(["thinRow", "row", "tile"], Names(new Probe(MetricHistory.None)));
        Assert.Equal(["thinRow", "row", "tile"], Names(new Probe(MetricHistory.Readings)));
        Assert.Equal(["thinRow", "row", "tile", "graphBehind", "graphBelow"], Names(new Probe(MetricHistory.Series)));
        Assert.Equal(["thinRow", "row", "tile", "gauge"], Names(new Probe(MetricHistory.Readings, gauge: MetricGauge.Percent)));

        // A new card is the thin row; its base is the style's, folded into the one Style picker (no second line called Style).
        var probe = new Probe(MetricHistory.Series);
        Assert.Equal(MetricStyle.ThinRow, probe.Style);
        Assert.False(((IItemBase)probe).OffersBase);
        Assert.Equal(
            [ItemBase.Thin, ItemBase.Row, ItemBase.Tile, ItemBase.Row, ItemBase.Row, null],
            Enum.GetValues<MetricStyle>().Select(MetricRules.Base));
        Assert.Equal([null, null, null, ItemGraphAt.Behind, ItemGraphAt.Under, null], Enum.GetValues<MetricStyle>().Select(MetricRules.GraphAt));

        // The Style picker writes the style, a shared base line the same.
        Assert.True(WidgetStyles.Set(probe, (int)MetricStyle.GraphBelow));
        Assert.Equal(MetricStyle.GraphBelow, probe.Style);
        ((IItemBase)probe).Base = ItemBase.Tile;
        Assert.Equal(MetricStyle.Tile, probe.Style);
        Assert.Equal(MetricStyle.Tile, ((Probe)probe.Clone()).Style);
    }

    [Fact]
    public void S19400_a_stored_style_or_trend_the_kind_has_not_is_repaired_to_the_default_loudly()
    {
        // The removed trend line is a name this build has not: read as unknown and repaired to none, said.
        var probe = new Probe(MetricHistory.Series) { Trend = Read<MetricTrend>("Line") };
        Assert.False(Enum.IsDefined(probe.Trend));
        Assert.Contains(probe.Repair(), note => note.Contains("trend unknown", StringComparison.Ordinal));
        Assert.Equal(MetricTrend.None, probe.Trend);

        // A graph style on a metric with no series, and an unknown style: drawn as the thin row (the load repairs them, said:
        // MetricFitTests.S19400_).
        Assert.Equal(MetricStyle.ThinRow, MetricRules.Effective((IMetricStyle)new Probe(MetricHistory.Readings) { Style = MetricStyle.GraphBelow }));
        Assert.Equal(MetricStyle.ThinRow, MetricRules.Effective((IMetricStyle)new Probe(MetricHistory.Series) { Style = Read<MetricStyle>("readout") }));
        Assert.Equal(MetricStyle.GraphBehind, MetricRules.Effective((IMetricStyle)new Probe(MetricHistory.Series) { Style = MetricStyle.GraphBehind }));
    }

    /// <summary>A stored name as the load reads it (its converter: an unknown name is the repair's "unknown").</summary>
    private static T Read<T>(string name)
        where T : struct, Enum
    {
        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes($"\"{name}\""));
        reader.Read();
        return new StyleJsonConverter<T>().Read(ref reader, typeof(T), new JsonSerializerOptions());
    }

    // ---- [S-19403] the sizing is the base's own ----------------------------------------------------------------

    [Fact]
    public void S19403_its_sizing_in_each_style_is_its_base_s_own_and_nothing_of_its_own()
    {
        var kind = new Probe(MetricHistory.Series, gauge: MetricGauge.Percent).OwnKind;
        var value = ItemLayout.ValueWidth(MetricRules.Widest(kind));
        var gauge = MetricRules.Gauge(kind);
        foreach (var style in Enum.GetValues<MetricStyle>())
        {
            var on = MetricRules.Base(style);
            var line = on is { } itemBase and not ItemBase.Tile ? MetricRules.LineWidth(kind, itemBase, reasons: false) : 0;
            var face = BaseStyles.Sizing(on, MetricRules.Shape, line, value, gauge, whole: line > 0);
            var expected = MetricRules.GraphAt(style) is { } at ? ItemGraphs.Sizing(face, at) : face;
            Assert.Equal(expected, MetricRules.Sizing(kind, style, MetricTrend.None));
        }

        // The thin row: the 30 tall row it was, its height kept, the widths every single item has; the row 60; the tile 110 x 100.
        var thin = MetricRules.Sizing(kind, MetricStyle.ThinRow, MetricTrend.None);
        Assert.Equal((30d, 30d, true), (thin.Min.Height, thin.Natural.Height, thin.KeepsHeight));
        Assert.Equal(ItemBases.Face(ItemBase.Thin, MetricRules.Shape, MetricRules.LineWidth(kind, ItemBase.Thin, reasons: false), value, whole: true).Natural.Width, thin.Natural.Width);
        Assert.Equal(60, MetricRules.Sizing(kind, MetricStyle.Row, MetricTrend.None).Natural.Height);
        Assert.Equal(new SizeDip(110, 100), MetricRules.Sizing(kind, MetricStyle.Tile, MetricTrend.None).Natural);

        // The arrow is the value block's part: its room counted in the value's, never a height.
        var arrow = MetricRules.Sizing(kind, MetricStyle.Row, MetricTrend.Arrow);
        Assert.Equal(60, arrow.Natural.Height);
        Assert.True(arrow.Min.Width >= MetricRules.Sizing(kind, MetricStyle.Row, MetricTrend.None).Min.Width);

        // A config's sizing is its style's, the trend its kind can draw; a stored style it has not is the thin row.
        Assert.Equal(thin, MetricRules.SizingOf(new Probe(MetricHistory.Series, gauge: MetricGauge.Percent)));
        Assert.Equal(thin, MetricRules.SizingOf(new Probe(MetricHistory.None, gauge: MetricGauge.Percent) { Style = MetricStyle.GraphBelow }));
    }

    [Fact]
    public void S19403_its_least_width_holds_its_name_its_widest_value_and_its_longest_reason_whole()
    {
        // WR-10, WR-18, WR-55: at the least width nothing is cut, in the thin row, the row and the graph styles.
        var plain = new Probe(MetricHistory.Series).OwnKind with { Name = LocalText.Fixed("Dedicated memory") };
        var saying = plain with { Reasons = _ => ["No graphics adapter", "unavailable"], Widest = _ => "1,023 MB / 1,023 GB" };
        Assert.Equal(ReadoutRules.Split("1,023 MB / 1,023 GB"), MetricRules.Widest(saying));
        var value = ItemLayout.ValueWidth(MetricRules.Widest(saying) with { Lead = true });
        var dashes = ItemLayout.ValueWidth(new ReadoutText("--", Lead: true));
        foreach (var style in new[] { MetricStyle.ThinRow, MetricStyle.Row, MetricStyle.GraphBehind, MetricStyle.GraphBelow })
        {
            // The name with the widest value, and the name and the reason with "--": never both at once, each whole.
            var on = MetricRules.Base(style)!.Value;
            var least = MetricRules.Sizing(saying, style, MetricTrend.Arrow).Min.Width;
            var texts = Math.Max(MetricRules.LineWidth(saying, on, reasons: false) + value, MetricRules.LineWidth(saying, on) + dashes);
            Assert.True(least >= texts + FamilySpace.S3 + (2 * FamilySpace.Inset), $"{style}: {least}");
            Assert.True(on != ItemBase.Thin || least < MetricRules.LineWidth(saying, on) + value + FamilySpace.S3 + (2 * FamilySpace.Inset) + 36 + FamilySpace.GlyphGap, $"{style}: {least} holds both at once");
            Assert.True(least > MetricRules.Sizing(plain, style, MetricTrend.Arrow).Min.Width, $"{style}");
            Assert.True(MetricRules.Sizing(saying, style, MetricTrend.Arrow).Natural.Width >= least);
        }

        // The thin row's one line: the name, 8, the reason; the row's two: the wider of the name and the reason (Caption).
        var name = HeroFit.Ems("Dedicated memory") * FamilyType.Body.FontSize;
        Assert.Equal(Math.Ceiling(name + FamilySpace.S2 + (HeroFit.Ems("No graphics adapter") * FamilyType.Body.FontSize)), MetricRules.LineWidth(saying, ItemBase.Thin));
        Assert.Equal(Math.Ceiling(Math.Max(name, HeroFit.Ems("No graphics adapter") * FamilyType.Caption.FontSize)), MetricRules.LineWidth(saying, ItemBase.Row));
        Assert.Equal(Math.Ceiling(name), MetricRules.LineWidth(plain, ItemBase.Thin));
        Assert.Equal(Math.Ceiling(name), MetricRules.LineWidth(saying, ItemBase.Thin, reasons: false));

        // The tile's value size is its own widest, a long value's the shared one (WR-91); the tile's sizing is the tile's.
        Assert.Equal(MetricRules.WidestValue, MetricRules.TileWidest(saying with { Long = true }));
        Assert.Equal(MetricRules.Widest(saying), MetricRules.TileWidest(saying));
        Assert.Equal(MetricRules.Sizing(plain, MetricStyle.Tile, MetricTrend.None), MetricRules.Sizing(saying, MetricStyle.Tile, MetricTrend.None));
    }

    [Fact]
    public void S19407_a_metric_s_gauge_holds_its_value_to_its_widest()
    {
        var kind = new Probe(MetricHistory.Readings, gauge: MetricGauge.Fraction).OwnKind;
        Assert.Equal(new GaugeSpec(MetricGauge.Fraction.Widest, Title: true) { Held = true }, MetricRules.Gauge(kind));
    }

    // ---- [S-19401] [S-19402] the read mapped to the base's records -----------------------------------------------

    [Fact]
    public void S19401_a_read_is_one_item_the_kind_s_glyph_its_lead_its_name_the_title_the_value_with_its_unit()
    {
        var kind = new Probe(MetricHistory.Series).OwnKind;
        var item = MetricRules.Item(kind, new MetricShown(new MetricValue("1,013 hPa", 1013)), "Pressure");
        Assert.Equal(("Pressure", kind.Glyph, ""), (item.Title, item.Lead!.Glyph, item.Subtitle));
        Assert.Equal((ItemEndKind.Reading, "1,013", " hPa", ColourRole.TextPrimary), (item.End!.Kind, item.End.Value, item.End.Unit, item.End.Role));
        Assert.Null(item.End.Arrow);

        // No data: "--" disabled and why the subtitle (the row's second line, the thin row's after the title), at every size.
        var none = MetricRules.Item(kind, new MetricShown(MetricValue.Unread) { Why = "Offline" }, "Pressure");
        Assert.Equal(("--", ColourRole.TextDisabled, "Offline"), (none.End!.Value, none.End.Role, none.Subtitle));
        Assert.Contains("Offline", none.Tooltip, StringComparison.Ordinal);

        // [S-19405] The arrow: its glyph before the value, its room blank with nothing to compare, none without the Arrow.
        Assert.Equal(MetricRules.ArrowGlyph(TrendDirection.Up), MetricRules.Arrow(MetricTrend.Arrow, TrendDirection.Up));
        Assert.Equal(string.Empty, MetricRules.Arrow(MetricTrend.Arrow, null));
        Assert.Null(MetricRules.Arrow(MetricTrend.None, TrendDirection.Up));
    }

    [Fact]
    public void S19844_a_reading_s_detail_is_its_subtitle_and_why_stands_there_without_one()
    {
        var kind = new Probe(MetricHistory.Series).OwnKind;
        var shown = new MetricShown(new MetricValue("2.6 mm", 2.6)) { Detail = "Light rain · 75% chance", Why = "Offline" };

        // With a reading the detail is the subtitle (why says nothing then); in the tooltip too.
        var item = MetricRules.Item(kind, shown, "Rain in 15 min");
        Assert.Equal("Light rain · 75% chance", item.Subtitle);
        Assert.Contains("Light rain", item.Tooltip, StringComparison.Ordinal);

        // Without one why stands there, never the detail.
        var none = MetricRules.Item(kind, shown with { Value = MetricValue.Unread }, "Rain next hour");
        Assert.Equal("Offline", none.Subtitle);

        // No detail: no subtitle, as every metric with a reading.
        Assert.Equal(string.Empty, MetricRules.Item(kind, shown with { Detail = null }, "Rain").Subtitle);
    }

    [Fact]
    public void S19845_the_least_width_holds_the_longest_title_and_on_the_row_the_longest_detail()
    {
        var plain = new Probe(MetricHistory.Series).OwnKind;
        var said = plain with
        {
            Titles = static _ => ["A sentence much longer than any name a metric has"],
            Details = static _ => ["A detail line that is longer still than the long sentence over it"],
        };

        // The title widens every base's line; the detail the row's alone (the thin row's one line carries none).
        Assert.True(MetricRules.LineWidth(said, ItemBase.Row) > MetricRules.LineWidth(plain, ItemBase.Row));
        Assert.True(MetricRules.LineWidth(said, ItemBase.Thin) > MetricRules.LineWidth(plain, ItemBase.Thin));
        Assert.Equal(MetricRules.LineWidth(said with { Details = static _ => [] }, ItemBase.Thin), MetricRules.LineWidth(said, ItemBase.Thin));
        Assert.True(MetricRules.LineWidth(said, ItemBase.Row, reasons: false) > MetricRules.LineWidth(said with { Details = static _ => [] }, ItemBase.Row, reasons: false));

        // So the sizing's least holds them.
        Assert.True(MetricRules.Sizing(said, MetricStyle.Row, MetricTrend.None).Min.Width > MetricRules.Sizing(plain, MetricStyle.Row, MetricTrend.None).Min.Width);
    }

    [Fact]
    public void S19401_a_history_is_the_item_s_graph_a_gap_left_out_a_rate_on_its_peak()
    {
        var kind = new Probe(MetricHistory.Series, MetricGraph.Hub(900, peak: true)).OwnKind;
        var graph = MetricRules.Graph(kind, new MetricShown(new MetricValue("12 ms", 12)) { Series = [1, null, 3], Slots = 60, Added = 5 }, ChartType.Line, 60);
        Assert.Equal(3, graph.Values.Count);
        Assert.True(double.IsNaN(graph.Values[1]));
        Assert.Equal((ItemGraphScale.Peak, 60, 5L, ChartType.Line, ColourRole.Accent), (graph.Scale, graph.Slots, graph.Added, graph.Type, graph.Role));

        var plain = MetricRules.Graph(new Probe(MetricHistory.Series, MetricGraph.Hours()).OwnKind, new MetricShown(MetricValue.Unread), ChartType.Area, 24);
        Assert.Equal((ItemGraphScale.Values, ColourRole.TextDisabled), (plain.Scale, plain.Role));
    }

    [Fact]
    public void S19402_a_gauge_kind_s_read_stands_on_its_range_or_its_family_s_share_with_its_segments()
    {
        var kind = new Probe(MetricHistory.Readings, gauge: MetricGauge.Percent).OwnKind;
        var fill = MetricRules.Gauge(kind, new MetricShown(new MetricValue("84%", 84)), "Humidity");
        Assert.Equal((0.84, "84", "%", "Humidity", kind.Glyph), (fill.Share!.Value, fill.Value, fill.Unit, fill.Title, fill.Glyph));
        Assert.Null(MetricRules.Gauge(kind, new MetricShown(MetricValue.Unread), "Humidity").Share);

        // No reading: "--" and why on the gauge's one name line (it has no subtitle).
        var none = MetricRules.Gauge(kind, new MetricShown(MetricValue.Unread) { Why = "Offline" }, "Humidity");
        Assert.Equal(("--", "Humidity · Offline", ColourRole.TextDisabled), (none.Value, none.Title, none.ValueRole));

        // The family's share and figure where it knows better (the index on its bands, its number alone).
        var index = new Probe(MetricHistory.Series, gauge: MetricGauge.AirIndex).OwnKind;
        var air = MetricRules.Gauge(index, new MetricShown(new MetricValue("42 · Fair", 42)) { Share = 0.4, GaugeValue = "42" }, "Air");
        Assert.Equal((0.4, "42"), (air.Share!.Value, air.Value));
        Assert.Equal(3, air.Segments.Count);

        // The UV's WHO levels and the drive's usage sections are segments; a fraction's range is 0..1.
        Assert.Equal([0, 0.25, 8 / 12.0], MetricGauge.Uv.Segments.Select(s => s.From));
        Assert.Equal(MeterPressures.Sections(PressureScale.Usage), MetricGauge.Drive(used: true).Segments);
        Assert.Equal(MetricGauge.LowEnd, MetricGauge.Drive(used: false).Segments);
        Assert.Equal(0.05, MetricRules.Share(MetricGauge.Fraction, new MetricShown(new MetricValue("5 %", 0.05))));
        Assert.Equal(1, MetricRules.Share(MetricGauge.Fraction, new MetricShown(new MetricValue("120 %", 1.2))));
    }

    [Fact]
    public void S18660_every_metric_gauge_has_a_critical_section_at_its_bad_end()
    {
        // WR-37: a critical section that always shows; WR-43: segments on every gauge.
        foreach (var gauge in new[] { MetricGauge.Percent, MetricGauge.Fraction, MetricGauge.Health, MetricGauge.Uv, MetricGauge.AirIndex, MetricGauge.Drive(true), MetricGauge.Drive(false) })
        {
            Assert.Contains(gauge.Segments, s => s.Role == ColourRole.Critical);
            Assert.Equal((0d, 1d), (gauge.Segments[0].From, gauge.Segments[^1].To));
        }

        // A high bad end its last 5 %; a low one (free space, health) the usage sections mirrored: critical under 10 %, caution under 30 %.
        Assert.Equal(new GaugeSegment(0.95, 1, ColourRole.Critical), MetricGauge.Percent.Segments[^1]);
        Assert.Equal(new GaugeSegment(0, 0.1, ColourRole.Critical), MetricGauge.LowEnd[0], new SegmentClose());
        Assert.Equal(new GaugeSegment(0.1, 0.3, ColourRole.Caution), MetricGauge.LowEnd[1], new SegmentClose());
    }

    private sealed class SegmentClose : IEqualityComparer<GaugeSegment>
    {
        public bool Equals(GaugeSegment x, GaugeSegment y) => Math.Abs(x.From - y.From) < 1e-9 && Math.Abs(x.To - y.To) < 1e-9 && x.Role == y.Role;

        public int GetHashCode(GaugeSegment obj) => 0;
    }

    // ---- [S-14602] the default ------------------------------------------------------------------------

    [Fact]
    public void S14602_without_a_reading_the_value_is_the_default_unavailable_with_nothing_to_trend()
    {
        Assert.Equal(new MetricValue("--", null, false), MetricValue.Unread);
        var shown = new MetricShown(MetricValue.Unread) { Why = "Offline" };
        Assert.Equal(("--", "Offline"), (shown.Value.Text, shown.Why));
        Assert.Null(MetricRules.Direction(new MetricValue("12", 12), MetricValue.Unread));
    }

    [Fact]
    public void S14604_a_sheet_s_fact_is_its_metric_and_one_not_read_or_absent_keeps_the_default_and_the_note()
    {
        var sheet = new DetailSheet(null, null, [new DetailFact("Speed", "3.40 GHz", Key: "speed", Number: 3400)], []);
        var speed = MetricRules.Pick(sheet, "speed");
        Assert.Equal((new MetricValue("3.40 GHz", 3400), "Speed"), (speed.Value, speed.Name));
        Assert.Equal(MetricValue.Unread, MetricRules.Pick(sheet, "cores").Value);

        var absent = sheet with { Absent = true, Note = "No battery" };
        var gone = MetricRules.Pick(absent, "speed");
        Assert.Equal((false, (double?)null, "No battery"), (gone.Value.Available, gone.Value.Number, gone.Why));
    }

    // ---- [S-14603] the trends -------------------------------------------------------------------------

    [Fact]
    public void S14603_a_history_offers_none_and_the_arrow_and_no_history_nothing()
    {
        // [S-19400] The trend line is a style now (Graph behind, Graph below): the trend is the value's arrow alone.
        Assert.Equal([MetricTrend.None, MetricTrend.Arrow], MetricRules.Offered(MetricHistory.Series));
        Assert.Equal([MetricTrend.None, MetricTrend.Arrow], MetricRules.Offered(MetricHistory.Readings));
        Assert.Empty(MetricRules.Offered(MetricHistory.None));

        Assert.Equal(MetricTrend.None, MetricRules.Effective(MetricTrend.Arrow, MetricHistory.None));
        Assert.Equal(MetricTrend.Arrow, MetricRules.Effective(MetricTrend.Arrow, MetricHistory.Readings));
    }

    [Fact]
    public void S14603_a_stored_trend_the_kind_cannot_draw_is_repaired_loudly_and_one_it_can_is_kept()
    {
        var arrow = new Probe(MetricHistory.None) { Trend = MetricTrend.Arrow };
        Assert.Single(arrow.Repair());
        Assert.Equal(MetricTrend.None, arrow.Trend);

        var bogus = new Probe(MetricHistory.Series) { Trend = (MetricTrend)9 };
        Assert.Single(bogus.Repair());
        Assert.Equal(MetricTrend.None, bogus.Trend);

        Assert.Empty(new Probe(MetricHistory.Series) { Trend = MetricTrend.Arrow }.Repair());
    }

    [Fact]
    public void S14603_the_shared_trend_is_held_only_by_a_metric_with_a_history_and_written_as_each_can_draw_it()
    {
        var series = new Probe(MetricHistory.Series) { Trend = MetricTrend.Arrow };
        var readings = new Probe(MetricHistory.Readings);
        var none = new Probe(MetricHistory.None);

        Assert.True(SharedSettings.MetricTrend.Holds(series));
        Assert.False(SharedSettings.MetricTrend.Holds(none));
        Assert.True(SharedSettings.MetricTrend.Copy(series, readings));
        Assert.Equal(MetricTrend.Arrow, readings.Trend);
        Assert.Contains(SharedSettings.MetricTrend, SharedSettings.All);
    }

    [Fact]
    public void S14603_the_arrow_says_what_the_shown_figure_did_flat_under_its_precision()
    {
        Assert.Equal(TrendDirection.Up, MetricRules.Direction(new MetricValue("1,012 hPa", 1012.2), new MetricValue("1,014 hPa", 1013.6)));
        Assert.Equal(TrendDirection.Down, MetricRules.Direction(new MetricValue("12.1 GB", 12.12e9), new MetricValue("11.9 GB", 11.9e9)));

        // The same text is flat, however the numbers under it moved.
        Assert.Equal(TrendDirection.Flat, MetricRules.Direction(new MetricValue("3.40 GHz", 3401), new MetricValue("3.40 GHz", 3399)));
        Assert.Null(MetricRules.Direction(null, new MetricValue("3.40 GHz", 3400)));
        Assert.Null(MetricRules.Direction(new MetricValue("NTFS"), new MetricValue("NTFS")));
    }

    [Fact]
    public void S14603_the_arrow_without_history_compares_the_last_two_readings_the_widget_saw()
    {
        var readings = new MetricReadings();
        readings.Add(1, new MetricValue("10", 10));
        Assert.Null(readings.Previous);

        // The same reading drawn again is never a move.
        readings.Add(1, new MetricValue("10", 10));
        Assert.Null(readings.Previous);

        readings.Add(2, new MetricValue("12", 12));
        Assert.Equal(new MetricValue("10", 10), readings.Previous);
        Assert.Equal(TrendDirection.Up, MetricRules.Direction(readings.Previous, new MetricValue("12", 12)));

        readings.Clear();
        Assert.Null(readings.Previous);
    }

    // ---- [S-14710] [S-14711] the graph as data and its span ----------------------------------------------

    [Fact]
    public void S14710_a_kind_s_graph_says_its_types_its_default_and_its_spans_and_the_config_takes_them()
    {
        var wind = new Probe(MetricHistory.Series, MetricGraph.Hours(ChartType.Line));
        Assert.Equal(ChartLooks.Hours, wind.ChartTypes);
        Assert.Equal(ChartType.Line, wind.DefaultChart);
        Assert.Equal(ChartType.Line, wind.Chart);

        // Its default is stored as nothing; another is stored, and a copy keeps it.
        Assert.Null(wind.ChartStored);
        wind.Chart = ChartType.Area;
        Assert.Equal(ChartType.Area, wind.ChartStored);
        Assert.Equal(ChartType.Area, ((Probe)wind.Clone()).Chart);
        wind.Chart = ChartType.Line;
        Assert.Null(wind.ChartStored);

        // A metric without a series has no graph: no type, no span.
        var none = new Probe(MetricHistory.Readings);
        Assert.Null(none.Graph);
        Assert.Empty(none.ChartTypes);
        Assert.Equal(0, MetricGraphs.EffectiveSpan(none));

        // The rain's minutes: a column a quarter hour, two hours, so the generic graph hosts the nowcast too.
        var minutes = MetricGraph.Minutes();
        Assert.Equal((GraphSeries.Minutes, ChartType.Bars, 120), (minutes.Series, minutes.Default, minutes.Span));
        Assert.Equal(8, minutes.Points(minutes.Span));

        // Every factory's default type is one of its types and its default span one of its spans.
        foreach (var graph in new[] { MetricGraph.Hub(), MetricGraph.Hub(900, peak: true), MetricGraph.Hours(), MetricGraph.Hours(ChartType.Bars, 48, MetricGraph.AirSpans), MetricGraph.Prices(), minutes })
        {
            Assert.Contains(graph.Default, graph.Types);
            Assert.Contains(graph.Span, graph.Spans);
        }
    }

    [Fact]
    public void S14711_the_span_is_the_graph_s_points_its_default_stored_as_none_and_one_not_offered_the_nearest_loudly()
    {
        // The hub's: a point a period (a minute of seconds, an hour of ten-second probes); the hours' an hour each.
        Assert.Equal(60, MetricGraph.Hub().Points(60, 1));
        Assert.Equal(360, MetricGraph.Hub().Points(3600, 10));
        Assert.Equal(48, MetricGraph.Hours().Points(48));
        Assert.Equal(24, MetricGraphs.Points(new Probe(MetricHistory.Series, MetricGraph.Hours())));

        var cpu = new Probe(MetricHistory.Series) { Span = 300 };
        Assert.Equal(300, MetricGraphs.EffectiveSpan(cpu));
        Assert.Empty(cpu.Repair());

        // A span not offered (a hand edit) is the nearest, said; the default stored is none, quietly.
        var odd = new Probe(MetricHistory.Series) { Span = 400 };
        Assert.Single(odd.Repair());
        Assert.Equal(300, odd.Span);
        var plain = new Probe(MetricHistory.Series) { Span = 60 };
        Assert.Empty(plain.Repair());
        Assert.Equal(0, plain.Span);

        // A span on a metric with no graph is none, said.
        var none = new Probe(MetricHistory.Readings) { Span = 60 };
        Assert.Single(none.Repair());
        Assert.Equal(0, none.Span);

        // [S-11750] Several selected set it once, only on a graph of the same series that offers it.
        var hours = new Probe(MetricHistory.Series, MetricGraph.Hours()) { Span = 48 };
        var hub = new Probe(MetricHistory.Series);
        Assert.True(SharedSettings.MetricSpan.Holds(hours));
        Assert.False(SharedSettings.MetricSpan.Holds(new Probe(MetricHistory.Readings)));
        Assert.False(SharedSettings.MetricSpan.Holds(new Probe(MetricHistory.Series, MetricGraph.Minutes())));
        SharedSettings.MetricSpan.Copy(hours, hub);
        Assert.Equal(0, hub.Span);
        var other = new Probe(MetricHistory.Series, MetricGraph.Hours());
        SharedSettings.MetricSpan.Copy(hours, other);
        Assert.Equal(48, MetricGraphs.EffectiveSpan(other));
    }

    // ---- [S-14706] what a click opens ----------------------------------------------------------------------

    [Fact]
    public void S14706_the_families_sources_are_their_own_widgets_targets()
    {
        var any = new Probe(MetricHistory.None);
        Assert.Equal(System.IO.Path.Combine(Environment.SystemDirectory, "Taskmgr.exe"), MetricOpens.TaskManager.Target(any)!.Value);
        Assert.Equal("ms-settings:network-status", MetricOpens.Network.Target(any)!.Value);
        Assert.Equal("ms-settings:batterysaver", MetricOpens.Battery.Target(any)!.Value);

        // A place's page needs the place; a drive's needs a drive config.
        Assert.Null(MetricOpens.Weather.Target(any));
        Assert.Null(MetricOpens.Drive.Target(any));
        Assert.All(new[] { MetricOpens.TaskManager, MetricOpens.Network, MetricOpens.Battery, MetricOpens.Weather, MetricOpens.Drive },
            open => Assert.False(string.IsNullOrWhiteSpace(open.Label.Text())));
    }

    [Fact]
    public void S14603_over_a_service_s_hours_the_arrow_is_this_hour_against_the_last_and_the_line_runs_on_from_the_last()
    {
        var start = new DateTimeOffset(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);
        var hours = Enumerable.Range(0, 30).Select(i => (At: start.AddHours(i), Value: (double?)(1000 + i))).ToList();

        var (direction, series) = MetricRules.Hours(hours, h => h.At, h => h.Value, 0, start.AddHours(5).AddMinutes(20));
        Assert.Equal(TrendDirection.Up, direction);
        Assert.Equal(1004, series[0]);
        Assert.Equal(MetricRules.LinePoints, series.Count);

        // Rounded as shown: 1004.2 against 1003.9 reads 1004 both: flat.
        var close = new List<(DateTimeOffset At, double? Value)> { (start, 1003.9), (start.AddHours(1), 1004.2) };
        Assert.Equal(TrendDirection.Flat, MetricRules.Hours(close, h => h.At, h => h.Value, 0, start.AddHours(1)).Direction);

        // The first hour has none before it; no hours, nothing.
        Assert.Null(MetricRules.Hours(hours, h => h.At, h => h.Value, 0, start.AddMinutes(10)).Direction);
        Assert.Empty(MetricRules.Hours(new List<(DateTimeOffset At, double? Value)>(), h => h.At, h => h.Value, 0, start).Series);
    }
}
