using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Stopwatch.Tests;

/// <summary>[S-4603] [S-18701] [S-18702] The stopwatch as one item on the bases: its widest reading, its card in each style, its controls, its laps.</summary>
public sealed class StopwatchFaceTests
{
    private static WidgetSizing Sizing(StopwatchStyle style) => StopwatchFace.Sizing(new StopwatchConfig { Style = style }, Locale.En);

    private static readonly TimeSpan T0 = TimeSpan.FromSeconds(1000);

    [Fact]
    public void S4603_the_time_is_sized_for_the_widest_reading_it_draws()
    {
        Assert.Equal("88:88.8", StopwatchFace.Widest(hours: false));
        Assert.Equal("88:88:88.8", StopwatchFace.Widest(hours: true));
        Assert.True(StopwatchFace.Tenths(hours: false));
        Assert.False(StopwatchFace.Tenths(hours: true));
        Assert.Equal("88:88:88", StopwatchFace.Worst().Value);
        Assert.Equal("88:88:88", ((ITileValue)new StopwatchConfig()).TileWidest(Locale.En)!.Value.Value);
    }

    [Fact]
    public void S18701_each_style_is_its_bases_card_row_line_thin_tile_and_gauge()
    {
        // Row: the item with its controls' line (60 + 30); the thin row 30 with its three inline; the tile 110 x 126.
        Assert.Equal(60, Sizing(StopwatchStyle.Row).Natural.Height);
        Assert.Equal(30, Sizing(StopwatchStyle.Thin).Natural.Height);
        Assert.Equal(new SizeDip(110, 100), Sizing(StopwatchStyle.Tile).Natural);
        Assert.Equal(Themia.Sdk.Bases.Gauge.GaugeLayout.Sizing(StopwatchFace.Gauge), Sizing(StopwatchStyle.Gauge));
        Assert.Equal(ControlsPlace.Slot, ItemControls.Place(ItemBase.Row, StopwatchFace.Shape.Controls));
    }

    [Fact]
    public void S18702_the_row_card_may_grow_by_its_laps_the_other_styles_keep_their_height()
    {
        var row = Sizing(StopwatchStyle.Row);
        Assert.Equal(row.Natural.Height + (StopwatchFace.MostLapRows * 30), row.Max.Height);
        Assert.Equal(row.Min.Height, row.Natural.Height);
        var thin = Sizing(StopwatchStyle.Thin);
        Assert.Equal(thin.Natural.Height, thin.Max.Height);
    }

    [Fact]
    public void S18701_its_controls_start_lap_and_reset_greyed_where_they_do_nothing()
    {
        var idle = StopwatchFace.ControlsOf(Locale.En, StopwatchState.None, () => { }, () => { }, () => { });
        Assert.Equal(["Start", "Lap", "Reset"], idle.Select(c => c.Name));
        Assert.False(idle[1].Enabled);
        Assert.False(idle[2].Enabled);

        var running = StopwatchFace.ControlsOf(Locale.En, StopwatchState.Start(T0), () => { }, () => { }, () => { });
        Assert.Equal("Pause", running[0].Name);
        Assert.True(running[1].Enabled);

        var paused = StopwatchState.Start(T0).Pause(T0 + TimeSpan.FromSeconds(5));
        Assert.Equal("Resume", StopwatchFace.ControlsOf(Locale.En, paused, () => { }, () => { }, () => { })[0].Name);

        // The thin row keeps all three in their order; the menu has every one that acts.
        Assert.Equal(3, ItemControls.Shown(running, ControlsPlace.Inline).Count);
        Assert.Single(Themia.Sdk.WinUI.Items.ItemControlsPanel.Actions(idle));
    }

    [Fact]
    public void S18701_the_item_reads_its_lap_under_way_and_its_time()
    {
        var started = StopwatchState.Start(T0);
        var lapped = started.Lap(T0 + TimeSpan.FromSeconds(31.2));
        var item = StopwatchFace.Item(Locale.En, lapped, T0 + TimeSpan.FromSeconds(83.4), []);
        Assert.Equal("Stopwatch", item.Title);
        Assert.Equal("Lap 2 · 0:52", item.Subtitle);
        Assert.Equal("1:23", item.End!.Value);
        Assert.Null(item.Bar);

        // Before a lap no line; paused without laps "Paused".
        Assert.Equal(string.Empty, StopwatchFace.Item(Locale.En, started, T0 + TimeSpan.FromSeconds(3), []).Subtitle);
        Assert.Equal("Paused", StopwatchFace.Item(Locale.En, started.Pause(T0 + TimeSpan.FromSeconds(3)), T0 + TimeSpan.FromSeconds(9), []).Subtitle);
    }

    [Fact]
    public void S18701_on_the_gauge_the_arc_is_the_second_hand()
    {
        var fill = StopwatchFace.Fill(Locale.En, StopwatchState.Start(T0), T0 + TimeSpan.FromSeconds(75));
        Assert.Equal(0.25, fill.Share!.Value, 6);
        Assert.Equal("1:15", fill.Value);
    }

    [Fact]
    public void S18702_its_laps_newest_first_with_their_tenth()
    {
        var state = StopwatchState.Start(T0).Lap(T0 + TimeSpan.FromSeconds(31.2)).Lap(T0 + TimeSpan.FromSeconds(58.9));
        var laps = StopwatchFace.Laps(Locale.En, state);
        Assert.Equal(["Lap 2", "Lap 1"], laps.Select(l => l.Title));
        Assert.Equal("0:27.7", laps[0].End!.Value);
        Assert.Equal("No laps yet", Assert.Single(StopwatchFace.Laps(Locale.En, StopwatchState.None)).Title);
    }

    [Fact]
    public void S18701_it_has_no_menu_lines_its_style_is_its_one_picker()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new StopwatchModule()).MenuLines(menu, new StopwatchConfig());
        Assert.Empty(menu.Lines);
        Assert.Empty(menu.StyleLines);
        Assert.Equal(4, ((IStyled)new StopwatchConfig()).Styles.Count);
        Assert.False(((IItemBase)new StopwatchConfig()).OffersBase);
    }
}
