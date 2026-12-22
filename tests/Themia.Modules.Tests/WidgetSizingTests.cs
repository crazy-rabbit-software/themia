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
    public void S2447_S14503_a_change_of_the_natural_alone_puts_the_card_at_its_new_natural_at_its_top_left()
    {
        // [S-14503] The sizing before with another natural height and the same least and most: a card of any height stands at the
        // natural now (the head, six rows and the add row: 30 + (6 * 30) + 30, [S-18850]), its top-left kept; a second refit
        // with nothing changed leaves it.
        var widget = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 0.3, 0.27));
        var now = SizeFit.Of(widget)!;
        var was = now with { Natural = now.Natural with { Height = 150 } };

        Assert.True(SizeFit.Refit(widget, Screen, 1, was));
        Assert.Equal(0.2, widget.Rect.X, 9);
        Assert.Equal(0.2, widget.Rect.Y, 9);
        Assert.Equal(0.24, widget.Rect.H, 9);
        Assert.False(SizeFit.Refit(widget, Screen, 1, SizeFit.Of(widget)));

        // A change that moved the least too (the Regular row) only fits the card into its new range: a taller one stays.
        var tall = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 0.3, 0.4));
        var before = SizeFit.Of(tall);
        ((TasksConfig)tall.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;
        SizeFit.Refit(tall, Screen, 1, before);
        Assert.Equal(0.4, tall.Rect.H, 9);
    }

    [Fact]
    public void S2447_S855_a_card_that_grows_stays_clear_of_a_taskbar_it_was_clear_of_and_one_hung_over_it_stays()
    {
        // A taskbar from 0.9 down. A list flush on its edge put at a taller natural ([S-14503]) is pushed up clear of it; one the user
        // hung over it ([S-6608], owner 2026-11-21: "the widgets should be able to go over the screen") stays where it is.
        var screen = Screen with { Allowed = new FracRect(0, 0, 1, 0.9), Bars = new EdgeHolds(false, false, false, true) };
        WidgetInstance List(double y)
        {
            return WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, y, 0.3, 0.12));
        }

        var flush = List(0.78);
        var hung = List(0.85);
        foreach (var widget in new[] { flush, hung })
        {
            var now = SizeFit.Of(widget)!;
            var was = now with { Natural = now.Natural with { Height = 150 } };
            Assert.True(SizeFit.Refit(widget, screen, 1, was));
            Assert.True(widget.Rect.H > 0.12 + 1e-9);
        }

        Assert.Equal(0.9, flush.Rect.Bottom, 9);
        Assert.Equal(0.85, hung.Rect.Y, 9);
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

        // Its size alone decides how many tasks are seen: setting the contract's rows changes nothing.
        var rows = (Themia.Sdk.Kit.IKitRows)config;
        rows.Rows = 12;
        Assert.Equal((TasksConfig.NaturalItems, false), (rows.Rows, rows.OffersRows));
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
        // [S-12833] It scales down to its smallest text's floor: its least height under its natural one.
        Assert.True(digital.Min.Height < digital.Natural.Height && !digital.FixedWidth);

        // [S-12411] Relaxed: no practical Max; the face scales up with the card.
        Assert.Equal(SizeStretch.Ceiling, digital.Max.Height);
        var dial = At(ClockStyle.Analog);
        // [S-12833] The dial scales down too, to its floor in the inset.
        Assert.Equal(new SizeDip(ClockFace.DialFloor + 24, ClockFace.DialFloor + 24), dial.Min);
        Assert.Equal(ClockFace.DialSide + (2 * Themia.Sdk.Kit.FamilySpace.Inset) + LayoutMath.Slack, dial.Natural.Height);
        Assert.Equal(ClockFace.DialSide + 24 + LayoutMath.Slack, dial.Natural.Width);
        Assert.Equal(new SizeDip(SizeStretch.Ceiling, SizeStretch.Ceiling), dial.Max);
        Assert.Null(typeof(ClockConfig).GetProperty("Size"));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S12411_S17100_every_kind_has_no_practical_max_where_its_content_grows(string id)
    {
        var kind = ModuleCatalog.Of(new WidgetId(id));
        foreach (var config in Configs(kind))
        {
            var sizing = kind.Sizing(config);
            if (sizing.Room == StretchRoom.None)
            {
                // Only a size that is not the content's to give (the desktop icon's cell).
                Assert.Equal("desktopItem", id);
                continue;
            }

            void Axis(string name, double max)
                => Assert.True(max >= SizeStretch.Ceiling - 0.01, $"{id}: {name} max {max} under the ceiling {SizeStretch.Ceiling}");

            // [S-17101] An axis of a fixed extent keeps its stated most: its natural.
            if (sizing.KeepsWidth)
            {
                Assert.Equal(sizing.Natural.Width, sizing.Max.Width);
            }
            else
            {
                Axis("width", sizing.Max.Width);
            }

            if (sizing.KeepsHeight)
            {
                Assert.True(sizing.Max.Height <= sizing.Natural.Height + 0.01 || id == "fence", $"{id}: a kept height {sizing.Max.Height} over its natural {sizing.Natural.Height}");
                continue;
            }

            Axis("height", sizing.Max.Height);

            // [S-17100] A face's height follows its width: its natural a size it takes, and at twice its natural width a
            // height its shape bounds, taller than its natural.
            if (sizing.Room == StretchRoom.Face)
            {
                var most = sizing.MostHeight(2 * sizing.Natural.Width);
                Assert.True(sizing.MostHeight(sizing.Natural.Width) >= sizing.Natural.Height - 0.5, $"{id}: its natural over its shape");
                Assert.InRange(most, sizing.Natural.Height, SizeStretch.Ceiling / 4);
            }
            else
            {
                Assert.Null(sizing.Shape);
                Assert.Equal(sizing.Max.Height, sizing.MostHeight(2 * sizing.Natural.Width));
            }
        }
    }

    [Theory]
    [InlineData("music", (int)MusicStyle.Stacked)]
    [InlineData("clock", null)]
    [InlineData("quickToggle", null)]
    public void S17100_the_scaled_faces_stop_their_height_at_their_shape(string id, int? style)
    {
        // Owner, 2026-11-23: "the now playing widget right now can be resized in the height as well for example, generally speaking
        // this is good but the height resize should be limited ... do this for all widgets." [S-16518] Now playing's default (the
        // Side cover) is the row item now, which keeps its height (MusicFaceTests.S16518_); its Stacked stops where its square cover
        // over the item does (the picture base, MusicFaceTests.S16523_).
        var kind = ModuleCatalog.Of(new WidgetId(id));
        var config = kind.CreateDefault();
        if (style is { } value)
        {
            ((IStyled)config).StyleValue = value;
        }

        var sizing = kind.Sizing(config);
        Assert.Equal(StretchRoom.Face, sizing.Room);
        var wide = 2 * sizing.Natural.Width;
        Assert.Equal(new SizeDip(wide, sizing.MostHeight(wide)), sizing.Fit(new SizeDip(wide, SizeStretch.Ceiling)));
        Assert.True(sizing.MostHeight(wide) < SizeStretch.Ceiling / 4, $"{id}: {sizing.MostHeight(wide)}");
    }

    [Theory]
    [InlineData("tasks")]
    [InlineData("calendar")]
    [InlineData("notes")]
    [InlineData("calendarWeek")]
    [InlineData("calendarYear")]
    public void S17102_lists_grids_editors_and_graphs_stay_relaxed(string id)
    {
        var sizing = ModuleCatalog.Of(new WidgetId(id)).SizingOf();
        Assert.NotEqual(StretchRoom.Face, sizing.Room);
        Assert.Equal(SizeStretch.Ceiling, sizing.MostHeight(sizing.Natural.Width), 6);
    }
}
