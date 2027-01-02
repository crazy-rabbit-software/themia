using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23203]..[S-23210] The desktop's rename from the second click to the undo, and what a paste beside the file itself is.</summary>
public sealed class DesktopRenameFlowTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static DesktopSelection Laid(params string[] names)
    {
        var selection = new DesktopSelection();
        selection.SetLayout([.. names.Select((name, row) => new DesktopBox(Desk + name, 0, 0, row * 110, 90, 110))], DesktopRename.FileName);
        return selection;
    }

    private static DesktopItem Item(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Icon(string name) => new() { Id = name + "-icon", Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(0, 0, 0.1, 0.1) };

    private static AppState StateWith(params WidgetInstance[] icons)
    {
        var view = ViewState.Create("Home");
        foreach (var icon in icons)
        {
            view.Add(icon);
        }

        return new AppState { Views = [view], ActiveViewId = view.Id };
    }

    [Fact]
    public void S23203_a_new_name_takes_the_selection_only_while_the_user_stays()
    {
        var stays = Laid("a", "b");
        stays.SelectWhenShown(Desk + "new");
        stays.SetLayout([new DesktopBox(Desk + "new", 0, 0, 0, 90, 110), new DesktopBox(Desk + "b", 0, 0, 110, 90, 110)], DesktopRename.FileName);
        Assert.Equal([Desk + "new"], stays.Selected);

        var went = Laid("a", "b");
        went.SelectWhenShown(Desk + "new");
        went.Press(Desk + "b", ctrl: false, shift: false);
        went.Release(Desk + "b");
        went.SetLayout([new DesktopBox(Desk + "new", 0, 0, 0, 90, 110), new DesktopBox(Desk + "b", 0, 0, 110, 90, 110)], DesktopRename.FileName);
        Assert.Equal([Desk + "b"], went.Selected);
    }

    [Fact]
    public void S23204_only_a_plain_click_on_the_one_icon_selected_on_an_active_desktop_is_a_second_click()
    {
        var selection = Laid("a", "b");
        bool Click(string name, bool ctrl = false, bool shift = false, bool active = true)
        {
            selection.Press(Desk + name, ctrl, shift, active);
            return selection.Release(Desk + name);
        }

        Assert.False(Click("a"));
        Assert.True(Click("a"));
        Assert.False(Click("a", active: false));
        Assert.False(Click("a", shift: true));
        Assert.False(Click("b"));
        Assert.False(Click("a", ctrl: true));
        Assert.False(Click("a"));

        // A drag from the press is no click.
        Assert.True(Click("a"));
        selection.Press(Desk + "a", ctrl: false, shift: false, active: true);
        selection.CancelPress();
        Assert.False(selection.Release(Desk + "a"));
    }

    [Fact]
    public void S23205_a_change_of_case_alone_is_read_off_the_listing_and_keeps_the_icon()
    {
        var state = StateWith(Icon("readme.txt"));
        state.Desktop.Known = [Desk + "readme.txt"];

        var plan = DesktopReconcile.Plan(state, [Item("ReadMe.txt")], []);

        Assert.Equal([(Desk + "readme.txt", Desk + "ReadMe.txt")], plan.Renames);
        Assert.Empty(plan.Gone);
        Assert.Empty(plan.Arrivals);
        Assert.True(plan.Changes(state));
        DesktopReconcile.Apply(state, plan, new ScreenMetrics(1000, 800), _ => new SizeDip(90, 100), (item, rect) => throw new InvalidOperationException(item.Name));
        Assert.Equal(Desk + "ReadMe.txt", Assert.IsType<DeskIconFake>(Assert.Single(state.Views[0].Widgets).Config).Item);
        Assert.False(DesktopReconcile.Plan(state, [Item("ReadMe.txt")], []).Changes(state));
    }

    [Fact]
    public void S23205_a_change_of_case_alone_is_undone_and_redone()
    {
        var step = DesktopFileUndo.Renamed([(Desk + "readme", Desk + "ReadMe")])!;
        static bool There(string path) => string.Equals(path, Desk + "readme", StringComparison.OrdinalIgnoreCase);

        Assert.Equal([new DesktopFileAction(DesktopFileOp.Rename, Desk + "ReadMe", Name: "readme")], DesktopFileUndo.Undo(step, There).Actions);
        Assert.Equal([new DesktopFileAction(DesktopFileOp.Rename, Desk + "readme", Name: "ReadMe")], DesktopFileUndo.Redo(step, There).Actions);
    }

    [Fact]
    public void S23206_tab_goes_to_the_next_icon_that_can_be_renamed_and_shift_tab_back()
    {
        string[] order = ["a", "bin", "b", "c"];
        string? Next(string key, bool back) => DesktopRename.Neighbour(order, key, back, k => k != "bin");

        Assert.Equal("b", Next("a", back: false));
        Assert.Equal("a", Next("b", back: true));
        Assert.Equal("b", Next("C", back: true));
        Assert.Null(Next("c", back: false));
        Assert.Null(Next("a", back: true));
        Assert.Null(Next("gone", back: false));
    }

    [Fact]
    public void S23206_the_renames_one_read_hears_are_one_step()
    {
        var step = DesktopFileUndo.Renamed([(Desk + "a", Desk + "x"), (Desk + "b", Desk + "y")])!;

        Assert.Equal([new DesktopFileChange(Desk + "a", Desk + "x"), new DesktopFileChange(Desk + "b", Desk + "y")], step.Changes);
    }

    [Fact]
    public void S23208_a_rename_heard_while_a_read_runs_goes_with_it_and_with_the_next()
    {
        var heard = new DesktopRenamesHeard();
        heard.Add("a", "b");
        heard.Begin();
        heard.Add("c", "d");

        Assert.Equal([("a", "b"), ("c", "d")], heard.Take());
        heard.Begin();
        Assert.Equal([("c", "d")], heard.Take());
        heard.Begin();
        Assert.Empty(heard.Take());
    }

    [Fact]
    public void S23208_a_rename_of_themias_own_is_known_before_it_is_done_and_forgotten_when_refused()
    {
        var heard = new DesktopRenamesHeard();
        heard.Expect("a", "b");
        heard.Expect("c", "d");
        heard.Begin();
        Assert.Equal([("a", "b"), ("c", "d")], heard.Take());

        heard.Settle("a", "b", went: true);
        heard.Settle("c", "d", went: false);
        heard.Begin();
        Assert.Equal([("a", "b")], heard.Take());
        heard.Begin();
        Assert.Empty(heard.Take());
    }

    [Fact]
    public void S5584_an_own_icons_rename_is_undone_and_redone_by_its_step()
    {
        var own = new DeskIconFake { Target = "https://example.com/" };
        var state = StateWith(new WidgetInstance { Id = "own", Config = own, Rect = new FracRect(0, 0, 0.1, 0.1) });
        var before = own.OwnName;
        own.RenameOwn("My site");
        var step = new OwnIconNameStep("own", before, own.OwnName);

        Assert.True(step.Apply(state, undo: true));
        Assert.Equal(before, own.OwnName);
        Assert.True(step.Apply(state, undo: false));
        Assert.Equal("My site", own.OwnName);
        Assert.False(new OwnIconNameStep("gone", "a", "b").Apply(state, undo: true));
    }

    [Theory]
    [InlineData("Notes - Copy.txt", "Notes.txt")]
    [InlineData("Notes - Kopie (2).txt", "Notes.txt")]
    [InlineData("Notes (2).txt", "Notes.txt")]
    [InlineData("Folder.with.dots - Copy", "Folder.with.dots")]
    [InlineData("Notes 2026 - Copy.txt", "Notes 2026.txt")]
    [InlineData("Notes.pdf", null)]
    [InlineData("Notes - Copy.pdf", null)]
    [InlineData("Notes and more.txt", null)]
    [InlineData("Notes.txt", null)]
    public void S23210_a_copy_is_known_by_the_name_windows_gives_it(string arrived, string? source)
        => Assert.Equal(source, DesktopLandings.CopiedFrom(arrived, ["Notes.txt", "Notes 2026.txt", "Folder.with.dots"]));

    [Fact]
    public void S23210_a_paste_beside_the_file_itself_lands_at_its_point_and_is_one_step()
    {
        var landings = new DesktopLandings();
        landings.Expect(new DesktopLandingHint("home", 0.5, 0.5, ["Notes.txt"]) { Undo = DesktopFileUndoKind.Copy, Sources = [Desk + "Notes.txt"] });

        var spot = Assert.Single(landings.Place([Item("Notes - Copy.txt")]));

        Assert.Equal((0.5, 0.5), (spot!.Value.X, spot.Value.Y));
        Assert.Null(landings.Pending);
        var step = DesktopFileUndo.Record(DesktopFileUndoKind.Copy, [Desk + "Notes - Copy.txt"], [Desk + "Notes.txt"])!;
        Assert.Equal([new DesktopFileChange(Desk + "Notes.txt", Desk + "Notes - Copy.txt")], step.Changes);
        Assert.Equal([new DesktopFileAction(DesktopFileOp.Recycle, Desk + "Notes - Copy.txt")], DesktopFileUndo.Undo(step, _ => true).Actions);
    }
}

/// <summary>[S-23741] [S-23743] [S-23744] The desktop's keys, several renamed at once and a thumbnail's mark, as Explorer's.</summary>
public sealed class DesktopParityRulesTests
{
    private static DesktopItem Item(string name, DesktopItemKind kind = DesktopItemKind.File) => new(@"C:\d\" + name, name, kind);

    [Fact]
    public void S23744_several_take_the_name_typed_numbered_each_with_its_extension()
    {
        var (a, b, folder) = (Item("a.txt"), Item("b.log"), Item("v1.2", DesktopItemKind.Folder));

        Assert.Equal(
            [(a.Key, "Trip (1).txt"), (b.Key, "Trip (3).log"), (folder.Key, "Trip (4)")],
            DesktopRename.Several(a, [b, folder], "Trip.txt", [a, b, folder, Item("Trip (2).log")]));
        Assert.Equal([(folder.Key, "v2.0 (1)"), (a.Key, "v2.0 (2).txt")], DesktopRename.Several(folder, [a], "v2.0", [a, folder]));
    }

    [Theory]
    [InlineData(0x44, false, true, WidgetKey.DeleteFile)]
    [InlineData(0x52, false, true, WidgetKey.Refresh)]
    [InlineData(0x46, false, true, WidgetKey.Find)]
    [InlineData(0x2D, false, true, WidgetKey.Copy)]
    [InlineData(0x2D, true, false, WidgetKey.Paste)]
    public void S23743_explorers_other_chords_are_the_desktops(int key, bool shift, bool ctrl, WidgetKey expected)
    {
        Assert.Equal(expected, WidgetKeys.FromVirtualKey(key, shift, ctrl, alt: false));
        Assert.Null(WidgetKeys.FromVirtualKey(key, shift: false, ctrl: false, alt: false));
    }

    [Fact]
    public void S23741_an_overlay_lies_over_the_thumbnail_centred_on_its_square()
    {
        // 2 x 1, both white, on a square of 2; the overlay's lower left quarter is opaque black.
        byte[] picture = [255, 255, 255, 255, 255, 255, 255, 255];
        var overlay = new byte[16];
        overlay[11] = 255;

        var drawn = DesktopIconOverlay.OnThumbnail(picture, 2, 1, overlay, 2);

        Assert.Equal([255, 255, 255, 255, 255, 255, 255, 255, 0, 0, 0, 255, 0, 0, 0, 0], drawn);
    }
}
