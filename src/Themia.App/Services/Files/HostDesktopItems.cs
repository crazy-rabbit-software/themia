using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.App.Services.Files;

/// <summary>
/// [S-5540]..[S-5549] What the desktop's gestures need of the host beyond the listing: the one
/// selection over every display's item widgets, the shell's menus and operations, the drags and the
/// rename box. The app host is it (<c>AppHost.DesktopDesk.cs</c>); a debug render has none, so its
/// previews act on nothing.
/// </summary>
internal interface IDesktopDesk
{
    bool IsSelected(string key);

    bool ShowsFocus(string key);

    bool Active { get; }

    bool OpensOnOneClick { get; }

    string? RenamingWidget { get; }

    string? DropTargetWidget { get; }

    void Press(string key, bool ctrl, bool shift, string? widgetId);

    bool Release(string key);

    void Context(string key, int screenX, int screenY, nint owner, bool classic);

    bool Key(WidgetKey key, bool shift, string? widgetId);

    bool Type(char character);

    void Open(string key);

    ItemDragOffer? BeginDrag(string key, nint window);

    DragPicture? DragPicture(ItemDragOffer drag);

    void EndDrag(ItemDragOffer drag);

    bool Dragging(string key);

    void SetDropTarget(string? widgetId);

    string? CommitRename(string key, string text, RenameEnd end);

    void CancelRename();

    bool IsFocused(string key);

    (int Position, int Count)? PositionOf(string key);

    string? RenameTo(string key, string name);

    /// <summary>[S-13000] The fences' side of the desktop.</summary>
    IDesktopFences Fences { get; }
}

/// <summary>
/// [S-5510]..[S-5512] [S-5530] <see cref="IWidgetHost.DesktopItems"/>: the host's one listing of the
/// desktop's namespace, read off the UI thread and read again when the shell says the desktop changed
/// (never on a clock), the items' overlaid icons, and the desktop's gestures handed to the host's
/// <see cref="IDesktopDesk"/> (the one selection, [S-5540]).
/// <para>
/// Running from start to quit (<see cref="Start"/>, <see cref="Stop"/>); a
/// debug render never starts it, so its previews draw the items they are given and never read the
/// user's desktop. Reads are coalesced without a timer: one runs at a time, and a change heard while it
/// runs queues exactly one more. UI thread, except the read itself.
/// </para>
/// </summary>
internal sealed class HostDesktopItems : IDesktopItems
{
    private const string Scope = "desktop-items";
    private const int IconCap = 512;

    public static HostDesktopItems Instance { get; } = new();

    private LoadCache<ImageSource> _icons = new(IconCap, StringComparer.OrdinalIgnoreCase);

    /// <summary>How often the shell said its icons changed.</summary>
    private int _iconRound;
    private readonly DesktopRenamesHeard _renames = new();
    private IReadOnlyList<DesktopItem> _items = [];
    private Dictionary<string, DesktopItem> _byKey = new(DesktopItemKeys.Comparer);
    private DesktopNotifications? _notifications;
    private DispatcherQueue? _dispatcher;
    private bool _reading;
    private bool _again;

    /// <summary>Renames of Themia's under way: the desktop is read when the last is done.</summary>
    private int _holds;
    private int _generation;

    private HostDesktopItems()
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<DesktopItem> Items => _items;

    /// <inheritdoc />
    public event Action? Changed;

    /// <inheritdoc />
    public event Action<IReadOnlySet<string>>? Picked;

    /// <summary>
    /// [S-5520] A read came back: the listing, and the renames the shell reported since the last one,
    /// for the reconcile. UI thread.
    /// </summary>
    public event Action<IReadOnlyList<DesktopItem>, IReadOnlyList<(string Old, string New)>>? Listed;

    /// <summary>Whether a listing is held (a read succeeded since <see cref="Start"/>).</summary>
    public bool HasListing { get; private set; }

    /// <summary>The host's side of the gestures, installed at start; null in a debug render.</summary>
    public IDesktopDesk? Desk { get; set; }

    /// <summary>[S-21750] The own icon under a key, null when there is none: set by the host at start, and by a render of fences.</summary>
    public Func<string, IDesktopItemConfig?>? OwnIcon { get; set; }

    /// <summary>[S-21778] The own icons as their cards last drew them.</summary>
    private readonly KeptIcons _kept = new();

    /// <inheritdoc />
    public event Action<string>? IconDrawn;

    /// <inheritdoc />
    public void Drew(string key, GhostIcon picture)
    {
        // A preview's icon is none of the desktop's.
        if (OwnIcon?.Invoke(key) is not { } own || !_kept.Keep(key, own, picture))
        {
            return;
        }

        try
        {
            IconDrawn?.Invoke(key);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a listener of the drawn icons threw", ex);
        }
    }

    /// <summary>[S-21750] The icon <paramref name="key"/> names as a sort, a fence's search and its layout read it: the listing's item, else an own icon under its name as drawn.</summary>
    public DesktopItem ItemOf(string key) => Find(key) ?? SmallIcons.Item(key, OwnIcon?.Invoke(key), _kept);

    /// <inheritdoc />
    public DesktopItem? Find(string? key) => key is not null && _byKey.TryGetValue(key, out var item) ? item : null;

    /// <inheritdoc />
    public bool IsSelected(string key) => Desk?.IsSelected(key) == true;

    /// <inheritdoc />
    public bool ShowsFocus(string key) => Desk?.ShowsFocus(key) == true;

    /// <inheritdoc />
    public bool Active => Desk?.Active == true;

    public bool OpensOnOneClick => Desk?.OpensOnOneClick == true;

    /// <inheritdoc />
    public bool IsCut(string key) => HostFileClipboard.Instance.IsCut(key);

    /// <inheritdoc />
    public string? RenamingWidget => Desk?.RenamingWidget;

    /// <inheritdoc />
    public string? DropTargetWidget => Desk?.DropTargetWidget;

    /// <summary>
    /// [S-13709] A free icon stands on the wallpaper, and so does one being placed: Explorer's look. One a fence holds stands
    /// on the fence's card: on a light one its name is the card's words, its highlight the black wash ([S-13019]).
    /// [S-20214] [S-20215] With an item background of the fence's own it stands on that, where it covers the card, and its name is
    /// in the fence's item text.
    /// </summary>
    public IconSurface? GroundOf(string? widgetId)
    {
        return widgetId is not null && Fenced.TryGetValue(widgetId, out var ink) ? SurfaceOf(ink) : null;
    }

    /// <summary>[S-20214] [S-20222] What an icon stands on in a fence that draws its items in <paramref name="ink"/>.</summary>
    internal static IconSurface SurfaceOf(FenceItemInk ink)
    {
        var name = HexBrush.Of(ink.Text);
        return ink.Covers && HexColor.TryParse(ink.Fill, out var r, out var g, out var b)
            ? new IconSurface(HexBrush.Ink(new RgbColor(r, g, b)), HexBrush.Of(ink.Fill)!, name, ink.Radius)
            : new IconSurface(Family.Brush(ColourRole.TextPrimary), Family.Brush(ColourRole.Solid), name, ink.Radius);
    }

    /// <summary>
    /// [S-13709] The widget ids of the icons a fence holds now (<c>DesktopFences.Members</c> of every view), set by the host
    /// with every change of the state (and by a render of fences), each with what its fence draws its items in
    /// ([S-20214], <see cref="ItemLook.OnFence"/>): what <see cref="GroundOf"/> reads.
    /// </summary>
    public IReadOnlyDictionary<string, FenceItemInk> Fenced { get; set; } = new Dictionary<string, FenceItemInk>(StringComparer.Ordinal);

    /// <summary>[S-25016] The tone the icon <paramref name="widgetId"/> is drawn in: its fence's, or the app's for a free one.</summary>
    internal IconTint? TintOf(string widgetId, DesignState design)
        => Fenced.TryGetValue(widgetId, out var ink) ? ink.Tint : IconTint.Of(design.IconTint, null, Shell.DesignApplier.IsDark);

    /// <inheritdoc />
    public IDesktopFences Fences => Desk?.Fences ?? NoFences.Instance;

    /// <inheritdoc />
    public void Press(string key, bool ctrl, bool shift, string? widgetId) => Desk?.Press(key, ctrl, shift, widgetId);

    /// <inheritdoc />
    public bool Release(string key) => Desk?.Release(key) == true;

    /// <inheritdoc />
    public void Context(string key, int screenX, int screenY, nint owner, bool classic) => Desk?.Context(key, screenX, screenY, owner, classic);

    /// <inheritdoc />
    public bool Key(WidgetKey key, bool shift, string? widgetId) => Desk?.Key(key, shift, widgetId) == true;

    /// <inheritdoc />
    public bool Type(char character) => Desk?.Type(character) == true;

    /// <inheritdoc />
    public void Open(string key) => Desk?.Open(key);

    /// <inheritdoc />
    public ItemDragOffer? BeginDrag(string key, nint window) => Desk?.BeginDrag(key, window);

    /// <inheritdoc />
    public DragPicture? DragPicture(ItemDragOffer drag) => Desk?.DragPicture(drag);

    /// <inheritdoc />
    public void EndDrag(ItemDragOffer drag) => Desk?.EndDrag(drag);

    /// <inheritdoc />
    public bool Dragging(string key) => Desk?.Dragging(key) == true;

    /// <inheritdoc />
    public void SetDropTarget(string? widgetId) => Desk?.SetDropTarget(widgetId);

    /// <inheritdoc />
    public string? CommitRename(string key, string text, RenameEnd end) => Desk?.CommitRename(key, text, end);

    /// <inheritdoc />
    public void CancelRename() => Desk?.CancelRename();

    /// <inheritdoc/>
    public bool IsFocused(string key) => Desk?.IsFocused(key) == true;

    /// <inheritdoc/>
    public (int Position, int Count)? PositionOf(string key) => Desk?.PositionOf(key);

    /// <inheritdoc/>
    public string? RenameTo(string key, string name) => Desk?.RenameTo(key, name);

    /// <inheritdoc/>
    public bool ShowThing(DeskThing thing) => false; // ignore: an icon lands on a display's view, and a card asks its display (SurfaceDesktopItems)

    /// <summary>The selection, a rename box or a drag's target changed: every item widget redraws. UI thread.</summary>
    public void Repaint() => Raise();

    /// <summary>[S-25156] The icons under <paramref name="keys"/> draw their selection again, and nothing else does.</summary>
    public void RepaintPicked(IReadOnlySet<string> keys)
    {
        if (keys.Count == 0)
        {
            return;
        }

        try
        {
            Picked?.Invoke(keys);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a desktop icon could not draw its selection", ex);
        }
    }

    private readonly FenceFactsReader _facts = new();
    private bool _readsFacts;

    /// <summary>[S-25001] A fence's rules ask for sizes, days or targets: every read from here on brings them, and one is made now. False: none does any more.</summary>
    public void ReadFacts(bool on)
    {
        if (_readsFacts == on)
        {
            return;
        }

        _readsFacts = on;
        if (on)
        {
            Refresh();
        }
    }

    /// <summary>[S-5545] [S-5547] F5, or Explorer's view settings changed: the desktop is read again (coalesced as any read).</summary>
    public void Refresh()
    {
        if (_notifications is not null)
        {
            Read();
        }
    }

    /// <inheritdoc />
    public async Task<DesktopItemFacts?> FactsAsync(DesktopItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        // A shell item is no file; a network path is never looked at unasked ([S-9504]'s rule).
        var target = LaunchTargets.Classify(item.Key);
        if (item.Kind == DesktopItemKind.ShellItem || target.Kind != LaunchKind.LocalPath || !LaunchTargets.MayProbe(target))
        {
            return null;
        }

        var path = item.Key;
        var folder = item.Kind == DesktopItemKind.Folder;
        var read = await Task.Run(() => DesktopItemStat.Read(path, folder)).ConfigureAwait(true);
        if (read is not { } stat)
        {
            return null;
        }

        // The type's name and a link's target are the shell's, asked on the UI thread as every caller of them does.
        var type = folder ? null : FileIcons.TypeName(new FolderEntry(Path.GetFileName(path), path, false, stat.Size ?? 0, stat.Modified ?? default, item.Hidden));
        string? link = null;
        if (item.Kind == DesktopItemKind.Shortcut && path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                link = ShellFileOps.ResolveShortcut(path);
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or IOException or UnauthorizedAccessException)
            {
                Log.Debug(Scope, $"a desktop shortcut's target could not be read for its tip ({ex.GetType().Name})");
            }
        }

        return new DesktopItemFacts(type, stat.Size, stat.Modified?.LocalDateTime, stat.Created?.LocalDateTime, link);
    }

    /// <inheritdoc />
    public bool TryIcon(DesktopItem item, int pixels, out ImageSource? image)
        => _shown.TryGetValue(IconKey(item, pixels), out image) || _icons.TryGet(IconKey(item, pixels), out image);

    /// <summary>[S-23741] The thumbnails held, by path, change time and size, and the one each item shows now.</summary>
    private readonly LoadCache<ImageSource> _pictures = new(IconCap, StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ImageSource?> _shown = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>[S-23741] The files, as they were, that have no thumbnail: not asked again till they change.</summary>
    private readonly HashSet<string> _plain = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public async Task<ImageSource?> PictureAsync(DesktopItem item, int pixels)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Kind != DesktopItemKind.File || DesktopItemKeys.IsOwn(item.Key) || DesktopItemKeys.IsShellItem(item.Key))
        {
            return null;
        }

        var slot = IconKey(item, pixels);
        ImageSource? picture = null;
        if (await Task.Run(() => DesktopItemStat.PictureStamp(item.Key)).ConfigureAwait(true) is { } stamp)
        {
            var key = $"{stamp.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{slot}|{item.Look}";
            if (_plain.Contains(key))
            {
                return null;
            }

            picture = await LoadWatch.Of(_pictures.GetAsync(key, () => AppIcons.LoadPictureAsync(item.Key, pixels))).ConfigureAwait(true);
            if (picture is null)
            {
                if (_plain.Count >= IconCap)
                {
                    _plain.Clear();
                }

                _plain.Add(key);
            }
        }

        if (_shown.Count >= IconCap)
        {
            _shown.Clear();
        }

        if (picture is null)
        {
            _shown.Remove(slot);
        }
        else
        {
            _shown[slot] = picture;
        }

        return picture;
    }

    /// <inheritdoc />
    public Task<ImageSource?> IconAsync(DesktopItem item, int pixels)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (DesktopItemKeys.IsOwn(item.Key))
        {
            return OwnPictureAsync(item.Key, pixels);
        }

        // [S-23741] A picture drawn before stands, so a card built anew never blinks through the type's icon.
        if (_shown.GetValueOrDefault(IconKey(item, pixels)) is { } picture)
        {
            return Task.FromResult<ImageSource?>(picture);
        }

        return LoadWatch.Of(_icons.GetAsync(IconKey(item, pixels), () => AppIcons.LoadOverlaidAsync(item.Key, item.Name, item.Kind, pixels, IsBin(item) ? BinVariant() : null)));
    }

    /// <summary>
    /// [S-21750] An own icon's picture where its fence draws it small (its marks, the rolled-up title bar): the one its card last drew,
    /// else, where none drew it yet ([S-21778]), the user's picture, none for an emoji or for
    /// a drive, a device and a network ([S-21777]; the slot draws those), the shell's icon of a local target; a network path is never looked at ([S-9504]).
    /// </summary>
    private async Task<ImageSource?> OwnPictureAsync(string key, int pixels)
    {
        if (OwnIcon?.Invoke(key) is not { } own)
        {
            return null;
        }

        if (_kept.Of(key, own) is { } kept)
        {
            var drawn = AppIcons.ToBitmap(kept);
            if (kept.KeepsColours)
            {
                TintedIcons.KeepColours(drawn);
            }

            return drawn;
        }

        if (SmallIcons.Choose(own, pictureReadable: true) == SmallIconSource.Picture
            && await IconPictures.LoadAsync(own.IconPicture!, pixels, LogoTheme.Dark).ConfigureAwait(true) is { } picture)
        {
            return picture;
        }

        return SmallIcons.Choose(own, pictureReadable: false) switch
        {
            SmallIconSource.Target when LaunchTargets.Classify(own.Target) is { Kind: LaunchKind.LocalPath or LaunchKind.ShellNamespace } target && LaunchTargets.MayProbe(target)
                => await AppIconSource.GetAsync(target.Value, pixels, LogoTheme.Dark).ConfigureAwait(true),
            _ => null,
        };
    }

    private static string IconKey(DesktopItem item, int pixels)
        => string.Concat(pixels.ToString(System.Globalization.CultureInfo.InvariantCulture), "|", item.Key, IsBin(item) ? BinVariant() : null);

    private static bool IsBin(DesktopItem item) => DesktopItemKeys.Comparer.Equals(item.Key, DesktopCommands.RecycleBinItem);

    /// <summary>[S-24771] The bin's icon to draw now; null while how full it is is not known (the shell's is drawn).</summary>
    private static string? BinVariant() => RecycleBinStatus.Current is not { } bin ? null : bin.IsEmpty ? AppIcons.BinEmpty : AppIcons.BinFull;

    /// <summary>[S-24771] Held while the desktop shows the Recycle Bin: its icon follows how full it is.</summary>
    private IDisposable? _binWatch;

    private string? _binDrawn;

    private void WatchBin(bool shown)
    {
        if (shown && _binWatch is null)
        {
            RecycleBinStatus.Changed += OnBinChanged;
            _binWatch = RecycleBinStatus.Watch();
        }
        else if (!shown && _binWatch is not null)
        {
            RecycleBinStatus.Changed -= OnBinChanged;
            _binWatch.Dispose();
            _binWatch = null;
        }
    }

    private void OnBinChanged()
    {
        if (BinVariant() != _binDrawn)
        {
            Adopt(_items);
        }
    }

    /// <summary>
    /// [S-5511] Follow the desktop: register for the shell's notifications on <paramref name="window"/>
    /// (the command window, which hands each one to <see cref="OnNotification"/>) and read it now.
    /// Twice is once. UI thread.
    /// </summary>
    public void Start(nint window, DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher;
        if (_notifications is null && window != 0)
        {
            _notifications = DesktopNotifications.Register(window);
            WatchFolders(dispatcher);
        }

        Read();
    }

    /// <summary>
    /// [S-5506] Stop following: the registration goes, the listing and the selection empty (a read
    /// still running is dropped when it lands), and the widgets hear it. UI thread.
    /// </summary>
    public void Stop()
    {
        _folders.ForEach(static folder => folder.Dispose());
        _folders.Clear();
        _notifications?.Dispose();
        _notifications = null;
        _generation++;
        _again = false;
        _renames.Clear();
        HasListing = false;
        Adopt([]);
    }

    /// <summary>[S-5511] One notification, in the window procedure: a rename's names kept, stale icons dropped, a read queued.</summary>
    public void OnNotification(nint wParam, nint lParam)
    {
        if (_notifications is null)
        {
            return;
        }

        var change = DesktopNotifications.Read(wParam, lParam);
        if (change.Renamed is { } renamed)
        {
            _renames.Add(renamed.Old, renamed.New);
        }

        // The shell's icons changed (an association, an overlay's state): every drawn icon is drawn again.
        if (change.IconsChanged)
        {
            _icons = new(IconCap, StringComparer.OrdinalIgnoreCase);
            _iconRound++;
        }

        Read();
    }

    /// <summary>
    /// [S-23745] The desktop's folders on disk, watched beside the shell's notifications: the shell's stop for a while after a delete
    /// of its own there, so a file another program saved meanwhile was never heard of. Themia's own file work is heard here too
    /// ([S-23208]). The shell's still tell of what is no file: the shell items, the icons, the overlays.
    /// </summary>
    private readonly List<FolderWatch> _folders = [];

    private void WatchFolders(DispatcherQueue dispatcher)
    {
        foreach (var folder in DesktopFolders.All().Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            _folders.Add(FolderWatch.OfDesktop(folder, Read, _renames.Add, dispatcher));
        }
    }

    /// <summary>
    /// [S-23208] A rename of <paramref name="path"/> to <paramref name="name"/> by Themia (<paramref name="rename"/>, the shell's): every
    /// read of the desktop knows it from before the shell is asked, so the icon keeps its place whichever read sees it first. UI thread.
    /// </summary>
    public async Task<FileOpOutcome> RenamingAsync(IReadOnlyList<(string Old, string New)> pairs, Func<Task<FileOpOutcome>> rename)
    {
        if (_notifications is null)
        {
            return await rename().ConfigureAwait(true);
        }

        var went = false;
        foreach (var (old, now) in pairs)
        {
            _renames.Expect(old, now);
        }

        // [S-23744] Read once, when they all are done: several renames are one step.
        _holds++;
        try
        {
            var outcome = await rename().ConfigureAwait(true);
            went = outcome == FileOpOutcome.Done;
            return outcome;
        }
        finally
        {
            // One of several may have gone through before the shell stopped: a listing that does not show it makes it none.
            foreach (var (old, now) in pairs)
            {
                _renames.Settle(old, now, went || pairs.Count > 1);
            }

            _holds--;
            Read();
        }
    }

    /// <summary>Read the namespace off the UI thread; while one read runs, a second request queues one more.</summary>
    private void Read()
    {
        if (_dispatcher is not { } dispatcher || _holds > 0)
        {
            return;
        }

        if (_reading)
        {
            _again = true;
            return;
        }

        _reading = true;
        _renames.Begin();
        var generation = _generation;
        var facts = _readsFacts;
        _ = Task.Run(() =>
        {
            IReadOnlyList<DesktopItem>? read;
            try
            {
                read = DesktopNamespace.Read();
                read = facts && read is not null ? _facts.Read(read) : read;
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "reading the desktop threw", ex);
                read = null;
            }

            if (!dispatcher.TryEnqueue(() => Landed(read, generation)))
            {
                Log.Warn(Scope, "could not bring the desktop's items back to the UI thread; they are read again on the next change");
            }
        });
    }

    private void Landed(IReadOnlyList<DesktopItem>? read, int generation)
    {
        _reading = false;
        if (generation != _generation)
        {
            return;
        }

        if (read is not null)
        {
            HasListing = true;
            var renames = _renames.Take();
            Adopt(read);
            Listed?.Invoke(read, renames);
        }

        if (_again)
        {
            _again = false;
            Read();
        }
    }

#if DEBUG
    /// <summary>Debug checks only: <paramref name="items"/> are the listing, as a read would land them (no read, nothing watched).</summary>
    internal void AdoptForCheck(IReadOnlyList<DesktopItem> items)
    {
        HasListing = true;
        Adopt(items);
    }

#endif
    private void Adopt(IReadOnlyList<DesktopItem> items)
    {
        // [S-21778] The shell's icons changed since the start: a small icon drawn before is of another look. [S-24771] So is the bin's, emptied or filled.
        WatchBin(items.Any(IsBin));
        _binDrawn = BinVariant();
        var round = _iconRound > 0 ? _iconRound.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
        items = [.. items.Select(i => i with { Look = IsBin(i) ? round + _binDrawn : round })];

        _items = items;
        _byKey = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
        foreach (var item in items)
        {
            _byKey.TryAdd(item.Key, item);
        }

        Raise();
    }

    private void Raise()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a desktop items listener threw", ex);
        }
    }
}

/// <summary>[S-5610] A desktop item's size and dates, read from disk on the thread pool for its tip.</summary>
internal static class DesktopItemStat
{
    /// <summary>
    /// [S-23741] When the file at <paramref name="path"/> last changed, for its thumbnail; null when it gets none: Explorer is set to
    /// "Always show icons, never thumbnails", the file is in the cloud alone (its picture would download it), it is gone or unreadable.
    /// </summary>
    public static long? PictureStamp(string path)
    {
        try
        {
            using var settings = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", writable: false);
            if (settings?.GetValue("IconsOnly") is int and not 0)
            {
                return null;
            }

            var info = new FileInfo(path);
            return info.Exists && !CloudBadges.WouldDownload((int)info.Attributes) ? info.LastWriteTimeUtc.Ticks : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Debug("desktop-items", $"a desktop item's file could not be looked at for its thumbnail ({ex.GetType().Name})");
            return null;
        }
    }

    /// <summary>The size (a file's) and dates of <paramref name="path"/>, or null when it is gone or cannot be read (logged, without its name).</summary>
    public static (long? Size, DateTimeOffset? Modified, DateTimeOffset? Created)? Read(string path, bool folder)
    {
        try
        {
            FileSystemInfo info = folder ? new DirectoryInfo(path) : new FileInfo(path);
            if (!info.Exists)
            {
                return null;
            }

            return (info is FileInfo file ? file.Length : null, info.LastWriteTime, info.CreationTime);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            Log.Debug("desktop-items", $"a desktop item's size and dates could not be read for its tip ({ex.GetType().Name})");
            return null;
        }
    }
}

/// <summary>[S-13000] The fences' side where there is no desktop (a debug render): a fence there acts on nothing.</summary>
internal sealed class NoFences : IDesktopFences
{
    public static NoFences Instance { get; } = new();

    public DesktopItem ItemOf(string key)
        => HostDesktopItems.Instance.ItemOf(key);

    public void Scroll(string fenceId, int rows)
    {
        // ignore: a render writes no state
    }

    public void Rename(string fenceId, string name)
    {
        // ignore: a render writes no state
    }

    public bool SeveralViews => false;

    public void ShowOnEveryView(string fenceId, bool on)
    {
        // ignore: a render writes no state
    }

    public void ShowTab(string tabId)
    {
        // ignore: a render writes no state
    }

    public void AddTab(string fenceId)
    {
        // ignore: a render writes no state
    }

    public void MoveTab(string tabId, int to)
    {
        // ignore: a render writes no state
    }

    public void SeparateTab(string tabId)
    {
        // ignore: a render writes no state
    }

    public void RemoveTab(string tabId)
    {
        // ignore: a render writes no state
    }

    public void HoldOverTab(string? tabId)
    {
        // ignore: nothing is dragged over a picture
    }

    public void Search(string fenceId, string query)
    {
        // ignore: a picture's fence searches its own items
    }

    public void Remove(string fenceId)
    {
        // ignore: a render writes no state
    }

    public DropEffect FilesOver(string fenceId, Themia.App.Widgets.IWidgetDrag drag, string title) => DropEffect.None;

    public DropEffect DropFiles(string fenceId, Themia.App.Widgets.IWidgetDrag drag) => DropEffect.None;

    public void Paste(string fenceId)
    {
        // ignore: a render touches no file
    }

    public void NewFolder(string fenceId)
    {
        // ignore: a render touches no file
    }

    /// <summary>[S-13040] A picture's cells: the title bar as the sizing states it, the desktop's plain cell for a box.</summary>
    /// <summary>[S-19950] The title bar and the cell of a new fence (Medium, the name under the icon), where no fence is there to ask.</summary>
    public static FenceCellsDip NewFenceCells { get; } = new(FenceGrid.TitleDip, DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below));

    public FenceCellsDip Cells(string fenceId) => NewFenceCells;

    public bool Band(string fenceId, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs press) => false;

    public Task<IReadOnlyList<FoundFile>> SearchAsync(FenceRuleSet rules, FenceQuery query, CancellationToken token)
        => Task.FromResult<IReadOnlyList<FoundFile>>([]);
}
