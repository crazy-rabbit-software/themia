#if DEBUG
using Themia.App.Services.Files;
using Themia.App.Widgets;
using Themia.Core.Files;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23740] What browsers, mail programs and apps offer, each dropped twice into a scratch folder: once straight into the folder's
/// own shell target, which is what Windows' desktop does, and once by the surface's own path (the route, then the forward). The two
/// have to bring the same files.
/// </summary>
internal static partial class DropCheck
{
    private static readonly byte[] Payload = "stand-in"u8.ToArray();

    private static async Task Sources(string outDir, CheckReport report)
    {
        var descriptor = StandInDragSource.Format("FileGroupDescriptorW");
        var descriptorA = StandInDragSource.Format("FileGroupDescriptor");
        var contents = StandInDragSource.Format("FileContents");
        var url = StandInDragSource.Format("UniformResourceLocatorW");
        var urlA = StandInDragSource.Format("UniformResourceLocator");
        const string Address = "https://example.com/page";
        var held = System.IO.Path.Combine(outDir, "src", "Held back.eml");
        await File.WriteAllBytesAsync(held, Payload).ConfigureAwait(true);

        (string Name, Func<StandInDragSource> Make)[] sources =
        [
            ("an image from a web page", () => new StandInDragSource()
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "photo.jpg")).With(contents, Payload, 0)
                .With(url, StandInDragSource.Text("https://example.com/photo.jpg")).With(StandInDragSource.UnicodeText, StandInDragSource.Text("https://example.com/photo.jpg"))),
            ("a link from a web page", () => new StandInDragSource()
                .With(url, StandInDragSource.Text(Address)).With(StandInDragSource.UnicodeText, StandInDragSource.Text(Address))
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "Example.url")).With(contents, "[InternetShortcut]\r\nURL=https://example.com/page\r\n"u8.ToArray(), 0)),
            ("a bare address", () => new StandInDragSource().With(url, StandInDragSource.Text(Address)).With(StandInDragSource.UnicodeText, StandInDragSource.Text(Address))),
            ("a bare ANSI address", () => new StandInDragSource().With(urlA, "https://example.com/page\0"u8.ToArray())),
            ("a mail of the new Outlook, an attachment of a web mail (held back till the drop)", () => new StandInDragSource()
                .With(StandInDragSource.Hdrop, DropFiles.Encode([held]), heldBack: true)),
            ("a mail of classic Outlook", () => new StandInDragSource()
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "Budget.msg")).WithObject(contents, Payload, 0, storage: true)),
            ("three mails", () => new StandInDragSource()
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "One.msg", "Two.msg", "Three.msg"))
                .WithObject(contents, Payload, 0, storage: true).WithObject(contents, Payload, 1, storage: true).WithObject(contents, Payload, 2, storage: true)),
            ("an attachment as a stream", () => new StandInDragSource()
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "Report.pdf")).WithObject(contents, Payload, 0, storage: false)),
            ("a mail with a name Windows refuses", () => new StandInDragSource()
                .With(descriptor, StandInDragSource.Descriptor(unicode: true, "RE: Budget?.msg")).With(contents, Payload, 0)),
            ("an old program's file (ANSI names)", () => new StandInDragSource()
                .With(descriptorA, StandInDragSource.Descriptor(unicode: false, "Old.txt")).With(contents, Payload, 0)),
            ("selected text", () => new StandInDragSource().With(StandInDragSource.UnicodeText, StandInDragSource.Text("Some words"))),
            ("a picture with no file", () => new StandInDragSource().With(StandInDragSource.Dib, new byte[40 + 4])),
        ];

        for (var i = 0; i < sources.Length; i++)
        {
            var (name, make) = sources[i];
            var windows = await Dropped(System.IO.Path.Combine(outDir, $"windows-{i}"), make, Straight).ConfigureAwait(true);
            await File.WriteAllBytesAsync(held, Payload).ConfigureAwait(true); // the shell may have moved it
            var themia = await Dropped(System.IO.Path.Combine(outDir, $"themia-{i}"), make, BySurface).ConfigureAwait(true);
            report.Expect(windows == themia, $"{name}: Windows {windows}; Themia {themia}");
        }
    }

    /// <summary>One drop of a fresh source into an empty <paramref name="folder"/>: the effect and what the folder holds after it.</summary>
    private static async Task<string> Dropped(string folder, Func<StandInDragSource> make, Func<StandInDragSource, string, DropEffect> drop)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }

        Directory.CreateDirectory(folder);
        using var source = make();
        var effect = drop(source, folder);
        if (effect != DropEffect.None && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            await RenderSettle.SignalAsync(Made(folder), "the shell's copy", CopyCeiling).ConfigureAwait(true);
        }

        var names = Directory.EnumerateFileSystemEntries(folder).Select(System.IO.Path.GetFileName).Order(StringComparer.Ordinal);
        return $"{effect} [{string.Join(", ", names)}]";
    }

    private static async Task Made(string folder)
    {
        using var watcher = new FileSystemWatcher(folder);
        var made = new TaskCompletionSource();
        watcher.Created += (_, _) => made.TrySetResult();
        watcher.EnableRaisingEvents = true;
        if (!Directory.EnumerateFileSystemEntries(folder).Any())
        {
            await made.Task.ConfigureAwait(true);
        }
    }

    private const DropEffect Every = DropEffect.Copy | DropEffect.Move | DropEffect.Link;

    /// <summary>What Windows' desktop does: the folder's own target, asked and dropped into.</summary>
    private static DropEffect Straight(StandInDragSource source, string folder)
    {
        using var target = DragDropInterop.FolderDropTarget(folder);
        var over = DragDropInterop.TargetEnter(target.Pointer, source.Pointer, SurfaceDrops.KeyLeftButton, 0, 0, Every);
        if (over == DropEffect.None)
        {
            DragDropInterop.TargetLeave(target.Pointer);
            return over;
        }

        source.LetGo = true;
        return DragDropInterop.TargetDrop(target.Pointer, source.Pointer, SurfaceDrops.KeyLeftButton, 0, 0, Every);
    }

    /// <summary>The surface's way, over bare desktop: the drag read, its route, the forward.</summary>
    private static DropEffect BySurface(StandInDragSource source, string folder)
    {
        using var drag = new WidgetDrag(source.Pointer, SurfaceDrops.KeyLeftButton, 0, 0, Every);
        if (SurfaceDrops.Route(SurfaceHit.Empty, editMode: false, widgetTakesDrops: false) != DropRoute.Desktop
            || drag.ForwardOver(folder, DropEffect.None) == DropEffect.None)
        {
            return DropEffect.None;
        }

        source.LetGo = true;
        return drag.ForwardDrop(folder, DropEffect.None);
    }
}
#endif
