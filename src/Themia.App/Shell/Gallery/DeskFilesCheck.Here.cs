#if DEBUG
using Themia.App.Services.Files;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Windows.Foundation;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-24490]..[S-24497] Files dragged out of a window on the desktop folder itself, and cut there and pasted: placed, never moved.</summary>
internal static partial class DeskFilesCheck
{
    private const DropEffect AnyEffect = DropEffect.Copy | DropEffect.Move | DropEffect.Link;

    private static async Task HereDropsAsync(Desk desk)
    {
        for (var on = 0; on < desk.Surfaces.Count; on++)
        {
            await PlacedAsync(desk, on).ConfigureAwait(true);
        }

        await MixedAsync(desk).ConfigureAwait(true);
        await FileWorkAsync(desk).ConfigureAwait(true);
        await AskedAsync(desk).ConfigureAwait(true);
        await CutPastedAsync(desk).ConfigureAwait(true);
    }

    private static string Files(Desk desk) => string.Join("|", Directory.EnumerateFileSystemEntries(desk.Folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));

    private static bool Near(FracRect? rect, double x, double y) => rect is { } at && Math.Abs(at.X + (at.W / 2) - x) < 0.08 && Math.Abs(at.Y + (at.H / 2) - y) < 0.12;

    /// <summary>One drag of <paramref name="paths"/> as Explorer hands it out, over the place and let go there: what each answered.</summary>
    private static (DropEffect Over, DropEffect Done) Let(Desk desk, int on, double x, double y, uint keys, params string[] paths)
    {
        using var data = DragDropInterop.CreateDataObject(paths, DropEffect.None);
        var at = Screen(desk, on, x, y);
        var surface = desk.Surfaces[on];
        _ = surface.Enter(data.Pointer, keys, at.X, at.Y, AnyEffect);
        var over = surface.Over(keys, at.X, at.Y, AnyEffect);
        if (over == DropEffect.None)
        {
            surface.Leave();
            return (over, over);
        }

        return (over, surface.Drop(data.Pointer, keys & ~(SurfaceDrops.KeyLeftButton | SurfaceDrops.KeyRightButton), at.X, at.Y, AnyEffect));
    }

    private static async Task PlacedAsync(Desk desk, int on)
    {
        var report = desk.Report;
        var display = $"display {on + 1}: ";
        var before = Files(desk);

        // An icon the view does not show.
        desk.Host.UnplaceDesktopItems(desk.View.Id, [desk.Key("README")]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.WidgetOf("README") is null, display + "README is off the view");
        var said = Let(desk, on, 0.45, 0.8, SurfaceDrops.KeyLeftButton, desk.Key("README"));
        report.Expect(said == (DropEffect.Move, DropEffect.None) && Near(desk.RectOf("README", on), 0.45, 0.8) && Files(desk) == before,
            $"{display}a file of the desktop folder the view does not show gets its icon where it was dropped, no file touched, the source told nothing was moved ({said})");
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(desk.WidgetOf("README") is null && Files(desk) == before, display + "Ctrl+Z takes the icon off again");
        var (fx, fy) = FenceSpot(desk, on);
        said = Let(desk, on, fx, fy, SurfaceDrops.KeyLeftButton, desk.Key("README"));
        report.Expect(said == (DropEffect.Move, DropEffect.None) && desk.Held().Contains("README") && Files(desk) == before, $"{display}on the fence it is the fence's ([{string.Join(", ", desk.Held())}])");
        await UndoAsync(desk, on).ConfigureAwait(true);
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(desk.Free().Contains("README") && !desk.Held().Contains("README"), display + "undone, README stands free as at first");

        // One it shows, named another way.
        var home = desk.RectOf("Notes.txt", on);
        said = Let(desk, on, 0.45, 0.8, SurfaceDrops.KeyLeftButton, desk.Key("NOTES.TXT"));
        report.Expect(said.Done == DropEffect.None && Near(desk.RectOf("Notes.txt", on), 0.45, 0.8) && Files(desk) == before, display + "an icon the view shows moves there");
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(desk.RectOf("Notes.txt", on) == home, display + "Ctrl+Z puts it back");
        said = Let(desk, on, fx, fy, SurfaceDrops.KeyLeftButton | SurfaceDrops.KeyShift, desk.Key("Notes.txt"), desk.Key("Folder B"));
        report.Expect(said.Done == DropEffect.None && desk.Held() is var held && held.Contains("Notes.txt") && held.Contains("Folder B") && Files(desk) == before, display + "two of them, with Shift, on the fence: both are the fence's");
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(!desk.Held().Contains("Notes.txt") && desk.RectOf("Notes.txt", on) == home, display + "one Ctrl+Z takes both out");
    }

    /// <summary>[S-24493] Some lie on the desktop, some do not.</summary>
    private static async Task MixedAsync(Desk desk)
    {
        var report = desk.Report;
        var outside = Path.Combine(Path.GetDirectoryName(desk.Folder)!, "mixed");
        Directory.CreateDirectory(outside);
        var file = Path.Combine(outside, "Brought along.txt");
        await File.WriteAllTextAsync(file, "brought").ConfigureAwait(true);
        var home = desk.RectOf("Notes.txt");

        var said = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyLeftButton, desk.Key("Notes.txt"), file);
        await desk.UntilAsync(() => desk.WidgetOf("Brought along.txt") is not null).ConfigureAwait(true);
        var (one, two) = (desk.RectOf("Notes.txt"), desk.RectOf("Brought along.txt"));
        report.Expect(said.Over == DropEffect.Move && !said.Done.HasFlag(DropEffect.Move) && File.Exists(desk.Key("Notes.txt")) && File.Exists(desk.Key("Brought along.txt")) && !File.Exists(file),
            $"one file of the desktop with one from elsewhere: the other is moved, the first stays, the source is not told of a move ({said})");
        report.Expect(Near(one, 0.45, 0.8) && two is { } b && one is { } a && DesktopGridFree(a, b) && Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) < 0.3, $"they stand beside each other ({one}, {two})");
        await UndoAsync(desk, 0).ConfigureAwait(true);
        await desk.UntilAsync(() => File.Exists(file)).ConfigureAwait(true);
        await UndoAsync(desk, 0).ConfigureAwait(true);
        report.Expect(File.Exists(file) && !File.Exists(desk.Key("Brought along.txt")) && await desk.UntilAsync(() => desk.RectOf("Notes.txt") == home).ConfigureAwait(true), "Ctrl+Z puts the file back where it was, a second the icon");

        static bool DesktopGridFree(FracRect a, FracRect b) => Core.Desktop.DesktopGrid.Free(a, [b]);
    }

    /// <summary>[S-24490] What stays real file work: a copy, a shortcut, a subfolder's file, a drop into a folder.</summary>
    private static async Task FileWorkAsync(Desk desk)
    {
        var report = desk.Report;
        foreach (var (keys, pattern, what) in new[] { (SurfaceDrops.KeyControl, "Notes - *.txt", "Ctrl copies"), (SurfaceDrops.KeyControl | SurfaceDrops.KeyShift, "Notes*.lnk", "Ctrl+Shift makes a shortcut"), (SurfaceDrops.KeyAlt, "Notes*.lnk", "Alt makes a shortcut") })
        {
            var said = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyLeftButton | keys, desk.Key("Notes.txt"));
            var there = await desk.UntilAsync(() => Directory.GetFiles(desk.Folder, pattern) is [var made] && desk.WidgetOf(Path.GetFileName(made)) is not null).ConfigureAwait(true);
            report.Expect(there && File.Exists(desk.Key("Notes.txt")), $"{what} as Windows does ({said})");
            await UndoAsync(desk, 0).ConfigureAwait(true);
            report.Expect(await desk.UntilAsync(() => Directory.GetFiles(desk.Folder, pattern).Length == 0).ConfigureAwait(true), "Ctrl+Z takes it away");
        }

        var inner = desk.Key(Path.Combine("Folder A", "Inner.txt"));
        await File.WriteAllTextAsync(inner, "inner").ConfigureAwait(true);
        var (x, y) = Middle(desk, "Folder A");
        report.Expect(Let(desk, 0, x, y, SurfaceDrops.KeyLeftButton, inner).Over == DropEffect.None && Let(desk, 0, x, y, SurfaceDrops.KeyLeftButton, desk.Key("Folder A")).Over == DropEffect.None && File.Exists(inner),
            "a folder's icon refuses what lies in it already, and the folder itself");
        _ = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyLeftButton, inner);
        report.Expect(await desk.UntilAsync(() => desk.WidgetOf("Inner.txt") is not null).ConfigureAwait(true) && File.Exists(desk.Key("Inner.txt")) && !File.Exists(inner), "a file of a folder on the desktop is really moved");
        _ = Let(desk, 0, x, y, SurfaceDrops.KeyLeftButton, desk.Key("Inner.txt"));
        report.Expect(await desk.UntilAsync(() => File.Exists(inner) && desk.WidgetOf("Inner.txt") is null).ConfigureAwait(true), "and dropped on the folder's icon goes into it");
        File.Delete(inner);
    }

    /// <summary>[S-24494] The right button: Themia's own menu.</summary>
    private static async Task AskedAsync(Desk desk)
    {
        var report = desk.Report;
        var before = Files(desk);
        var home = desk.RectOf("Notes.txt");
        var said = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyRightButton, desk.Key("Notes.txt"));
        var lines = await desk.MenuAsync().ConfigureAwait(true);
        var words = new[] { Str.Desktop_Drop_Copy, Str.Desktop_Drop_Move, Str.Desktop_Drop_Shortcuts, Str.Common_Cancel }.Select(s => s.Text());
        report.Expect(said.Done == DropEffect.None && lines.SequenceEqual(words) && desk.RectOf("Notes.txt") == home && Files(desk) == before, $"with the right button it asks ({string.Join(" | ", lines)}), and closed it does nothing");

        _ = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyRightButton, desk.Key("Notes.txt"));
        await desk.ChooseAsync(0, Str.Desktop_Drop_Move.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => Near(desk.RectOf("Notes.txt"), 0.45, 0.8)).ConfigureAwait(true) && Files(desk) == before, "Move here places the icon, no file touched");
        await UndoAsync(desk, 0).ConfigureAwait(true);

        _ = Let(desk, 0, 0.45, 0.8, SurfaceDrops.KeyRightButton, desk.Key("Notes.txt"));
        await desk.ChooseAsync(0, Str.Desktop_Drop_Copy.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => Directory.GetFiles(desk.Folder, "Notes - *.txt") is [var made] && Near(desk.RectOf(Path.GetFileName(made)), 0.45, 0.8)).ConfigureAwait(true), "Copy here copies it there");
        await UndoAsync(desk, 0).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => Files(desk) == before && desk.RectOf("Notes.txt") == home).ConfigureAwait(true), "undone, all is as before");
    }

    /// <summary>[S-24496] Cut in a window on the desktop folder and pasted onto the desktop.</summary>
    private static async Task CutPastedAsync(Desk desk)
    {
        var report = desk.Report;
        var before = Files(desk);
        desk.Host.UnplaceDesktopItems(desk.View.Id, [desk.Key("README")]);
        HostFileClipboard.Instance.SetFiles([desk.Key("README"), desk.Key("Letter.txt")], cut: true);
        var letter = desk.RectOf("Letter.txt");
        desk.ClickEmpty();
        await Desk.PressAsync(VirtualKey.V, ctrl: true).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => Near(desk.RectOf("README"), 0.8, 0.8) && !HostFileClipboard.Instance.HasFiles).ConfigureAwait(true) && desk.RectOf("Letter.txt") == letter && Files(desk) == before,
            $"cut there and pasted here: what the view lacked stands at the press, what it showed stays, no file touched ({desk.RectOf("README")})");
        await UndoAsync(desk, 0).ConfigureAwait(true);
        report.Expect(desk.WidgetOf("README") is null, "Ctrl+Z takes it off again");

        HostFileClipboard.Instance.SetFiles([desk.Key("Letter.txt"), desk.Key("README")], cut: true);
        var surface = desk.Surfaces[0];
        var (x, y) = FenceSpot(desk, 0);
        desk.Host.DesktopBackgroundMenu(surface, new Point(x * surface.Metrics.Width, y * surface.Metrics.Height), classic: false);
        await desk.ChooseAsync(0, Str.CtxMenu_Paste.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.Held().Contains("README") && desk.Held().Contains("Letter.txt")).ConfigureAwait(true) && Files(desk) == before, $"a fence's Paste puts both into the fence ([{string.Join(", ", desk.Held())}])");
        await UndoAsync(desk, 0).ConfigureAwait(true);
        await UndoAsync(desk, 0).ConfigureAwait(true);
        report.Expect(desk.Free().Contains("README") && desk.RectOf("Letter.txt") == letter, "undone, both are back");
    }
}
#endif
