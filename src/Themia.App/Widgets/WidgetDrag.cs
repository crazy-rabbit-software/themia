using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.App.Interop;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>[S-24490] What a drag of files that lie on the desktop already does where it is let go.</summary>
internal enum DeskLanding
{
    /// <summary>Not such a drag, or not only: a file operation.</summary>
    None,

    /// <summary>Icons the view shows move here.</summary>
    Moves,

    /// <summary>The view gets an icon it does not show.</summary>
    Adds,
}

/// <summary>
/// [S-1022] One OLE drag over a desktop surface, from the moment it enters to its drop or its leaving:
/// what it carries (read once, on entry, so a move over a widget never goes back to the source), the
/// keys and the effects the source allows as they change, and — for a view that drops into a folder —
/// the forwarding to that folder's shell drop target.
/// <para>
/// The source's data object is held (AddRef) for the drag's life, because OLE hands it over only on
/// entry and on the drop while a shell target has to be entered again whenever the folder under the
/// pointer changes. The surface creates and disposes the drag; a view uses it only inside the
/// <see cref="IWidgetDropTarget"/> calls.
/// </para>
/// <para>
/// A drag one of our own views started (<see cref="Themia.Sdk.WinUI.ItemDrag"/>) is not read from its
/// data object: that object hands out its files only when asked, by this very thread, which is the one
/// waiting here inside OLE's callback. What it carries is its offer, known in the process, and what a
/// folder's shell target is given is the shell's own data object for those paths, made when first
/// forwarded, exactly what Explorer would drag. The source's object still takes the caption.
/// </para>
/// <para>UI thread only, like every OLE drop callback.</para>
/// </summary>
internal sealed class WidgetDrag : IWidgetDrag, IDisposable
{
    private const string Scope = "surface-drop";

    private ComPtr _data;
    private ComPtr _forward;
    private string? _forwardFolder;

    /// <summary>[S-24493] Which data object the folder target was entered with: all of the drag's, or its <see cref="_rest"/>.</summary>
    private bool _forwardRest;

    /// <summary>[S-24493] The shell's own data object for the files that do not lie on the desktop already, made when first forwarded.</summary>
    private ComPtr _rest;
    private bool _restAsked;
    private DesktopDrop? _desk;
    private IReadOnlyList<DesktopItem>? _items;

    /// <summary>Whether the drag is one of our own views', and then the shell's data object for its paths once a forward asked for it (null ref: none, or it could not be made).</summary>
    private readonly bool _own;

    /// <summary>[S-23880] What a shell target is handed of a drag of our own: its files, or the shell items it carries in place of any.</summary>
    private readonly IReadOnlyList<string> _ownItems = [];
    private ComPtr _ownData;
    private bool _ownDataAsked;

    /// <param name="own">The offer of the drag when a view of ours started it (<c>ItemDrag.Running</c>), else null: a drag from elsewhere, read from <paramref name="data"/>.</param>
    public WidgetDrag(nint data, uint keys, int screenX, int screenY, DropEffect allowed, ItemDragOffer? own = null)
    {
        // 0: a drag of our own that reached the surface through XAML's drop events, which hand no OLE object.
        if (data != 0)
        {
            ComApi.AddRef(data);
        }

        _data = new ComPtr(data);
        Update(keys, screenX, screenY, allowed);

        if (own is not null)
        {
            _own = true;
            _ownItems = own.Paths.Count > 0 ? own.Paths : own.ShellItems;
            Paths = own.Paths;
            VirtualFileNames = [];
            Urls = [];

            // The shell's data object for files always carries their shell items.
            HasShellItems = Paths.Count > 0;
            return;
        }

        var paths = DragDropInterop.ReadPaths(data);

        // [S-1025] Chromium apps (VS Code) offer CF_HDROP and then fail to render it; the paths are
        // in their text as file:/// lines instead.
        Paths = paths.Count > 0 ? paths : SurfaceDrops.FileUrls(DragDropInterop.ReadText(data));
        VirtualFileNames = [.. DragDropInterop.ReadVirtualFiles(data).Select(v => v.File.RelativePath)];

        // A browser's link counts only when no file came with it (original S-34): a dragged image
        // carries both, and the file is what was meant.
        Urls = Paths.Count == 0 && VirtualFileNames.Count == 0 ? DragDropInterop.ReadUrls(data) : [];
        HasShellItems = DragDropInterop.HasShellItems(data);
    }

    /// <summary>[S-24491] Its files told apart: those that lie on the desktop already, and the others. Looked at once, when first asked.</summary>
    public DesktopDrop Desk => _desk ??= FolderNames.OnDesktop(Paths);

    /// <summary>[S-24898] What its files would be on the desktop, by their names and whether each is a folder ([S-25001] a file on this PC with its size, age and target too); none for links, which have no file yet. Looked at once, when first asked.</summary>
    public IReadOnlyList<DesktopItem> Items => _items ??= Paths.Count > 0
        ? [.. Paths.Select(path => FenceFactsReader.Read(FenceRules.ItemAt(path, Path.GetFileName(Path.TrimEndingDirectorySeparator(path)), Directory.Exists(path))))]
        : [.. VirtualFileNames.Select(name => FenceRules.ItemAt(name, name, isFolder: false))];

    /// <summary>[S-24490] What letting go here does to icons alone, no file touched; the surface clears it before every hover.</summary>
    public DeskLanding Lands { get; set; }

    /// <summary>[S-24498] What the last drop did to files, a move the shell answered None for included. For the undo log, never for the source.</summary>
    public DropEffect Performed { get; private set; }

    /// <summary>[S-24494] Whether the right button drags: seen while it was held, since a drop comes after it went up.</summary>
    public bool RightButton { get; private set; }

    /// <summary>
    /// The source's <c>IDataObject</c>: what the caption is set on, and whether the drag still runs.
    /// Valid inside the view calls; 0 once the drag ended.
    /// </summary>
    public nint Data => _data.Pointer;

    /// <summary>
    /// The data object the drag's content is read from and a shell target is handed: the source's, or
    /// for a drag of our own the shell's for its paths, made on first use. 0 when there is none.
    /// </summary>
    private nint Carried
    {
        get
        {
            if (!_own)
            {
                return _data.Pointer;
            }

            if (!_ownDataAsked && _ownItems.Count > 0)
            {
                _ownDataAsked = true;
                _ownData = DragDropInterop.CreateDataObject(_ownItems, DropEffect.None);
            }

            return _ownData.Pointer;
        }
    }

    /// <summary>File-system paths (<c>CF_HDROP</c>, or a Chromium app's <c>file:///</c> lines), in the source's order.</summary>
    public IReadOnlyList<string> Paths { get; }

    /// <summary>Web addresses (<c>UniformResourceLocatorW</c>, or http(s) text), only read when no file came with the drag.</summary>
    public IReadOnlyList<string> Urls { get; }

    /// <summary>How many "virtual" files it offers (Outlook attachments).</summary>
    public int VirtualFiles => VirtualFileNames.Count;

    /// <summary>The virtual files' relative names.</summary>
    public IReadOnlyList<string> VirtualFileNames { get; }

    /// <summary>The drag carries shell items (<c>Shell IDList Array</c>): every Explorer drag, and a Start-menu app, which has nothing else.</summary>
    public bool HasShellItems { get; }

    public IReadOnlyList<ShellItemInfo> ReadShellItems() => DragDropInterop.ReadShellItems(Carried);

    /// <summary>
    /// How many things the drag carries, for logs: its paths, else its virtual files (Explorer offers
    /// both for the same files), else its links.
    /// </summary>
    public int ItemCount => Paths.Count > 0 ? Paths.Count : VirtualFiles > 0 ? VirtualFiles : Urls.Count;

    public DropContent Content =>
        (Paths.Count > 0 ? DropContent.Files : DropContent.None)
        | (VirtualFiles > 0 ? DropContent.VirtualFiles : DropContent.None)
        | (Urls.Count > 0 ? DropContent.Urls : DropContent.None)
        | (HasShellItems ? DropContent.ShellItems : DropContent.None);

    /// <summary>The raw <c>MK_*</c> state of the last callback.</summary>
    public uint Keys { get; private set; }

    /// <summary>Ctrl held (copy rather than move, where that means something).</summary>
    public bool Ctrl => (Keys & SurfaceDrops.KeyControl) != 0;

    public bool Shift => (Keys & SurfaceDrops.KeyShift) != 0;

    /// <summary>The effects the source allows.</summary>
    public DropEffect Allowed { get; private set; }

    public int ScreenX { get; private set; }

    public int ScreenY { get; private set; }

    /// <summary>
    /// [S-1024] Where a drop would land, as the caption beside the drag image names it ("Move to
    /// <b>Downloads</b>"). A view sets it in <see cref="IWidgetDropTarget.DragOver"/>; the surface
    /// clears it before every call, and no place means no caption, just the cursor.
    /// </summary>
    public string? Place { get; set; }

    /// <summary>The surface's callbacks refresh the keys, the point and the allowed effects.</summary>
    public void Update(uint keys, int screenX, int screenY, DropEffect allowed)
    {
        Keys = keys;
        RightButton |= (keys & SurfaceDrops.KeyRightButton) != 0;
        ScreenX = screenX;
        ScreenY = screenY;
        Allowed = allowed;
    }

    /// <summary>
    /// [S-1022] Hover over <paramref name="folder"/>: the effect its shell drop target answers, entered
    /// afresh when the folder changed (the previous one is left). <paramref name="forced"/> makes the
    /// shell do that effect (<see cref="SurfaceDrops.KeysFor"/>); None keeps the user's keys, so the
    /// shell's own defaults apply (move on one volume, copy across).
    /// </summary>
    public DropEffect ForwardOver(string folder, DropEffect forced) => Over(folder, forced, rest: false);

    /// <summary>[S-24493] <see cref="ForwardOver"/> with the files alone that do not lie on the desktop already.</summary>
    public DropEffect ForwardRestOver(string folder) => Over(folder, DropEffect.None, rest: true);

    /// <summary>What a folder's target is handed: all of it, or the files that do not lie on the desktop already.</summary>
    private nint Handed(bool rest)
    {
        if (!rest)
        {
            return Carried;
        }

        if (!_restAsked && Desk.Others.Count > 0)
        {
            _restAsked = true;
            _rest = DragDropInterop.CreateDataObject(Desk.Others, DropEffect.None);
        }

        return _rest.Pointer;
    }

    private DropEffect Over(string folder, DropEffect forced, bool rest)
    {
        var keys = SurfaceDrops.Hovering(SurfaceDrops.KeysFor(forced, Keys), RightButton);
        var allowed = forced == DropEffect.None ? Allowed : Allowed & forced;

        if (allowed == DropEffect.None || Handed(rest) == 0)
        {
            EndForward();
            return DropEffect.None;
        }

        if (_forwardFolder is null || _forwardRest != rest || !FileDrops.SamePath(_forwardFolder, folder))
        {
            EndForward();
            _forwardRest = rest;
            _forward = DragDropInterop.FolderDropTarget(folder);

            // [S-5549] Remembered even when the shell has no target there (a text file on the desktop):
            // the next hover over the same item answers None at once instead of asking (and logging) again.
            _forwardFolder = folder;

            if (_forward.IsNull)
            {
                return DropEffect.None;
            }

            return DragDropInterop.TargetEnter(_forward.Pointer, Handed(rest), keys, ScreenX, ScreenY, allowed);
        }

        return _forward.IsNull ? DropEffect.None : DragDropInterop.TargetOver(_forward.Pointer, keys, ScreenX, ScreenY, allowed);
    }

    /// <summary>
    /// [S-1022] Drop into <paramref name="folder"/> through its shell drop target: the shell copies,
    /// moves or links, with its own conflict and progress UI and the source's move handshake. Returns
    /// what it did.
    /// </summary>
    public DropEffect ForwardDrop(string folder, DropEffect forced) => Dropped(folder, forced, rest: false);

    /// <summary>
    /// [S-24493] <see cref="ForwardDrop"/> with the files alone that do not lie on the desktop already. The shell's move handshake is
    /// with the data object made for them, not the source's: the source is answered by <see cref="DesktopDrop.Answer"/>.
    /// </summary>
    public DropEffect ForwardRestDrop(string folder) => Dropped(folder, DropEffect.None, rest: true);

    private DropEffect Dropped(string folder, DropEffect forced, bool rest)
    {
        // Hover at this exact spot first: a drop without the hover before it is not something a shell
        // target is promised to handle, and a target that answers None would refuse the drop anyway.
        if (Over(folder, forced, rest) == DropEffect.None || _forward.IsNull)
        {
            EndForward();
            return DropEffect.None;
        }

        var keys = SurfaceDrops.KeysFor(forced, Keys);
        var allowed = forced == DropEffect.None ? Allowed : Allowed & forced;
        var target = _forward.Detach();
        _forwardFolder = null;

        try
        {
            var done = DragDropInterop.TargetDrop(target, Handed(rest), keys, ScreenX, ScreenY, allowed);
            Performed = done != DropEffect.None ? done : DragDropInterop.ReadPerformed(Handed(rest));
            Log.Debug(Scope, $"dropped {ItemCount} item(s) into the shell's target: {done} ({Performed})");
            return done;
        }
        finally
        {
            ComApi.Release(target);
        }
    }

    /// <summary>Leave the folder target, if one is entered.</summary>
    public void EndForward()
    {
        if (!_forward.IsNull)
        {
            DragDropInterop.TargetLeave(_forward.Pointer);
            _forward.Dispose();
        }

        _forwardFolder = null;
    }

    /// <summary>
    /// Save the drag's virtual files under <paramref name="destination"/>, for a view that takes them
    /// itself rather than through a folder's shell target. Returns the paths written.
    /// </summary>
    public IReadOnlyList<string> SaveVirtualFiles(string destination)
        => _data.IsNull || _own ? [] : DragDropInterop.SaveVirtualFiles(_data.Pointer, destination);

    public void Dispose()
    {
        EndForward();
        _rest.Dispose();
        _ownData.Dispose();
        _data.Dispose();
    }
}
