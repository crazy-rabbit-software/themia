#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Themia.App.Interop;
using Themia.Core.Files;
using Themia.Sdk.WinUI;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23740]..[S-23744] What a Windows user expects of the desktop beyond its files' own commands.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task ParityAsync(Desk desk)
    {
        await ArrivalsAsync(desk).ConfigureAwait(true);
        ClipboardKept(desk);
        await KeysAsync(desk).ConfigureAwait(true);
        await RenameSeveralAsync(desk).ConfigureAwait(true);
        await PicturesAsync(desk).ConfigureAwait(true);
        await DropsAsync(desk).ConfigureAwait(true);
    }

    /// <summary>[S-23745] What another program writes to the desktop folder comes, goes and is renamed on the desktop, one after the other.</summary>
    private static async Task ArrivalsAsync(Desk desk)
    {
        var slowest = TimeSpan.Zero;
        var missed = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            var (name, now) = ($"saved {i}.txt", $"kept {i}.txt");
            await File.WriteAllTextAsync(desk.Key(name), name).ConfigureAwait(true);
            await SeenAsync($"{name} made", () => desk.WidgetOf(name) is not null).ConfigureAwait(true);
            File.Move(desk.Key(name), desk.Key(now));
            await SeenAsync($"{name} renamed", () => desk.WidgetOf(now) is not null && desk.WidgetOf(name) is null).ConfigureAwait(true);
            File.Delete(desk.Key(now));
            await SeenAsync($"{now} deleted", () => desk.WidgetOf(now) is null).ConfigureAwait(true);
        }

        desk.Report.Expect(missed.Count == 0, $"every file another program makes, renames and deletes is seen (slowest {slowest.TotalMilliseconds:0} ms; missed: {string.Join(", ", missed)})");

        async Task SeenAsync(string what, Func<bool> done)
        {
            var since = System.Diagnostics.Stopwatch.StartNew();
            if (!await desk.UntilAsync(done).ConfigureAwait(true))
            {
                missed.Add(what);
            }

            slowest = since.Elapsed > slowest ? since.Elapsed : slowest;
        }
    }

    /// <summary>[S-23746] A move that ends empties the clipboard it was pasted from, never what was copied since.</summary>
    private static void ClipboardKept(Desk desk)
    {
        var clipboard = Themia.App.Services.Files.HostFileClipboard.Instance;
        clipboard.SetFiles([desk.Key("Notes.txt")], cut: true);
        var pasted = clipboard.Read()!;
        clipboard.SetFiles([desk.Key("Letter.txt")], cut: true);
        clipboard.CompleteCut(pasted);
        desk.Report.Expect(clipboard.HasFiles && clipboard.IsCut(desk.Key("Letter.txt")), "what was cut while a paste moved its files stays on the clipboard");
        clipboard.CompleteCut(clipboard.Read()!);
        desk.Report.Expect(!clipboard.HasFiles, "a pasted cut leaves the clipboard empty");
    }

    private static async Task KeysAsync(Desk desk)
    {
        var report = desk.Report;
        await File.WriteAllTextAsync(desk.Key("Keys.txt"), "keys").ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Keys.txt") is not null).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        desk.Click("Keys.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Insert, ctrl: true).ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Insert, shift: true).ConfigureAwait(true);
        await desk.UntilAsync(() => Directory.GetFiles(desk.Folder, "Keys - *.txt").Length == 1).ConfigureAwait(true);
        report.Expect(Directory.GetFiles(desk.Folder, "Keys - *.txt").Length == 1, "Ctrl+Insert, Shift+Insert copy and paste");
        desk.Click("Keys.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.D, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Keys.txt") is null && !File.Exists(desk.Key("Keys.txt"))).ConfigureAwait(true);
        report.Expect(!File.Exists(desk.Key("Keys.txt")), "Ctrl+D deletes, as Delete");

        var asked = 0;
        ShutDownDialog.StandIn = () => asked++;
        try
        {
            foreach (var surface in desk.Surfaces)
            {
                Desk.HoldAlt(true);
                Win32.PostMessage(surface.Hwnd, 0x0112, 0xF060, 0);
                await Desk.TurnsAsync().ConfigureAwait(true);
                Desk.HoldAlt(false);
            }

            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(asked == desk.Surfaces.Count && desk.Surfaces.All(s => s.IsAlive && Win32.IsWindow(s.Hwnd)), $"Alt+F4 opens Windows' shut-down dialog and the desktop stays ({asked})");
        }
        finally
        {
            ShutDownDialog.StandIn = null;
        }

        report.Expect(ShutDownDialog.Available, "Windows has that dialog (asked, not opened)");
    }

    private static async Task RenameSeveralAsync(Desk desk)
    {
        var report = desk.Report;
        foreach (var name in (string[])["s1.txt", "s2.log", "Trip (2).log"])
        {
            await File.WriteAllTextAsync(desk.Key(name), name).ConfigureAwait(true);
        }

        await desk.UntilAsync(() => desk.WidgetOf("s1.txt") is not null && desk.WidgetOf("s2.log") is not null && desk.WidgetOf("Trip (2).log") is not null).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        var place = desk.RectOf("s2.log");
        desk.Click("s2.log");
        desk.Click("s1.txt", ctrl: true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.F2).ConfigureAwait(true);
        if (await desk.BoxAsync("F2 with two selected").ConfigureAwait(true) is not { } box)
        {
            return;
        }

        box.Text = "Trip.txt";
        await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("Trip (1).txt") is not null && desk.WidgetOf("Trip (3).log") is not null).ConfigureAwait(true);
        report.Expect(File.Exists(desk.Key("Trip (1).txt")) && File.Exists(desk.Key("Trip (3).log")) && desk.RectOf("Trip (3).log") == place, "F2 on two: both take the name, numbered, each with its extension, in their places");
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => desk.WidgetOf("s1.txt") is not null && desk.WidgetOf("s2.log") is not null).ConfigureAwait(true);
        report.Expect(File.Exists(desk.Key("s1.txt")) && File.Exists(desk.Key("s2.log")), "one Ctrl+Z gives both their names back");
    }

    private static async Task PicturesAsync(Desk desk)
    {
        var report = desk.Report;
        await PaintAsync(desk.Key("Photo.png"), 0xE0, 0x20, 0x20).ConfigureAwait(true);
        await desk.UntilAsync(() => Shown() is { R: > 180, B: < 90 }).ConfigureAwait(true);
        report.Expect(Shown() is { R: > 180, B: < 90 }, $"a photo's icon is its thumbnail ({Shown()})");
        await PaintAsync(desk.Key("Photo.png"), 0x20, 0x20, 0xE0).ConfigureAwait(true);
        await desk.UntilAsync(() => Shown() is { B: > 180, R: < 90 }).ConfigureAwait(true);
        report.Expect(Shown() is { B: > 180, R: < 90 }, $"changed, it is the new picture ({Shown()})");

        // The middle of the picture the card draws.
        (byte R, byte G, byte B)? Shown()
        {
            if (desk.WidgetOf("Photo.png") is not { } widget || desk.Surfaces[0].CardFor(widget.Id)?.View is not IDesktopIconView { DragIcon: { } icon })
            {
                return null;
            }

            var at = (((icon.Height / 2) * icon.Width) + (icon.Width / 2)) * 4;
            return (icon.Bgra[at + 2], icon.Bgra[at + 1], icon.Bgra[at]);
        }
    }

    private static async Task PaintAsync(string path, byte r, byte g, byte b)
    {
        const int Width = 320, Height = 200;
        var pixels = new byte[Width * Height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (b, g, r, 255);
        }

        using var stream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, Width, Height, 96, 96, pixels);
        await encoder.FlushAsync();
        var bytes = new byte[stream.Size];
        await stream.AsStreamForRead(0).ReadExactlyAsync(bytes).ConfigureAwait(true);
        await File.WriteAllBytesAsync(path, bytes).ConfigureAwait(true);
    }

    /// <summary>A mail held back till the drop and a web page's image, dropped on each display's own surface.</summary>
    private static async Task DropsAsync(Desk desk)
    {
        var report = desk.Report;
        var elsewhere = Path.Combine(Path.GetDirectoryName(desk.Folder)!, "mail");
        Directory.CreateDirectory(elsewhere);
        for (var on = 0; on < desk.Surfaces.Count; on++)
        {
            var mail = $"Mail {on}.eml";
            var held = Path.Combine(elsewhere, mail);
            await File.WriteAllTextAsync(held, "mail").ConfigureAwait(true);
            using (var source = new StandInDragSource().With(StandInDragSource.Hdrop, DropFiles.Encode([held]), heldBack: true))
            {
                await DropAsync(source, on, mail, 0.55, 0.62).ConfigureAwait(true);
            }

            var image = $"web {on}.jpg";
            using (var source = new StandInDragSource()
                .With(StandInDragSource.Format("FileGroupDescriptorW"), StandInDragSource.Descriptor(unicode: true, image))
                .With(StandInDragSource.Format("FileContents"), "jpg"u8.ToArray(), 0))
            {
                await DropAsync(source, on, image, 0.7, 0.4).ConfigureAwait(true);
            }
        }

        async Task DropAsync(StandInDragSource source, int on, string name, double x, double y)
        {
            var surface = desk.Surfaces[on];
            var origin = default(Win32.Point);
            _ = Win32.ClientToScreen(surface.Hwnd, ref origin);
            var scale = surface.DebugRoot.XamlRoot.RasterizationScale;
            var (sx, sy) = (origin.X + (int)(x * surface.Metrics.Width * scale), origin.Y + (int)(y * surface.Metrics.Height * scale));
            var over = surface.Enter(source.Pointer, SurfaceDrops.KeyLeftButton, sx, sy, DropEffect.Copy);
            source.LetGo = true;
            var done = surface.Drop(source.Pointer, SurfaceDrops.KeyLeftButton, sx, sy, DropEffect.Copy);
            await desk.UntilAsync(() => desk.WidgetOf(name) is not null).ConfigureAwait(true);
            var rect = desk.RectOf(name, on);
            var near = rect is { } at && Math.Abs(at.X + (at.W / 2) - x) < 0.08 && Math.Abs(at.Y + (at.H / 2) - y) < 0.12;
            report.Expect(over == DropEffect.Copy && near, $"display {on + 1}: {name} is taken ({over}, {done}) and lands where it was dropped ({rect})");
            await Desk.TurnsAsync().ConfigureAwait(true);
            desk.Click("Folder A", on);
            await Desk.TurnsAsync().ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
            await desk.UntilAsync(() => desk.WidgetOf(name) is null && !File.Exists(desk.Key(name))).ConfigureAwait(true);
            report.Expect(!File.Exists(desk.Key(name)), $"Ctrl+Z takes {name} away again");
        }
    }
}
#endif
