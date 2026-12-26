#if DEBUG
using System.Runtime.InteropServices;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Widgets;
using Themia.Core.Files;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24491] [S-24493] Files told apart by a folder that stands in for the desktop, named as it is and by its short name, and the
/// others alone handed to the shell's own move.
/// </summary>
internal static partial class DropCheck
{
    private static async Task HereAlready(string outDir, CheckReport report)
    {
        var root = System.IO.Path.Combine(outDir, "here");
        var desk = System.IO.Path.Combine(root, "Desktop of the check");
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }

        Directory.CreateDirectory(System.IO.Path.Combine(desk, "Folder"));
        var there = System.IO.Path.Combine(desk, "A long name there.txt");
        var other = System.IO.Path.Combine(root, "Other.txt");
        var inner = System.IO.Path.Combine(desk, "Folder", "Inner.txt");
        foreach (var file in new[] { there, other, inner })
        {
            await File.WriteAllTextAsync(file, file).ConfigureAwait(true);
        }

        DesktopFolders.StandIn = desk;
        try
        {
            var brief = Brief(there);
            var told = FolderNames.OnDesktop([there, brief, there.ToUpperInvariant(), other, inner]);
            report.Expect(told.Here is [var key] && key == there && told.Others.SequenceEqual([other, inner]),
                $"the desktop's own file is known by its name, {(brief.Contains('~', StringComparison.Ordinal) ? "its short one" : "(this disk keeps no short one)")} and another case ({told.Here.Count} there, {told.Others.Count} others)");

            using var data = DragDropInterop.CreateDataObject([there, other], DropEffect.None);
            using var drag = new WidgetDrag(data.Pointer, SurfaceDrops.KeyLeftButton, 0, 0, Every);
            var way = drag.Desk.Way(drag.Keys, drag.RightButton, drag.Allowed);
            var over = drag.ForwardRestOver(desk);
            var done = drag.ForwardRestDrop(desk);
            var arrived = await ArrivesAsync(System.IO.Path.Combine(desk, "Other.txt")).ConfigureAwait(true);
            report.Expect(way == DesktopDropWay.Place && over.HasFlag(DropEffect.Move) && arrived && File.Exists(there) && !File.Exists(other) && !DesktopDrop.Answer(done).HasFlag(DropEffect.Move),
                $"with one from elsewhere, Windows moves that one alone ({over}, {done}; the source is told {DesktopDrop.Answer(done)})");
        }
        finally
        {
            DesktopFolders.StandIn = null;
        }
    }

    /// <summary>The path in 8.3 names, as an old program hands it over; the path itself where the disk keeps none.</summary>
    private static unsafe string Brief(string path)
    {
        var text = new char[1024];
        fixed (char* at = text)
        {
            var length = GetShortPathNameW(path, at, (uint)text.Length);
            return length == 0 || length >= text.Length ? path : new string(text, 0, (int)length);
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial uint GetShortPathNameW(string path, char* brief, uint length);
}
#endif
