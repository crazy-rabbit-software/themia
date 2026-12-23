using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-2438]..[S-2449] Every kind states its sizes, and they hold: over the registry this build
/// generates, for the default config and for every style a styled kind offers.
/// </summary>
public sealed class WidgetSizingTests
{
    public static TheoryData<string> Kinds() => [.. ModuleRegistry.WidgetIds];

    /// <summary>The configs a kind's sizing is checked over: its defaults, then each of its styles.</summary>
    private static IEnumerable<WidgetConfig> Configs(WidgetDescriptor kind)
    {
        yield return kind.CreateDefault();
        if (kind.CreateDefault() is IStyled styled)
        {
            foreach (var style in styled.Styles)
            {
                var config = kind.CreateDefault();
                ((IStyled)config).StyleValue = style.Value;
                yield return config;
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S2441_every_kind_states_a_sizing_that_holds_for_its_defaults_and_every_style(string id)
    {
        var kind = ModuleCatalog.Of(new WidgetId(id));
        foreach (var config in Configs(kind))
        {
            var sizing = kind.Sizing(config);
            Assert.True(sizing.Problems().Count == 0, $"{id}: {string.Join("; ", sizing.Problems())}");
            Assert.Equal(sizing, kind.Sizing(config.Clone()));
        }
    }

    /// <summary>Displays the resize is checked on: whole DIP cells, 1536 × 864's cells of 9.974 × 10.047, 1366 × 768's.</summary>
    private static readonly ScreenMetrics[] Screens = [new(1920, 1080), new(1536, 864), new(1366, 768)];

    private static readonly ScreenMetrics Screen = new(1000, 1000);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S14500_every_kind_resizes_by_one_grid_cell_on_both_axes(string id)
    {
        // Owner, 2026-11-20: "the widgets should not have the size increments anymore but should be incrementable in steps
        // of one": over every kind and style, on displays of whole and of part DIP cells, each axis that is not fixed lands
        // a resize on every whole cell from its least, none skipped.
        var kind = ModuleCatalog.Of(new WidgetId(id));
        foreach (var config in Configs(kind))
        {
            foreach (var screen in Screens)
            {
                var limits = SizeFit.Limits(kind.Sizing(config), screen, 1)!;
                var (cols, rows) = GridGeometry.GridDims(screen);
                foreach (var (axis, lines, name) in new[] { (limits.Width, cols, "width"), (limits.Height, rows, "height") })
                {
                    if (axis.Fixed)
                    {
                        continue;
                    }

                    var least = (int)Math.Round(axis.Min * lines);
                    var most = Math.Min((int)Math.Round(axis.Max * lines), least + 24);
                    for (var cells = least; cells <= most; cells++)
                    {
                        Assert.True(Math.Abs(axis.Range(cells / (double)lines) - (cells / (double)lines)) < 1e-9, $"{id} on {screen.Width:0}: {name} of {cells} cells lands on {axis.Range(cells / (double)lines) * lines:0.##}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S13018_a_widget_added_into_a_lassoed_area_takes_the_box_its_kind_allows_there()
    {
        // A tall area: a task list as tall as the area (its card decides its rows, [S-14502]), as wide as it allows, anchored
        // at its corner; its config as it was.
        var area = Themia.Core.Desktop.LassoArea.Offered(new FracRect(0.2, 0.1, 0.3, 0.5), caught: 0, Screen)!.Value;
        var tasks = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0, 0, 0.1, 0.1));
        Themia.Core.Desktop.LassoArea.Fill(tasks, area, Screen, 1);

        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, Assert.IsType<TasksConfig>(tasks.Config).Density);
        Assert.Equal(area.H, tasks.Rect.H, 9);
        Assert.Equal(area.X, tasks.Rect.X, 9);
        Assert.Equal(area.Y, tasks.Rect.Y, 9);
        Assert.True(tasks.Rect.W <= area.W + 1e-9 && tasks.Rect.H <= area.H + 1e-9);

        // An area larger than a kind's maximum: the widget stops at its maximum, inside the area.
        var toggle = WidgetInstance.Create(new WidgetId("quickToggle"), new FracRect(0, 0, 0.1, 0.1));
        var max = SizeFit.Limits(toggle, Screen, 1)!;
        Themia.Core.Desktop.LassoArea.Fill(toggle, area, Screen, 1);
        Assert.True(toggle.Rect.W <= max.Width.Max + 1e-9 && toggle.Rect.W <= area.W + 1e-9);
    }

    [Fact]
    public void S2447_S20068_a_card_its_sizing_holds_stays_and_one_it_does_not_goes_to_the_nearest_size_at_its_top_left()
    {
        // A task list 270 tall is no natural height of any density (240, 300, 420), and all three stand in it: it stays.
        var widget = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 0.3, 0.27));
        foreach (var density in Enum.GetValues<Themia.Sdk.Items.ItemDensity>())
        {
            ((TasksConfig)widget.Config).Density = density;
            Assert.False(SizeFit.Refit(widget, Screen, 1));
            Assert.Equal(new FracRect(0.2, 0.2, 0.3, 0.27), widget.Rect);
        }

        // One stored under the shared least grows to it, its top-left kept.
        var least = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 0.3, 0.01));
        Assert.True(SizeFit.Refit(least, Screen, 1));
        Assert.Equal((0.2, 0.2, 0.02), (Math.Round(least.Rect.X, 9), Math.Round(least.Rect.Y, 9), Math.Round(least.Rect.H, 9)));
        Assert.False(SizeFit.Refit(least, Screen, 1));
    }

    [Fact]
    public void S2447_S855_a_card_that_grows_stays_clear_of_a_taskbar_it_was_clear_of()
    {
        // A taskbar from 0.9 down: a list flush on its edge that grows to the shared least is pushed up clear of it.
        var screen = Screen with { Allowed = new FracRect(0, 0, 1, 0.9), Bars = new EdgeHolds(false, false, false, true) };
        var flush = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.89, 0.3, 0.01));
        Assert.True(SizeFit.Refit(flush, screen, 1));
        Assert.Equal(0.02, flush.Rect.H, 9);
        Assert.Equal(0.9, flush.Rect.Bottom, 9);
    }

    [Fact]
    public void S17330_tasks_rows_are_the_density_s_compact_by_default()
    {
        // Owner, 2026-12-08: "One row component with two densities ... Each list picks a sensible default; user can switch."
        var compact = new TasksConfig();
        var regular = new TasksConfig { Density = Themia.Sdk.Items.ItemDensity.Regular };

        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, compact.Density);
        Assert.Equal(1, compact.RowsShown.Lines);
        Assert.Equal(2, regular.RowsShown.Lines);
        var tasks = ModuleCatalog.Of(new WidgetId("tasks"));
        // [S-18850] Under the head's band of 30, the add row of 30 under the rows.
        Assert.Equal(30 + (TasksConfig.NaturalItems * 30) + 30, tasks.Sizing(compact).Natural.Height);
        Assert.Equal(30 + (TasksConfig.NaturalItems * 60) + 30, tasks.Sizing(regular).Natural.Height);
    }

    [Fact]
    public void S20044_an_unknown_density_is_repaired_a_copy_keeps_it_and_no_rows_are_stored()
    {
        var config = new TasksConfig { Density = (Themia.Sdk.Items.ItemDensity)7 };
        Assert.NotEmpty(config.Repair());
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, config.Density);

        config.Density = Themia.Sdk.Items.ItemDensity.Regular;
        var copy = (TasksConfig)config.Clone();
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Regular, copy.Density);

        // Its size alone decides how many tasks are seen: a new card stands the kind's own number, none stored.
        Assert.Equal(TasksConfig.NaturalItems, ((Themia.Sdk.Kit.IKitRows)config).Rows);
    }

    [Fact]
    public void S2449_retired_the_clocks_size_is_its_cards_its_natural_the_one_readout_step()
    {
        // Owner, 2026-11-20: "the size should not be settable, it is set by the size of the widget".
        var kind = ModuleCatalog.Of(new WidgetId("clock"));
        WidgetSizing At(ClockStyle style) => kind.Sizing(new ClockConfig { Style = style });

        var digital = At(ClockStyle.Digital);
        // [S-15801] Its natural card is the step's figures' ink in the inset, not the step's line (WR-8).
        var ink = Themia.Sdk.Kit.LineInk.Of(ClockFace.Step);
        Assert.Equal(Math.Ceiling(ClockFace.Step.LineHeight - ink.Over - ink.Under) + (2 * Themia.Sdk.Kit.FamilySpace.Inset) + LayoutMath.Slack, digital.Natural.Height);
        var dial = At(ClockStyle.Analog);
        Assert.Equal(ClockFace.DialSide + (2 * Themia.Sdk.Kit.FamilySpace.Inset) + LayoutMath.Slack, dial.Natural.Height);
        Assert.Equal(ClockFace.DialSide + 24 + LayoutMath.Slack, dial.Natural.Width);
        Assert.Null(typeof(ClockConfig).GetProperty("Size"));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20600_every_kind_but_the_desktop_icon_is_resized_freely_from_the_one_shared_least(string id)
    {
        // WR-156: "every widgets by rule resizable in every direction ... (except for the desktop icon ones, they still have their
        // fixed size)". By trait: what is a desktop icon says so in its config.
        var kind = ModuleCatalog.Of(new WidgetId(id));
        foreach (var config in Configs(kind))
        {
            foreach (var ground in Enum.GetValues<WidgetGround>())
            {
                var sizing = kind.SizingOn(ground, config);
                Assert.Equal(config is not IDesktopItemConfig, sizing.Resizes);
                Assert.Empty(sizing.Problems());
            }
        }
    }
}
