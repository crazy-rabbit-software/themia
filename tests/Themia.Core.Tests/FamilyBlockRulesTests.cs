using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-6702], [S-6710]..[S-6717] The seven blocks' rules: which step, which parts, how many lines, what folds.</summary>
public sealed class FamilyBlockRulesTests
{
    [Theory]
    [InlineData(96, 96, 28)]
    [InlineData(296, 216, 68)]
    [InlineData(536, 396, 136)]
    [InlineData(776, 536, 192)]
    public void S6702_a_one_readout_box_holds_the_largest_hero_step_that_fits_it(double width, double height, double expected)
    {
        var step = ReadoutRules.Step(width, height, new ReadoutText("10:42", " AM", LineUnder: true, OneReadout: true));

        Assert.Equal(expected, step.FontSize);
    }

    [Fact]
    public void S6702_a_readout_takes_the_largest_step_that_fits_and_never_less_than_28()
    {
        // A long reading in a narrow box: no Hero step for a data reading, 40 fits.
        var step = ReadoutRules.Step(200, 372, new ReadoutText("188.8", " KB/s"));
        Assert.Equal(40, step.FontSize);

        // An unmeasured box is the floor, never a NaN.
        Assert.Equal(28, ReadoutRules.Step(double.NaN, 0, new ReadoutText("1")).FontSize);
        Assert.Equal(28, ReadoutRules.Step(10, 10, new ReadoutText("123456")).FontSize);
    }

    [Fact]
    public void S6702_a_lead_glyph_and_the_unit_are_part_of_the_width()
    {
        var step = FamilyType.Big40;
        var plain = ReadoutRules.Width(step, new ReadoutText("14"));
        var withUnit = ReadoutRules.Width(step, new ReadoutText("14", "°C"));
        var withLead = ReadoutRules.Width(step, new ReadoutText("14", "°C", Lead: true));

        Assert.Equal(HeroFit.Ems("14") * 40, plain, 3);
        Assert.Equal(plain + (HeroFit.Ems("°C") * 20), withUnit, 3);
        Assert.Equal(withUnit + 40 + 8, withLead, 3);
        Assert.Equal(52 + 20, ReadoutRules.Height(step, new ReadoutText("14", LineUnder: true)));
    }

    [Fact]
    public void S16232_a_pair_of_buttons_gives_way_together()
    {
        LinePart[] parts = [new(LinePartKind.Button, 24, Paired: true), new(LinePartKind.Button, 24, Paired: true)];

        // Room for both: both; room for one only: neither, never a lone back arrow.
        Assert.Equal([true, true], LineRules.Shown(LineRules.Needs(80, parts, [true, true]), 80, parts));
        Assert.Equal([false, false], LineRules.Shown(LineRules.Needs(80, parts, [true, false]), 80, parts));

        // Unpaired buttons still give way one at a time.
        LinePart[] single = [new(LinePartKind.Button, 24), new(LinePartKind.Button, 24)];
        Assert.Equal([true, false], LineRules.Shown(LineRules.Needs(80, single, [true, false]), 80, single));
    }

    [Fact]
    public void S6710_the_label_gives_way_first_then_buttons_from_the_last_then_the_count()
    {
        LinePart[] parts =
        [
            new(LinePartKind.Problem, 16), new(LinePartKind.Label, 50), new(LinePartKind.Button, 24),
            new(LinePartKind.Button, 24), new(LinePartKind.Count, 20),
        ];

        // Everything fits a wide header.
        Assert.Equal([true, true, true, true, true], LineRules.Shown(400, 80, parts));

        // Narrower: the label goes, then the second button, then the first, then the count.
        var needs = LineRules.Needs(80, parts, [true, false, true, true, true]);
        Assert.Equal([true, false, true, true, true], LineRules.Shown(needs, 80, parts));
        Assert.Equal([true, false, true, false, true], LineRules.Shown(needs - 1, 80, parts));
        Assert.Equal([true, false, false, false, true], LineRules.Shown(LineRules.Needs(80, parts, [true, false, false, false, true]), 80, parts));
        Assert.Equal([true, false, false, false, false], LineRules.Shown(60, 80, parts));

        // An unmeasured header shows all.
        Assert.All(LineRules.Shown(0, 80, parts), Assert.True);
    }

    [Fact]
    public void S6710_two_buttons_stand_side_by_side_and_the_last_ones_glyph_sits_on_the_inset()
    {
        LinePart[] two = [new(LinePartKind.Button, 24), new(LinePartKind.Button, 24)];

        // The label, 8 before the trail, two buttons with no gap, less the last one's overhang.
        Assert.Equal(100 + 8 + 24 + 24 - 4, LineRules.Needs(100, two, [true, true]));
        Assert.Equal(0, LineRules.Gap(LinePartKind.Button, LinePartKind.Button));
        Assert.Equal(4, LineRules.Gap(LinePartKind.Count, LinePartKind.Button));
        Assert.Throws<ArgumentException>(() => LineRules.Shown(300, 50, [.. two, new(LinePartKind.Button, 24)]));
    }

    [Fact]
    public void S6710_a_part_with_nothing_to_say_takes_no_room_and_folds_nothing_away()
    {
        // Regression: the kit's line folded its Clear all button on a 200 tile because its hidden
        // problem glyph and ring still counted a gap each (Notifications at S).
        LinePart[] parts = [new(LinePartKind.Problem, 0), new(LinePartKind.Busy, 0), new(LinePartKind.Button, 24), new(LinePartKind.Count, 19)];
        bool[] wanted = [false, false, true, true];

        // 81.5 label + 8 + 24 + 4 + 19 = 136.5 fits 140; with the hidden two it would need 144.5.
        Assert.Equal([false, false, true, true], LineRules.Shown(140, 81.5, parts, wanted));
        Assert.Equal([false, false, false, true], LineRules.Shown(130, 81.5, parts, wanted));
    }

    [Fact]
    public void S6711_what_is_read_is_primary()
    {
        var fact = RowRules.Roles(RowKind.Fact);
        var item = RowRules.Roles(RowKind.List);

        Assert.Equal((ColourRole.TextSecondary, ColourRole.TextPrimary), (fact.Name, fact.Value));
        Assert.Equal((ColourRole.TextPrimary, ColourRole.TextSecondary), (item.Name, item.Value));
        Assert.Equal((ColourRole.TextSecondary, ColourRole.TextTertiary), (item.Second, item.Third));
        Assert.All(new[] { RowRules.Roles(RowKind.Fact, available: false) }, r => Assert.Equal(ColourRole.TextDisabled, r.Value));
        Assert.Equal(24, RowRules.NameStart(16));
        Assert.Equal(40, RowRules.NameStart(32));
        Assert.Equal(0, RowRules.NameStart(0));
    }

    [Fact]
    public void S2270_a_read_row_of_a_list_that_tells_unread_by_its_names_has_a_secondary_name()
    {
        var read = RowRules.Roles(RowKind.List, quiet: true);
        var unread = RowRules.Roles(RowKind.List);

        Assert.Equal(ColourRole.TextSecondary, read.Name);
        Assert.Equal(ColourRole.TextPrimary, unread.Name);
        Assert.Equal((unread.Value, unread.Second, unread.Third), (read.Value, read.Second, read.Third));
        Assert.Equal(ColourRole.TextDisabled, RowRules.Roles(RowKind.List, available: false, quiet: true).Name);
    }

    [Fact]
    public void S6712_only_whole_rows_fit()
    {
        Assert.Equal(6, RowRules.Fit(180, 1));
        Assert.Equal(7, RowRules.Fit(196, 1));
        Assert.Equal(4, RowRules.Fit(180, 2));
        Assert.Equal(3, RowRules.Fit(180, 3));
        Assert.Equal(0, RowRules.Fit(double.NaN, 1));
    }

    [Theory]
    [InlineData(120)]
    [InlineData(320)]
    [InlineData(560)]
    [InlineData(800)]
    public void S2220_S14816_S16438_a_grids_cells_start_on_the_card_edge_and_leave_less_than_a_cell_at_its_right(double card)
    {
        // [S-14816] The cells' boxes stand from the card's left edge, touching; [S-16438] a wrapped list, so whole columns
        // only: the last ends on the card's right edge or less than a cell short of it (owner, 2026-11-23: "Fixed size, gap
        // at right").
        var grid = RowRules.Cells(card, 400, FamilyShape.IconLarge, named: true, ItemGrid.Default());
        Assert.Equal(0, grid.Left(0));
        Assert.True(grid.Left(grid.Columns) <= card + 0.01, $"{card}: {grid.Left(grid.Columns)}");
        Assert.True(card - grid.Left(grid.Columns) < grid.Width, $"{card}: {grid.Left(grid.Columns)}");
    }

    [Fact]
    public void S6713_a_cell_is_its_icon_over_a_caption()
    {
        Assert.Equal(32 + 4 + 16, RowRules.CellHeight(32, named: true));
        Assert.Equal(48, RowRules.CellHeight(48, named: false));
    }

    [Fact]
    public void S6714_a_status_is_its_glyph_its_sentence_and_its_action()
    {
        Assert.Equal(288 - 24 - 82, StatusRules.Room(288, 70));

        Assert.Equal(new StatusLook(ColourRole.TextTertiary, MainAction: true), StatusRules.Look(StatusKind.Setup));
        Assert.Equal(new StatusLook(ColourRole.Caution, MainAction: false), StatusRules.Look(StatusKind.Problem));
        Assert.Equal(new StatusLook(ColourRole.TextTertiary, MainAction: false), StatusRules.Look(StatusKind.Empty));
    }

    [Fact]
    public void S6715_on_is_the_whole_tile_in_the_accent_and_missing_is_disabled()
    {
        Assert.Equal(new TileRoles(ColourRole.Accent, null, ColourRole.TextOnAccent, ColourRole.TextOnAccent, ColourRole.TextOnAccentSecondary), TileRules.Roles(TileLook.Tile, TileState.On));
        Assert.Equal(new TileRoles(null, null, ColourRole.TextPrimary, ColourRole.TextPrimary, ColourRole.TextSecondary), TileRules.Roles(TileLook.Tile, TileState.Off));
        Assert.Equal(ColourRole.Accent, TileRules.Roles(TileLook.Round, TileState.On).Circle);
        Assert.Null(TileRules.Roles(TileLook.Round, TileState.On).Fill);
        Assert.Null(TileRules.Roles(TileLook.Round, TileState.Off).Circle);
        var missing = TileRules.Roles(TileLook.Tile, TileState.Unavailable);
        Assert.Null(missing.Fill);
        Assert.Equal(ColourRole.TextDisabled, missing.Glyph);

        Assert.Equal(32, TileRules.RoundGlyph(68));
        Assert.Equal(48, TileRules.RoundGlyph(96));
        Assert.Equal(16, TileRules.RoundGlyph(28));
    }

    [Theory]
    [InlineData(TileLook.Tile)]
    [InlineData(TileLook.Round)]
    [InlineData(TileLook.Switch)]
    public void S6736_unknown_is_secondary_critical_is_critical_and_neither_fills(TileLook look)
    {
        Assert.Equal(new TileRoles(null, null, ColourRole.TextSecondary, ColourRole.TextSecondary, ColourRole.TextSecondary), TileRules.Roles(look, TileState.Unknown));
        Assert.Equal(new TileRoles(null, null, ColourRole.Critical, ColourRole.Critical, ColourRole.Critical), TileRules.Roles(look, TileState.Critical));
        Assert.Equal(new TileRoles(null, null, ColourRole.TextDisabled, ColourRole.TextDisabled, ColourRole.TextDisabled), TileRules.Roles(look, TileState.Unavailable));

        // The accent is only for on, never for text on the card.
        foreach (var state in Enum.GetValues<TileState>())
        {
            var roles = TileRules.Roles(look, state);
            Assert.NotEqual(ColourRole.Accent, roles.Label);
            Assert.NotEqual(ColourRole.Accent, roles.State);
            Assert.NotEqual(ColourRole.Accent, roles.Glyph);
            Assert.Equal(state == TileState.On && look != TileLook.Switch, roles.Fill is not null || roles.Circle is not null);
        }
    }

    [Theory]
    [InlineData(28, 37.333)]
    [InlineData(96, 128)]
    [InlineData(12, 16)]
    public void S15740_a_ringed_glyph_is_the_mark_and_its_ring_stands_round_it(double glyph, double ring)
    {
        // The ring's room no longer stands between the glyph and its name (WR-7): the glyph is the mark at its step, the
        // ring three quarters out from it, drawn past the mark's box.
        Assert.Equal(ring, TileRules.RingAround(glyph), 3);
        Assert.Equal(TileRules.RingShare, glyph / TileRules.RingAround(glyph), 6);
        Assert.Equal(0, TileRules.RingAround(0));
    }

    [Theory]
    [InlineData(88, true, false)]
    [InlineData(168, false, true)]
    [InlineData(176, true, true)]
    [InlineData(288, true, true)]
    [InlineData(double.NaN, true, false)]
    public void S6736_the_switch_row_drops_its_glyph_first_then_its_lines(double width, bool glyph, bool lines)
        => Assert.Equal(new SwitchParts(glyph, lines), TileRules.Switch(width));

    [Fact]
    public void S6716_one_main_action_and_icons_give_way_first()
    {
        ControlPart[] parts = [new(ControlKind.Icon, 32), new(ControlKind.Main, 72), new(ControlKind.Icon, 32), new(ControlKind.Slider, 80)];

        Assert.All(ControlsRules.Shown(400, parts), Assert.True);
        Assert.Equal(32 + 72 + 32 + 80 + (3 * 8), ControlsRules.Needs(parts, [true, true, true, true]));
        Assert.Equal([true, true, false, true], ControlsRules.Shown(200, parts));
        Assert.Equal([false, true, false, false], ControlsRules.Shown(80, parts));
        Assert.Throws<ArgumentException>(() => ControlsRules.Check([new(ControlKind.Main, 50), new(ControlKind.Main, 50)]));
    }

    [Fact]
    public void S6717_a_chart_is_the_accent_until_its_threshold()
    {
        Assert.Equal(ColourRole.Accent, ChartRules.Role(50, 85, 95));
        Assert.Equal(ColourRole.Caution, ChartRules.Role(86, 85, 95));
        Assert.Equal(ColourRole.Critical, ChartRules.Role(95, 85, 95));
        Assert.Equal(ColourRole.Accent, ChartRules.Role(99));

        var line = ChartRules.Line([0, 1, double.NaN], 100, 50);
        Assert.Equal([new ChartPoint(0, 49), new ChartPoint(50, 1), new ChartPoint(100, 49)], line);
        Assert.Empty(ChartRules.Line([0.5], 100, 50));

        Assert.Equal((25, 50), ChartRules.Bar(100, 0.25, 0.75));
        Assert.Equal((0, 100), ChartRules.Bar(100, 4));
        Assert.Equal(90, ChartRules.Sweep(0.25));
        Assert.Equal(0, ChartRules.Sweep(double.NaN));
    }

    [Fact]
    public void S6717_a_range_bar_fills_between_its_two_ends_from_the_tracks_start_or_its_foot()
    {
        // A day's range from 8° to 16° on a week of 5° to 17°: along a row's track, or up a column's.
        var (start, length) = ChartRules.Bar(120, (16 - 5) / 12.0, (8 - 5) / 12.0);
        Assert.Equal(30, start, 6);
        Assert.Equal(80, length, 6);
        Assert.Equal(ChartRules.Bar(120, 0.25, 0.75), ChartRules.Bar(120, 0.75, 0.25));
    }

    [Fact]
    public void S6717_a_value_stands_inside_its_band()
    {
        // A 0 half a stroke over the foot, a 1 half a stroke under the top, a bad value at 0.
        Assert.Equal(49, ChartRules.Y(0, 50));
        Assert.Equal(1, ChartRules.Y(1, 50));
        Assert.Equal(49, ChartRules.Y(double.NaN, 50));
        Assert.Equal(1, ChartRules.Y(3, 50));
    }

    [Fact]
    public void S6707_a_delta_stands_beside_the_value_and_its_unit_where_they_fit()
    {
        var text = new ReadoutText("420.27", " USD");
        Assert.Equal(new ReadoutFold(Unit: true, DeltaBeside: true), ReadoutRules.Fold(FamilyType.Big28, text, "+88.88%", 288));
    }

    [Fact]
    public void S6707_the_unit_gives_way_before_the_delta_leaves_the_line()
    {
        var text = new ReadoutText("420.27", " USD");
        var bare = ReadoutRules.Width(FamilyType.Big28, text with { Unit = "" }) + ReadoutRules.DeltaWidth("+88.88%");
        Assert.Equal(new ReadoutFold(Unit: false, DeltaBeside: true), ReadoutRules.Fold(FamilyType.Big28, text, "+88.88%", bare));
    }

    [Fact]
    public void S6707_a_delta_with_no_room_beside_takes_the_line_under_and_the_unit_comes_back()
    {
        var text = new ReadoutText("420.27", " USD");
        var withUnit = ReadoutRules.Width(FamilyType.Big28, text);
        Assert.Equal(new ReadoutFold(Unit: true, DeltaBeside: false), ReadoutRules.Fold(FamilyType.Big28, text, "+88.88%", withUnit));
        Assert.Equal(new ReadoutFold(Unit: false, DeltaBeside: false), ReadoutRules.Fold(FamilyType.Big28, text, "+88.88%", withUnit - 1));
    }

    [Fact]
    public void S6707_no_delta_always_stands_beside()
        => Assert.True(ReadoutRules.Fold(FamilyType.Big40, new ReadoutText("1.0675", " EUR"), "", 200).DeltaBeside);

    [Fact]
    public void S11882_a_toggles_or_power_buttons_card_is_resized_freely_from_its_glyph_alone()
    {
        // Owner, 2026-11-15: "widgets like the toggle buttons should not have size limitations".
        foreach (var stateLine in new[] { true, false })
        {
            var tile = TileRules.Sizing(TileLook.Tile, stateLine);
            Assert.False(tile.FixedWidth || tile.FixedHeight);
            Assert.Empty(tile.Problems());
            Assert.Equal(tile, TileRules.Sizing(TileLook.Round, stateLine));

            // The least is its face at its floor ([S-12806], [S-16705]); the most is large on both axes, each free.
            Assert.Equal(new SizeDip(TileRules.MinSide, TileRules.MinSide), tile.Min);
            Assert.Equal(new SizeDip(TileRules.MaxSide, TileRules.MaxSide), tile.Max);
            Assert.True(TileRules.MaxSide >= 400);
        }

        // Where a new one lands, as the Medium tiles were: a toggle 116, a power button 100.
        Assert.Equal(new SizeDip(116, 116), TileRules.Sizing(TileLook.Tile).Natural);
        Assert.Equal(new SizeDip(100, 100), TileRules.Sizing(TileLook.Tile, stateLine: false).Natural);

        var row = TileRules.Sizing(TileLook.Switch);
        Assert.Empty(row.Problems());
        // [S-17101] The Switch is one row: its width free, its height at most the row's (a taller card only stood room round it),
        // thinner down to its name alone ([S-17150]).
        Assert.False(row.FixedWidth);
        Assert.True(row.KeepsHeight);
        Assert.Equal(TileRules.SwitchHeight, row.Max.Height);
        Assert.Equal(60, row.Natural.Height);

        // [S-17100] A tile's face scales as one: the card at most as tall as it is wide.
        Assert.Equal(StretchRoom.Face, TileRules.Sizing(TileLook.Tile).Room);
        Assert.Equal(200, TileRules.Sizing(TileLook.Tile).MostHeight(200), 6);
        Assert.Equal(new SwitchParts(Glyph: true, Lines: false), TileRules.Switch(row.Min.Width - 24));
        Assert.Equal(new SwitchParts(Glyph: true, Lines: true), TileRules.Switch(row.Natural.Width - 24));
    }

    [Fact]
    public void S17153_a_tiles_words_are_planned_in_one_box_whatever_they_say()
    {
        // Owner, 2026-11-23: "at the same size the text and icon size for the toggle widgets and power widgets should be the
        // same regardless of the amount of text."; "they should also be at the same location, the text should not wrap".
        Assert.Equal(98, TileRules.WordsRoom(400, 98));
        Assert.Equal(98, TileRules.WordsRoom(double.PositiveInfinity, 98));
        Assert.Equal(60, TileRules.WordsRoom(60, 98));
        Assert.Equal(FamilyType.Big28.FontSize, TileRules.WordsRoom(10, 98));
        Assert.Equal(TileRules.NameRoom(FamilyType.Body), TileRules.WordsRoom(400, 0));
        Assert.True(TileRules.Face(100, 100, stateLine: false, nameLines: 1, nameWidth: 98).Texted);
    }

    [Fact]
    public void S17150_the_switch_row_narrows_to_its_name_alone_its_state_line_hidden()
    {
        // Owner, 2026-11-23: "the switch style should be able to be even narrower, it should then hide the on / off text
        // under the title."
        var row = TileRules.Sizing(TileLook.Switch);
        Assert.Equal((2 * FamilySpace.Inset) + FamilyType.BodyLine, row.Min.Height);
        Assert.True(row.Min.Height < TileRules.SwitchHeight);

        Assert.True(TileRules.SwitchShowsState(TileRules.SwitchHeight));
        Assert.True(TileRules.SwitchShowsState(200));
        Assert.False(TileRules.SwitchShowsState(TileRules.SwitchHeight - 1));
        Assert.False(TileRules.SwitchShowsState(row.Min.Height));
    }

    [Fact]
    public void S12806_under_the_glyphs_inset_the_inset_gives_way_and_the_glyph_shrinks_to_the_smallest()
    {
        // Owner, 2026-11-17: "they should not really have a smallest size at all"; WR-14, 2026-11-19: "no lower limit except
        // for one that makes sense so you can still see the widget"; [S-16705] its face at its floor.
        Assert.Equal(20, TileRules.MinSide);
        Assert.Equal((28.0, 6.0), (TileRules.Face(40, 40).MarkSize, TileRules.Face(40, 40).Inset));
        Assert.Equal((16.0, 4.0), (TileRules.Face(24, 24).MarkSize, TileRules.Face(24, 24).Inset));
        Assert.Equal((16.0, 6.0), (TileRules.Face(28, 60).MarkSize, TileRules.Face(28, 60).Inset));
        Assert.Equal((28.0, 4.0), (TileRules.Face(36, 36).MarkSize, TileRules.Face(36, 36).Inset));
        Assert.Equal((28.0, 10.0), (TileRules.Face(48, 48).MarkSize, TileRules.Face(48, 48).Inset));
        Assert.Equal((28.0, 12.0), (TileRules.Face(52, 52).MarkSize, TileRules.Face(52, 52).Inset));

        // [S-16705] Under the 16's room the glyph is the rest of the 4 inset down to its 12; under the least two thirds of the
        // box, the inset the rest.
        Assert.Equal((12.0, 4.0), (TileRules.Face(20, 20).MarkSize, TileRules.Face(20, 20).Inset));
        Assert.Equal((14.0, 4.0), (TileRules.Face(22, 22).MarkSize, TileRules.Face(22, 22).Inset));
        Assert.Equal((12.0, 3.0), (TileRules.Face(19, 19).MarkSize, TileRules.Face(19, 19).Inset));
        Assert.Equal((6.0, 2.0), (TileRules.Face(10, 10).MarkSize, TileRules.Face(10, 10).Inset));

        // Every box from the app's floor (a face is still drawn under the tile's least): the glyph alone fits its inset (4
        // from the 16's room on), and grows with the box.
        var last = 0.0;
        for (var side = WidgetSizing.Floor; side < 60; side++)
        {
            var face = TileRules.Face(side, side);
            Assert.False(face.Texted);
            Assert.True(face.Inset >= (side >= 24 ? TileRules.TightInset : 1) && face.MarkSize + (2 * face.Inset) <= side && face.MarkSize > 0, $"{side}: {face}");
            Assert.True(face.MarkSize >= last, $"{side}: shrank");
            last = face.MarkSize;
        }
    }

    /// <summary>
    /// [S-16705] Owner, 2026-11-23: "the toggle buttons should be possible to be even smaller". A tile's least is its face at
    /// its floor: the 12 glyph in the 4 inset, 20, two cells where the 32 took four; from there up its words show only where
    /// they are read at 9 or more, the name giving way (with the state line) before the glyph, which never draws under 12.
    /// </summary>
    [Fact]
    public void S16705_a_tiles_least_is_its_face_at_its_floor_the_words_giving_way_before_the_glyph()
    {
        Assert.Equal(ScaleFloor.Glyph + (2 * TileRules.TightInset), TileRules.MinSide);
        Assert.True(TileRules.MinSide < WidgetSizing.LeastScaled);
        var least = TileRules.Face(TileRules.MinSide, TileRules.MinSide);
        Assert.Equal((ScaleFloor.Glyph, TileRules.TightInset, false), (least.MarkSize, least.Inset, least.Texted));

        // On a 10-DIP grid the least is two cells where it was four.
        var screen = new Themia.Core.Geometry.ScreenMetrics(1920, 1080);
        var limits = Themia.Core.Geometry.SizeFit.Limits(TileRules.Sizing(TileLook.Tile), screen, 1)!;
        Assert.Equal(2, (int)Math.Round(limits.Width.Min * 192));
        Assert.Equal(2, (int)Math.Round(limits.Height.Min * 108));

        for (var h = TileRules.MinSide; h <= 160; h += 2)
        {
            for (var w = TileRules.MinSide; w <= 160; w += 2)
            {
                var face = TileRules.Face(w, h);
                var room = Math.Min(w, h) - (2 * face.Inset);
                Assert.True(face.MarkSize >= ScaleFloor.Glyph && face.MarkSize <= room + 1e-9, $"{w} x {h}: glyph {face.MarkSize}");

                // The round look's glyph stays inside its circle.
                Assert.True(TileRules.RoundGlyph(face.MarkSize) <= face.MarkSize, $"{w} x {h}: round glyph");

                // Words only where they are read: the block scaled into the inset keeps its smallest text at 9 or more.
                if (face.Texted)
                {
                    Assert.True(TileRules.WordsKept(w - (2 * FamilySpace.Inset), h - (2 * FamilySpace.Inset), stateLine: true), $"{w} x {h}");
                }
            }
        }
    }

    [Theory]
    [InlineData(300, 100, true)]
    [InlineData(240, 100, true)]
    [InlineData(100, 100, true)]
    [InlineData(300, 100, false)]
    [InlineData(80, 80, false)]
    public void S15741_a_short_tile_keeps_its_words_scaled_down_with_its_glyph(double width, double height, bool stateLine)
    {
        // WR-7, owner 2026-11-19: Readouts "All together, scaled": at 300 x 100 a toggle dropped its name and state line and
        // drew its glyph alone, though the block scaled down still drew its caption over the floor.
        var face = TileRules.Face(width, height, stateLine);
        Assert.True(face.Texted, $"{width} x {height}: {face}");
        Assert.Equal(FamilyType.Big28, face.Glyph);
    }

    [Theory]
    [InlineData(400, 60, true)]
    [InlineData(60, 300, true)]
    [InlineData(70, 70, true)]
    public void S15741_under_the_words_floor_the_glyph_stands_alone(double width, double height, bool stateLine)
        => Assert.False(TileRules.Face(width, height, stateLine).Texted);

    [Fact]
    public void S15764_the_words_planned_width_and_lines_and_the_ring_decide_whether_they_are_kept()
    {
        // A 70 wide card holds "Restart" (45 wide on Body) at its own size; planned on a short name's 76 it dropped it.
        Assert.True(TileRules.Face(70, 100, nameLines: 1, nameWidth: 45).Texted);
        Assert.False(TileRules.Face(70, 100, nameLines: 1, nameWidth: 0, stateLines: 2).Texted);

        // A ringed glyph's ring and a two-line why line make the block taller: a short card keeps its words for less.
        Assert.True(TileRules.WordsKept(76, 76, stateLine: true, nameLines: 1, nameWidth: 60));
        Assert.False(TileRules.WordsKept(76, 50, stateLine: true, nameLines: 1, nameWidth: 60, stateLines: 2, ringed: true));
    }

    [Fact]
    public void S15755_a_name_on_one_line_keeps_its_words_in_a_wide_short_tile()
    {
        // A power button at 350 x 70: "Restart" on one line fits the floor beside nothing; planned on two it dropped them.
        Assert.True(TileRules.Face(350, 70, stateLine: false, nameLines: 1).Texted);
        Assert.False(TileRules.Face(350, 70, stateLine: false, nameLines: 2).Texted);
        Assert.True(TileRules.Face(350, 80, stateLine: true, nameLines: 1).Texted);
        Assert.Equal(TileRules.Face(300, 300), TileRules.Face(300, 300, nameLines: 9));
    }

    [Fact]
    public void S11882_the_glyph_and_its_words_grow_with_the_box_and_always_fit_it()
    {
        // The smallest box is the glyph alone; the natural ones hold the glyph, two name lines and the state line.
        Assert.Equal(new TileFace(FamilyType.Big28, false, FamilyType.Body, FamilyType.Caption), TileRules.Face(52, 52));
        Assert.Equal(new TileFace(FamilyType.Big28, true, FamilyType.Body, FamilyType.Caption), TileRules.Face(116, 116));
        Assert.Equal(new TileFace(FamilyType.Big28, true, FamilyType.Body, FamilyType.Caption), TileRules.Face(100, 100, stateLine: false));

        // [S-15763] One plan at every size, the block scaled as one by its fit: the glyph never climbs steps of its own.
        Assert.Equal(new TileFace(FamilyType.Big28, true, FamilyType.Body, FamilyType.Caption), TileRules.Face(128, 128));
        Assert.Equal(new TileFace(FamilyType.Big28, true, FamilyType.Body, FamilyType.Caption), TileRules.Face(480, 480));

        // Wide and short, or tall and narrow, under the words' floor: the glyph alone, as large as the short side holds.
        Assert.False(TileRules.Face(400, 60).Texted);
        Assert.False(TileRules.Face(52, 400).Texted);
        Assert.Equal(FamilyType.Big28, TileRules.Face(52, 400).Glyph);

        // Never larger than the box: every box from the least to the most, on both axes; a face that holds its words only
        // scaled down holds them at the floor at least ([S-15741]).
        for (var w = 52.0; w <= TileRules.MaxSide; w += 12)
        {
            for (var h = 52.0; h <= TileRules.MaxSide; h += 20)
            {
                foreach (var stateLine in new[] { true, false })
                {
                    var face = TileRules.Face(w, h, stateLine);
                    var (iw, ih) = (w - 24, h - 24);
                    Assert.Equal(FamilyType.Big28, face.Glyph);
                    Assert.Equal(TileRules.WordsKept(iw, ih, stateLine), face.Texted);
                }
            }
        }

        // Growing never shrinks the glyph.
        var last = 0.0;
        for (var side = 52.0; side <= TileRules.MaxSide; side += 4)
        {
            var glyph = TileRules.Face(side, side).Glyph.FontSize;
            Assert.True(glyph >= last, $"{side}");
            last = glyph;
        }
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    [InlineData(0, 4)]
    [InlineData(9, 2)]
    public void S12807_a_rows_band_is_what_its_height_leaves_over_and_under_its_text(int lines, double band)
        => Assert.Equal(band, FamilyShape.RowBand(lines));

    [Theory]
    [InlineData(10, 28)]    // 12 + 28 = 40: four cells
    [InlineData(12, 24)]    // 12 + 24 = 36: three cells of 12
    [InlineData(9.6, 26.4)] // 12 + 26.4 = 38.4: four cells of 9.6
    public void S12834_a_tool_line_is_a_band_ending_on_a_grid_line_under_the_cards_inset(double cell, double band)
    {
        // WR-1 (owner, 2026-11-19): "there should not be a space at the top"; the rows under a line start right under it.
        var grid = new ItemGrid(cell);
        Assert.Equal(band, LineRules.Band(grid), 6);
        Assert.True(grid.IsWhole(FamilySpace.Inset + LineRules.Band(grid), 1e-6));
        Assert.True(LineRules.Band(grid) >= FamilySpace.HeaderLine + FamilySpace.HeaderGap);
        Assert.Equal(28, LineRules.NaturalBand, 6);
    }

    [Fact]
    public void S12834_a_line_on_the_cards_top_edge_and_a_field_over_rows_end_on_grid_lines()
    {
        var grid = ItemGrid.Default();

        // The compact state or Set up line on the card's top edge: a row of 28 in whole cells.
        Assert.Equal(30, LineRules.EdgeRow(grid), 6);

        // A widget's search field: the family's control of 28 from where it stands, grown to the next grid line.
        Assert.Equal(28, LineRules.Under(grid, FamilySpace.Inset, FamilyShape.Button), 6);
        Assert.Equal(30, LineRules.Under(grid, 40, FamilyShape.Button), 6);
        Assert.True(grid.IsWhole(40 + LineRules.Under(grid, 40, FamilyShape.Button), 1e-6));
    }
    [Fact]
    public void S18696_a_bars_segments_take_the_gaps_first_and_share_the_rest_end_to_end()
    {
        BarSegment[] three = [new(0.25, 1, ColourRole.Accent), new(0.25, 0.5, ColourRole.TextSecondary), new(0.5, 0, ColourRole.Accent)];
        var bar = ChartRules.Segments(312, three);

        // 312 less two gaps of 4 is 304: 76, 76 and 152.
        Assert.Equal([0, 80, 160], bar.Select(r => r.Left));
        Assert.Equal([76, 76, 152], bar.Select(r => r.Width));
        Assert.Equal([76, 38, 0], bar.Select(r => r.Filled));
        Assert.Equal([ColourRole.Accent, ColourRole.TextSecondary, ColourRole.Accent], bar.Select(r => r.Role));
        Assert.Equal(312, bar[^1].Left + bar[^1].Width, 9);
        Assert.Equal(FamilySpace.S1, ChartRules.SegmentGap);
    }

    [Fact]
    public void S18696_a_bar_too_short_for_its_gaps_lays_its_segments_touching_and_no_bar_none()
    {
        BarSegment[] three = [new(1, 0, ColourRole.Accent), new(1, 0, ColourRole.Accent), new(1, 2, ColourRole.Accent)];

        // Shares are of their sum; a fill is held to the segment.
        Assert.Equal([0, 2, 4], ChartRules.Segments(6, three).Select(r => r.Left));
        Assert.Equal(2, ChartRules.Segments(6, three)[2].Filled);
        Assert.Empty(ChartRules.Segments(0, three));
        Assert.Empty(ChartRules.Segments(double.NaN, three));
        Assert.Empty(ChartRules.Segments(100, []));
    }
}
