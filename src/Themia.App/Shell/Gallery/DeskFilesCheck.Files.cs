#if DEBUG
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23200] What a user does with the desktop's icons besides renaming them: select, new, delete, copy, cut, paste, undo, sort, the views.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task FilesAsync(Desk desk)
    {
        await SelectsAsync(desk).ConfigureAwait(true);
        await DeletesAsync(desk).ConfigureAwait(true);
        await PastesAsync(desk).ConfigureAwait(true);
        await MovesAsync(desk).ConfigureAwait(true);
        await MenusAsync(desk).ConfigureAwait(true);
        await ViewsAsync(desk).ConfigureAwait(true);
    }

    /// <summary>[S-5540] [S-5545] Click, Ctrl, Shift, the band, Ctrl+A, the arrows, typing, on each display, the keys following the click.</summary>
    private static async Task SelectsAsync(Desk desk)
    {
        var report = desk.Report;
        for (var on = 0; on < desk.Surfaces.Count; on++)
        {
            var where = $"display {on + 1}";
            desk.Click("Folder A", on);
            report.Expect(desk.Selected() == "Folder A", $"{where}: a click selects that icon alone ([{desk.Selected()}])");
            desk.Click("Folder B", on, ctrl: true);
            report.Expect(desk.Selected() == "Folder A,Folder B", $"Ctrl+click adds one ([{desk.Selected()}])");
            desk.Click("Folder A", on, ctrl: true);
            report.Expect(desk.Selected() == "Folder B", $"Ctrl+click takes one out ([{desk.Selected()}])");
            desk.Click("Folder A", on);
            desk.Click("Letter.txt", on, shift: true);
            var run = desk.Selected().Split(',');
            report.Expect(run.Length > 2 && run.Contains("Folder A") && run.Contains("Letter.txt"), $"Shift+click selects the run between ({run.Length} icons)");
            desk.Click("Folder B", on);
            report.Expect(desk.Selected() == "Folder B", $"a click on one of several narrows to it ([{desk.Selected()}])");
            desk.ClickEmpty(on);
            report.Expect(desk.Selected().Length == 0, "a click on empty desktop selects nothing");

            // The keys after a click on empty desktop, and after one on an icon.
            await Desk.TurnsAsync().ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.A, ctrl: true).ConfigureAwait(true);
            var all = desk.Selected().Split(',').Length;
            report.Expect(all >= 9, $"{where}: Ctrl+A after a click on empty desktop selects every icon ({all})");
            desk.Click("Folder A", on);
            await Desk.TurnsAsync().ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.Right).ConfigureAwait(true);
            var right = desk.Selected();
            await Desk.PressAsync(VirtualKey.Left).ConfigureAwait(true);
            report.Expect(right != "Folder A" && !right.Contains(',') && desk.Selected() == "Folder A", $"{where}: Right goes to the next icon ({right}), Left back ({desk.Selected()})");
            await Desk.PressAsync(VirtualKey.L).ConfigureAwait(true);
            report.Expect(desk.Selected() == "Letter.txt", $"{where}: L goes to the icon that starts with it ([{desk.Selected()}])");
            await Desk.PressAsync(VirtualKey.Right, shift: true).ConfigureAwait(true);
            report.Expect(desk.Selected().Split(',').Length >= 2, $"Shift+Right takes the next one along ([{desk.Selected()}])");
            await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);

            // The band over the first icons.
            var surface = desk.Surfaces[on];
            var (w, h) = (surface.Metrics.Width, surface.Metrics.Height);
            var rect = desk.RectOf("Folder A", on)!.Value;
            desk.ClickEmpty(on);
            desk.Host.DesktopBandBegin(ctrl: false, shift: false);
            desk.Host.DesktopBand(surface, new Point((rect.X + rect.W) * w, (rect.Y + rect.H) * h), new Point((rect.X * w) + 4, (rect.Y * h) + 4));
            desk.Host.DesktopBandEnd();
            report.Expect(desk.Selected().Split(',').Contains("Folder A"), $"{where}: a band selects what it touches ([{desk.Selected()}])");
        }
    }

    /// <summary>[S-5583] [S-5597] Delete to the Recycle Bin, one and several, and back with Ctrl+Z; New and its undo.</summary>
    private static async Task DeletesAsync(Desk desk)
    {
        var report = desk.Report;
        var last = desk.Surfaces.Count - 1;
        var place = desk.RectOf("Letter.txt");
        desk.Click("Letter.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Delete).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Letter.txt") is null).ConfigureAwait(true);
        report.Expect(!File.Exists(desk.Key("Letter.txt")) && desk.WidgetOf("Letter.txt") is null, "Delete: the file and its icon are gone");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Letter.txt") is not null && File.Exists(desk.Key("Letter.txt"))).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(File.Exists(desk.Key("Letter.txt")) && desk.RectOf("Letter.txt") == place, "Ctrl+Z right after: the file is back, its icon where it was");

        // Several, a folder with something in it among them, from the last display.
        await File.WriteAllTextAsync(Path.Combine(desk.Key("Folder B"), "inside.txt"), "inside").ConfigureAwait(true);
        desk.Click("Folder B", last);
        desk.Click("README", last, ctrl: true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Delete).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Folder B") is null && desk.WidgetOf("README") is null).ConfigureAwait(true);
        report.Expect(!Directory.Exists(desk.Key("Folder B")) && !File.Exists(desk.Key("README")), "Delete on two: both gone");
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Folder B") is not null && desk.WidgetOf("README") is not null && File.Exists(desk.Key("README"))).ConfigureAwait(true);
        report.Expect(File.Exists(Path.Combine(desk.Key("Folder B"), "inside.txt")) && File.Exists(desk.Key("README")), "one Ctrl+Z brings both back, the folder with what it held");
        await Desk.PressAsync(VirtualKey.Y, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Folder B") is null && !File.Exists(desk.Key("README"))).ConfigureAwait(true);
        report.Expect(!Directory.Exists(desk.Key("Folder B")) && !File.Exists(desk.Key("README")), "Ctrl+Y deletes both again");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Folder B") is not null && File.Exists(desk.Key("README"))).ConfigureAwait(true);

        // A new folder, its name kept as it came, taken back.
        desk.ClickEmpty(last);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.N, ctrl: true, shift: true).ConfigureAwait(true);
        if (await desk.BoxAsync("Ctrl+Shift+N", last).ConfigureAwait(true) is { } box)
        {
            var name = box.Text;
            await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key(name)) && desk.Selected() == name && desk.Boxes().Count == 0, $"Enter keeps the new folder's own name (\"{name}\")");
            await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
            await desk.UntilAsync(() => !Directory.Exists(desk.Key(name)) && desk.WidgetOf(name) is null).ConfigureAwait(true);
            report.Expect(!Directory.Exists(desk.Key(name)) && desk.WidgetOf(name) is null, "Ctrl+Z takes the new folder away");
        }
    }

    /// <summary>[S-5545] [S-13102] Copy, cut and paste, onto the desktop, into a folder and a fence, and their undo.</summary>
    private static async Task PastesAsync(Desk desk)
    {
        var report = desk.Report;
        var outside = Path.Combine(Path.GetDirectoryName(desk.Folder)!, "Outside");
        Directory.CreateDirectory(outside);
        await File.WriteAllTextAsync(Path.Combine(outside, "Brought.txt"), "brought").ConfigureAwait(true);

        // Copy and paste on the desktop itself: a second one beside the first.
        desk.Click("Notes.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.C, ctrl: true).ConfigureAwait(true);
        var before = Directory.GetFiles(desk.Folder);
        await Desk.PressAsync(VirtualKey.V, ctrl: true).ConfigureAwait(true);
        string? Copy() => Directory.GetFiles(desk.Folder).Except(before, StringComparer.OrdinalIgnoreCase).Select(Path.GetFileName).FirstOrDefault();
        await desk.UntilAsync(() => Copy() is { } made && desk.WidgetOf(made) is not null).ConfigureAwait(true);
        var copy = Copy();
        if (report.Expect(copy is not null && desk.WidgetOf(copy) is not null, $"Ctrl+C, Ctrl+V on the desktop makes a second one ({copy})"))
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
            await desk.UntilAsync(() => Copy() is null && desk.WidgetOf(copy!) is null).ConfigureAwait(true);
            report.Expect(Copy() is null && File.Exists(desk.Key("Notes.txt")), "Ctrl+Z takes the copy away, the first stays");
        }

        // From elsewhere: pasted as a copy, at the point last clicked, on the last display.
        var last = desk.Surfaces.Count - 1;
        HostFileClipboard.Instance.SetFiles([Path.Combine(outside, "Brought.txt")], cut: false);
        desk.ClickEmpty(last);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.V, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Brought.txt") is not null).ConfigureAwait(true);
        var at = desk.RectOf("Brought.txt", last);
        report.Expect(at is { } r && Math.Abs(r.X + (r.W / 2) - 0.8) < 0.1 && Math.Abs(r.Y + (r.H / 2) - 0.8) < 0.15, $"Ctrl+V of a file from elsewhere lands where the desktop was clicked ({at?.X:0.00}, {at?.Y:0.00})");
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Brought.txt") is null && !File.Exists(desk.Key("Brought.txt"))).ConfigureAwait(true);
        report.Expect(!File.Exists(desk.Key("Brought.txt")) && File.Exists(Path.Combine(outside, "Brought.txt")), "Ctrl+Z takes it off the desktop, the source stays");

        // Cut on the desktop, drawn faded, pasted into a folder through its menu; undone.
        desk.Click("Notes.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.X, ctrl: true).ConfigureAwait(true);
        report.Expect(desk.Surfaces[0].DeskItems.IsCut(desk.Key("Notes.txt")) && File.Exists(desk.Key("Notes.txt")), "Ctrl+X: the icon is marked cut, the file still there");
        desk.Click("Folder A");
        desk.Context("Folder A");
        if (report.Expect(await desk.ChooseAsync(0, Str.CtxMenu_Paste.Text()).ConfigureAwait(true), "a folder's menu has Paste"))
        {
            await desk.UntilAsync(() => desk.WidgetOf("Notes.txt") is null && !HostFileClipboard.Instance.HasFiles).ConfigureAwait(true);
            report.Expect(File.Exists(Path.Combine(desk.Key("Folder A"), "Notes.txt")) && !File.Exists(desk.Key("Notes.txt")) && !HostFileClipboard.Instance.HasFiles, "Paste on a folder moves the cut file into it, the clipboard empty after");
        }

        // Cut from elsewhere, pasted onto the desktop: moved, and moved back by Ctrl+Z.
        HostFileClipboard.Instance.SetFiles([Path.Combine(desk.Key("Folder A"), "Notes.txt")], cut: true);
        desk.ClickEmpty();
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.V, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Notes.txt") is not null).ConfigureAwait(true);
        report.Expect(File.Exists(desk.Key("Notes.txt")) && !File.Exists(Path.Combine(desk.Key("Folder A"), "Notes.txt")), "Ctrl+V of a cut file moves it onto the desktop");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Notes.txt") is null && File.Exists(Path.Combine(desk.Key("Folder A"), "Notes.txt"))).ConfigureAwait(true);
        report.Expect(File.Exists(Path.Combine(desk.Key("Folder A"), "Notes.txt")), "Ctrl+Z moves it back into its folder");
        await Desk.PressAsync(VirtualKey.Y, ctrl: true).ConfigureAwait(true);
        // The icon stands at once; the shell's move ends a moment after.
        await desk.UntilAsync(() => desk.WidgetOf("Notes.txt") is not null && File.Exists(desk.Key("Notes.txt"))).ConfigureAwait(true);
        report.Expect(File.Exists(desk.Key("Notes.txt")), "Ctrl+Y moves it onto the desktop again");

        // Into a fence, the keys being with one of its icons: it is that fence's.
        HostFileClipboard.Instance.SetFiles([Path.Combine(outside, "Brought.txt")], cut: false);
        desk.Click("Zebra");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.V, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Brought.txt") is not null).ConfigureAwait(true);
        report.Expect(desk.Held().Contains("Brought.txt"), $"Ctrl+V with a fence's icon selected lands in the fence ([{string.Join(", ", desk.Held())}])");
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Brought.txt") is null).ConfigureAwait(true);
        report.Expect(desk.Held() is ["Zebra"], $"Ctrl+Z takes it out again ([{string.Join(", ", desk.Held())}])");
    }

    /// <summary>[S-5554] [S-5594] [S-13042] The icons moved: into a fence and out, sorted, arranged; the files stay.</summary>
    private static async Task MovesAsync(Desk desk)
    {
        var report = desk.Report;
        report.Expect(desk.Host.PlaceInFence(desk.Fence, [desk.Key("Folder B"), desk.Key("Letter.txt")]) && desk.Held().Count == 3, $"two icons moved into the fence ([{string.Join(", ", desk.Held())}])");
        desk.Click("Zebra");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        report.Expect(desk.Held() is ["Zebra"] && desk.WidgetOf("Folder B") is not null, $"Ctrl+Z takes both out ([{string.Join(", ", desk.Held())}])");

        foreach (var (line, what) in new[] { (Str.Desktop_Menu_Sort_Name, "name"), (Str.Desktop_Menu_Sort_Size, "size"), (Str.Desktop_Menu_Sort_Type, "type"), (Str.Desktop_Menu_Sort_Date, "date") })
        {
            desk.Background();
            if (report.Expect(await desk.ChooseAsync(0, Str.Desktop_Menu_SortBy.Text(), line.Text()).ConfigureAwait(true), $"the desktop's menu has Sort by {what}"))
            {
                await Desk.TurnsAsync().ConfigureAwait(true);
                var rects = desk.Free().Select(n => desk.RectOf(n)!.Value).ToList();
                report.Expect(rects.Distinct().Count() == rects.Count && rects.Count >= 7, $"sorted by {what}: every icon on a cell of its own ({rects.Count})");
            }
        }

        desk.Background();
        await desk.ChooseAsync(0, Str.Desktop_Menu_SortBy.Text(), Str.Desktop_Menu_Sort_Name.Text()).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        var order = desk.Free().OrderBy(n => desk.RectOf(n)!.Value.X).ThenBy(n => desk.RectOf(n)!.Value.Y).ToList();
        report.Expect(order[0].StartsWith("Folder", StringComparison.Ordinal), $"by name: the folders first ({string.Join(", ", order)})");
        desk.Background();
        report.Expect(await desk.ChooseAsync(0, Str.Desktop_Menu_View.Text(), Str.Desktop_Icons_AutoArrange.Text()).ConfigureAwait(true), "the desktop's menu has View › Auto arrange icons");

        // F5: a change nothing reported is seen, and nothing else moves.
        var kept = desk.RectOf("Folder A");
        await Desk.PressAsync(VirtualKey.F5).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.RectOf("Folder A") == kept, "F5 moves nothing");
    }

    /// <summary>[S-5582] [S-5548] The menus open with their lines: one icon, several, one in a fence, empty desktop.</summary>
    private static async Task MenusAsync(Desk desk)
    {
        var report = desk.Report;
        for (var on = 0; on < desk.Surfaces.Count; on++)
        {
            foreach (var (name, needs) in new[]
            {
                ("Folder A", new[] { Str.CtxMenu_Open.Text(), Str.Common_Rename.Text(), Str.Common_Delete.Text() }),
                ("Notes.txt", [Str.CtxMenu_Open.Text(), Str.Common_Rename.Text(), Str.Common_Delete.Text()]),
                ("Zebra", [Str.CtxMenu_Open.Text(), Str.Common_Rename.Text(), Str.Common_Delete.Text()]),
            })
            {
                desk.Context(name, on);
                var lines = await desk.MenuAsync(on).ConfigureAwait(true);
                report.Expect(needs.All(lines.Contains) && desk.Selected() == name, $"display {on + 1}: a right-click on {name} selects it and opens its menu ({lines.Count} lines)");
            }

            desk.Click("Folder A", on);
            desk.Click("Notes.txt", on, ctrl: true);
            desk.Context("Notes.txt", on);
            var several = await desk.MenuAsync(on).ConfigureAwait(true);
            report.Expect(several.Contains(Str.Common_Delete.Text()) && desk.Selected() == "Folder A,Notes.txt", $"a right-click on one of two keeps both ([{desk.Selected()}], {several.Count} lines)");
            desk.Background(on);
            var ground = await desk.MenuAsync(on).ConfigureAwait(true);
            report.Expect(ground.Contains(Str.WidgetsB_Folder_New.Text()) && ground.Contains(Str.Desktop_Menu_Refresh.Text()), $"empty desktop's menu ({ground.Count} lines)");
        }
    }

    /// <summary>[S-24950] [S-24803] [S-5593] What a view shows, and the icons' size and layout: nothing on disk changes, no icon is lost.</summary>
    private static async Task ViewsAsync(Desk desk)
    {
        var report = desk.Report;
        foreach (var size in Enum.GetValues<DesktopIconSize>())
        {
            foreach (var layout in Enum.GetValues<DesktopIconLayout>())
            {
                desk.Host.SetDesktopIconSize(desk.View.Id, size);
                desk.Host.SetDesktopIconLayout(desk.View.Id, layout);
                await Desk.TurnsAsync().ConfigureAwait(true);
                var rects = desk.Free().Select(n => desk.RectOf(n)!.Value).ToList();
                report.Expect(rects.Count >= 7 && rects.Distinct().Count() == rects.Count && desk.Held().Contains("Zebra"), $"{size} icons, {layout}: {rects.Count} free icons, each on its own cell, the fence's kept");
            }
        }

        // [S-24430] A copy of the view goes its own way: the icons in sight follow the view shown, the one that is not keeps its look.
        var (monitor, first) = (desk.Surfaces[0].Monitor.Id, desk.View.Id);
        desk.Host.DuplicateView(first, monitor);
        await Desk.TurnsAsync().ConfigureAwait(true);
        var second = desk.Surfaces[0].CurrentViewId;
        report.Expect(DesktopViews.Shown(desk.Host.State.FindView(second)!).Count == 0 && desk.WidgetOf("Zebra") is not null, "[S-24955] the copy has none of the desktop's files, the view it was made of has them all");

        // [S-24958] Two icons go to the copy; one of them a fence held.
        var were = desk.Free().Count;
        desk.Host.MoveToView(second, [desk.Key("Notes.txt"), desk.Key("Zebra")]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(DesktopViews.Free(desk.Host.State.FindView(second)!).Count == 2 && desk.WidgetOf("Notes.txt") is null && !desk.Held().Contains("Zebra") && desk.Free().Count == were - 1, "[S-24958] two icons moved to the copy are there and no longer here, one of them out of its fence");
        desk.Host.SetDesktopIconLayout(second, DesktopIconLayout.Below);
        desk.Host.SetDesktopIconSize(second, DesktopIconSize.Large);
        await Desk.TurnsAsync().ConfigureAwait(true);
        bool Drawn(string id, DesktopLook look)
        {
            var surface = desk.Surfaces[0];
            var box = DesktopGrid.IconSize(look.Cell, surface.Metrics);
            var free = surface.Layout.Widgets.Where(w => w.Config is IDesktopItemConfig { HeldLook: null }).ToList();
            return surface.CurrentViewId == id && surface.Layout.View.IconLook == look && free.Count > 0
                && free.All(w => ((IDesktopItemConfig)w.Config).ViewLook == look && Math.Abs(w.Rect.W - box.W) < 1e-6 && Math.Abs(w.Rect.H - box.H) < 1e-6);
        }

        var last = new DesktopLook(Enum.GetValues<DesktopIconSize>()[^1], Enum.GetValues<DesktopIconLayout>()[^1]);
        var large = new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Below);
        report.Expect(second != first && Drawn(second, large), "[S-24430] a copy of the view with large icons, text below: its icons are drawn and boxed so");
        desk.Host.ShowView(monitor, first);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Drawn(first, last), $"[S-24430] the first view shown again still has {last.Size} icons, {last.Layout}");
        desk.Host.ShowView(monitor, second);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Drawn(second, large), "[S-24430] and the copy its large ones");
        desk.Host.DeleteView(second);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.Surfaces[0].CurrentViewId == first && desk.WidgetOf("Notes.txt") is not null && desk.WidgetOf("Zebra") is not null, "[S-24954] the copy deleted, its two icons are on the view that took its place");
        report.Expect(desk.Host.PlaceInFence(desk.Fence, [desk.Key("Zebra")]), "and one goes back into its fence");

        desk.Host.SetDesktopIconSize(desk.View.Id, DesktopIconSize.Medium);
        desk.Host.SetDesktopIconLayout(desk.View.Id, default);
        await File.WriteAllTextAsync(desk.Key("Arrives.txt"), "x").ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Arrives.txt") is not null).ConfigureAwait(true);
        report.Expect(desk.WidgetOf("Arrives.txt") is not null, "[S-5520] a file that comes gets an icon by itself");
        File.Delete(desk.Key("Arrives.txt"));
        await desk.UntilAsync(() => desk.WidgetOf("Arrives.txt") is null).ConfigureAwait(true);
        report.Expect(desk.WidgetOf("Arrives.txt") is null, "a file deleted elsewhere loses its icon");

        // [S-24952] A view just made has no file; a new one goes to the view on the display.
        desk.Host.Mutate(state => state.Views.Add(new ViewState { Id = "blank", Name = "Blank" }));
        await File.WriteAllTextAsync(desk.Key("New.txt"), "x").ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("New.txt") is not null).ConfigureAwait(true);
        var twice = HostDesktopItems.Instance.Items.Where(i => desk.Host.State.Views.Count(v => DesktopViews.Shown(v).Contains(i.Key)) != 1).Select(i => i.Name).ToList();
        report.Expect(twice.Count == 0 && DesktopViews.Shown(desk.Host.State.FindView("blank")!).Count == 0, $"[S-24950] with a second view every file is on one view, a new one on the view in sight (not so: [{string.Join(", ", twice)}])");
        desk.Host.DeleteView("blank");
        File.Delete(desk.Key("New.txt"));
        await desk.UntilAsync(() => desk.WidgetOf("New.txt") is null).ConfigureAwait(true);

        // [S-24803] The display's switch: none drawn, every place kept.
        var places = desk.Surfaces[0].Layout.Widgets.Select(w => (w.Id, w.Rect)).ToList();
        desk.Host.ShowDesktopIcons(monitor, false);
        await Desk.TurnsAsync().ConfigureAwait(true);
        var drawn = desk.View.Widgets.Count(w => DesktopViews.IsOfIcons(w.Config) && desk.Surfaces[0].CardFor(w.Id) is { Visibility: Microsoft.UI.Xaml.Visibility.Visible });
        report.Expect(drawn == 0, $"[S-24803] desktop icons off on this display: {drawn} of them drawn");
        desk.Host.ShowDesktopIcons(monitor, true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.Surfaces[0].Layout.Widgets.Select(w => (w.Id, w.Rect)).SequenceEqual(places) && desk.WidgetOf("Folder A") is { } shown && desk.Surfaces[0].CardFor(shown.Id) is { Visibility: Microsoft.UI.Xaml.Visibility.Visible }, "[S-24803] on again, each stands where it stood");
    }
}
#endif
