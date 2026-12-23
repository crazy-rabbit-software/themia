using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19604] Every geometry write on a display that shows a preview saves it: the write's layout is the preview object
/// adopted inside the write (<see cref="LayoutPreviews.Adopt"/>, the host's <c>EditArrangement</c>), so the view stores exactly
/// the preview plus the edit, in the write's one undo step, and its undo removes that layout alone. One test per write path,
/// each over the Core call the host's path makes inside its <c>Mutate</c>.
/// </summary>
public sealed class LayoutAdoptionTests : IDisposable
{
    private static readonly SizeDip Cell = new(76, 86);

    private static readonly ScreenMetrics Made = new(1920, 1080);

    private static readonly ScreenMetrics Here = new(2560, 1600);

    private static readonly WidgetId Clock = new("clock");

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-tests", Guid.NewGuid().ToString("n"));

    public LayoutAdoptionTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
            // ignore: temp cleanup is best effort and must not fail a test run
        }
    }

    private sealed record World(AppState State, ViewState View, StateWriter Writer, LayoutPreviews Previews, Arrangement Preview, ViewState Other);

    private static WidgetInstance Natural(WidgetId kind, double x, double y, ScreenMetrics screen)
    {
        var widget = WidgetInstance.Create(kind, PlacementPayload.NewSize(kind, ModuleCatalog.Of(kind).Natural.Width, ModuleCatalog.Of(kind).Natural.Height, screen, new PlacementSizes(1)));
        var (cols, rows) = GridGeometry.GridDims(screen);
        widget.Rect = widget.Rect with { X = Math.Round(x * cols) / cols, Y = Math.Round(y * rows) / rows };
        return widget;
    }

    private static WidgetInstance Icon(string name, double x, double y, ScreenMetrics screen)
    {
        var box = DesktopGrid.IconSize(Cell, screen);
        var (cols, rows) = GridGeometry.GridDims(screen);
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(Math.Round(x * cols) / cols, Math.Round(y * rows) / rows, box.W, box.H));
        ((IDesktopItemConfig)icon.Config).Item = @"C:\Users\a\Desktop\" + name;
        return icon;
    }

    /// <summary>
    /// A view saved on 1920 x 1080 (a clock, a second clock, a fence, three icons) shown on a 2560 x 1600 display: a
    /// preview; a second view of one clock, saved on 2560 x 1600, for a widget handed over.
    /// </summary>
    private World Setup()
    {
        // [S-19950] A fence is whole boxes of its own cell, not of the desktop's.
        var fenceBox = DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below), Made);
        var fence = WidgetInstance.Create(new WidgetId("fence"), FenceCells.Snap(new FracRect(0.6, 0.1, 3 * fenceBox.W, 0.25), Made, (IHoldsDesktopItems)ModuleCatalog.Of(new WidgetId("fence")).CreateDefault()));
        var view = ViewState.Create("v", GridGeometry.GridDims(Made)).Holding(
        [
            Natural(Clock, 0.1, 0.2, Made),
            Natural(Clock, 0.3, 0.6, Made),
            fence,
            Icon("a.txt", 0.01, 0.02, Made),
            Icon("b.txt", 0.01, 0.2, Made),
            Icon("c.txt", 0.01, 0.4, Made),
        ]);
        view.Id = "v";
        var other = ViewState.Create("w", GridGeometry.GridDims(Here)).Holding([Natural(Clock, 0.5, 0.5, Here)]);
        other.Id = "w";
        var state = new AppState { Views = [view, other], ActiveViewId = view.Id };
        var writer = new StateWriter(state, new AppStateStore(Path.Combine(_dir, "state.json")), () => { });
        writer.StartHistory();
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, new ArrangementMetrics(Here, 1, Settled: true), Cell);
        Assert.True(previews.IsPreview(preview));
        return new World(state, view, writer, previews, preview, other);
    }

    private static Dictionary<string, FracRect> Boxes(Arrangement layout) => layout.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);

    private static Func<Arrangement, ArrangementMetrics> MetricsOf(World world)
        => layout => ReferenceEquals(layout, world.Preview) || layout.Grid == GridGeometry.GridDims(Here) ? new ArrangementMetrics(Here, 1, Settled: true) : ArrangementScreens.Unshown(layout);

    /// <summary>
    /// The path <paramref name="edit"/> as the host runs it: one write that resolves its layout by adopting the preview, then
    /// edits it. The view stores the preview object with exactly the preview's boxes but what <paramref name="edited"/> names
    /// (each checked by <paramref name="check"/>), the saved layout's other boxes untouched; one undo step, whose undo leaves the view as it
    /// was (its one layout, its boxes).
    /// </summary>
    private static void Adopts(World world, UndoAction action, Action<AppState, Arrangement> edit, IReadOnlyCollection<string> edited, Action<Arrangement>? check = null)
    {
        var (state, view, writer, previews, preview, _) = world;
        var shown = Boxes(preview);
        var saved = view.OnlyLayout();
        var savedBoxes = Boxes(saved);
        var steps = writer.History!.Version;

        Assert.True(writer.Write(s => edit(s, previews.Adopt(preview)), action));
        previews.Settle(written: true);

        Assert.Equal(2, view.Layouts.Count);
        Assert.Same(preview, view.Layouts[1]);
        Assert.False(previews.IsPreview(preview));
        Assert.Equal(GridGeometry.GridDims(Here), preview.Grid);
        Assert.True(preview.Bound);
        foreach (var (id, box) in shown.Where(pair => !edited.Contains(pair.Key)))
        {
            Assert.True(preview.Find(id) is { } placed && placed.Rect == box, $"'{id}' kept its preview box");
        }

        check?.Invoke(preview);

        // The saved layout keeps every box but what the edit names (a widget that joins the view joins it too, [S-19606];
        // an icon whose fence changed is laid by its fence there, [S-19610]).
        foreach (var (id, box) in savedBoxes.Where(pair => !edited.Contains(pair.Key)))
        {
            Assert.True(saved.Find(id) is { } kept && kept.Rect == box, $"'{id}' kept its saved box");
        }

        Assert.Empty(view.CheckInvariants());
        Assert.NotEqual(steps, writer.History.Version);

        // One step: its undo takes the edit and the saved layout away together.
        Assert.Equal(action, writer.History.Undo(state));
        Assert.Same(saved, Assert.Single(view.Layouts));
        Assert.Equal(savedBoxes, Boxes(saved));
        Assert.Equal(shown.Keys.Order(StringComparer.Ordinal), view.Widgets.Select(w => w.Id).Order(StringComparer.Ordinal));
        Assert.Empty(view.CheckInvariants());
    }

    private static string ClockId(World world, int i) => world.View.Widgets.Where(w => w.Kind == Clock).ElementAt(i).Id;

    private static string IconId(World world, string name)
        => world.View.Widgets.First(w => w.Config is IDesktopItemConfig c && c.Item.EndsWith(name, StringComparison.Ordinal)).Id;

    // ---- the landings: move, grip/frame resize, nudge, block resize, held-arrow run ([S-19604], the host's Land) --------

    [Theory]
    [InlineData(UndoAction.Move)]
    [InlineData(UndoAction.Resize)]
    public void S19604_a_landing_move_resize_nudge_or_block_resize_saves_the_preview_with_the_new_box(UndoAction action)
    {
        var world = Setup();
        var id = ClockId(world, 0);
        var to = world.Preview.Grid.Frac(new CellBox(40, 30, 30, 15));

        Adopts(world, action, (_, layout) => layout.Find(id)!.Rect = FenceCells.Landed(layout.Find(id)!, to), [id], layout => Assert.Equal(to, layout.Find(id)!.Rect));
    }

    // ---- placements on that display: a new widget (gallery drop, Add), a ready-made group, a paste, a hand-off ----------

    [Fact]
    public void S19604_a_new_widget_placed_on_the_display_saves_the_preview_with_it()
    {
        var world = Setup();
        Assert.True(WidgetPick.TryParse("clock", out var pick));
        var plan = PlacementPayload.ForNew(pick, 200, 100).Plan(0.7, 0.7, Here);
        var added = plan.Added.Select(w => w.Id).ToList();

        Adopts(world, UndoAction.Add, (s, layout) => s.ApplyPlacement(plan, world.View.Id, _ => layout, MetricsOf(world)), added, layout =>
        {
            Assert.All(added, id => Assert.NotNull(layout.Find(id)));
            Assert.All(added, id => Assert.NotNull(world.View.FirstLayout.Find(id)));
        });
    }

    [Fact]
    public void S19604_a_ready_made_group_placed_on_the_display_saves_the_preview_with_it()
    {
        var world = Setup();
        var plan = PlacementPayload.ForReadyMade(ReadyMadeGroups.All[0]).Plan(0.5, 0.5, Here);
        var added = plan.Added.Select(w => w.Id).ToList();
        Assert.NotEmpty(added);

        Adopts(world, UndoAction.Add, (s, layout) => s.ApplyPlacement(plan, world.View.Id, _ => layout, MetricsOf(world)), added,
            layout => Assert.All(added, id => Assert.NotNull(layout.Find(id))));
    }

    [Fact]
    public void S19604_a_paste_on_the_display_saves_the_preview_with_the_copies()
    {
        var world = Setup();
        var plan = PlacementPayload.FromView(world.Preview, [ClockId(world, 1)], PlacementMode.Copy)!.Plan(0.6, 0.7, Here);
        var added = plan.Added.Select(w => w.Id).ToList();

        Adopts(world, UndoAction.Add, (s, layout) => s.ApplyPlacement(plan, world.View.Id, _ => layout, MetricsOf(world)), added,
            layout => Assert.All(added, id => Assert.NotNull(layout.Find(id))));
    }

    [Fact]
    public void S19604_a_widget_handed_over_from_another_view_saves_the_preview_with_it()
    {
        var world = Setup();
        var handed = world.Other.Widgets[0].Id;
        var plan = PlacementPayload.FromView(world.Other.OnlyLayout(), [handed], PlacementMode.Move)!.Plan(0.7, 0.2, Here);

        Adopts(world, UndoAction.Move, (s, layout) => s.ApplyPlacement(plan, world.View.Id, _ => layout, MetricsOf(world)), [handed], layout =>
        {
            Assert.Equal(plan.Added[0].Rect, layout.Find(handed)!.Rect);
            Assert.Empty(world.Other.Widgets);
        });
        Assert.Single(world.Other.Widgets);
    }

    // ---- the icon commands: sort, auto arrange ----------------------------------------------------------------------

    [Fact]
    public void S19604_auto_arrange_on_the_display_saves_the_preview_with_the_icons_packed()
    {
        var world = Setup();
        SurfaceMetrics surface = new(world.View.Id, Here, 1, Settled: true);
        var planned = DesktopGrid.Packs(world.State, [surface], Cell, _ => world.Preview);
        Assert.NotEmpty(planned);
        var moved = planned.Select(m => m.Widget.Id).ToList();

        Adopts(world, UndoAction.Move, (s, layout) =>
        {
            foreach (var (widget, rect) in DesktopGrid.Packs(s, [surface], Cell, _ => layout))
            {
                widget.Rect = rect;
            }
        }, moved, layout => Assert.All(planned, m => Assert.Equal(m.Rect, layout.Find(m.Widget.Id)!.Rect)));
    }

    [Fact]
    public void S19604_a_sort_on_the_display_saves_the_preview_with_the_icons_in_their_new_cells()
    {
        var world = Setup();
        var icons = DesktopFences.FreeIcons(world.Preview).ToList();
        var others = world.Preview.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => w.Rect).ToList();
        var cells = DesktopSort.Arrange(icons.Count, others, DesktopGrid.IconSize(Cell, Here), Here);

        // Sorted by name descending: c, b, a.
        var ordered = icons.OrderByDescending(w => ((IDesktopItemConfig)w.Config).Item, StringComparer.Ordinal).Select(w => w.Id).ToList();
        Adopts(world, UndoAction.Move, (_, layout) =>
        {
            for (var i = 0; i < ordered.Count; i++)
            {
                layout.Find(ordered[i])!.Rect = cells[i]!.Value;
            }
        }, ordered, layout => Assert.Equal(cells[0], layout.Find(IconId(world, "c.txt"))!.Rect));
    }

    // ---- desk drops, PlaceInFence, a fence's move ----------------------------------------------------------------------

    [Fact]
    public void S19604_icons_dropped_on_the_display_land_on_the_saved_preview()
    {
        var world = Setup();
        var id = IconId(world, "b.txt");
        var to = world.Preview.Grid.Frac(new CellBox(120, 100, (int)Math.Round(world.Preview.Find(id)!.Rect.W * world.Preview.Grid.Cols), (int)Math.Round(world.Preview.Find(id)!.Rect.H * world.Preview.Grid.Rows)));

        Adopts(world, UndoAction.Move, (_, layout) =>
        {
            layout.Find(id)!.Rect = to;
            DesktopFences.Land(layout, [id], id, Here, DesktopGrid.IconSize(Cell, Here), MetricsOf(world));
        }, [id], layout => Assert.Equal(to, layout.Find(id)!.Rect));
    }

    [Fact]
    public void S19604_a_file_dropped_on_the_display_saves_the_preview_with_it_at_the_drop_in_the_drops_step()
    {
        var world = Setup();
        var key = @"C:\Users\a\Desktop\dropped.txt";
        var listing = world.View.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>()
            .Select(c => new DesktopItem(c.Item, Path.GetFileName(c.Item), DesktopItemKind.File)).Append(new DesktopItem(key, "dropped.txt", DesktopItemKind.File)).ToList();
        WidgetInstance Create(DesktopItem item, FracRect rect)
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), rect);
            ((IDesktopItemConfig)icon.Config).Item = item.Key;
            return icon;
        }

        Adopts(world, UndoAction.DesktopFiles, (state, layout) =>
        {
            var plan = DesktopReconcile.Plan(state, listing, []);
            DesktopReconcile.Apply(state, plan, Made, (Cell.Width, Cell.Height), Create,
                [.. plan.Arrivals.Select(a => a.Key == key ? new DesktopLandingSpot(world.View.Id, 0.5, 0.5) { Grid = layout.Grid } : (DesktopLandingSpot?)null)],
                l => MetricsOf(world)(l).Screen, (_, grid) => grid == layout.Grid ? layout : null);
        }, [], layout =>
        {
            var icon = layout.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == key).Rect;
            Assert.Equal(0.5, icon.X + (icon.W / 2), 1);
            Assert.Equal(0.5, icon.Y + (icon.H / 2), 1);
            Assert.True(world.View.FirstLayout.Find(world.View.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == key).Id) is not null);
        });
    }

    [Fact]
    public void S19604_items_put_into_a_fence_from_elsewhere_save_the_preview_of_the_display()
    {
        var world = Setup();
        var fence = world.View.Widgets.First(w => w.Config is IHoldsDesktopItems).Id;
        var icon = IconId(world, "a.txt");
        var key = ((IDesktopItemConfig)world.View.Find(icon)!.Config).Item;

        Adopts(world, UndoAction.Move, (_, layout) =>
        {
            DesktopFences.MoveIn(layout, fence, [key], 0);
            foreach (var l in world.View.Layouts)
            {
                DesktopFences.Lay(l, MetricsOf(world)(l).Screen);
            }
        }, [icon], layout => Assert.Contains(key, ((IHoldsDesktopItems)layout.Find(fence)!.Config).Items));
    }

    [Fact]
    public void S19604_a_fence_moved_on_the_display_saves_the_preview_with_it_and_its_icons()
    {
        var world = Setup();
        var fence = world.View.Widgets.First(w => w.Config is IHoldsDesktopItems).Id;
        var was = world.Preview.Find(fence)!.Rect;
        var to = was with { X = was.X - (10.0 / world.Preview.Grid.Cols), Y = was.Y + (10.0 / world.Preview.Grid.Rows) };

        Adopts(world, UndoAction.Move, (_, layout) =>
        {
            layout.Find(fence)!.Rect = to;
            DesktopFences.Lay(layout, Here);
        }, [fence], layout => Assert.Equal(to, layout.Find(fence)!.Rect));
    }

    // ---- a fence made on the display (right-drag, from the selection), the lasso's area, the drawing order ----------------

    [Fact]
    public void S19604_a_fence_made_on_the_display_saves_the_preview_with_it()
    {
        var world = Setup();
        var made = WidgetInstance.Create(new WidgetId("fence"), world.Preview.Grid.Frac(new CellBox(150, 90, 40, 30)));
        var icon = IconId(world, "c.txt");
        var key = ((IDesktopItemConfig)world.View.Find(icon)!.Config).Item;

        Adopts(world, UndoAction.Add, (_, layout) =>
        {
            world.View.Add(made, layout, MetricsOf(world));
            DesktopFences.MoveIn(layout, made.Id, [key], 0);
        }, [made.Id, icon], layout =>
        {
            Assert.Equal(made.Rect, layout.Find(made.Id)!.Rect);
            Assert.NotNull(world.View.FirstLayout.Find(made.Id));
        });
    }

    [Fact]
    public void S19604_a_widget_placed_in_the_lassoed_area_saves_the_preview_with_it()
    {
        var world = Setup();
        var area = world.Preview.Grid.Frac(new CellBox(180, 20, 30, 15));
        var widget = WidgetInstance.Create(Clock, area);

        Adopts(world, UndoAction.Add, (_, layout) => world.View.Add(widget, layout, MetricsOf(world)), [widget.Id],
            layout => Assert.Equal(area, layout.Find(widget.Id)!.Rect));
    }

    [Fact]
    public void S19604_the_drawing_order_changed_on_the_display_saves_the_preview_in_that_order()
    {
        var world = Setup();
        var back = ClockId(world, 1);

        Adopts(world, UndoAction.Change, (_, layout) => Assert.True(layout.SendToBack(back)), [], layout => Assert.Equal(back, layout.Widgets[0].Id));
    }

    // ---- never an adoption ---------------------------------------------------------------------------------------------

    [Fact]
    public void S19604_a_delete_or_a_config_change_saves_no_layout()
    {
        var world = Setup();
        var gone = ClockId(world, 0);

        Assert.True(world.Writer.Write(s => s.FindView("v")!.Remove(gone), UndoAction.Delete));
        Assert.True(world.Writer.Write(s => s.FindView("v")!.Find(ClockId(world, 0))!.Scale = 2, UndoAction.Change));
        world.Previews.Refresh(world.State, _ => new ArrangementMetrics(Here, 1, Settled: true), Cell);

        Assert.Single(world.View.Layouts);
        Assert.True(world.Previews.IsPreview(world.Preview));
        Assert.Null(world.Preview.Find(gone));
    }
}
