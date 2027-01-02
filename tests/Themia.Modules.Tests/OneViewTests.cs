using System.Runtime.CompilerServices;
using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24950]..[S-24958] One desktop icon, one view, with the real widgets: undo and redo across views, and a layout written by 2.5.0.</summary>
public sealed class OneViewTests : IDisposable
{
    private static readonly ScreenMetrics Screen = new(1920, 1080);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-one-view-" + Guid.NewGuid().ToString("N"));

    public OneViewTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    /// <summary>
    /// [S-24957] <c>Fixtures/state-2.5.0.json</c> is frozen: never edit or regenerate it. Written on 2027-01-02 by the code of the tag
    /// v2.5.0 itself, checked out and built: three views, every desktop item on each of them, a fence on the first and two on the last.
    /// </summary>
    private static string Fixture([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-2.5.0.json");

    private static AppState Load() => StateDocument.Parse(File.ReadAllText(Fixture())).State!;

    private static string NameOf(string key) => DesktopItemKeys.FallbackName(key);

    /// <summary>Each item and where it is: "home", or "home/office" in a fence.</summary>
    private static SortedDictionary<string, string> Places(AppState state)
    {
        var places = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var view in state.Views)
        {
            foreach (var key in DesktopViews.Shown(view))
            {
                places.Add(NameOf(key), DesktopFences.Holding(view.Arrangement, key) is { } fence ? $"{view.Id}/{fence.Widget.Id}" : view.Id);
            }
        }

        return places;
    }

    private static string KeyOf(AppState state, string name) => state.Desktop.Known.Single(k => NameOf(k) == name);

    [Fact]
    public void S24957_a_layout_of_2_5_0_keeps_icons_in_their_fences_and_the_rest_on_the_main_display()
    {
        var state = Load();
        Assert.True(DesktopHomes.Doubled(state));
        var known = state.Desktop.Known.ToList();
        var widgets = state.Views.SelectMany(v => v.Widgets).Where(w => w.Config is not IDesktopItemConfig { Item.Length: > 0 }).Select(w => w.Id).ToList();

        Assert.True(DesktopHomes.Follow(state, null, "home") > 0);

        var places = Places(state);
        Assert.Equal(known.Count, places.Count);
        Assert.Equal("home/office", places["Budget.xlsx"]);
        Assert.Equal("home/office", places["Plan.docx"]);
        Assert.Equal("play/media", places["Holiday.jpg"]);
        Assert.Equal("play/media", places["Song.mp3"]);
        Assert.Equal("play/papers", places["Invoice.pdf"]);
        Assert.Equal("home", places["Notes.txt"]);
        Assert.Equal(2, places.Values.Count(v => v == "home"));
        Assert.Equal(widgets, state.Views.SelectMany(v => v.Widgets).Where(w => w.Config is not IDesktopItemConfig { Item.Length: > 0 }).Select(w => w.Id));
        Assert.All(state.Views, v => Assert.Empty(v.CheckInvariants()));

        // Done once: saved and read again it is one of now, and nothing is left to do.
        var again = StateDocument.Parse(JsonSerializer.Serialize(state, StateJson.AppState)).State!;
        Assert.False(DesktopHomes.Doubled(again));
        Assert.Equal(0, DesktopHomes.Follow(again, null, "work"));
        Assert.Equal(places, Places(again));
    }

    [Fact]
    public void S24957_the_copy_kept_of_it_is_imported_again_and_brought_over_the_same_way()
    {
        var state = Load();
        var backups = new LayoutBackups(Path.Combine(_dir, "state.json"));
        Assert.Null(backups.Keep(state, BackupReason.Upgrade, out var copy));
        Assert.Equal(copy, Assert.Single(backups.All()));
        DesktopHomes.Follow(state, null, "home");
        var places = Places(state);

        // Later the user has moved everything about, and takes the copy.
        DesktopViews.MoveTo(state, state.FindView("work")!, [.. state.Desktop.Known], Screen);
        Assert.NotEqual(places, Places(state));
        SettingsTransfer.Apply(state, SettingsTransfer.ReadFile(copy!.Path).State!);
        Assert.True(DesktopHomes.Doubled(state));
        DesktopHomes.Follow(state, null, "home");

        Assert.Equal(places, Places(state));
    }

    /// <summary>The layout of 2.5.0 brought over, and a history of it from then on.</summary>
    private static (AppState State, LayoutHistory History) Now()
    {
        var state = Load();
        DesktopHomes.Follow(state, null, "home");
        return (state, new LayoutHistory(state));
    }

    /// <summary>What the host runs after a step taken back or done again: no icon twice, none lost.</summary>
    private static void Settle(AppState state, DesktopHomes before)
    {
        DesktopHomes.Follow(state, before, "home");
        Assert.False(DesktopHomes.Doubled(state));
        Assert.Equal(state.Desktop.Known.Count, Places(state).Count);
        Assert.All(state.Views, v => Assert.Empty(v.CheckInvariants()));
    }

    [Fact]
    public void S24951_S24958_a_move_between_views_is_one_step_and_undo_and_redo_carry_the_icon_with_it()
    {
        var (state, history) = Now();
        var places = Places(state);
        var note = KeyOf(state, "Notes.txt");
        var rect = state.FindView("home")!.Arrangement.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == note).Rect;

        Assert.Equal(3, DesktopViews.MoveTo(state, state.FindView("work")!, [note, KeyOf(state, "Budget.xlsx"), KeyOf(state, "Song.mp3")], Screen));
        Assert.True(history.Commit(state, UndoAction.Move));
        var moved = Places(state);
        Assert.Equal(("work", "work", "work"), (moved["Notes.txt"], moved["Budget.xlsx"], moved["Song.mp3"]));

        var before = DesktopHomes.Of(state);
        Assert.Equal(UndoAction.Move, history.Undo(state));
        Settle(state, before);
        Assert.Equal(places, Places(state));
        Assert.Equal(rect, state.FindView("home")!.Arrangement.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == note).Rect);

        before = DesktopHomes.Of(state);
        Assert.Equal(UndoAction.Move, history.Redo(state));
        Settle(state, before);
        Assert.Equal(moved, Places(state));
    }

    [Fact]
    public void S24958_icons_moved_to_a_view_stand_clear_of_what_is_there_and_an_own_icon_goes_along()
    {
        var (state, _) = Now();
        var home = state.FindView("home")!;
        var work = state.FindView("work")!;
        var own = DesktopItemKeys.Of((IDesktopItemConfig)work.Find("own")!.Config);

        Assert.Equal(1, DesktopViews.MoveTo(state, home, [own], Screen));
        Assert.Null(work.Find("own"));
        Assert.NotNull(home.Find("own"));
        Assert.Equal(0, DesktopViews.MoveTo(state, home, [own], Screen));

        DesktopViews.MoveTo(state, home, [.. state.Desktop.Known], Screen);
        Assert.Equal(state.Desktop.Known.Count, DesktopViews.Shown(home).Count);
        var free = DesktopFences.FreeIcons(home.Arrangement).ConvertAll(w => w.Rect);
        Assert.Equal(free.Count, free.Distinct().Count());
    }

    [Fact]
    public void S24954_a_deleted_view_comes_back_with_undo_and_has_its_icons_again()
    {
        var (state, history) = Now();
        var places = Places(state);
        var before = DesktopHomes.Of(state);

        ViewOps.Delete(state, "play");
        var gone = state.Desktop.Known.Where(k => !state.Views.Exists(v => DesktopViews.ShowsItem(v, k))).ToList();
        Assert.Equal(["Holiday.jpg", "Invoice.pdf", "Song.mp3"], gone.Select(NameOf).Order(StringComparer.Ordinal));

        // As the host lands what no view has: here by hand on the view that took its place.
        var home = state.FindView("home")!;
        foreach (var key in gone)
        {
            var spot = before.Of(state, key, ["DISPLAY-A", "DISPLAY-B"]);
            Assert.Null(spot);
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), DesktopGrid.LastSpot(DesktopGrid.IconSize(home.IconLook.Cell, Screen), Screen));
            ((IDesktopItemConfig)icon.Config).Item = key;
            home.Add(icon);
        }

        Assert.True(history.Commit(state, UndoAction.Delete));
        before = DesktopHomes.Of(state);
        Assert.Equal(UndoAction.Delete, history.Undo(state));
        Settle(state, before);
        Assert.Equal(places, Places(state));
    }
}
