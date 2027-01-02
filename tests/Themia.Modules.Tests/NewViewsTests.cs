using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24394] [S-24955] A new view as add-view mode makes it: its widgets inside the visible desktop, and no desktop icon.</summary>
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

    public static TheoryData<string> Views() => [.. ViewTemplates.All.Select(t => t.Id), "empty"];

    [Theory]
    [MemberData(nameof(Views))]
    public void S24394_a_view_has_its_widgets_clear_of_each_other_and_no_desktop_icon(string id)
    {
        foreach (var (name, width, height) in Displays)
        {
            foreach (var side in new[] { false, true })
            {
                var what = $"{id} on {name}{(side ? " taskbar left" : "")}";
                var desk = new NewViewDesk(Screen(width, height, side), 1, new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside)) { Name = "View 2", Grid = new IconGrid(true, IconSpacing.Wide) };
                var view = NewViews.Make(ViewTemplates.Find(id), desk);

                Assert.True(view.IconLook == desk.Look, $"{what}: drawn {view.IconLook}, not as the view the user is on");
                Assert.True(view.IconGrid == desk.Grid, $"{what}: [S-25100] icon grid {view.IconGrid}, not as the view the user is on");
                Assert.Empty(view.CheckInvariants());
                Assert.Empty(DesktopViews.Shown(view));
                Assert.Equal(ViewTemplates.Find(id)?.Count ?? 0, view.Widgets.Count);

                var area = new CellBox(0, 0, desk.On.Area.Cols, desk.On.Area.Rows);
                var boxes = view.Arrangement.Widgets.Select(w => GridBoxes.Cells(w.Rect, desk.On.Grid).Box).ToList();
                Assert.All(boxes, box => Assert.True(area.Holds(box), $"{what}: a widget off the desktop at {box}"));
                Assert.False(boxes.Where((box, i) => boxes.Skip(i + 1).Any(box.Overlaps)).Any(), $"{what}: two widgets on one place");
            }
        }
    }

    [Fact]
    public void S24394_the_same_display_gives_the_same_places()
    {
        var desk = new NewViewDesk(Screen(1920, 1080, side: true), 1.25, DesktopLook.Default);
        Assert.Equal(
            NewViews.Make(ViewTemplates.Music, desk).Arrangement.Widgets.Select(w => (w.Kind, w.Rect)),
            NewViews.Make(ViewTemplates.Music, desk).Arrangement.Widgets.Select(w => (w.Kind, w.Rect)));
    }
}
