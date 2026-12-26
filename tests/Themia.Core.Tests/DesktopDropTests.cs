using Themia.Core.Desktop;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24490]..[S-24495] Files dropped on the desktop that lie in the desktop folder already. Owner, 2026-12-26: "it currently
/// shows as same destination, themia should recognize that and should not try to move it onto the desktop but if it is not
/// already on the desktop place it as item there in that view."
/// </summary>
public sealed class DesktopDropTests
{
    private const string Own = @"C:\Users\Anna\OneDrive\Desktop";
    private const string Public = @"C:\Users\Public\Desktop";
    private const DropEffect All = DropEffect.Copy | DropEffect.Move | DropEffect.Link;
    private const uint Left = SurfaceDrops.KeyLeftButton;

    private static readonly ScreenMetrics Screen = new(1536, 864);
    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);
    private static readonly (double W, double H) Box = DesktopGrid.IconSize(new SizeDip(76, 100), Screen);

    private static DesktopDrop Of(params string[] paths) => DesktopDrop.Of(paths, [Own, Public], static _ => null, static p => p);

    // ---- which files lie on the desktop already -----------------------------------------------------

    [Theory]
    [InlineData(@"C:\Users\Anna\OneDrive\Desktop\Notes.txt", Own + @"\Notes.txt")]
    [InlineData(@"c:\users\ANNA\onedrive\desktop\Notes.txt", Own + @"\Notes.txt")]
    [InlineData(@"C:/Users/Anna/OneDrive/Desktop/Folder/", Own + @"\Folder")]
    [InlineData(@"C:\Users\Public\Desktop\App.lnk", Public + @"\App.lnk")]
    public void S24491_a_file_of_either_desktop_folder_is_on_the_desktop_already(string path, string key)
    {
        var drop = Of(path);
        Assert.Equal([key], drop.Here);
        Assert.Empty(drop.Others);
    }

    [Theory]
    [InlineData(@"C:\Users\Anna\OneDrive\Desktop\Folder\Notes.txt")]
    [InlineData(@"C:\Users\Anna\OneDrive\Desktop 2\Notes.txt")]
    [InlineData(@"C:\Users\Anna\Desktop\Notes.txt")]
    [InlineData(@"C:\Users\Anna\OneDrive\Desktop")]
    [InlineData(@"D:\")]
    [InlineData("Notes.txt")]
    public void S24491_anything_else_is_not(string path)
    {
        var drop = Of(path);
        Assert.Empty(drop.Here);
        Assert.Equal([path], drop.Others);
    }

    [Fact]
    public void S24491_a_folder_named_another_way_is_the_same_folder()
    {
        // A short name, a mapped drive or a link: the disk says what the folder is, once for each folder.
        var asked = new List<string>();
        string? Real(string folder)
        {
            asked.Add(folder);
            return folder is @"C:\Users\ANNA~1\OneDrive\Desktop" or @"H:\Desktop" ? Own : folder;
        }

        var drop = DesktopDrop.Of([@"C:\Users\ANNA~1\OneDrive\Desktop\NOTES~1.TXT", @"H:\Desktop\b.txt", @"H:\Desktop\c.txt", @"H:\Other\d.txt"], [Own + @"\", Public], Real,
            p => p.Replace("NOTES~1.TXT", "Notes for Anna.txt", StringComparison.Ordinal));

        Assert.Equal([Own + @"\Notes for Anna.txt", Own + @"\b.txt", Own + @"\c.txt"], drop.Here);
        Assert.Equal([@"H:\Other\d.txt"], drop.Others);
        Assert.Equal(asked.Count, asked.Distinct().Count());
    }

    // ---- what is done with them -----------------------------------------------------------------------

    [Theory]
    [InlineData(Left, DesktopDropWay.Place)]
    [InlineData(0u, DesktopDropWay.Place)]
    [InlineData(Left | SurfaceDrops.KeyShift, DesktopDropWay.Place)]
    [InlineData(Left | SurfaceDrops.KeyControl, DesktopDropWay.Windows)]
    [InlineData(Left | SurfaceDrops.KeyControl | SurfaceDrops.KeyShift, DesktopDropWay.Windows)]
    [InlineData(Left | SurfaceDrops.KeyAlt, DesktopDropWay.Windows)]
    public void S24490_a_plain_drop_places_and_a_copy_or_a_shortcut_stays_file_work(uint keys, DesktopDropWay way)
    {
        Assert.Equal(way, Of(Own + @"\a.txt").Way(keys, rightButton: false, All));
        Assert.Equal(way, Of(Own + @"\a.txt", @"D:\b.txt").Way(keys, rightButton: false, All));

        // Nothing of the desktop in it: Windows' own, whatever is held.
        Assert.Equal(DesktopDropWay.Windows, Of(@"D:\b.txt").Way(keys, rightButton: false, All));
        Assert.Equal(DesktopDropWay.Windows, Of().Way(keys, rightButton: false, All));
    }

    [Fact]
    public void S24493_a_source_that_allows_no_move_or_no_copy_still_has_its_files_placed()
    {
        Assert.Equal(DesktopDropWay.Place, Of(Own + @"\a.txt").Way(Left, rightButton: false, DropEffect.Copy));
        Assert.Equal(DesktopDropWay.Place, Of(Own + @"\a.txt").Way(Left | SurfaceDrops.KeyControl, rightButton: false, DropEffect.Move));
        Assert.Equal(DesktopDropWay.Place, Of(Own + @"\a.txt").Way(Left | SurfaceDrops.KeyAlt, rightButton: false, DropEffect.Copy));
    }

    [Fact]
    public void S24494_the_right_button_asks()
    {
        Assert.Equal(DesktopDropWay.Ask, Of(Own + @"\a.txt").Way(0, rightButton: true, All));
        Assert.Equal(DesktopDropWay.Ask, Of(Own + @"\a.txt").Way(SurfaceDrops.KeyControl, rightButton: true, All));
        Assert.Equal(DesktopDropWay.Windows, Of(@"D:\b.txt").Way(0, rightButton: true, All));
    }

    [Fact]
    public void S24492_the_source_is_never_told_that_its_files_were_moved()
    {
        Assert.Equal(DropEffect.None, DesktopDrop.Answer(DropEffect.None));
        Assert.Equal(DropEffect.None, DesktopDrop.Answer(DropEffect.Move));
        Assert.Equal(DropEffect.Copy, DesktopDrop.Answer(DropEffect.Copy | DropEffect.Move));
        Assert.Equal(DropEffect.Link, DesktopDrop.Answer(DropEffect.Link));
    }

    [Fact]
    public void S24496_nothing_to_move_where_every_file_is_in_the_folder_already_or_is_it()
    {
        Assert.True(FileDrops.StaysPut([@"C:\Desk\Folder\a.txt"], @"C:\Desk\Folder", Left, All));
        Assert.True(FileDrops.StaysPut([@"C:\Desk\Folder"], @"C:\Desk\Folder", Left, All));
        Assert.False(FileDrops.StaysPut([@"C:\Desk\a.txt"], @"C:\Desk\Folder", Left, All));
        Assert.False(FileDrops.StaysPut([@"C:\Desk\Folder\a.txt", @"C:\Desk\a.txt"], @"C:\Desk\Folder", Left, All));
        Assert.False(FileDrops.StaysPut([], @"C:\Desk\Folder", Left, All));

        // A copy beside itself and a shortcut are file work.
        Assert.False(FileDrops.StaysPut([@"C:\Desk\Folder\a.txt"], @"C:\Desk\Folder", Left | SurfaceDrops.KeyControl, All));
        Assert.False(FileDrops.StaysPut([@"C:\Desk\Folder\a.txt"], @"C:\Desk\Folder", Left | SurfaceDrops.KeyAlt, All));
    }

    // ---- where they stand -----------------------------------------------------------------------------

    private static string Key(string name) => Own + @"\" + name;

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = "icon-" + name, Config = new DeskIconFake { Item = Key(name) }, Rect = rect };

    private static WidgetInstance? Make(string key) => Icon(Path.GetFileName(key), new FracRect(0, 0, 0, 0));

    private static (ViewState View, WidgetInstance Fence, FenceFake Config) Fenced(params string[] names)
    {
        var view = ViewState.Create("Home", Grid);
        var config = new FenceFake { Items = [.. names.Select(Key)] };
        var fence = new WidgetInstance
        {
            Id = "fence",
            Config = config,
            Rect = new FracRect(80.0 / Grid.Cols, 20.0 / Grid.Rows, 3 * Box.W, FenceCells.TitleHeight(Screen) + (2 * Box.H)),
        };
        view.Add(fence);
        view.AddRange(names.Select(n => Icon(n, new FracRect(0, 0, 0, 0))));
        DesktopFences.Lay(view.Design, Screen);
        return (view, fence, config);
    }

    private static FracRect RectOf(ViewState view, string name) => view.Design.Find("icon-" + name)!.Rect;

    private static bool Holds(FracRect rect, double x, double y) => x >= rect.X && x <= rect.Right && y >= rect.Y && y <= rect.Bottom;

    [Fact]
    public void S24495_an_item_the_view_does_not_show_gets_its_icon_where_it_was_dropped()
    {
        var home = ViewState.Create("Home", Grid);
        home.NewIcons = NewDesktopIcons.Unplaced;

        Assert.Equal(1, DesktopPlacing.Place(home.Design, [Key("a.txt")], (0.4, 0.5), null, Screen, Box, Make));

        var rect = RectOf(home, "a.txt");
        Assert.True(Holds(rect, 0.4, 0.5));
        Assert.Equal((Box.W, Box.H), (rect.W, rect.H));
        Assert.True(Math.Abs((rect.X * Grid.Cols) - Math.Round(rect.X * Grid.Cols)) < 1e-6 && Math.Abs((rect.Y * Grid.Rows) - Math.Round(rect.Y * Grid.Rows)) < 1e-6);
    }

    [Fact]
    public void S24495_an_item_the_view_shows_has_its_icon_moved_there_and_no_second_one()
    {
        var home = ViewState.Create("Home", Grid);
        home.Add(Icon("a.txt", new FracRect(0, 0, Box.W, Box.H)));

        Assert.Equal(0, DesktopPlacing.Place(home.Design, [Key("A.TXT")], (0.4, 0.5), null, Screen, Box, Make));

        Assert.True(Holds(RectOf(home, "a.txt"), 0.4, 0.5));
        Assert.Single(home.Widgets);
    }

    [Fact]
    public void S24495_several_stand_beside_each_other_and_over_nothing()
    {
        var home = ViewState.Create("Home", Grid);
        home.Add(Icon("there.txt", DesktopGrid.Drop([new FracRect(0, 0, Box.W, Box.H)], 0, 0.4, 0.45, Screen)[0]));

        Assert.Equal(4, DesktopPlacing.Place(home.Design, [Key("a"), Key("b"), Key("c"), Key("d")], (0.4, 0.5), null, Screen, Box, Make));

        var rects = home.Design.Widgets.Select(w => w.Rect).ToList();
        Assert.Equal(5, rects.Count);
        for (var i = 0; i < rects.Count; i++)
        {
            Assert.True(DesktopGrid.Free(rects[i], [.. rects.Where((_, j) => j != i)]));
        }
    }

    [Fact]
    public void S24495_dropped_on_a_fence_they_are_the_fences_from_the_cell_under_the_pointer()
    {
        var (view, fence, config) = Fenced("x", "y");
        view.Add(Icon("a", new FracRect(0, 0, Box.W, Box.H)));
        var second = RectOf(view, "y");

        Assert.Equal(1, DesktopPlacing.Place(view.Design, [Key("a"), Key("b")], (second.X + (second.W / 2), second.Y + (second.H / 2)), fence.Id, Screen, Box, Make));

        Assert.Equal([Key("x"), Key("a"), Key("b"), Key("y")], config.Items);
        DesktopFences.Lay(view.Design, Screen);
        Assert.Equal(second, RectOf(view, "a"));
    }

    [Fact]
    public void S24495_dropped_on_a_fences_title_bar_they_go_to_its_end()
    {
        var (view, fence, config) = Fenced("x", "y");
        Assert.Equal(1, DesktopPlacing.Place(view.Design, [Key("a"), Key("x")], (fence.X + (fence.W / 2), fence.Y + 0.002), fence.Id, Screen, Box, Make));
        Assert.Equal([Key("y"), Key("a"), Key("x")], config.Items);
    }

    [Fact]
    public void S24495_dropped_beside_its_fence_an_icon_leaves_it()
    {
        var (view, _, config) = Fenced("x", "y");
        Assert.Equal(0, DesktopPlacing.Place(view.Design, [Key("x")], (0.1, 0.8), null, Screen, Box, Make));
        Assert.Equal([Key("y")], config.Items);
        Assert.True(Holds(RectOf(view, "x"), 0.1, 0.8));
    }

    [Fact]
    public void S24495_a_paste_that_names_no_place_moves_nothing_the_view_shows()
    {
        var (view, fence, config) = Fenced("x");
        var a = new FracRect(0, 0, Box.W, Box.H);
        view.Add(Icon("a", a));

        Assert.Equal(1, DesktopPlacing.Place(view.Design, [Key("a"), Key("b"), Key("x")], null, null, Screen, Box, Make));
        Assert.Equal(a, RectOf(view, "a"));
        Assert.Equal([Key("x")], config.Items);
        Assert.NotNull(view.Design.Find("icon-b"));

        // Pasted into a fence, all are the fence's; what it holds keeps its place.
        Assert.Equal(1, DesktopPlacing.Place(view.Design, [Key("x"), Key("c"), Key("a")], null, fence.Id, Screen, Box, Make));
        Assert.Equal([Key("x"), Key("c"), Key("a")], config.Items);
    }
}
