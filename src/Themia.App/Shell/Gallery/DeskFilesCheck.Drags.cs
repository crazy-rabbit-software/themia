#if DEBUG
using System.Runtime.InteropServices;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23880]..[S-23884] The icons dragged with the right button, dropped on another icon, and what lands in a fence from its own menu.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task DragsAsync(Desk desk)
    {
        for (var on = 0; on < desk.Surfaces.Count; on++)
        {
            await NeighboursAsync(desk, on).ConfigureAwait(true);
            await RightDropsAsync(desk, on).ConfigureAwait(true);
        }

        await HereDropsAsync(desk).ConfigureAwait(true);
        await OntoIconsAsync(desk).ConfigureAwait(true);
        await FenceShortcutsAsync(desk).ConfigureAwait(true);
    }

    /// <summary>
    /// [S-24780] The widgets and icons near where a drag of the desktop's own icons lands show their corners, as in a move: the drag a
    /// move becomes once it passed over a folder or left the desktop, and a move aimed at this display from another.
    /// </summary>
    private static async Task NeighboursAsync(Desk desk, int on)
    {
        var report = desk.Report;
        var display = $"display {on + 1}: ";
        var surface = desk.Surfaces[on];
        var fence = surface.CardFor(desk.Fence)!;
        var held = desk.Card("Notes.txt", on);
        var (box, icon) = (surface.Layout.Find(desk.Fence)!.Rect, desk.RectOf("Notes.txt", on)!.Value);
        var beside = (X: box.X - (icon.W * 0.6), Y: box.Y + (box.H / 2));

        await DragAsync(desk, on, "Notes.txt", 0.3, 0.8).ConfigureAwait(true);
        report.Expect(fence.CornersForCheck == 0, $"{display}dragged far from the fence, it shows no corners ({fence.CornersForCheck:0.00}) [S-24780]");
        desk.Host.RightDragOver(surface, Screen(desk, on, beside.X, beside.Y), SurfaceDrops.KeyRightButton);
        report.Expect(fence.CornersForCheck > 0.3, $"{display}dragged beside the fence, it shows its corners ({fence.CornersForCheck:0.00}) [S-24780]");
        report.Expect(held.CornersForCheck == 0, $"{display}the icon left where it stands shows none ({held.CornersForCheck:0.00}) [S-24780]");
        await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(desk.Folder, "..", "..", $"neighbours-{on + 1}.png"), Scope).ConfigureAwait(true);
        desk.Host.RightDragOver(surface, Screen(desk, on, 0.3, 0.8), SurfaceDrops.KeyRightButton);
        report.Expect(fence.CornersForCheck == 0, $"{display}dragged away again, its corners are gone ({fence.CornersForCheck:0.00}) [S-24780]");
        desk.Host.RightDragOver(surface, Screen(desk, on, beside.X, beside.Y), SurfaceDrops.KeyRightButton);
        await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);
        report.Expect(fence.CornersForCheck == 0, $"{display}the drag given up, its corners are gone ({fence.CornersForCheck:0.00}) [S-24780]");
        held.CheckRightRelease();
        await Desk.TurnsAsync().ConfigureAwait(true);

        var id = held.Model.Id;
        surface.AimAt(Screen(desk, on, beside.X, beside.Y), PlacementPayload.FromView(surface.Layout, [id], PlacementMode.Move, id)!);
        report.Expect(fence.CornersForCheck > 0.3, $"{display}a move aimed here from another display, beside the fence: it shows its corners ({fence.CornersForCheck:0.00}) [S-24780]");
        surface.HideGhost();
        report.Expect(fence.CornersForCheck == 0, $"{display}the move elsewhere again, its corners are gone ({fence.CornersForCheck:0.00}) [S-24780]");
    }

    /// <summary>[S-23881] Copy here, Move here, Create shortcuts here, Cancel and Escape, on empty desktop and over the fence.</summary>
    private static async Task RightDropsAsync(Desk desk, int on)
    {
        var report = desk.Report;
        var display = $"display {on + 1}: ";
        var home = desk.RectOf("Notes.txt", on);
        string[] Copies() => Directory.GetFiles(desk.Folder, "Notes - *.txt");
        string[] Links() => Directory.GetFiles(desk.Folder, "Notes*.lnk");

        await DragAsync(desk, on, "Notes.txt", 0.45, 0.8).ConfigureAwait(true);
        report.Expect(desk.Surfaces[on].ShowsDragPicture && desk.RectOf("Notes.txt", on) == home, display + "the icon stays, its picture follows the pointer");
        desk.Card("Notes.txt", on).CheckRightRelease();
        var lines = await desk.MenuAsync(on).ConfigureAwait(true);
        var words = new[] { Str.Desktop_Drop_Copy, Str.Desktop_Drop_Move, Str.Desktop_Drop_Shortcuts, Str.Common_Cancel }.Select(s => s.Text());
        report.Expect(lines.SequenceEqual(words), $"{display}let go, it asks ({string.Join(" | ", lines)})");
        report.Expect(await desk.UntilAsync(() => desk.Host.RunningOffer is null).ConfigureAwait(true) && !desk.Surfaces[on].ShowsDragPicture
            && desk.RectOf("Notes.txt", on) == home && Copies().Length + Links().Length == 0, display + "its menu closed, nothing happened");

        foreach (var (line, what, made) in new (Str, string, Func<string[]>)[] { (Str.Desktop_Drop_Copy, "Copy here", Copies), (Str.Desktop_Drop_Shortcuts, "Create shortcuts here", Links) })
        {
            await DragAsync(desk, on, "Notes.txt", 0.45, 0.8).ConfigureAwait(true);
            desk.Card("Notes.txt", on).CheckRightRelease();
            await desk.ChooseAsync(on, line.Text()).ConfigureAwait(true);
            await desk.UntilAsync(() => made() is [var file] && desk.WidgetOf(Path.GetFileName(file)) is not null).ConfigureAwait(true);
            var name = made() is [var one] ? Path.GetFileName(one) : string.Empty;
            var near = name.Length > 0 && desk.RectOf(name, on) is { } at && Math.Abs(at.X + (at.W / 2) - 0.45) < 0.08 && Math.Abs(at.Y + (at.H / 2) - 0.8) < 0.12;
            report.Expect(near && desk.RectOf("Notes.txt", on) == home, $"{display}{what} makes \"{name}\" there, the icon staying");
            await UndoAsync(desk, on).ConfigureAwait(true);
            report.Expect(await desk.UntilAsync(() => made().Length == 0 && desk.WidgetOf(name) is null).ConfigureAwait(true), $"{display}Ctrl+Z takes it away");
        }

        await DragAsync(desk, on, "Notes.txt", 0.45, 0.8).ConfigureAwait(true);
        desk.Card("Notes.txt", on).CheckRightRelease();
        await desk.ChooseAsync(on, Str.Desktop_Drop_Move.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.RectOf("Notes.txt", on) is { } to && Math.Abs(to.Y + (to.H / 2) - 0.8) < 0.12 && to != home).ConfigureAwait(true)
            && File.Exists(desk.Key("Notes.txt")), display + "Move here moves the icon");
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.RectOf("Notes.txt", on) == home).ConfigureAwait(true), display + "Ctrl+Z puts it back");

        var (fx, fy) = FenceSpot(desk, on);
        await DragAsync(desk, on, "Notes.txt", fx, fy).ConfigureAwait(true);
        desk.Card("Notes.txt", on).CheckRightRelease();
        await desk.ChooseAsync(on, Str.Desktop_Drop_Copy.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.Held().Any(n => n.StartsWith("Notes - ", StringComparison.Ordinal))).ConfigureAwait(true)
            && !desk.Held().Contains("Notes.txt"), $"{display}over the fence, the copy is the fence's ([{string.Join(", ", desk.Held())}])");
        await UndoAsync(desk, on).ConfigureAwait(true);
        await desk.UntilAsync(() => Copies().Length == 0).ConfigureAwait(true);

        await DragAsync(desk, on, "Notes.txt", fx, fy).ConfigureAwait(true);
        desk.Card("Notes.txt", on).CheckRightRelease();
        await desk.ChooseAsync(on, Str.Desktop_Drop_Move.Text()).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.Held().Contains("Notes.txt")).ConfigureAwait(true) && Copies().Length == 0, display + "over the fence, Move here gives it the icon");
        await UndoAsync(desk, on).ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => !desk.Held().Contains("Notes.txt") && desk.RectOf("Notes.txt", on) == home).ConfigureAwait(true), display + "Ctrl+Z takes it out again");

        await DragAsync(desk, on, "Notes.txt", 0.45, 0.8).ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);
        report.Expect(desk.Host.RunningOffer is null && !desk.Surfaces[on].ShowsDragPicture, display + "Escape gives the drag up");
        desk.Card("Notes.txt", on).CheckRightRelease();
        desk.Context("Notes.txt", on);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(desk.Surfaces[on].DebugRoot.XamlRoot).Count == 0, display + "its release opens no menu of the icon");
    }

    /// <summary>[S-23882] Onto a folder's icon: the left button's drop goes in, the right button's asks with Windows' own menu, also for a drag from outside.</summary>
    private static async Task OntoIconsAsync(Desk desk)
    {
        var report = desk.Report;
        var (x, y) = Middle(desk, "Folder A");
        await DragAsync(desk, 0, "Letter.txt", x, y).ConfigureAwait(true);
        var asked = MenuSeenAsync();
        desk.Card("Letter.txt").CheckRightRelease();
        report.Expect(await asked.ConfigureAwait(true) && File.Exists(desk.Key("Letter.txt")), "with the right button onto a folder: Windows' menu opens, and closed it does nothing");
        await desk.UntilAsync(() => desk.Host.RunningOffer is null).ConfigureAwait(true);

        await DragAsync(desk, 0, "Letter.txt", x, y, SurfaceDrops.KeyLeftButton).ConfigureAwait(true);
        desk.Card("Letter.txt").CheckRightRelease();
        report.Expect(await desk.UntilAsync(() => File.Exists(desk.Key(Path.Combine("Folder A", "Letter.txt"))) && desk.WidgetOf("Letter.txt") is null).ConfigureAwait(true),
            "one of the desktop's icons dropped on a folder's goes into it");

        var elsewhere = Path.Combine(Path.GetDirectoryName(desk.Folder)!, "outside");
        Directory.CreateDirectory(elsewhere);
        var file = Path.Combine(elsewhere, "Right.txt");
        await File.WriteAllTextAsync(file, "right").ConfigureAwait(true);
        using var data = DragDropInterop.CreateDataObject([file], DropEffect.None);
        const DropEffect All = DropEffect.Copy | DropEffect.Move | DropEffect.Link;
        var at = Screen(desk, 0, 0.45, 0.8);
        _ = desk.Surfaces[0].Enter(data.Pointer, SurfaceDrops.KeyRightButton, at.X, at.Y, All);
        asked = MenuSeenAsync();
        _ = desk.Surfaces[0].Drop(data.Pointer, 0, at.X, at.Y, All);
        report.Expect(await asked.ConfigureAwait(true) && File.Exists(file) && !File.Exists(desk.Key("Right.txt")), "a file dragged in from outside with the right button: Windows' menu opens, and closed it does nothing");
    }

    /// <summary>[S-23884] Paste and Paste shortcut on the fence's own menu bring into the fence.</summary>
    private static async Task FenceShortcutsAsync(Desk desk)
    {
        HostFileClipboard.Instance.SetFiles([desk.Key("README"), desk.Key("Folder B")], cut: false);
        var surface = desk.Surfaces[0];
        var (x, y) = FenceSpot(desk, 0);
        foreach (var (line, count, what) in new[] { (Str.Desktop_Menu_PasteShortcut, 2, "Paste shortcut"), (Str.CtxMenu_Paste, 2, "Paste") })
        {
            var before = desk.Held();
            desk.Host.DesktopBackgroundMenu(surface, new Point(x * surface.Metrics.Width, y * surface.Metrics.Height), classic: false);
            await desk.ChooseAsync(0, line.Text()).ConfigureAwait(true);
            report().Expect(await desk.UntilAsync(() => desk.Held().Except(before).Count() == count).ConfigureAwait(true), $"{what} on a fence's menu lands in the fence ([{string.Join(", ", desk.Held().Except(before))}])");
            await UndoAsync(desk, 0).ConfigureAwait(true);
            report().Expect(await desk.UntilAsync(() => desk.Held().SequenceEqual(before)).ConfigureAwait(true), $"Ctrl+Z takes what {what} made away, all of it");
        }

        CheckReport report() => desk.Report;
    }

    private static async Task UndoAsync(Desk desk, int on)
    {
        await Desk.TurnsAsync().ConfigureAwait(true);
        desk.ClickEmpty(on);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
    }

    /// <summary>The right button pressed on <paramref name="name"/> and dragged to a place of the display, still held.</summary>
    private static async Task DragAsync(Desk desk, int on, string name, double x, double y, uint keys = SurfaceDrops.KeyRightButton)
    {
        await Desk.TurnsAsync().ConfigureAwait(true);
        var card = desk.Card(name, on);
        var from = new Point(Microsoft.UI.Xaml.Controls.Canvas.GetLeft(card) + (card.ActualWidth / 2), Microsoft.UI.Xaml.Controls.Canvas.GetTop(card) + 20);
        if (!card.CheckRightDrag(from, new Point(from.X + 30, from.Y + 30)))
        {
            desk.Report.Expect(false, $"a right-button drag of {name} begins");
            return;
        }

        desk.Host.RightDragOver(desk.Surfaces[on], Screen(desk, on, x, y), keys);
        await Desk.TurnsAsync().ConfigureAwait(true);
    }

    private static Win32.Point Screen(Desk desk, int on, double x, double y)
        => desk.Surfaces[on].ToScreen(new Point(x * desk.Surfaces[on].Metrics.Width, y * desk.Surfaces[on].Metrics.Height));

    private static (double X, double Y) Middle(Desk desk, string name) => desk.RectOf(name) is { } r ? (r.X + (r.W / 2), r.Y + (r.H / 2)) : (0, 0);

    /// <summary>Empty body of the fence, in its last row.</summary>
    private static (double X, double Y) FenceSpot(Desk desk, int on)
        => desk.Surfaces[on].Layout.Find(desk.Fence)!.Rect is var r ? (r.X + (r.W * 0.6), r.Y + (r.H * 0.75)) : (0, 0);

    /// <summary>Whether a classic menu opens within some seconds; it is closed again with Escape, from beside its loop.</summary>
    private static Task<bool> MenuSeenAsync() => Task.Run(static async () =>
    {
        for (var i = 0; i < 100; i++)
        {
            if (FindWindowExW(0, 0, "#32768", null) is var menu and not 0)
            {
                await Task.Delay(100).ConfigureAwait(false);
                Win32.PostMessage(menu, 0x0100, (nint)VirtualKey.Escape, 1);
                return true;
            }

            await Task.Delay(50).ConfigureAwait(false);
        }

        return false;
    });

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowExW(nint parent, nint after, string? className, string? windowName);
}
#endif
