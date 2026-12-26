using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-5593]..[S-5596] [S-5610] [S-2343] The desktop's view settings (its icon size and cell, Auto
/// arrange, Align to grid, the remembered sort), a desktop icon's tip, and the selection's page held
/// back while a drag runs.
/// </summary>
public sealed class DesktopViewTests
{
    // ---- [S-5593] the icon size and its cell -------------------------------------------------------

    [Theory]
    [InlineData(DesktopIconSize.Large, 96, 124, 148)]
    [InlineData(DesktopIconSize.Medium, 48, 76, 100)]
    [InlineData(DesktopIconSize.Small, 32, 60, 84)]
    public void S5593_each_size_has_explorers_icon_and_a_cell_that_grows_with_it(DesktopIconSize size, double icon, double width, double height)
    {
        Assert.Equal(icon, DesktopCell.Icon(size));
        Assert.Equal(new SizeDip(width, height), DesktopCell.Size(size, DesktopIconLayout.Below, 2));
        Assert.Equal(new SizeDip(width, height), DesktopCell.Grid(size, DesktopIconLayout.Below));

        // One name line less is one 16-DIP line less, at every size; the room round the icon never changes.
        Assert.Equal(new SizeDip(width, height - 16), DesktopCell.Size(size, DesktopIconLayout.Below, 1));
        Assert.Equal(icon + 3 + 2 + 32 + 1, DesktopCell.HighlightHeight(size, 32));
        Assert.Equal(width - DesktopCell.NameApart, DesktopCell.NameWidth(size, DesktopIconLayout.Below, 0));
        Assert.Equal(new DesktopCellFit(icon, 2), DesktopCell.Fit(size, DesktopIconLayout.Below, 5));
    }

    [Theory]
    [InlineData(DesktopIconSize.Large, 1.0, 96)]
    [InlineData(DesktopIconSize.Large, 1.5, 144)]
    [InlineData(DesktopIconSize.Large, 2.0, 192)]
    [InlineData(DesktopIconSize.Small, 1.0, 32)]
    [InlineData(DesktopIconSize.Small, 1.5, 48)]
    [InlineData(DesktopIconSize.Medium, 1.5, 72)]
    public void S5593_the_icon_is_asked_of_the_shell_at_the_displays_own_pixels(DesktopIconSize size, double scale, int pixels)
        => Assert.Equal(pixels, DesktopIconPixels.For(DesktopCell.Icon(size), scale));

    [Fact]
    public void S5593_the_wheel_steps_one_size_and_stops_at_the_ends()
    {
        Assert.Equal(DesktopIconSize.Large, DesktopCell.Step(DesktopIconSize.Medium, 120));
        Assert.Equal(DesktopIconSize.Small, DesktopCell.Step(DesktopIconSize.Medium, -120));
        Assert.Equal(DesktopIconSize.Medium, DesktopCell.Step(DesktopIconSize.Small, 1));
        Assert.Equal(DesktopIconSize.Large, DesktopCell.Step(DesktopIconSize.Large, 360));
        Assert.Equal(DesktopIconSize.Small, DesktopCell.Step(DesktopIconSize.Small, -1));
        Assert.Equal(DesktopIconSize.Medium, DesktopCell.Step(DesktopIconSize.Medium, 0));
    }

    // ---- the settings as stored --------------------------------------------------------------------

    [Fact]
    public void S5593_S13970_a_new_view_has_medium_icons_with_the_text_below_sorted_by_name()
    {
        Assert.Equal(new DesktopLook(DesktopIconSize.Medium, DesktopIconLayout.Below), ViewState.Create("New").IconLook);
        Assert.Equal(DesktopLook.Default, ViewState.Create("New").IconLook);
        Assert.Equal(DesktopSortBy.Name, new AppState().Desktop.Sort);
    }

    [Fact]
    public void S5593_S5596_S13970_a_number_that_names_no_size_layout_or_sort_is_repaired_to_the_default()
    {
        var state = AppState.CreateDefault();
        state.Views[0].IconLook = new DesktopLook((DesktopIconSize)42, (DesktopIconLayout)42);
        state.Desktop.Sort = (DesktopSortBy)42;

        var repairs = StateRepair.Repair(state);

        Assert.Equal(DesktopLook.Default, state.Views[0].IconLook);
        Assert.Equal(DesktopSortBy.Name, state.Desktop.Sort);
        Assert.Contains(repairs, r => r.Contains("desktop icon size", StringComparison.Ordinal));
        Assert.Contains(repairs, r => r.Contains("desktop icon layout", StringComparison.Ordinal));
        Assert.Contains(repairs, r => r.Contains("desktop sort", StringComparison.Ordinal));
    }

    // ---- [S-24430] [S-24431] a look a view -----------------------------------------------------------

    private static readonly ScreenMetrics Screen = new(1920, 1080);

    /// <summary>A view of three icons in a column, one of them in a fence, as the host leaves it after a change.</summary>
    private static ViewState Iconic(string name)
    {
        var view = ViewState.Create(name, GridGeometry.GridDims(Screen));
        var (w, h) = DesktopGrid.IconSize(DesktopLook.Default.Cell, Screen);
        for (var i = 0; i < 3; i++)
        {
            view.Add(new WidgetInstance { Id = $"{name}-{i}", Config = new DeskIconFake { Item = $@"C:\Desk\{i}.txt" }, Rect = GridGeometry.Settle(new FracRect(0.01, 0.02 + (i * h), w, h), Screen) });
        }

        view.Add(new WidgetInstance { Id = $"{name}-fence", Config = new FenceFake { Items = { @"C:\Desk\2.txt" } }, Rect = GridGeometry.Settle(new FracRect(0.5, 0.1, 0.3, 0.4), Screen) });
        Settled(view);
        return view;
    }

    /// <summary>What follows every change of the state for a view: its icons re-laid for its look, then dressed in it.</summary>
    private static bool Settled(ViewState view)
    {
        var followed = DesktopViews.FollowLook(view, new ArrangementMetrics(Screen, 1, true));
        DesktopFences.Dress(view);
        return followed;
    }

    private static DesktopLook LookOf(ViewState view, int icon) => DesktopLook.Of((IDesktopItemConfig)view.Design.Find($"{view.Name}-{icon}")!.Config);

    [Fact]
    public void S24430_S24431_one_views_icons_take_another_look_and_box_and_the_other_views_do_not()
    {
        var (work, home) = (Iconic("work"), Iconic("home"));
        var before = home.Design.Widgets.Select(w => w.Rect).ToList();
        Assert.False(Settled(work));

        work.IconLook = new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside);
        Assert.True(Settled(work));
        Assert.False(Settled(home));

        // The free icons are drawn in it, in its box, none over another.
        var box = DesktopGrid.IconSize(work.IconLook.Cell, Screen);
        var free = Enumerable.Range(0, 2).Select(i => work.Design.Find($"work-{i}")!.Rect).ToList();
        Assert.All(free, r => Assert.Equal((box.W, box.H), (r.W, r.H)));
        Assert.True(free[0].Bottom <= free[1].Y + 1e-9 || free[0].Right <= free[1].X + 1e-9);
        Assert.Equal((work.IconLook, work.IconLook), (LookOf(work, 0), LookOf(work, 1)));

        // [S-19950] The one the fence holds keeps the fence's; the other view is as it was.
        Assert.Equal(DesktopLook.Of(new FenceFake()), LookOf(work, 2));
        Assert.Equal(before, home.Design.Widgets.Select(w => w.Rect));
        Assert.Equal(DesktopLook.Default, LookOf(home, 0));
    }

    [Fact]
    public void S24431_nothing_is_laid_on_a_display_not_settled_and_it_follows_once_it_is()
    {
        var work = Iconic("work");
        work.IconSize = DesktopIconSize.Large;
        Assert.False(DesktopViews.FollowLook(work, new ArrangementMetrics(Screen, 1, false)));
        Assert.True(Settled(work));
    }

    // ---- [S-2343] the selection's page and a drag ---------------------------------------------------

    [Theory]
    [InlineData("a", "a", true, true)]    // a move, a resize, a change of the widget: its page stands
    [InlineData("a", "b", true, false)]   // another widget selected: closed, and nothing opens for it
    [InlineData("a", "a,b", true, false)] // one more selected
    [InlineData("a", "", false, false)]   // nothing selected here any more
    [InlineData(null, "a", true, false)]
    public void S2343_an_open_page_stands_for_the_selection_it_was_opened_for_alone(string? openedFor, string selection, bool shows, bool stands)
        => Assert.Equal(stands, SelectionPage.Stands(openedFor, selection, shows));

    // ---- [S-5610] the tip ---------------------------------------------------------------------------

    private static readonly DateTime Written = new(2026, 11, 14, 10, 42, 0);

    private static DesktopItem Item(string name, DesktopItemKind kind) => new(@"C:\Users\a\Desktop\" + name, name, kind);

    [Fact]
    public void S5610_a_file_says_its_type_its_size_and_when_it_was_modified()
    {
        var tip = DesktopTip.Item(Locale.En, Item("Budget.xlsx", DesktopItemKind.File), new DesktopItemFacts("Microsoft Excel Worksheet", 2048, Written, Written), nameCut: false);

        var lines = tip!.Split('\n');
        Assert.Equal(3, lines.Length);
        Assert.Equal("Type: Microsoft Excel Worksheet", lines[0]);
        Assert.StartsWith("Size: ", lines[1], StringComparison.Ordinal);
        Assert.Contains("2", lines[1], StringComparison.Ordinal);
        Assert.StartsWith("Date modified: ", lines[2], StringComparison.Ordinal);
        Assert.Contains("2026", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void S5610_a_folder_says_when_it_was_made_and_nothing_of_a_size()
    {
        var tip = DesktopTip.Item(Locale.En, Item("Projects", DesktopItemKind.Folder), new DesktopItemFacts(null, null, Written, Written), nameCut: false);

        Assert.StartsWith("Date created: ", tip, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', tip!);
    }

    [Fact]
    public void S5610_a_shortcut_says_where_it_points_as_explorer_writes_it()
    {
        var facts = new DesktopItemFacts("Shortcut", 1204, Written, Written, @"C:\Program Files\Planner\Planner.exe");

        Assert.Equal(@"Location: Planner.exe (C:\Program Files\Planner)", DesktopTip.Item(Locale.En, Item("Planner.lnk", DesktopItemKind.Shortcut), facts, nameCut: false));

        // A link whose target is not known says what a file says.
        var plain = DesktopTip.Item(Locale.En, Item("Site.url", DesktopItemKind.Shortcut), facts with { LinkTarget = null }, nameCut: false);
        Assert.StartsWith("Type: Shortcut", plain, StringComparison.Ordinal);
    }

    [Fact]
    public void S5610_there_is_no_tip_while_the_name_is_whole_and_there_is_nothing_more_to_say()
    {
        // Not read yet, a shell item (no file), and an own icon whose name is its place.
        Assert.Null(DesktopTip.Item(Locale.En, Item("Budget.xlsx", DesktopItemKind.File), null, nameCut: false));
        Assert.Null(DesktopTip.Item(Locale.En, new DesktopItem("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "This PC", DesktopItemKind.ShellItem), new DesktopItemFacts("x", 1, Written, Written), nameCut: false));
        Assert.Null(DesktopTip.Own(Locale.En, "Documents", LaunchTargets.Classify("shell:Personal"), nameCut: false));
        Assert.Null(DesktopTip.Own(Locale.En, "Anything", default, nameCut: false));
    }

    [Fact]
    public void S5610_a_name_cut_short_leads_the_tip_in_full()
    {
        Assert.Equal("A very long name of a file.txt", DesktopTip.Item(Locale.En, Item("A very long name of a file.txt", DesktopItemKind.File), null, nameCut: true));
        Assert.Equal("My papers of the year\nLocation: Documents", DesktopTip.Own(Locale.En, "My papers of the year", LaunchTargets.Classify("shell:Personal"), nameCut: true));
    }

    [Theory]
    [InlineData("shell:Personal", "Location: Documents")]
    [InlineData("shell:RecycleBinFolder", "Location: Recycle Bin")]
    [InlineData("ms-settings:display", "Location: Display")]
    [InlineData("https://example.com/a", "Location: https://example.com/a")]
    [InlineData(@"C:\Tools\run.exe", @"Location: run.exe (C:\Tools)")]
    [InlineData(@"D:\run.exe", @"Location: run.exe (D:\)")]
    public void S5610_an_own_icon_says_its_location_by_name_never_a_raw_shell_or_settings_string(string target, string tip)
    {
        var said = DesktopTip.Own(Locale.En, "Mine", LaunchTargets.Classify(target), nameCut: false);

        Assert.Equal(tip, said);
        Assert.DoesNotContain("shell:", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ms-settings:", said, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void S5610_a_windows_location_with_no_name_of_its_own_says_nothing()
    {
        // Regression: the tip was the raw target under the name ("shell:Personal").
        Assert.Null(DesktopTip.Own(Locale.En, "Mine", LaunchTargets.Classify("shell:AppsFolder"), nameCut: false));
        Assert.Null(DesktopTip.Place(Locale.En, LaunchTargets.Classify("shell:::{645FF040-5081-101B-9F08-00AA002F954E}")));
    }
}
