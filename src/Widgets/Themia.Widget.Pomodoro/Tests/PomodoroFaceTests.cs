using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-1466] [S-8116] [S-18704] The Pomodoro as one item on the bases: its widest time, its card in each style, its item, its controls, its gauge.</summary>
public sealed class PomodoroFaceTests
{
    private static WidgetSizing Sizing(PomodoroStyle style) => PomodoroFace.Sizing(new PomodoroConfig { Style = style }, Locale.En);

    private static IReadOnlyList<ItemControl> Controls(bool running = false, bool shorter = true, bool longer = true)
        => PomodoroFace.ControlsOf(Locale.En, running, shorter, longer, () => { }, () => { }, () => { }, () => { }, () => { });

    [Fact]
    public void S1466_the_time_is_sized_on_the_longest_phases_widest_time()
    {
        Assert.Equal("88:88", PomodoroFace.Worst(new PomodoroConfig()).Value);
        Assert.Equal("888:88", PomodoroFace.Worst(new PomodoroConfig { Phases = [PomodoroPhaseSpec.Of(PomodoroPhaseKind.Focus), PomodoroPhaseSpec.Of(PomodoroPhaseKind.LongBreak, 120)] }).Value);
        Assert.Equal("88:88", ((ITileValue)new PomodoroConfig()).TileWidest(Locale.En)!.Value.Value);
    }

    [Fact]
    public void S8115_the_items_bar_is_the_whole_cycle_a_segment_a_phase()
    {
        // WR-66: the bar at the item's foot still shows every phase: the two done filled, the third by its progress.
        var config = new PomodoroConfig();
        var bar = PomodoroFace.Item(Locale.En, config, 2, (9 * 60) + 24, 25 * 60, []).Bar!;
        Assert.Equal(8, bar.Segments!.Count);
        Assert.Equal([1, 1, 1 - (564.0 / 1500), 0], bar.Segments.Take(4).Select(s => Math.Round(s.Fill, 6)));
        Assert.Equal([ColourRole.Accent, ColourRole.TextSecondary], bar.Segments.Take(2).Select(s => s.Role));
        Assert.Equal(1, bar.Segments.Sum(s => s.Share), 9);

        // A cycle of one phase is the one bar.
        var one = new PomodoroConfig { Phases = [PomodoroPhaseSpec.Of(PomodoroPhaseKind.Focus)] };
        Assert.Null(PomodoroFace.Item(Locale.En, one, 0, 60, 1500, []).Bar!.Segments);
    }

    [Fact]
    public void S8116_the_caption_is_sized_on_the_cycles_longest()
        => Assert.Equal("Short break · 2 of 8", PomodoroFace.WorstCaption(new PomodoroConfig(), Locale.En));

    [Fact]
    public void S18704_each_style_is_its_bases_card()
    {
        Assert.Equal(PomodoroStyle.Row, new PomodoroConfig().Style);
        Assert.Equal(80, Sizing(PomodoroStyle.Row).Natural.Height);
        Assert.Equal(30, Sizing(PomodoroStyle.Thin).Natural.Height);
        Assert.Equal(new SizeDip(110, 100), Sizing(PomodoroStyle.Tile).Natural);
        Assert.Equal(Themia.Sdk.Bases.Gauge.GaugeLayout.Sizing(PomodoroFace.Gauge(new PomodoroConfig())), Sizing(PomodoroStyle.Gauge));
        Assert.Equal(4, ((IStyled)new PomodoroConfig()).Styles.Count);
    }

    [Fact]
    public void S18704_its_controls_and_what_the_thin_row_and_the_tile_keep()
    {
        Assert.Equal(["Start", "5 minutes shorter", "5 minutes longer", "Reset", "Skip to the next phase"], Controls().Select(c => c.Name));
        Assert.Equal("Pause", Controls(running: true)[0].Name);
        Assert.False(Controls(shorter: false)[1].Enabled);
        Assert.Equal(["Start", "Reset", "Skip to the next phase"], ItemControls.Shown(Controls(), ControlsPlace.Inline).Select(c => c.Name));
        Assert.Equal(["Start", "Reset", "Skip to the next phase"], ItemControls.Shown(Controls(), ControlsPlace.Slot).Select(c => c.Name));
        Assert.Equal(["Start"], ItemControls.Shown(Controls(), ControlsPlace.Corner).Select(c => c.Name));
    }

    [Fact]
    public void S18704_the_item_reads_its_phase_what_comes_next_the_time_left_and_the_phases_progress()
    {
        var config = new PomodoroConfig();
        var item = PomodoroFace.Item(Locale.En, config, 2, (9 * 60) + 24, 25 * 60, []);
        Assert.Equal("Focus · 3 of 8", item.Title);
        Assert.Equal("Next: Short break 5:00", item.Subtitle);
        Assert.Equal("9:24", item.End!.Value);
        Assert.Equal(1 - (564.0 / 1500), item.Bar!.To, 6);
        Assert.Equal(ColourRole.Accent, item.Bar.Role);

        // A break's bar is calm.
        Assert.Equal(ColourRole.TextSecondary, PomodoroFace.Item(Locale.En, config, 1, 60, 300, []).Bar!.Role);
    }

    [Fact]
    public void S18704_on_the_gauge_the_arc_is_the_whole_cycle_a_segment_a_phase()
    {
        var config = new PomodoroConfig();
        var fill = PomodoroFace.Fill(Locale.En, config, 1, 150, 300);
        Assert.Equal(8, fill.Segments.Count);
        Assert.Equal(0, fill.Segments[0].From);
        Assert.Equal(1, fill.Segments[^1].To, 6);
        Assert.Equal(ColourRole.Accent, fill.Segments[0].Role);
        Assert.Equal(ColourRole.TextSecondary, fill.Segments[1].Role);

        // The first phase done, the second half gone: its share and half the next.
        Assert.Equal(fill.Segments[0].To + ((fill.Segments[1].To - fill.Segments[1].From) / 2), fill.Share!.Value, 6);
        Assert.Equal("2:30", fill.Value);
    }
}
