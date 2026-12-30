using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-13703]..[S-13712] The icons of Add icon's page: what a press acts on, a drag's block, the box and the lines.</summary>
public sealed class IconBlocksTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1000, 800);

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    private static WidgetInstance Fence(string id, FenceSource source = FenceSource.Held, params string[] names)
        => new() { Id = id, Config = new FenceFake { Items = [.. names.Select(n => Desk + n)], Source = source, Name = id }, Rect = new FracRect(0.5, 0.1, 0.3, 0.3) };

    private static WidgetInstance Create(DesktopItem item, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = item.Key }, Rect = rect };

    private static IEnumerable<string> Names(IEnumerable<DesktopItem> items) => items.Select(i => i.Name);

    [Fact]
    public void S13703_a_press_acts_on_the_selection_that_holds_it_else_on_its_item_alone()
    {
        IReadOnlyList<string> selected = [Desk + "a.txt", Desk + "c.txt"];
        Assert.Equal(selected, IconBlocks.Acting(selected, Desk + "C.TXT"));
        Assert.Equal([Desk + "b.txt"], IconBlocks.Acting(selected, Desk + "b.txt"));
        Assert.Equal([Desk + "b.txt"], IconBlocks.Acting([], Desk + "b.txt"));
    }

    [Fact]
    public void S24140_icons_are_held_where_the_pointer_took_them()
    {
        var block = IconBlocks.Block(5, (0.1, 0.2));
        string[] keys = ["a", "b", "c", "d", "e"];

        var (x, y) = new IconGrip("B", 0.25, 0.75).In(block, keys);
        Assert.Equal(0.125, x, 9);
        Assert.Equal(0.15, y, 9);

        // Enter holds the last by its middle; an icon gone meanwhile leaves the first held.
        (x, y) = IconGrip.Middle(keys).In(block, keys);
        Assert.Equal((0.05, 0.3), (Math.Round(x, 9), Math.Round(y, 9)));
        Assert.Equal((0.0, 0.0), new IconGrip("gone", 0, 0).In(block, keys));
    }

    [Fact]
    public void S13705_a_drag_carries_its_icons_as_a_block_of_rows_four_wide()
    {
        var block = IconBlocks.Block(6, (0.1, 0.2));

        Assert.Equal(6, block.Count);
        Assert.Equal(new FracRect(0, 0, 0.1, 0.2), block[0]);
        Assert.Equal(0.3, block[3].X, 9);
        Assert.Equal(0, block[3].Y, 9);
        Assert.Equal(0, block[4].X, 9);
        Assert.Equal(0.2, block[4].Y, 9);
        Assert.Equal(0.1, block[5].X, 9);
        Assert.Equal([new FracRect(0, 0, 0.1, 0.2)], IconBlocks.Block(1, (0.1, 0.2)));
        Assert.Empty(IconBlocks.Block(0, (0.1, 0.2)));
    }

    [Theory]
    [InlineData(DesktopIconSize.Small)]
    [InlineData(DesktopIconSize.Medium)]
    [InlineData(DesktopIconSize.Large)]
    public void S13707_an_icon_on_the_page_has_the_box_the_desktop_gives_it(DesktopIconSize size)
    {
        // Owner, 2026-11-19: "it should show the icons exactly how they would look like on the desktop".
        var screen = new ScreenMetrics(1920, 1080);
        var (w, h) = DesktopGrid.IconSize(DesktopCell.Grid(size, DesktopIconLayout.Below), screen);
        var box = IconBlocks.Dips((w, h), screen);

        Assert.Equal(w * screen.Width, box.Width, 9);
        Assert.Equal(h * screen.Height, box.Height, 9);

        // At least Explorer's cell at that size: whole grid cells round it up, never down.
        Assert.True(box.Width >= DesktopCell.Grid(size, DesktopIconLayout.Below).Width - 1e-9 && box.Height >= DesktopCell.Grid(size, DesktopIconLayout.Below).Height - 1e-9);
    }

    [Fact]
    public void S13707_icons_stand_box_against_box_in_rows_as_wide_as_the_page_holds()
    {
        var screen = new ScreenMetrics(1920, 1080);
        var medium = IconBlocks.Dips(DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below), screen), screen);
        var large = IconBlocks.Dips(DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Large, DesktopIconLayout.Below), screen), screen);

        // Cells per row: as many whole boxes as the width holds, at least one.
        Assert.Equal((int)Math.Floor(1848 / medium.Width), IconBlocks.Columns(1848, medium.Width));
        Assert.True(IconBlocks.Columns(1848, large.Width) < IconBlocks.Columns(1848, medium.Width));
        Assert.True(IconBlocks.Columns(852, medium.Width) < IconBlocks.Columns(1848, medium.Width));
        Assert.Equal(3, IconBlocks.Columns(300, 100));
        Assert.Equal(3, IconBlocks.Columns(399.9, 100));
        Assert.Equal(1, IconBlocks.Columns(50, 100));
        Assert.Equal(1, IconBlocks.Columns(0, 100));

        // As tall as its rows.
        Assert.Equal(360, IconBlocks.Height(7, 300, new SizeDip(100, 120)));
        Assert.Equal(120, IconBlocks.Height(3, 300, new SizeDip(100, 120)));
        Assert.Equal(0, IconBlocks.Height(0, 300, new SizeDip(100, 120)));
    }

    [Fact]
    public void S13712_the_grid_runs_at_the_desktops_pitch_from_the_corner_both_edges_and_every_fifth_line_heavier()
    {
        // Owner, 2026-11-21: "it should show the grid too": the desktop's cells, so every icon box (whole cells) stands on lines.
        var screen = new ScreenMetrics(1920, 1080);
        var pitch = (X: GridGeometry.CellDip, Y: GridGeometry.CellDip);
        var box = IconBlocks.Dips(DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below), screen), screen);
        var lines = IconBlocks.GridLines(3 * box.Width, pitch.X);
        var at = lines.Select(l => l.At).ToList();
        var rows = IconBlocks.GridLines(2 * box.Height, pitch.Y).Select(l => l.At).ToList();
        foreach (var cell in IconOffers.Lay([.. Enumerable.Repeat(IconGroup.Own, 6)], 3 * box.Width, 2 * box.Height, box, 0, _ => 0).Cells)
        {
            Assert.Contains(at, x => Math.Abs(x - cell.X) < 1e-6);
            Assert.Contains(rows, y => Math.Abs(y - cell.Y) < 1e-6);
        }

        Assert.Equal(0, lines[0].At);
        Assert.True(lines[0].Major);
        Assert.Equal(3 * box.Width, lines[^1].At, 6);
        Assert.Equal([false, false, false, false, true], lines.Skip(1).Take(5).Select(l => l.Major));

        // A side of 25 at a pitch of 10: 0, 10, 20 (the last whole cell); nothing for no room or no pitch.
        Assert.Equal([0.0, 10.0, 20.0], IconBlocks.GridLines(25, 10).Select(l => l.At));
        Assert.Empty(IconBlocks.GridLines(0, 10));
        Assert.Empty(IconBlocks.GridLines(100, 0));
        Assert.Empty(IconBlocks.GridLines(double.NaN, 10));
    }

    private sealed class OtherConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new OtherConfig();
    }
}

/// <summary>[S-24040] The box of an icon of the page.</summary>
public sealed class IconBoxTests
{
    [Fact]
    public void S24040_an_icon_on_the_page_has_the_box_the_desktop_gives_its_layout()
    {
        var screen = new ScreenMetrics(1920, 1080);
        foreach (var size in Enum.GetValues<DesktopIconSize>())
        {
            var boxes = Enum.GetValues<DesktopIconLayout>().ToDictionary(layout => layout, layout => IconBlocks.Box(new DesktopLook(size, layout), screen));
            foreach (var (layout, box) in boxes)
            {
                var cell = DesktopCell.Grid(size, layout);
                Assert.True(box.Width >= cell.Width - 1e-9 && box.Height >= cell.Height - 1e-9, $"{size} {layout}: {box} holds {cell}");
                Assert.True(box.Width < cell.Width + 10 && box.Height < cell.Height + 10, $"{size} {layout}: {box}, the next whole cell");
            }

            Assert.True(boxes[DesktopIconLayout.Beside].Width > boxes[DesktopIconLayout.Below].Width);
            Assert.True(boxes[DesktopIconLayout.IconOnly].Height < boxes[DesktopIconLayout.Below].Height);
        }

        Assert.Equal(new SizeDip(200, 60), IconBlocks.Box(new DesktopLook(DesktopIconSize.Medium, DesktopIconLayout.Beside), screen));
    }
}
