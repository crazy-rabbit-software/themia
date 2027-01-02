#if DEBUG
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-24965] What a click and the icons' menu make on the desktop: a fence of the selection, through the real host.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task ClicksAsync(Desk desk)
    {
        await FenceOfSelectionAsync(desk).ConfigureAwait(true);
        await FolderAsWidgetAsync(desk).ConfigureAwait(true);
        await DoubleClicksAsync(desk).ConfigureAwait(true);
        await OneClickAsync(desk).ConfigureAwait(true);
    }

    /// <summary>[S-24981] "Show as widget" on a folder: a Folder widget of it beside the icon, which stays, and one undo.</summary>
    private static async Task FolderAsWidgetAsync(Desk desk)
    {
        var report = desk.Report;
        var on = desk.Surfaces.Count - 1;
        var before = desk.Surfaces[on].Layout.Widgets.Select(w => w.Id).ToHashSet();
        var files = Directory.GetFileSystemEntries(desk.Folder).Order().ToList();
        desk.Context("Folder A", on);
        report.Expect(await desk.ChooseAsync(on, Str.Desktop_Folder_AsWidget.Text()).ConfigureAwait(true), "a folder's menu shows it as a widget");
        await desk.UntilAsync(() => desk.Surfaces[on].Layout.Widgets.Count > before.Count).ConfigureAwait(true);
        var made = desk.Surfaces[on].Layout.Widgets.FirstOrDefault(w => !before.Contains(w.Id));
        report.Expect(made?.Config is IShowsFolder shows && DesktopItemKeys.Comparer.Equals(shows.Folder, desk.Key("Folder A")), "the widget shows that folder");
        report.Expect(before.All(id => desk.Surfaces[on].Layout.Find(id) is not null), "its icon and everything else stay");
        var members = DesktopFences.Members(desk.Surfaces[on].Layout).Keys.ToHashSet();
        report.Expect(made is not null && !desk.Surfaces[on].Layout.Widgets.Any(w => w.Id != made.Id && !members.Contains(w.Id) && Lattice.Overlaps(w.Rect, made.Rect)), "it covers nothing");
        desk.Host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.Surfaces[on].Layout.Widgets.Select(w => w.Id).ToHashSet().SetEquals(before), "one undo takes the widget away");
        report.Expect(Directory.GetFileSystemEntries(desk.Folder).Order().SequenceEqual(files), "the folder is not touched");
    }

    /// <summary>[S-24967] [S-24969] A double-click on the empty desktop: everything away on that display alone, and every way back.</summary>
    private static async Task DoubleClicksAsync(Desk desk)
    {
        var report = desk.Report;
        var (host, surface) = (desk.Host, desk.Surfaces[0]);
        var all = surface.Layout.Widgets.Count(w => surface.Draws(w.Id));
        int Drawn(int on = 0) => desk.Surfaces[on].Layout.Widgets.Count(w => desk.Surfaces[on].Draws(w.Id));

        desk.Click("Folder A");
        host.DesktopDoubleClicked(surface);
        report.Expect(Drawn() == 0, $"a double-click on the empty desktop hides everything ({Drawn()} of {all} left)");
        report.Expect(!host.IsSelected(desk.Key("Folder A")), "what is hidden is not selected");
        if (desk.Surfaces.Count > 1)
        {
            report.Expect(Drawn(1) == all, $"the other display keeps everything ({Drawn(1)} of {all})");
        }

        host.Mutate(_ => { });
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Drawn() == 0, "a change elsewhere brings nothing back");

        host.DesktopDoubleClicked(surface);
        report.Expect(Drawn() == all, $"the next brings all of it back ({Drawn()} of {all})");

        host.DesktopDoubleClicked(surface);
        var menu = host.DesktopMenuLines(surface, new Windows.Foundation.Point(400, 300));
        report.Expect(menu[0].Text == Str.Desktop_Click_ShowEverything.Text(), "the desktop's menu offers it first");
        menu[0].Action!();
        report.Expect(Drawn() == all, "the menu brings all of it back");

        host.DesktopDoubleClicked(surface);
        host.SetEditMode(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Drawn() == all, "edit mode brings all of it back");
        host.SetEditMode(false);
        await Desk.TurnsAsync().ConfigureAwait(true);

        host.Mutate(s => s.Preferences.DesktopDoubleClick = DesktopDoubleClick.HideIcons);
        host.DesktopDoubleClicked(surface);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(!DesktopViews.IconsOn(host.State, surface.Monitor.Id) && Drawn() == surface.Layout.Widgets.Count(w => !DesktopViews.IsOfIcons(w.Config)), "set to icons and fences it hides those alone");
        host.DesktopDoubleClicked(surface);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Drawn() == all, "and shows them again");

        host.Mutate(s => s.Preferences.DesktopDoubleClick = DesktopDoubleClick.Nothing);
        host.DesktopDoubleClicked(surface);
        report.Expect(Drawn() == all, "set to nothing it does nothing");
        host.Mutate(s => s.Preferences.DesktopDoubleClick = DesktopDoubleClick.HideEverything);
        await Desk.TurnsAsync().ConfigureAwait(true);
    }

    /// <summary>[S-24971] How many clicks open an item is the setting's, or what Windows says.</summary>
    private static async Task OneClickAsync(Desk desk)
    {
        var (report, host) = (desk.Report, desk.Host);
        report.Expect(host.OpensOnOneClick == host.WindowsOpensOnOneClick, $"as in Windows ({(host.WindowsOpensOnOneClick ? "one click" : "double click")} here)");
        host.Mutate(s => s.Preferences.OpenItems = OpenItemsWith.SingleClick);
        report.Expect(host.OpensOnOneClick, "one click opens where it is set to");
        host.Mutate(s => s.Preferences.OpenItems = OpenItemsWith.DoubleClick);
        report.Expect(!host.OpensOnOneClick, "a double click where it is set to");
        host.Mutate(s => s.Preferences.OpenItems = OpenItemsWith.Windows);
        await Desk.TurnsAsync().ConfigureAwait(true);
    }

    /// <summary>[S-24965] [S-24966] "Create fence from selection" for icons apart, side by side, in a fence and at the edge.</summary>
    private static async Task FenceOfSelectionAsync(Desk desk)
    {
        var report = desk.Report;
        var line = Str.Desktop_Fence_FromSelection.Text();

        desk.Context("Folder A");
        report.Expect(!(await desk.MenuAsync().ConfigureAwait(true)).Contains(line), "one folder alone offers no fence of a selection");

        await FenceAsync("neighbours", "Folder A", "Folder B").ConfigureAwait(true);
        await FenceAsync("neighbours of a column", "Letter.txt", "Notes.txt", "README").ConfigureAwait(true);

        Put("Folder A", 0.02, 0.05);
        Put("README", 0.75, 0.85);
        await FenceAsync("icons far apart", "Folder A", "README").ConfigureAwait(true);

        Put("Folder A", 0.96, 0.92);
        Put("Folder B", 0.92, 0.92);
        await FenceAsync("icons in the corner", "Folder A", "Folder B").ConfigureAwait(true);

        desk.Host.PlaceInFence(desk.Fence, [desk.Key("Letter.txt"), desk.Key("Notes.txt")]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await FenceAsync("icons of another fence", "Letter.txt", "Notes.txt").ConfigureAwait(true);
        await FenceAsync("one in a fence, one free", "Letter.txt", "README").ConfigureAwait(true);

        void Put(string name, double x, double y)
        {
            var widget = desk.WidgetOf(name)!;
            var rect = GridBoxes.OnLines(desk.RectOf(name)!.Value with { X = x, Y = y }, desk.Surfaces[0].Layout.Grid);
            desk.Host.Land(desk.Surfaces[0], [new Landing(widget.Id, rect)], UndoAction.Move, widget.Id);
        }

        async Task FenceAsync(string what, params string[] names)
        {
            var on = desk.Surfaces.Count - 1;
            await Desk.TurnsAsync().ConfigureAwait(true);
            var before = desk.Surfaces[on].Layout.Widgets.ToDictionary(w => w.Id, w => w.Rect);
            var files = Directory.GetFileSystemEntries(desk.Folder).Order().ToList();
            desk.Click(names[0], on);
            foreach (var name in names.Skip(1))
            {
                desk.Click(name, on, ctrl: true);
            }

            desk.Context(names[0], on);
            if (!await desk.ChooseAsync(on, line).ConfigureAwait(true))
            {
                report.Expect(false, $"{what}: the menu has the line");
                return;
            }

            await desk.UntilAsync(() => desk.Surfaces[on].Layout.Widgets.Any(w => !before.ContainsKey(w.Id))).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            var made = desk.Surfaces[on].Layout.Widgets.FirstOrDefault(w => !before.ContainsKey(w.Id));
            if (made?.Config is not IHoldsDesktopItems fence)
            {
                report.Expect(false, $"{what}: a fence is made");
                return;
            }

            var held = fence.Items.Select(k => Path.GetFileName(k)!).ToList();
            report.Expect(held.Order().SequenceEqual(names.Order()), $"{what}: it holds them and nothing else ([{string.Join(", ", held)}])");
            var mine = desk.Surfaces[on].Layout.Widgets.Where(w => w.Config is IDesktopItemConfig icon && fence.Items.Contains(DesktopItemKeys.Of(icon))).Select(w => w.Id).ToHashSet();
            var inOther = DesktopFences.Members(desk.Surfaces[on].Layout).Keys.ToHashSet();
            var covered = desk.Surfaces[on].Layout.Widgets.Where(w => w.Id != made.Id && !mine.Contains(w.Id) && !inOther.Contains(w.Id) && Lattice.Overlaps(w.Rect, made.Rect))
                .Select(w => w.Config is IDesktopItemConfig icon ? Path.GetFileName(icon.Item) : w.Id).ToList();
            report.Expect(covered.Count == 0, $"{what}: it covers nothing ({string.Join(", ", covered)}; at {At(made.Rect)})");
            var cells = FenceCells.Of(made.Rect, fence, desk.Surfaces[on].Metrics, FenceCells.GroundOf(made));
            report.Expect(cells.MaxScroll(held.Count) == 0, $"{what}: it shows them all ({cells.Columns} x {cells.Rows})");
            desk.Host.Undo();
            await Desk.TurnsAsync().ConfigureAwait(true);
            var moved = desk.Surfaces[on].Layout.Widgets.Where(w => !before.TryGetValue(w.Id, out var was) || !Lattice.Same(was.X, w.Rect.X) || !Lattice.Same(was.Y, w.Rect.Y)).ToList();
            report.Expect(moved.Count == 0 && desk.Surfaces[on].Layout.Widgets.Count == before.Count, $"{what}: one undo puts everything back ({moved.Count} elsewhere)");
            report.Expect(Directory.GetFileSystemEntries(desk.Folder).Order().SequenceEqual(files), $"{what}: no file moved");
        }

        static string At(FracRect r) => FormattableString.Invariant($"{r.X:0.###},{r.Y:0.###} {r.W:0.###}x{r.H:0.###}");
    }
}
#endif
