using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Fence;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24394]..[S-24397] A new view as add-view mode makes it: its widgets, and every item of the desktop on it.</summary>
public sealed class NewViewsTests
{
    /// <summary>The displays by name: 1366 × 768 and 1920 × 1080 at 100 %, 3840 × 2160 at 150 %, an 1100 wide one; their taskbar at the foot or at the left.</summary>
    private static readonly (string Name, double Width, double Height)[] Displays =
    [
        ("1366x768", 1366, 768), ("1920x1080", 1920, 1080), ("3840x2160@150", 2560, 1440), ("1100x700", 1100, 700),
    ];

    private static ScaleScreen Screen(double width, double height, bool side)
    {
        var bounds = new DeviceRect(0, 0, (int)width, (int)height);
        var work = side ? new DeviceRect(48, 0, (int)width - 48, (int)height) : new DeviceRect(0, 0, (int)width, (int)height - 48);
        return ScaleScreen.Of(GridGeometry.DisplayScreen(bounds, work, 1));
    }

    private static IReadOnlyList<DesktopItem> Items(int count)
        => [.. Enumerable.Range(1, count).Select(i => new DesktopItem($@"C:\Stand-in\Item {i:000}.txt", $"Item {i:000}", DesktopItemKind.File))];

    public static TheoryData<string> Views() => [.. ViewTemplates.All.Select(t => t.Id), "empty"];

    [Theory]
    [MemberData(nameof(Views))]
    public void S24394_every_item_is_on_the_view_once_clear_of_every_widget_and_of_every_other(string id)
    {
        foreach (var (name, width, height) in Displays)
        {
            foreach (var side in new[] { false, true })
            {
                foreach (var layout in Enum.GetValues<DesktopIconLayout>())
                {
                    foreach (var count in new[] { 0, 5, 40, 150, 400 })
                    {
                        var what = $"{id} on {name}{(side ? " taskbar left" : "")}, {layout}, {count} items";
                        var desk = new NewViewDesk(Screen(width, height, side), 1, Items(count), new DesktopLook(DesktopIconSize.Medium, layout)) { Name = "View 2" };
                        Holds(NewViews.Make(ViewTemplates.Find(id), desk), desk, what);
                    }
                }
            }
        }
    }

    private static void Holds(ViewState view, NewViewDesk desk, string what)
    {
        Assert.Equal(NewDesktopIcons.Placed, view.NewIcons);
        Assert.True(view.IconLook == desk.Look, $"{what}: drawn {view.IconLook}, not as the view the user is on");
        Assert.Empty(view.CheckInvariants());
        Assert.Equal(desk.Items.Select(i => i.Key).Order(), DesktopViews.Shown(view).Order());
        var icons = view.Arrangement.Widgets.Where(w => w.Config is IDesktopItemConfig).ToList();
        Assert.True(icons.Count == desk.Items.Count, $"{what}: {icons.Count} icons");

        var screen = desk.On.Metrics;
        var area = new CellBox(0, 0, desk.On.Area.Cols, desk.On.Area.Rows);
        var held = DesktopFences.Held(view);
        var widgets = view.Arrangement.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => (Widget: w, Box: Cells(w, desk))).ToList();
        var free = icons.Where(w => !held.Contains(((IDesktopItemConfig)w.Config).Item)).Select(w => Cells(w, desk)).ToList();

        var (w, h) = DesktopGrid.IconSize(desk.Look.Cell, screen);
        Assert.All(free, icon => Assert.Equal(GridBoxes.Cells(new FracRect(0, 0, w, h), desk.On.Grid).Box with { X = icon.X, Y = icon.Y }, icon));
        Assert.All(free, icon => Assert.True(area.Holds(icon), $"{what}: an icon off the desktop at {icon}"));
        Assert.All(free, icon => Assert.All(widgets, w => Assert.False(icon.Overlaps(w.Box), $"{what}: an icon under {w.Widget.Kind} at {icon}")));
        Assert.Equal(free.Count, free.Distinct().Count());
        for (var i = 0; i < free.Count; i++)
        {
            Assert.False(free.Skip(i + 1).Any(free[i].Overlaps), $"{what}: two icons on one place");
        }

        foreach (var (widget, box) in widgets.Where(w => w.Widget.Config is IHoldsDesktopItems))
        {
            var config = (IHoldsDesktopItems)widget.Config;
            Assert.True(area.Holds(box), $"{what}: the fence is off the desktop");
            Assert.True(widgets.TrueForAll(w => ReferenceEquals(w.Widget, widget) || !w.Box.Overlaps(box)), $"{what}: the fence is on a widget");
            var cells = FenceCells.Of(widget, config, screen);
            Assert.True(cells.Shown >= Math.Min(6, config.Items.Count), $"{what}: the fence shows {cells.Shown} of {config.Items.Count}");
            Assert.Equal((desk.Look.Size, desk.Look.Layout), (config.IconSize, config.IconLayout));
            Assert.False(DesktopFences.Lay(view.Arrangement, screen), $"{what}: the fence's icons were not on their cells");
        }
    }

    private static CellBox Cells(WidgetInstance widget, NewViewDesk desk)
    {
        // An icon is drawn in the box it was laid in; its kind's own size follows the desktop's setting in force, not this desk's.
        if (widget.Config is IDesktopItemConfig)
        {
            return GridBoxes.Cells(widget.Rect, desk.On.Grid).Box;
        }

        var screen = desk.On.Metrics;
        var limits = SizeFit.Limits(widget, screen, WidgetScale.For(widget, desk.Scale));
        return GridBoxes.Cells(FenceCells.Painted(widget.Rect, limits, widget.Config, screen, desk.Scale), desk.On.Grid).Box;
    }

    [Fact]
    public void S24395_icons_fill_the_desktop_as_Windows_does_down_a_column_then_the_next()
    {
        var desk = new NewViewDesk(Screen(1920, 1080, side: false), 1, Items(40), DesktopLook.Default);
        var view = NewViews.Make(null, desk);
        var at = view.Arrangement.Widgets.Select(w => Cells(w, desk)).ToList();

        Assert.Equal(at, at.OrderBy(b => b.X).ThenBy(b => b.Y));
        Assert.Equal((1, 1), (at[0].X, at[0].Y));
        Assert.Equal(at[0].X, at[1].X);
        Assert.Equal(at[0].Bottom, at[1].Y);
        Assert.Equal(["Item 001", "Item 002"], view.Widgets.Take(2).Select(w => Path.GetFileNameWithoutExtension(((IDesktopItemConfig)w.Config).Item)));
    }

    [Fact]
    public void S24396_the_widgets_give_way_before_the_icons_go_into_a_fence()
    {
        var screen = Screen(1366, 768, side: false);
        double Wide(int items) => NewViews.Make(ViewTemplates.Files, new NewViewDesk(screen, 1, Items(items), DesktopLook.Default))
            .Arrangement.Widgets.Where(w => w.Config is not IDesktopItemConfig).Max(w => w.W);

        var smaller = Enumerable.Range(1, 90).FirstOrDefault(n => Wide(n) < Wide(1) - 1e-9);
        Assert.InRange(smaller, 30, 90);
        Assert.DoesNotContain(NewViews.Make(ViewTemplates.Files, new NewViewDesk(screen, 1, Items(smaller), DesktopLook.Default)).Widgets, w => w.Config is IHoldsDesktopItems);
    }

    [Fact]
    public void S24397_more_than_the_desktop_holds_stand_in_one_fence_that_scrolls()
    {
        var desk = new NewViewDesk(Screen(1366, 768, side: false), 1, Items(400), DesktopLook.Default);
        var view = NewViews.Make(ViewTemplates.Day, desk);

        var fence = Assert.Single(view.Arrangement.Widgets, w => w.Config is IHoldsDesktopItems);
        var config = (FenceConfig)fence.Config;
        Assert.Equal(desk.Items.Select(i => i.Key), config.Items);
        Assert.NotEmpty(config.Name);
        Assert.True(FenceCells.Of(fence, config, desk.On.Metrics).MaxScroll(config.Items.Count) > 0);
    }

    [Fact]
    public void S24394_the_same_display_and_desktop_give_the_same_places()
    {
        var desk = new NewViewDesk(Screen(1920, 1080, side: true), 1.25, Items(60), new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside));
        Assert.Equal(
            NewViews.Make(ViewTemplates.Music, desk).Arrangement.Widgets.Select(w => (w.Kind, w.Rect)),
            NewViews.Make(ViewTemplates.Music, desk).Arrangement.Widgets.Select(w => (w.Kind, w.Rect)));
    }
}
