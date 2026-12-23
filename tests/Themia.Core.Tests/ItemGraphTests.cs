using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17601] [S-17602] The item base's graphs: their sizes, their boxes and the chart each draws.</summary>
public sealed class ItemGraphTests
{
    private static readonly WidgetSizing Face = ItemLayout.Face(ItemShape.Device, 100, ItemLayout.ReadingWidth);

    [Fact]
    public void S17602_a_graph_behind_keeps_the_items_sizing_and_one_under_adds_a_plot()
    {
        Assert.Equal(Face, ItemGraphs.Sizing(Face, ItemGraphAt.Behind));

        var under = ItemGraphs.Sizing(Face, ItemGraphAt.Under);
        Assert.Equal(Face.Natural.Width, under.Natural.Width);
        Assert.Equal(120.0, under.Natural.Height);

        // Two items (the network's): the plot under both.
        var two = ItemGraphs.Sizing(ItemLayout.Face(ItemShape.Device, 100, ItemLayout.ReadingWidth, count: 2), ItemGraphAt.Under);
        Assert.Equal(180.0, two.Natural.Height);
    }

    [Fact]
    public void S17601_a_graph_is_its_series_on_the_chart_newest_at_the_right_edge()
    {
        // Nothing yet, or one value: the plot at its baseline (WR-10), its range as stated.
        var empty = ItemGraphs.Model(ItemGraph.Empty, 300);
        Assert.Empty(empty.Series);
        Assert.Equal((0.0, 1.0), (empty.Low, empty.High));
        Assert.Empty(ItemGraphs.Model(new ItemGraph([0.5]), 300).Series);

        // A share on 0..1, the newest at the right edge, a history still filling its 60 slots standing at the right.
        var share = ItemGraphs.Model(new ItemGraph([0.2, 0.4, 0.6], Slots: 60, Added: 3), 300);
        Assert.Equal(ChartType.Area, share.Type);
        Assert.Equal([0.2, 0.4, 0.6], share.Series.Select(s => s.Value));
        Assert.Equal(300 - 1, share.Series[^1].X, 3);
        Assert.True(share.Series[0].X > 250, "three of sixty slots stand at the right end");

        // A gap is left out.
        Assert.Equal(2, ItemGraphs.Model(new ItemGraph([0.2, double.NaN, 0.6]), 300).Series.Count);
    }

    [Fact]
    public void S20741_a_graphs_columns_stand_whole_inside_the_plot_clear_of_its_sides()
    {
        // weatherUv's and weatherPrecipitation's bars: never a column's middle on the plot's edge, half of it cut.
        var hours = Enumerable.Range(0, 24).Select(i => (i % 5) / 5.0).ToArray();
        var bars = ItemGraphs.Model(new ItemGraph(hours, Type: ChartType.Bars), 300);
        var (side, width) = (ItemGraphs.ColumnSide, ChartPlot.ColumnWidth(bars, 300));
        Assert.Equal(side + (width / 2), bars.Series[0].X, 6);
        Assert.Equal(300 - side - (width / 2), bars.Series[^1].X, 6);

        // A history still filling stands at the right end, its columns whole too.
        var filling = ItemGraphs.Model(new ItemGraph([0.2, 0.4, 0.6], Slots: 60, Added: 3, Type: ChartType.Bars), 300);
        Assert.Equal(300 - side - (ChartPlot.ColumnWidth(filling, 300) / 2), filling.Series[^1].X, 6);
        Assert.True(filling.Series[0].X > 250);

        // On the narrowest card less, or no two columns were left.
        var narrow = ItemGraphs.Model(new ItemGraph(hours, Type: ChartType.Bars), 20);
        Assert.True(narrow.Series.Count >= 3 && narrow.Series[0].X >= 3);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(60)]
    public void S20741_few_columns_are_slim_on_every_card(int slots)
    {
        // Owner, 2026-12-22: "the bars are way to wide".
        double[] values = [.. Enumerable.Range(0, slots).Select(i => 1.0 + (i % 3))];
        foreach (var width in new[] { 20.0, 60, 160, 300, 800, 3840 })
        {
            var bars = ItemGraphs.Model(new ItemGraph(values, Scale: ItemGraphScale.Peak, Slots: slots, Type: ChartType.Bars), width);
            Assert.InRange(ChartPlot.ColumnWidth(bars, width), 1, ItemGraphs.ColumnMost);
        }
    }

    [Fact]
    public void S20744_candles_keep_a_body_and_a_plot_too_narrow_for_a_course_draws_the_line()
    {
        double[] closes = [.. Enumerable.Range(0, 78).Select(i => 100 + Math.Sin(i / 4.0))];
        var points = new ItemGraph(closes, Scale: ItemGraphScale.Values, Type: ChartType.Candles, Ohlc: [.. closes.Select(Candle.Point)]);

        // Prices without real periods: four of them a candle at least, so none is a speck.
        var model = ItemGraphs.Model(points, 800);
        Assert.Null(model.Ohlc);
        var candles = ChartPlot.Periods(model, 800).Candles;
        Assert.InRange(candles.Count, ItemGraphs.CandlesLeast, 78 / ChartPlot.PointsPerCandle);
        Assert.All(candles, c => Assert.True(c.Candle.High > c.Candle.Low));

        Assert.Equal(ChartType.Line, ItemGraphs.Model(points, 20).Type);
        Assert.Equal(ChartType.Line, ItemGraphs.Model(points, 60).Type);
        Assert.Equal(ChartType.Candles, ItemGraphs.Model(points, 110).Type);
    }

    [Theory]
    [InlineData(60, 300)]
    [InlineData(60, 1200)]
    [InlineData(60, 110)]
    [InlineData(3600, 300)]
    [InlineData(24, 40)]
    [InlineData(7, 300)]
    public void S20100_a_filling_historys_bars_have_the_width_and_place_of_a_full_ones_and_never_overlap(int slots, double width)
    {
        // Owner, 2026-12-22 (WR-135): "the disk graph for example when it is empty at the beginning the bars are way to wide and overlap."
        var values = Enumerable.Range(0, slots).Select(i => 1.0 + (i % 5)).ToArray();
        ChartModel Bars(int count) => ItemGraphs.Model(
            new ItemGraph([.. values.TakeLast(count)], null, 0, 10, ItemGraphScale.Peak, Slots: slots, Added: slots, Type: ChartType.Bars), width);

        var full = Bars(slots);
        var bar = ChartPlot.ColumnWidth(full, width);
        foreach (var count in new[] { 1, 2, 3, 6, slots / 2, slots - 1 }.Where(c => c > 0))
        {
            var some = Bars(count);
            Assert.NotEmpty(some.Series);
            Assert.Equal(bar, ChartPlot.ColumnWidth(some, width), 6);

            // The newest at the right edge, each older one where a full history has it.
            Assert.Equal(full.Series.TakeLast(some.Series.Count).Select(s => s.X), some.Series.Select(s => s.X));
            Assert.All(some.Series.Zip(some.Series.Skip(1)), p => Assert.True(p.Second.X - p.First.X >= bar - 1e-6, $"{p.First.X} and {p.Second.X}, {bar} wide"));
        }
    }

    [Fact]
    public void S20100_a_gap_widens_no_bar_and_one_sample_is_drawn_as_its_bar()
    {
        var gap = ItemGraphs.Model(new ItemGraph([1, double.NaN, double.NaN, 2], null, 0, 2, Slots: 60, Added: 4, Type: ChartType.Bars), 300);
        Assert.Equal(ChartPlot.BarWidth((300.0 - (2 * ItemGraphs.ColumnSide)) / 60), ChartPlot.ColumnWidth(gap, 300), 6);

        var one = ItemGraphs.Model(new ItemGraph([1], null, 0, 2, Slots: 60, Added: 1, Type: ChartType.Bars), 300);
        Assert.Equal(1, Assert.Single(ChartPlot.Drawn(one, 300)).Value);
    }

    [Fact]
    public void S20101_a_filling_historys_candles_have_a_full_ones_cells_and_stand_at_the_right()
    {
        var values = Enumerable.Range(0, 60).Select(i => (double)(i % 7)).ToArray();
        (double Cell, IReadOnlyList<(double X, Candle Candle)> Candles) Of(int count) => ChartPlot.Periods(
            ItemGraphs.Model(new ItemGraph([.. values.TakeLast(count)], null, 0, 10, Slots: 60, Added: 60, Type: ChartType.Candles), 300), 300);

        var full = Of(60);
        Assert.Equal(15, full.Candles.Count);
        foreach (var count in new[] { 2, 4, 9, 30, 59 })
        {
            var some = Of(count);
            Assert.Equal(full.Cell, some.Cell, 6);
            Assert.Equal((count + 3) / 4, some.Candles.Count);
            Assert.Equal(full.Candles.TakeLast(some.Candles.Count).Select(c => c.X), some.Candles.Select(c => c.X));
            Assert.Equal(full.Candles[^1], some.Candles[^1] with { Candle = count >= 4 ? some.Candles[^1].Candle : full.Candles[^1].Candle });
        }
    }

    [Theory]
    [InlineData(ChartType.Area)]
    [InlineData(ChartType.Line)]
    [InlineData(ChartType.Bars)]
    [InlineData(ChartType.Candles)]
    public void S20103_two_readings_are_stacked_to_their_total_two_lines_at_their_own_values_and_candles_of_the_total(ChartType type)
    {
        // Owner, 2026-12-22 (WR-134): "the disk graph should show the read and write in differnet shades for example so that you
        // can actually see them. same for other graphs that show two values combined."
        double[] total = [10, 40, double.NaN, 20, 30], writes = [4, 0, 5, double.NaN, 90];
        var model = ItemGraphs.Model(new ItemGraph(total, writes, 0, 30, ItemGraphScale.Peak, Slots: 60, Added: 5, Type: type), 300);

        // One scale whatever the type: the total's. The gap is one in both; a second not read is the first alone, one over the total the total.
        Assert.Equal((0.0, 40.0), (model.Low, model.High));
        if (type == ChartType.Candles)
        {
            Assert.False(model.Pair);
            Assert.Empty(model.Second);
            Assert.Equal([10, 40, 20, 30], model.Series.Select(s => s.Value));
            return;
        }

        Assert.True(model.Pair);
        Assert.Equal([6, 40, 20, 0], model.Series.Select(s => s.Value));
        Assert.Equal(type == ChartType.Line ? [4, 0, 0, 30] : [10, 40, 20, 30], model.Second.Select(s => s.Value));
        Assert.Equal(model.Series.Select(s => s.X), model.Second.Select(s => s.X));
    }

    [Fact]
    public void S20103_one_reading_is_no_pair_and_folded_slots_keep_the_totals_peak()
    {
        Assert.False(ItemGraphs.Model(new ItemGraph([1, 2, 3]), 300).Pair);
        Assert.False(ItemGraphs.Model(new ItemGraph([1, 2, 3], [double.NaN, double.NaN, double.NaN]), 300).Pair);

        // The two peak at different moments of a slot: the column is the highest total, not the two peaks' sum.
        var total = Enumerable.Range(0, 600).Select(_ => 100.0).ToArray();
        var second = Enumerable.Range(0, 600).Select(i => i % 2 == 0 ? 90.0 : 10.0).ToArray();
        var folded = ItemGraphs.Model(new ItemGraph(total, second, 0, 1, ItemGraphScale.Peak, Slots: 600, Added: 600, Type: ChartType.Bars), 100);
        Assert.Equal(100, folded.High);
        Assert.All(folded.Second, s => Assert.Equal(100, s.Value));
        Assert.All(folded.Series, s => Assert.Equal(90, s.Value));
    }

    [Fact]
    public void S17601_a_graphs_scale_is_fixed_a_rates_peak_or_a_prices_own_range()
    {
        var rate = ItemGraphs.Model(new ItemGraph([10, 40, 20], null, 0, 30, ItemGraphScale.Peak), 300);
        Assert.Equal((0.0, 40.0), (rate.Low, rate.High));

        // The floor holds a quiet rate low.
        Assert.Equal(100, ItemGraphs.Model(new ItemGraph([1, 2, 3], null, 0, 100, ItemGraphScale.Peak), 300).High);

        var price = ItemGraphs.Model(new ItemGraph([101.5, 99, 104], Scale: ItemGraphScale.Values), 300);
        Assert.Equal((99.0, 104.0), (price.Low, price.High));

        var fixedShare = ItemGraphs.Model(new ItemGraph([0.1, 0.2]), 300);
        Assert.Equal((0.0, 1.0), (fixedShare.Low, fixedShare.High));
    }

    [Fact]
    public void S17601_a_span_longer_than_the_plots_slots_folds_its_rates_by_their_peak()
    {
        // 600 values on a plot of 100 DIPs: two DIPs a slot at least, so neighbours fold; a rate keeps its peak.
        var values = Enumerable.Range(0, 600).Select(i => i == 599 ? 1000.0 : 1.0).ToArray();
        var model = ItemGraphs.Model(new ItemGraph(values, null, 0, 1, ItemGraphScale.Peak, Slots: 600, Added: 600), 100);
        Assert.True(model.Series.Count <= 50, $"{model.Series.Count} slots on 100 DIPs");
        Assert.Equal(1000, model.Series.Max(s => s.Value));
    }

    [Theory]
    [InlineData(ChartType.Area)]
    [InlineData(ChartType.Line)]
    [InlineData(ChartType.Bars)]
    [InlineData(ChartType.Candles)]
    public void S17720_a_graph_is_drawn_in_its_type_on_the_same_series_and_scale(ChartType type)
    {
        // Owner, 2026-12-08: "there should also be different graph types for the graph versions of the base widget. like bar
        // graph, candlestick, filled area and the line one."
        double[] values = [0.2, 0.4, 0.3, 0.9, 0.5, 0.6];
        var area = ItemGraphs.Model(new ItemGraph(values), 200);
        var typed = ItemGraphs.Model(new ItemGraph(values, Type: type), 200);
        Assert.Equal(ChartType.Area, area.Type);
        Assert.Equal(type, typed.Type);
        Assert.Equal(ChartDetail.Simple, typed.Detail);
        Assert.Equal(area.Series.Select(s => s.Value), typed.Series.Select(s => s.Value));
        if (type != ChartType.Bars)
        {
            // Columns stand on their slots edge to edge, each whole (S17601_a_graphs_columns_…); every other type on the same points.
            Assert.Equal(area.Series, typed.Series);
        }

        Assert.Equal((area.Low, area.High), (typed.Low, typed.High));
        Assert.Contains(type, ChartLooks.Graphs);
    }

    [Fact]
    public void S17720_candles_are_a_prices_real_periods_where_it_has_them_and_made_of_the_values_otherwise()
    {
        double[] closes = [10, 12, 11, 13];
        Candle[] periods = [new(9, 11, 8, 10), new(10, 13, 10, 12), new(12, 12, 10, 11), new(11, 14, 11, 13)];

        Assert.Equal(periods, ItemGraphs.Model(new ItemGraph(closes, Scale: ItemGraphScale.Values, Type: ChartType.Candles, Ohlc: periods), 200).Ohlc);
        Assert.Null(ItemGraphs.Model(new ItemGraph(closes, Scale: ItemGraphScale.Values, Type: ChartType.Candles), 200).Ohlc);

        // Another type draws the closes alone: the periods are the candles'.
        Assert.Null(ItemGraphs.Model(new ItemGraph(closes, Scale: ItemGraphScale.Values, Type: ChartType.Line, Ohlc: periods), 200).Ohlc);
    }

    [Fact]
    public void S20692_a_rising_candle_is_the_accent_unless_its_kind_states_another_role_and_a_falling_one_critical()
    {
        var plain = ItemGraphs.Model(new ItemGraph([1, 2, 3], Type: ChartType.Candles), 200);
        Assert.Equal((ColourRole.Accent, ColourRole.Critical), (plain.CandleRole(rises: true), plain.CandleRole(rises: false)));
        Assert.Equal(ColourRole.Accent, ChartModel.Empty.CandleRole(rises: true));

        var price = ItemGraphs.Model(new ItemGraph([1, 2, 3], Type: ChartType.Candles, Rise: ColourRole.Gain), 200);
        Assert.Equal((ColourRole.Gain, ColourRole.Critical), (price.CandleRole(rises: true), price.CandleRole(rises: false)));
    }
}
