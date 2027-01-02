using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-5551] [S-5552] [S-5562] [S-5563] [S-5570] The desktop's edges: Themia's lines in
/// the background menu, New ›'s rename, work areas that change, the icon
/// at each scale and the reading order.
/// </summary>
public sealed class DesktopEdgeTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private sealed class OtherConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new OtherConfig();
    }

    /// <summary>A display of 900 x 1100 DIPs: a 90 x 110 cell is 0.1 x 0.1 of it.</summary>
    private static readonly ScreenMetrics Screen = new(900, 1100);

    private static readonly SizeDip Cell = new(90, 110);

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Item(string name, double x, double y)
        => new() { Id = "w-" + name + "-" + Guid.NewGuid().ToString("n")[..6], Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(x, y, 0.1, 0.1) };

    /// <summary>Two displays: "main" shows Home, "side" shows Side.</summary>
    private static AppState TwoDisplays(out ViewState home, out ViewState side)
    {
        home = ViewState.Create("Home", GridGeometry.GridDims(Screen));
        side = ViewState.Create("Side", GridGeometry.GridDims(Screen));
        var state = new AppState { Views = [home, side], ActiveViewId = home.Id };
        state.MonitorViews["main"] = home.Id;
        state.MonitorViews["side"] = side.Id;
        return state;
    }

    private static IReadOnlyList<(WidgetInstance Widget, FracRect Rect)> Settle(AppState state, params DesktopShownView[] shown)
        => DesktopDisplays.Settle(state, shown, _ => Cell);

    // ---- [S-5548] [S-5551] [S-5552] the background menu ------------------------------------------

    /// <summary>The menu as a flat list: a command, a submenu's group, or null for a separator.</summary>
    private static object?[] Flat(IReadOnlyList<DesktopMenuEntry> menu)
        => [.. menu.Select(entry => entry.IsSeparator ? null : entry.Group is { } group ? group : (object?)entry.Command)];

    [Fact]
    public void S5548_the_background_menu_is_windows_elevens_with_themias_lines_where_an_apps_go()
    {
        var menu = DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true));

        Assert.Equal(
            [
                DesktopMenuGroup.View, DesktopMenuGroup.SortBy, DesktopMenuCommand.Refresh, null,
                DesktopMenuCommand.Paste, DesktopMenuCommand.PasteShortcut, DesktopMenuGroup.New, null,
                DesktopMenuCommand.DisplaySettings, DesktopMenuCommand.Personalise, DesktopMenuCommand.OpenInTerminal, null,
                DesktopMenuCommand.Peek, DesktopMenuCommand.EditMode, DesktopMenuCommand.AddWidget, DesktopMenuCommand.AddIcon, null,
                DesktopMenuCommand.ShowMoreOptions,
            ],
            Flat(menu));
        Assert.Equal(
            [DesktopMenuCommand.NewFolder, DesktopMenuCommand.NewShortcut],
            menu.Single(entry => entry.Group == DesktopMenuGroup.New).Children.Select(child => child.Command!.Value));
    }

    [Fact]
    public void S24959_find_icon_stands_before_refresh_while_there_are_several_views()
    {
        var menu = Flat(DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: false, HasTerminal: false, ManyViews: true)));

        Assert.Equal([DesktopMenuGroup.View, DesktopMenuGroup.SortBy, DesktopMenuCommand.FindIcon, DesktopMenuCommand.Refresh, null], menu[..5]);
    }

    [Fact]
    public void S5548_paste_is_there_only_with_files_on_the_clipboard_and_the_terminal_only_where_it_is_installed()
    {
        var menu = DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: false, HasTerminal: false));

        Assert.Equal(
            [
                DesktopMenuGroup.View, DesktopMenuGroup.SortBy, DesktopMenuCommand.Refresh, null,
                DesktopMenuGroup.New, null,
                DesktopMenuCommand.DisplaySettings, DesktopMenuCommand.Personalise, null,
                DesktopMenuCommand.Peek, DesktopMenuCommand.EditMode, DesktopMenuCommand.AddWidget, DesktopMenuCommand.AddIcon, null,
                DesktopMenuCommand.ShowMoreOptions,
            ],
            Flat(menu));
    }

    [Fact]
    public void S5548_S13103_no_background_menu_has_two_separators_in_a_row_or_one_at_an_end_and_undo_only_with_a_file_step()
    {
        foreach (var clipboard in new[] { true, false })
        {
            foreach (var terminal in new[] { true, false })
            {
                foreach (var undo in new DesktopUndoName?[] { null, DesktopUndoName.Delete })
                {
                    var menu = DesktopBackground.Menu(new DesktopBackgroundFacts(clipboard, terminal, Undo: undo));

                    Assert.False(menu[0].IsSeparator);
                    Assert.False(menu[^1].IsSeparator);
                    Assert.DoesNotContain(Enumerable.Range(1, menu.Count - 1), i => menu[i].IsSeparator && menu[i - 1].IsSeparator);
                    Assert.Equal(DesktopMenuCommand.ShowMoreOptions, menu[^1].Command);

                    // [S-13103] Explorer's Undo line while Ctrl+Z would take back a file step of the desktop, else none.
                    Assert.Equal(undo is null ? 0 : 1, menu.Count(line => line.Command == DesktopMenuCommand.Undo));
                }
            }
        }
    }

    [Fact]
    public void S5551_S24160_themias_lines_are_the_way_into_edit_mode_then_add_widget_and_add_icon_between_windows_lines_and_show_more_options()
    {
        var menu = Flat(DesktopBackground.Menu(new DesktopBackgroundFacts(true, true)));
        var at = Array.IndexOf(menu, DesktopMenuCommand.Peek);

        Assert.Equal([null, DesktopMenuCommand.Peek, DesktopMenuCommand.EditMode, DesktopMenuCommand.AddWidget, DesktopMenuCommand.AddIcon, null, DesktopMenuCommand.ShowMoreOptions], menu[(at - 1)..]);
    }

    [Fact]
    public void S5552_a_command_beside_new_folder_is_one_of_news()
    {
        Assert.True(DesktopBackground.IsNewCommand([null, "NewFolder", ".txt"]));
        Assert.True(DesktopBackground.IsNewCommand(["newfolder"]));
        Assert.False(DesktopBackground.IsNewCommand(["paste", "display"]));
        Assert.False(DesktopBackground.IsNewCommand(null));
    }

    [Fact]
    public void S5552_news_hint_renames_the_first_arrival_it_lands_only()
    {
        var landings = new DesktopLandings();
        landings.Expect(new DesktopLandingHint("home", 0.5, 0.5, [], Renames: true));

        var spots = landings.Place([File("New folder"), File("other.txt")]);

        Assert.True(spots[0]!.Value.Renames);
        Assert.False(spots[1]!.Value.Renames);
        Assert.Null(landings.Pending);
    }

    [Fact]
    public void S5552_a_paste_or_a_drop_renames_nothing()
    {
        var landings = new DesktopLandings();
        landings.Expect(new DesktopLandingHint("home", 0.5, 0.5, ["a.txt"]));

        Assert.False(landings.Place([File("a.txt")])[0]!.Value.Renames);
    }

    // ---- [S-5562] the work area ----------------------------------------------------------------

    [Fact]
    public void S5562_a_taskbar_that_now_covers_an_item_stores_nothing()
    {
        var state = TwoDisplays(out var home, out _);
        var low = Item("a.txt", 0, 0.9);
        var other = new WidgetInstance { Id = "clock", Config = new OtherConfig(), Rect = new FracRect(0.5, 0.85, 0.3, 0.15) };
        home.AddRange([low, other]);

        // The taskbar now takes the bottom tenth: the display shows the view scaled clear of it ([S-20896]).
        var shrunk = new ScreenMetrics(900, 1100) { Allowed = new FracRect(0, 0, 1, 0.9) };
        var plan = Settle(state, new DesktopShownView(home.Design, shrunk));

        Assert.Empty(plan);
        Assert.Equal((0, 0.9), (low.Rect.X, low.Rect.Y));
        Assert.Equal(new FracRect(0.5, 0.85, 0.3, 0.15), other.Rect);
    }

    [Fact]
    public void S5562_a_work_area_that_grows_moves_nothing()
    {
        var state = TwoDisplays(out var home, out _);
        var item = Item("a.txt", 0.3, 0.4);
        home.Add(item);

        var plan = Settle(state, new DesktopShownView(home.Design, Screen));

        Assert.Empty(plan);
        Assert.Equal(new FracRect(0.3, 0.4, 0.1, 0.1), item.Rect);
    }

    // ---- [S-5563] the icon at each scale -------------------------------------------------------

    [Theory]
    [InlineData(48, 1.0, 48, DesktopIconList.ExtraLarge)]
    [InlineData(48, 1.25, 60, DesktopIconList.Jumbo)]
    [InlineData(48, 1.5, 72, DesktopIconList.Jumbo)]
    [InlineData(48, 2.0, 96, DesktopIconList.Jumbo)]
    [InlineData(32, 1.5, 48, DesktopIconList.ExtraLarge)]
    [InlineData(16, 0, 16, DesktopIconList.ExtraLarge)]
    public void S5563_an_icon_takes_the_pixels_of_its_displays_scale_from_the_list_that_has_them(double dip, double scale, int pixels, DesktopIconList list)
    {
        Assert.Equal(pixels, DesktopIconPixels.For(dip, scale));
        Assert.Equal(list, DesktopIconPixels.ListFor(pixels, DesktopIconPixels.ExtraLarge));
    }

    [Theory]
    [InlineData(2, 2, 0)] // a shortcut: the shell's arrow is never drawn (WR-104)
    [InlineData(0, 2, 0)] // a shortcut not on disk gets no arrow made up for it
    [InlineData(3, 3, 0)] // the arrow is the system's link overlay, whatever its number
    [InlineData(2, 3, 2)] // another overlay that is not the link's stays
    [InlineData(1, 2, 1)] // a share stays
    [InlineData(9, 2, 9)] // a sync engine's state stays
    [InlineData(16, 2, 0)] // out of the image list's 1..15
    public void S5512_a_desktop_icon_draws_its_overlay_but_never_the_shortcut_arrow(int shell, int link, int drawn)
    {
        Assert.Equal(drawn, DesktopIconOverlay.Drawn(shell, link));
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(5, 5)]
    [InlineData(-1, DesktopIconOverlay.ShellLink)] // the system did not answer
    [InlineData(0, DesktopIconOverlay.ShellLink)]
    [InlineData(16, DesktopIconOverlay.ShellLink)]
    public void S5512_the_shortcut_arrow_is_the_systems_link_overlay(int asked, int link)
    {
        Assert.Equal(link, DesktopIconOverlay.Link(asked));
    }

    [Fact]
    public void S5563_a_jumbo_image_that_is_only_a_small_icon_in_a_corner_is_drawn_from_the_extra_large_list()
    {
        const int Side = 256;
        var small = new byte[Side * Side * 4];
        for (var y = 0; y < 48; y++)
        {
            for (var x = 0; x < 48; x++)
            {
                small[((y * Side) + x) * 4 + 3] = 255;
            }
        }

        Assert.True(DesktopIconPixels.HoldsOnlySmallImage(small, Side, Side, 48));

        var large = (byte[])small.Clone();
        large[((200 * Side) + 200) * 4 + 3] = 255;
        Assert.False(DesktopIconPixels.HoldsOnlySmallImage(large, Side, Side, 48));

        // An extra-large image is never "too small" for itself.
        Assert.False(DesktopIconPixels.HoldsOnlySmallImage(new byte[48 * 48 * 4], 48, 48, 48));
    }

    private static byte[] Square(int side, int drawn)
    {
        var bgra = new byte[side * side * 4];
        for (var y = 0; y < drawn; y++)
        {
            for (var x = 0; x < drawn; x++)
            {
                bgra[((y * side) + x) * 4 + 3] = 255;
            }
        }

        return bgra;
    }

    [Fact]
    public void S13016_at_150_percent_the_extra_large_list_is_72_and_a_jumbo_holding_only_it_is_drawn_from_it()
    {
        // The owner's proCertum, Questa FSE and SimplySign shortcuts (2026-11-19): no image above 48 of their own, so the
        // jumbo list holds the 72-pixel extra-large image in its corner; measured against 48 it looked large and the icon
        // was drawn at 72/256 of its box, a tiny picture over an empty square.
        var jumbo = Square(256, 72);
        Assert.True(DesktopIconPixels.HoldsOnlySmallImage(jumbo, 256, 256, 72));
        Assert.False(DesktopIconPixels.HoldsOnlySmallImage(Square(256, 200), 256, 256, 72));

        // A 72-pixel icon on that display comes from the extra-large list itself; 96 is the jumbo list's.
        Assert.Equal(DesktopIconList.ExtraLarge, DesktopIconPixels.ListFor(72, 72));
        Assert.Equal(DesktopIconList.Jumbo, DesktopIconPixels.ListFor(96, 72));

        // A side the shell did not give counts as 48.
        Assert.Equal(DesktopIconList.Jumbo, DesktopIconPixels.ListFor(72, 0));
    }

    // ---- [S-5570] the reading order -------------------------------------------------------------

    [Fact]
    public void S5570_a_screen_reader_hears_an_items_place_in_the_desktops_order()
    {
        DesktopBox[] boxes = [new(Desk + "b", 0, 0, 110, 90, 110), new(Desk + "a", 0, 0, 0, 90, 110), new(Desk + "z", 1, 2000, 0, 90, 110)];
        var ordered = DesktopNav.Order(boxes);

        Assert.Equal((1, 3), DesktopNav.PositionOf(ordered, Desk + "A"));
        Assert.Equal((2, 3), DesktopNav.PositionOf(ordered, Desk + "b"));
        Assert.Equal((3, 3), DesktopNav.PositionOf(ordered, Desk + "z"));
        Assert.Null(DesktopNav.PositionOf(ordered, Desk + "gone"));
    }

    [Fact]
    public void S24803_view_shows_desktop_icons_checked_while_the_display_does()
    {
        var state = TwoDisplays(out var home, out _);
        DesktopMenuEntry Line() => DesktopBackground.Menu(DesktopBackgroundFacts.Of(state, home, "main", false, false))
            .Single(entry => entry.Group == DesktopMenuGroup.View).Children.Single(child => child.Command == DesktopMenuCommand.ShowIcons);

        Assert.True(Line().Checked);
        DesktopViews.ShowIcons(state, "main", on: false);
        Assert.False(Line().Checked);
    }
}
