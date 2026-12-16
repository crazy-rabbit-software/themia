using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-18640]..[S-18646] The item bases as code of their own: which arrangement repeats which base, each base's size on the
/// default grid whatever parts a kind draws, and a single item's card in each base.
/// </summary>
public sealed class ItemBasesTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    private static readonly ItemShape[] Kinds =
    [
        DeviceItems.Shape([]),
        ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End], [], action: true),
        ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle], []),
        DeviceItems.Shape([ItemPart.Bar, ItemPart.Subtitle]),
    ];

    [Fact]
    public void S18644_a_list_is_one_base_several_times()
    {
        foreach (var itemBase in ItemBases.All)
        {
            Assert.Equal(itemBase, ItemBases.Of(ItemBases.Style(itemBase)));
        }

        // The owner's "remove the column design" (WR-40): the row item, the thin row item and the tile are the item bases; the
        // Row list is a kind's own columns (the forecast's days), no base's arrangement.
        Assert.Equal([ItemBase.Row, ItemBase.Thin, ItemBase.Tile], ItemBases.All);
        Assert.Null(ItemBases.Of(ItemStyle.RowList));
        Assert.DoesNotContain(ItemStyles.All, o => o.Value == (int)ItemStyle.RowList);
        Assert.DoesNotContain(ItemStyles.Lists, o => o.Value == (int)ItemStyle.RowList);

        // [S-18642] The thin row item is the one-line Compact row; the two-line Dense row is a list density and the table the
        // special case: no base. The grid repeats the tile.
        Assert.Equal(ItemBase.Tile, ItemBases.Of(ItemStyle.Grid));
        Assert.Equal(ItemBase.Thin, ItemBases.Of(ItemStyle.ColumnList));
        Assert.Null(ItemBases.Of(ItemStyle.DenseList));
        Assert.Null(ItemBases.Of(ItemStyle.Table));
        Assert.Equal(ItemBase.Row, ItemBases.All[0]);
    }

    [Fact]
    public void S19405_a_reading_s_arrow_is_an_optional_part_of_the_value_its_room_counted_where_the_widest_states_it()
    {
        var worst = new ReadoutText("100", "%");
        Assert.Equal(ItemLayout.ValueWidth(worst) + ItemLayout.ArrowRoom, ItemLayout.ValueWidth(worst with { Lead = true }));
        Assert.Equal(
            TileLayout.LineWidth(ItemLayout.ValueType, worst) + ItemLayout.ArrowRoom,
            TileLayout.LineWidth(ItemLayout.ValueType, worst with { Lead = true }));

        // No arrow by default; an empty one keeps its room blank, so the figure never moves when one arrives.
        Assert.Null(ItemEnd.Reading("42", "%").Arrow);
        Assert.Equal(string.Empty, (ItemEnd.Reading("42", "%") with { Arrow = string.Empty }).Arrow);
    }

    [Fact]
    public void S18641_S18642_S18646_each_base_has_its_size_in_whole_cells()
    {
        // The rows and the tile: one size whatever the parts.
        Assert.All(Kinds, shape => Assert.Equal(60, ItemBases.Size(ItemBase.Row, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal(30, ItemBases.Size(ItemBase.Thin, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal((110.0, 100.0), ItemBases.Size(ItemBase.Tile, shape, Grid)));

        // The base's size is the size its arrangement lays every item at.
        foreach (var itemBase in ItemBases.All.Where(b => b != ItemBase.Row))
        {
            var (w, h) = ItemBases.Size(itemBase, Kinds[0], Grid);
            var (lw, lh) = ItemLayout.Size(ItemBases.Style(itemBase), Kinds[0], ItemCells.Base, Grid);
            Assert.Equal(h, lh);
            Assert.True(lw == 0 || lw == w);
        }
    }

    [Fact]
    public void S18642_the_thin_row_has_no_bar_and_keeps_no_room_for_one()
    {
        // WR-42 (owner, 2026-12-10): "the narrow base item should not have the progress bar."
        Assert.False(ItemLayout.DrawsBar(ItemStyle.ColumnList));
        Assert.All(Enum.GetValues<ItemStyle>().Where(s => s != ItemStyle.ColumnList), s => Assert.True(ItemLayout.DrawsBar(s)));

        // A bar under the row added 8 (40 on the grid) until then: the thin row is 30 with any parts.
        var under = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, BarAt: ItemBarAt.Under);
        Assert.True(under.Under);
        Assert.Equal(FamilyShape.Row1, ItemLayout.CompactNatural(under));
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, under, ItemCells.Base, Grid).Height);
        Assert.Equal(30, ItemBases.Size(ItemBase.Thin, under, Grid).Height);
    }

    [Fact]
    public void S18656_a_thin_row_whose_words_give_way_is_its_thin_row_down_to_its_lead_and_its_end()
    {
        var shape = new ItemShape(Lead: true, Subtitle: false, End: true, Bar: false, Note: false);
        var face = ItemBases.Face(ItemBase.Thin, shape, 80, 40);
        var giving = ItemBases.ThinGivingWay(shape, 80, 40);

        // The natural, the most and the one line of the thin row stand; only its least narrows, to the lead and the end in the inset.
        Assert.Equal((face.Natural, face.Max, face.KeepsHeight), (giving.Natural, giving.Max, giving.KeepsHeight));
        Assert.Equal(new SizeDip(FamilyShape.Icon + FamilySpace.GlyphGap + 40 + (2 * FamilySpace.Inset), face.Min.Height), giving.Min);
        Assert.True(giving.Min.Width < face.Min.Width);

        // No lead: the end alone.
        Assert.Equal(40 + (2 * FamilySpace.Inset), ItemBases.ThinGivingWay(shape with { Lead = false }, 80, 40).Min.Width);
    }

    [Fact]
    public void S18656_with_the_name_gone_the_12_before_the_controls_gives_way_so_a_switch_row_is_88()
    {
        // The controls as Beside gives them, the 12 before them in it: with no name left that 12 goes, the switch the glyph gap after the lead.
        var shape = new ItemShape(Lead: true, Subtitle: false, End: false, Bar: false, Note: false, Controls: 1);
        var beside = BaseStyles.Beside(ControlsPlace.Inline, 1, aSwitch: true);
        Assert.Equal(FamilySpace.S3 + ControlsRules.SwitchWidth, beside);
        Assert.Equal(12 + 16 + 8 + 40 + 12, ItemBases.ThinGivingWay(shape, 80, beside).Min.Width);
        Assert.Equal(88, ItemBases.ThinGivingWay(shape, 80, beside).Min.Width);

        // The gap ItemView draws: the 12 while the name has room, what is left of it as it goes, none once it is gone.
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(200));
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(FamilySpace.S3));
        Assert.Equal(5, BaseStyles.BeforeControls(5));
        Assert.Equal(0, BaseStyles.BeforeControls(0));
        Assert.Equal(0, BaseStyles.BeforeControls(-12));
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(double.NaN));
    }

    [Fact]
    public void S18656_with_a_slider_the_name_gives_way_the_slider_keeps_its_least_and_the_12_before_the_value()
    {
        var level = new ItemShape(Lead: true, Subtitle: false, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value, Slider: true);
        var giving = ItemBases.ThinGivingWay(level, 60, ItemSliders.ThinValue);
        Assert.Equal(12 + 16 + 8 + 80 + 12 + 41 + 12, giving.Min.Width);
        Assert.Equal(ItemBases.Face(ItemBase.Thin, level, 60, ItemSliders.ThinValue).Natural, giving.Natural);
    }

    [Fact]
    public void S18648_the_thin_row_button_has_its_own_smaller_size_with_room_over_and_under()
    {
        // WR-45 (owner, 2026-12-10): "in the thin row the button should have a different size."
        var thin = ItemLayout.ActionButton(ItemStyle.ColumnList);
        var row = ItemLayout.ActionButton(ItemStyle.List);
        Assert.Equal((FamilyShape.Button, FamilyType.Body, FamilyShape.ButtonPadding), (row.Height, row.Type, row.Padding));
        Assert.True(thin.Height < row.Height, $"{thin.Height}");
        Assert.True(thin.Type.FontSize < row.Type.FontSize);
        Assert.Equal(FamilyType.Caption, thin.Type);

        // Its words' line fits inside it, and it stands in the thin row's line (28, 30 on the grid) with room over and under.
        Assert.True(thin.Type.LineHeight < thin.Height);
        var line = ItemLayout.Size(ItemStyle.ColumnList, DeviceItems.Shape([]), ItemCells.Base, Grid).Height;
        Assert.Equal(FamilySpace.S1, (line - thin.Height) / 2);
        Assert.True(FamilyShape.Row1 - thin.Height > 0);

        // Every other arrangement keeps the family's text button.
        Assert.All(Enum.GetValues<ItemStyle>().Where(s => s != ItemStyle.ColumnList), s => Assert.Equal(row, ItemLayout.ActionButton(s)));
    }

    [Fact]
    public void S18646_the_tile_lays_its_parts_from_its_top_left_and_its_bar_along_the_foot()
    {
        var (w, h) = TileLayout.Size(Grid);
        Assert.Equal((110.0, 100.0), (w, h));
        Assert.Equal(100, TileLayout.Natural);
        Assert.Equal(0, w % Grid.Pitch);
        Assert.Equal(0, h % Grid.Pitch);

        var slots = TileLayout.Slots(w, h);

        // The lead at the top left in the inset; the band (the end at its right) as wide as the inset.
        Assert.Equal((12.0, 12.0), (slots.Lead.X, slots.Lead.Y));
        Assert.Equal(w - 24, slots.Band.Width);

        // The title under the band, the subtitle under it, nothing centred: every text from the inset's left.
        Assert.True(slots.Title.Y >= slots.Band.Bottom);
        Assert.Equal(slots.Title.Bottom, slots.Subtitle.Y);
        Assert.All(new[] { slots.Title, slots.Subtitle, slots.Bar }, b => Assert.Equal(12, b.X));

        // The bar along the foot, one inset over it; a taller tile leaves its room over the bar, never moving the texts.
        Assert.Equal(h - 12, slots.Bar.Bottom);
        Assert.True(slots.Bar.Y > slots.Subtitle.Bottom);
        var taller = TileLayout.Slots(w, h + 40);
        Assert.Equal(slots.Subtitle, taller.Subtitle);
        Assert.Equal(h + 40 - 12, taller.Bar.Bottom);

        // Squeezed under its natural, the bar keeps its place under the texts.
        Assert.True(TileLayout.Slots(w, 40).Bar.Y > slots.Subtitle.Bottom);
    }

    [Fact]
    public void S18646_a_tile_name_takes_the_subtitle_line_where_there_is_none_and_the_value_its_room()
    {
        var slots = TileLayout.Slots(110, 100);

        // Without a subtitle the title has two lines: its own, the subtitle's and the gap over the bar hold them, the bar untouched.
        Assert.Equal(1, TileLayout.TitleLines(subtitle: true));
        Assert.Equal(2, TileLayout.TitleLines(subtitle: false));
        Assert.Equal(slots.Title.Y, slots.Texts.Y);
        Assert.True(slots.Texts.Height >= 2 * Themia.Sdk.Kit.FamilyType.Body.LineHeight);
        Assert.True(slots.Texts.Bottom <= slots.Bar.Y);

        // The end's room in the band: right of the lead's slot and its gap, or the whole band without a lead.
        Assert.Equal(110 - 24 - 28 - 8, TileLayout.EndRoom(110, lead: true));
        Assert.Equal(110 - 24, TileLayout.EndRoom(110, lead: false));
        Assert.Equal(0, TileLayout.EndRoom(10, lead: true));
    }

    [Fact]
    public void S19847_a_tile_s_lead_gives_way_where_lead_mark_and_end_do_not_fit_and_the_mark_keeps_the_corner()
    {
        // The rain's stale tile: the problem glyph stood on the cloud (the mark before an end as wide as the band beside the lead).
        const double mark = 20;
        var beside = TileLayout.EndRoom(TileLayout.Width, lead: true);

        // All three fit: the lead stays, the mark in the corner.
        Assert.Equal(new TileMarkPlace(Lead: true, Corner: true), TileLayout.MarkPlace(TileLayout.Width, beside - mark, mark, lead: true));

        // The end is too wide beside the lead and the mark: the lead gives way, the mark keeps the corner, never over a part.
        Assert.Equal(new TileMarkPlace(Lead: false, Corner: true), TileLayout.MarkPlace(TileLayout.Width, beside - mark + 1, mark, lead: true));
        Assert.Equal(new TileMarkPlace(Lead: false, Corner: true), TileLayout.MarkPlace(TileLayout.Width, beside, mark, lead: true));

        // No mark: the band as laid, the lead kept.
        Assert.Equal(new TileMarkPlace(Lead: true, Corner: false), TileLayout.MarkPlace(TileLayout.Width, beside, 0, lead: true));

        // No lead: the corner where the end fits, else the mark before the end (there is no lead to stand on).
        var whole = TileLayout.EndRoom(TileLayout.Width, lead: false);
        Assert.Equal(new TileMarkPlace(Lead: false, Corner: true), TileLayout.MarkPlace(TileLayout.Width, whole - mark, mark, lead: false));
        Assert.Equal(new TileMarkPlace(Lead: false, Corner: false), TileLayout.MarkPlace(TileLayout.Width, whole, mark, lead: false));
    }

    [Fact]
    public void S18649_a_kind_draws_every_tile_value_at_the_one_step_its_widest_value_fits()
    {
        // WR-51 (owner, 2026-12-10): "One size per kind". "3.4 MB/s" had drawn smaller than its neighbours, per tile, per update.
        var room = TileLayout.EndRoom(TileLayout.Width, lead: true);
        var steps = TileLayout.ValueSteps;
        Assert.Equal(ItemLayout.ValueType, steps[0]);
        Assert.True(steps.Zip(steps.Skip(1)).All(p => p.First.FontSize > p.Second.FontSize));

        // A percentage's widest ("100 %") fits at the value's own size; no reading keeps it too.
        Assert.Equal(steps[0], TileLayout.ValueStep(TileValues.Percent(Locale.En), lead: true));
        Assert.Equal(steps[0], TileLayout.ValueStep(null, lead: true));

        foreach (var widest in new[] { TileValues.Percent(Locale.En), TileValues.Size(Locale.En), TileValues.Rate(Locale.En), TileValues.Temperature(Locale.En), TileValues.Price(Locale.En) })
        {
            var step = TileLayout.ValueStep(widest, lead: true);
            var at = steps.ToList().IndexOf(step);
            if (TileLayout.Fits(widest, lead: true))
            {
                // The largest step it fits at: it fits there, and not at the step over it.
                Assert.True(TileLayout.LineWidth(step, widest) <= room, $"{widest}");
                Assert.True(at == 0 || TileLayout.LineWidth(steps[at - 1], widest) > room, $"{widest}");
            }
            else
            {
                // Wider than the smallest step allows: drawn at it and cut with its ellipsis.
                Assert.Equal(steps[^1], step);
            }
        }

        // A price over its currency does not fit a tile at the smallest step: a value that wide is cut.
        Assert.False(TileLayout.Fits(TileValues.Price(Locale.En), lead: true));
    }

    /// <summary>No value <paramref name="format"/> gives over <paramref name="values"/> is wider on a tile than <paramref name="widest"/>.</summary>
    private static void NeverWider(Func<Locale, ReadoutText> widest, Func<Locale, double, string> format, IEnumerable<double> values)
    {
        var step = TileLayout.ValueSteps[0];
        var all = values.ToList();
        foreach (var locale in LanguageResolver.All)
        {
            var most = TileLayout.LineWidth(step, widest(locale));
            foreach (var value in all)
            {
                var shown = ReadoutRules.Split(format(locale, value));
                Assert.True(TileLayout.LineWidth(step, shown) <= most, $"{locale}: {shown} wider than {widest(locale)}");
            }
        }
    }

    private static IEnumerable<double> Bytes => Enumerable.Range(0, 360).Select(i => Math.Pow(1.1, i)).Concat(Enumerable.Range(0, 5).Select(u => 1023 * Math.Pow(1024, u)));

    [Fact]
    public void S18649_percent_the_widest_is_100()
        => NeverWider(TileValues.Percent, Formatting.Percent, Enumerable.Range(0, 1001).Select(i => i / 1000.0));

    [Fact]
    public void S18649_size_the_widest_is_four_figures_in_the_widest_unit()
        => NeverWider(TileValues.Size, Formatting.Bytes, Bytes);

    [Fact]
    public void S18649_rate_the_widest_is_four_figures_per_second()
        => NeverWider(TileValues.Rate, Formatting.Rate, Bytes);

    [Fact]
    public void S18649_temperature_the_widest_is_the_coldest_in_either_unit()
    {
        NeverWider(TileValues.Temperature, (_, t) => Join(WeatherReport.TemperatureParts(t, Themia.Core.Model.TemperatureUnit.Fahrenheit)), Enumerable.Range(-129, 264).Select(i => (double)i));
        NeverWider(TileValues.Temperature, (_, t) => Join(WeatherReport.TemperatureParts(t, Themia.Core.Model.TemperatureUnit.Celsius)), Enumerable.Range(-89, 147).Select(i => (double)i));

        static string Join((string Number, string Unit) parts) => parts.Number + parts.Unit;
    }

    [Fact]
    public void S18649_S18681_price_the_widest_is_five_figures_without_its_currency()
    {
        NeverWider(TileValues.Price, (l, p) => MarketQuote.Price(l, p, 2), Enumerable.Range(0, 1000).Select(i => (i * 100.0) + 0.99));

        // WR-56 (owner, 2026-12-10): "Price without currency": the widest states no unit, so the tile draws none.
        Assert.Equal(string.Empty, TileValues.Price(Locale.En).Unit);
    }

    [Fact]
    public void S18680_a_rows_value_block_is_five_insets_wide_its_bar_and_value_ending_on_the_items_inset()
    {
        // WR-55 (owner, 2026-12-10): "could we increase the width of the text area and the progress bar?"; "B: 60 wide".
        Assert.Equal(60, ItemLayout.BlockWide(ItemDensity.Regular));
        Assert.Equal(48, ItemLayout.BlockWide(ItemDensity.Compact));
        Assert.Equal(36, ItemLayout.BlockWide(ItemDensity.Dense));

        // "it should not move the progress bar though": the bar's place is the item's width alone, never the value's.
        var place = ItemLayout.EndPlace(300, bar: true);
        Assert.Equal((300 - 12 - 60, 60.0), (place.BarLeft!.Value, place.BarWidth));
        Assert.Equal(place.ValueRight, place.BarLeft.Value + place.BarWidth);
        Assert.Equal(place.ValueRight, ItemLayout.EndPlace(300, bar: false).ValueRight);

        // The block's height stays the square's 36: a row is 60 tall as before.
        Assert.Equal(36, ItemLayout.BlockSide(ItemDensity.Regular));
    }

    [Fact]
    public void S18645_a_single_item_card_is_its_base_size()
    {
        var shape = DeviceItems.Shape([]);
        var row = ItemBases.Face(ItemBase.Row, shape, 100, 40);
        Assert.Equal(ItemLayout.Face(shape, 100, 40), row);

        var thin = ItemBases.Face(ItemBase.Thin, shape, 100, 40);
        Assert.Equal((30.0, 30.0, 30.0), (thin.Min.Height, thin.Natural.Height, thin.Max.Height));
        Assert.Equal(row.Natural.Width, thin.Natural.Width);
        Assert.True(thin.KeepsHeight);

        var tile = ItemBases.Face(ItemBase.Tile, shape, 100, 40);
        Assert.Equal((110.0, 100.0), (tile.Natural.Width, tile.Natural.Height));

        // [S-19408] Its least its parts at 0.75 (its Caption 9 DIP) and the inset: 89 × 81.
        Assert.Equal((89.0, 81.0), (tile.Min.Width, tile.Min.Height));

        // Two items (a price and its holding) stand side by side in the tile.
        Assert.Equal(220, ItemBases.Face(ItemBase.Tile, shape, 100, 40, count: 2).Natural.Width);
    }

    [Fact]
    public void S18685_a_single_tile_changes_its_size_scaled_as_one()
    {
        // WR-60: no longer a fixed card; it scales as one, its height held to its shape at its width (S-17100).
        var shape = DeviceItems.Shape([]);
        var tile = SizeStretch.Relax(ItemBases.Face(ItemBase.Tile, shape, 100, 40));
        Assert.False(tile.KeepsWidth);
        Assert.False(tile.KeepsHeight);
        Assert.Equal(StretchRoom.Face, tile.Room);
        Assert.Empty(tile.Problems());
        Assert.True(tile.Max.Width > 110);
        Assert.Equal(100, tile.MostHeight(110), 6);
        Assert.True(tile.Shape is { Keeps: true }, "WR-90: it keeps its shape on both axes");

        // Twice as wide inside the inset, twice as tall inside it: the inset kept on every side.
        var inset = FamilySpace.Inset;
        var wide = 110 + (110 - (2 * inset));
        Assert.Equal(100 + (100 - (2 * inset)), tile.MostHeight(wide), 6);
        Assert.Equal(2, TileLayout.Scale(wide, 100 + (100 - (2 * inset))), 6);

        // Two tiles alone share the card's width alike, each the whole height.
        var two = TileLayout.Alone(2, 440, 180);
        Assert.Equal([(0.0, 220.0), (220.0, 220.0)], two.Select(b => (b.X, b.Width)));
        Assert.All(two, b => Assert.Equal(180, b.Height));
    }

    [Fact]
    public void S18685_the_tile_scales_its_parts_inside_the_kept_inset()
    {
        var inset = FamilySpace.Inset;

        // The tile's own box draws at its size; [S-19408] a smaller one smaller, never under its least (WR-90, WR-14).
        Assert.Equal(1, TileLayout.Scale(TileLayout.Width, TileLayout.Natural));
        Assert.Equal(TileLayout.Least, TileLayout.Scale(60, 60));
        Assert.Equal((100 - (2 * inset)) / (TileLayout.Width - (2 * inset)), TileLayout.Scale(100, 95), 6);
        Assert.Equal(1, TileLayout.Scale(double.NaN, 100));

        // The smaller axis decides: a wide short card scales by its height, [S-19408] the face centred across, never spread.
        var scale = TileLayout.Scale(400, 176);
        Assert.Equal((176 - (2 * inset)) / (TileLayout.Natural - (2 * inset)), scale, 6);
        var (x, y) = TileLayout.Centred(400, 176, scale);
        Assert.Equal(0, y, 6);
        Assert.Equal((400 - (((TileLayout.Width - (2 * inset)) * scale) + (2 * inset))) / 2, x, 6);
        Assert.Equal((0.0, 0.0), TileLayout.Centred(TileLayout.Width, TileLayout.Natural, 1));
    }
}
