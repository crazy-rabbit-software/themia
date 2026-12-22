using Themia.Sdk.Bases.Head;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.WeatherForecast.Tests;

/// <summary>[S-16974] The forecast on the item base: a day as an item in each style, its sizes and its config.</summary>
public sealed class ForecastItemsTests
{
    private static readonly DateOnly Today = new(2026, 11, 12);

    private static readonly ForecastDay Rainy = new(Today, 61, 6, 13, 2.6) { PrecipitationChance = 75 };

    private static Item Of(ForecastStyle style, bool precipitation = true)
        => ForecastItems.Item(Rainy, style, Today, 3, 14, precipitation, Locale.En);

    [Fact]
    public void S16974_S725_a_tables_day_is_its_sky_its_day_its_range_and_low_high()
    {
        var item = Of(ForecastStyle.Table);
        Assert.Equal(("2026-11-12", "Today", true), (item.Id, item.Title, item.Strong));
        Assert.Equal(WeatherGlyph.Of(WeatherReport.Look(61)), item.Lead!.Glyph);
        Assert.Equal($"{WeatherReport.Degrees(6)} {WeatherReport.Degrees(13)}", item.End!.Value);

        // [S-16591] The bar on the scale of every day laid: 6..13 of 3..14.
        Assert.Equal((3.0 / 11, 10.0 / 11), (item.Bar!.From, item.Bar.To), new ToleranceComparer());

        // [S-11147] The sky in words with its chance and its amount, the precipitation on; the sky alone off.
        Assert.StartsWith(WeatherReport.Describe(Locale.En, 61) + " · 75", item.Subtitle, StringComparison.Ordinal);
        Assert.Equal(WeatherReport.Describe(Locale.En, 61), Of(ForecastStyle.Table, precipitation: false).Subtitle);
    }

    [Fact]
    public void S16974_S726_a_row_lists_day_is_the_high_over_its_bar_the_low_under_it_and_the_rain_at_its_foot()
    {
        var item = Of(ForecastStyle.RowList);
        Assert.Equal((WeatherReport.Degrees(13), WeatherReport.Degrees(6)), (item.End!.Value, item.Subtitle));
        Assert.Equal(WeatherReport.PrecipitationAmount(Locale.En, 2.6), item.Note);

        // A dry day keeps the rain's line, blank, so the columns line up.
        Assert.Equal(" ", ForecastItems.Item(Rainy with { Precipitation = 0 }, ForecastStyle.RowList, Today, 3, 14, true, Locale.En).Note);
        Assert.DoesNotContain(ItemPart.Subtitle, ForecastItems.Hidden(ForecastStyle.RowList, [ItemPart.Subtitle]));
    }

    [Fact]
    public void S16974_S6171_a_grid_cell_is_the_day_the_sky_and_the_high_beside_the_low()
    {
        var item = Of(ForecastStyle.Grid);
        Assert.Equal((WeatherReport.Degrees(13), WeatherReport.Degrees(6)), (item.End!.Value, item.End.Second));
        Assert.Contains(ItemPart.Bar, ForecastItems.Hidden(ForecastStyle.Grid, []));
        Assert.Equal((80.0, 100.0), ItemLayout.Size(ItemStyle.Grid, ForecastItems.Shape(ForecastStyle.Grid, [], true), ForecastItems.Cells, ItemGrid.Default()));
    }

    [Fact]
    public void S16440_S16441_S18782_no_figures_keep_the_empty_track_one_default_reading_and_every_day_keeps_its_sky()
    {
        var unread = ForecastItems.Item(new ForecastDay(Today, null, null, null, null), ForecastStyle.Table, Today, 0, 1, true, Locale.En);
        Assert.Equal((0.0, 0.0), (unread.Bar!.From, unread.Bar.To));

        // WR-10: the default reading whole, "--", never "-- --" (cut to "--…" in its column); a day with one figure keeps both places.
        Assert.Equal("--", unread.End!.Value);
        Assert.Equal($"-- {WeatherReport.Degrees(13)}", ForecastItems.LowHigh(new ForecastDay(Today, null, null, 13, null)));

        // WR-54: a day's lead is its sky whatever the forecast's state; a stale forecast's glyph is the kit's status, never a lead.
        Assert.Equal(WeatherGlyph.Of(WeatherReport.Look(Rainy.Code)), Of(ForecastStyle.Table).Lead!.Glyph);
    }

    [Fact]
    public void S16974_S11146_each_style_keeps_its_sizes()
    {
        var table = WeatherForecastLayout.Sizing(new WeatherForecastConfig());
        Assert.Equal((320.0, 5 * 30.0), (table.Natural.Width, table.Natural.Height));

        // [S-726] Columns of 60, one height: the day, the sky, the high, the standing bar, the low, the rain (184, 190 in whole cells).
        var row = WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.RowList });
        Assert.Equal((5 * 60.0, 190.0), (row.Natural.Width, row.Natural.Height));
        Assert.Equal(row.Min.Height, row.Max.Height);
        Assert.Equal(170, WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.RowList, HiddenDetails = [ForecastDetail.Precipitation] }).Natural.Height);

        // [S-6171] A new grid three cells across, two lines down.
        var grid = WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.Grid });
        Assert.Equal((240.0, 200.0), (grid.Natural.Width, grid.Natural.Height));
    }

    [Fact]
    public void S20416_every_style_has_the_heads_band_over_its_days()
    {
        var kind = new WeatherForecastModule().Descriptor;
        foreach (var style in Enum.GetValues<ForecastStyle>())
        {
            var config = new WeatherForecastConfig { Style = style };
            var days = WeatherForecastLayout.Sizing(config);
            var headed = HeadLayout.Over(days, config.Head);
            Assert.Equal((headed.Min.Height, headed.Natural), (kind.Sizing(config).Min.Height, kind.Sizing(config).Natural));
            Assert.Equal(days.Natural.Height + HeadLayout.NaturalBand, headed.Natural.Height);
            config.Head.Place = HeadPlace.Hidden;
            Assert.Equal((days.Min.Height, days.Natural), (kind.Sizing(config).Min.Height, kind.Sizing(config).Natural));
        }
    }

    [Fact]
    public void S20416_the_rolled_up_head_shows_the_skies_from_today_on()
    {
        ForecastDay[] days = [.. Enumerable.Range(-1, 9).Select(i => Rainy with { Day = Today.AddDays(i) })];
        Assert.Equal(Enumerable.Range(0, 5).Select(Today.AddDays), ForecastItems.Overview(days, Today).Select(d => d.Day));
        Assert.Empty(ForecastItems.Overview(null, Today));
        Assert.Empty(ForecastItems.Overview([new ForecastDay(Today, null, null, null, null)], Today));
    }

    [Fact]
    public void S18780_S20020_the_lists_days_are_the_rows_of_its_density_at_their_own_heights()
    {
        // WR-19: a Regular row 60, a Dense one 40 and a Compact one 30, as every list's of their density; before, the range bar under
        // the row made them 80 and 40.
        var list = WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.List });
        Assert.Equal((300.0, 5 * ItemLayout.RowNatural(ItemDensity.Regular)), (list.Natural.Width, list.Natural.Height));
        Assert.Equal(60.0, ItemLayout.RowNatural(ItemDensity.Regular));
        var thin = WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.List, Density = ItemDensity.Compact });
        Assert.Equal(5 * 30.0, thin.Natural.Height);
        var dense = WeatherForecastLayout.Sizing(new WeatherForecastConfig { Style = ForecastStyle.List, Density = ItemDensity.Dense });
        Assert.Equal(5 * 40.0, dense.Natural.Height);

        // The range bar is the row base's bar part, under the figures at the day's end, every end one width (WR-21).
        var shape = ForecastItems.Shape(ForecastStyle.List, [], precipitation: true);
        Assert.Equal((true, false, true), (shape.AtValue, shape.Under, shape.Even));

        // The table, the row list and the grid keep their own.
        Assert.False(ForecastItems.Shape(ForecastStyle.Table, [], true).Even);
        Assert.True(ForecastItems.Shape(ForecastStyle.RowList, [], true).Under);
    }

    [Fact]
    public void S20020_a_style_is_a_kind_of_list_with_the_days_own_cells_and_the_curve_is_none()
    {
        (ForecastStyle Style, ItemStyle? Kind)[] kinds =
        [
            (ForecastStyle.Table, ItemStyle.Table), (ForecastStyle.RowList, ItemStyle.RowList), (ForecastStyle.Curve, null),
            (ForecastStyle.Grid, ItemStyle.Grid), (ForecastStyle.List, ItemStyle.List),
        ];
        Assert.Equal(Enum.GetValues<ForecastStyle>(), kinds.Select(k => k.Style));
        foreach (var (style, kind) in kinds)
        {
            // Only a List reads the density.
            var config = new WeatherForecastConfig { Style = style, Density = ItemDensity.Compact };
            Assert.Equal(kind, ((IListLayout)config).ListKind);
            Assert.Equal(kind == ItemStyle.List ? ItemStyle.ColumnList : kind, config.Arrangement);
            Assert.Equal(kind == ItemStyle.List, ((IListDensity)config).OffersDensity);
            Assert.Same(ForecastItems.Cells, config.Cells());
        }

        var wild = new WeatherForecastConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal(ItemDensity.Regular, wild.Density);
        Assert.Equal(ItemDensity.Dense, ((WeatherForecastConfig)new WeatherForecastConfig { Density = ItemDensity.Dense }.Clone()).Density);
    }

    [Fact]
    public void S16974_a_new_forecast_is_the_table_without_its_conditions_and_a_copy_keeps_its_parts()
    {
        var config = new WeatherForecastConfig();
        Assert.Equal((ForecastStyle.Table, false), (config.Style, config.ColumnTitles));
        Assert.Equal([ItemPart.Subtitle], config.HiddenParts);

        var copy = (WeatherForecastConfig)new WeatherForecastConfig { Style = ForecastStyle.Curve, HiddenParts = [], PartOrder = [ItemPart.End] }.Clone();
        Assert.Equal((ForecastStyle.Curve, 0, ItemPart.End), (copy.Style, copy.HiddenParts.Count, copy.PartOrder.Single()));
    }

    private sealed class ToleranceComparer : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) x, (double, double) y) => Math.Abs(x.Item1 - y.Item1) < 1e-9 && Math.Abs(x.Item2 - y.Item2) < 1e-9;

        public int GetHashCode((double, double) obj) => 0;
    }
}
