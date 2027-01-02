using Microsoft.UI.Xaml.Media;
using Themia.Core.Desktop;
using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-5510]..[S-5512] [S-5540]..[S-5549] The desktop's items as an item widget reads them
/// (<see cref="IWidgetHost.DesktopItems"/>): the host's one listing of the shell's desktop namespace,
/// kept current by the shell's change notifications, the items' icons as Explorer's desktop draws them,
/// and the one selection every item widget on every display shares, with the desktop's gestures
/// (press, keys, typing, the shell's menu, rename, drags). An item widget forwards its gestures here
/// and paints what it reads; the selection's rules, the namespace, the notifications, the image lists,
/// the shell's menus, file operations and the OLE drop target stay host code. UI thread throughout.
/// </summary>
public interface IDesktopItems
{
    /// <summary>The items as last read: empty until the first read, and while the desktop shows no item of Themia's.</summary>
    IReadOnlyList<DesktopItem> Items { get; }

    /// <summary>The listed item with <paramref name="key"/>, or null.</summary>
    DesktopItem? Find(string? key);

    /// <summary>Raised on the UI thread when the items, the selection, its look, a rename box or a drag's target changed.</summary>
    event Action? Changed;

    /// <summary>
    /// [S-25156] Raised on the UI thread when a selection rectangle, or a press on empty desktop, changed the look of these keys alone: the
    /// icons among them paint at once. Nothing else of the desktop changed, so nothing is read, built or asked for again.
    /// </summary>
    event Action<IReadOnlySet<string>>? Picked;

    /// <summary>[S-21778] A card drew the own icon under <paramref name="key"/> as <paramref name="picture"/>: what a fence draws small of it from now on.</summary>
    void Drew(string key, GhostIcon picture);

    /// <summary>[S-21778] Raised on the UI thread with an own icon's key when a card drew it another picture than before.</summary>
    event Action<string>? IconDrawn;

    /// <summary>[S-5540] Whether <paramref name="key"/> is selected.</summary>
    bool IsSelected(string key);

    /// <summary>[S-6628] Whether <paramref name="key"/> draws the focus cue (focused, and the keys moved it there).</summary>
    bool ShowsFocus(string key);

    /// <summary>[S-6626] Whether the desktop has the keyboard: a selection is drawn active, else inactive.</summary>
    bool Active { get; }

    /// <summary>[S-24971] Whether one click opens an item on the desktop (the setting, or what Windows is set to): asked at each click.</summary>
    bool OpensOnOneClick { get; }

    /// <summary>[S-5570] Whether <paramref name="key"/> is the focused item while the desktop has the keyboard: what a screen reader is told has the focus.</summary>
    bool IsFocused(string key);

    /// <summary>[S-5570] <paramref name="key"/>'s place in the desktop's order and the count ("3 of 12"), or null when it is not shown.</summary>
    (int Position, int Count)? PositionOf(string key);

    /// <summary>[S-5545] Whether <paramref name="key"/> is cut and still on the clipboard: drawn faded, as Explorer does.</summary>
    bool IsCut(string key);

    /// <summary>[S-5543] [S-23201] The widget (its id) whose item shows its rename box on this display now, or null: one box, on the display the user is on, however many show the view.</summary>
    string? RenamingWidget { get; }

    /// <summary>
    /// [S-21767] Put <paramref name="thing"/> on the desktop as an icon, at the first free place of the view this card is on.
    /// False where nothing was put (the free edition's room is used, the display is not settled).
    /// </summary>
    bool ShowThing(DeskThing thing);

    /// <summary>[S-13000] What a fence asks of the desktop beyond the gestures on its items.</summary>
    IDesktopFences Fences { get; }

    /// <summary>[S-5549] The item widget a drag hovers as its drop target now (its id), or null.</summary>
    string? DropTargetWidget { get; }

    /// <summary>
    /// [S-13709] What the icon of <paramref name="widgetId"/> stands on: null for the wallpaper (a free icon on the desktop, and
    /// one being placed, which lands on it), else a surface of Themia's with its own text and ground: the fence that holds it,
    /// Add icon's page. An icon's picture, cell and box never follow it; its name and highlight do
    /// (<see cref="SelectionLook.DesktopIconInk"/>: a light fence's icons are named dark, their highlight the black wash).
    /// </summary>
    IconSurface? GroundOf(string? widgetId);

    /// <summary>
    /// [S-5540] A left press on <paramref name="key"/>'s widget <paramref name="widgetId"/> outside edit mode (Ctrl toggles, Shift
    /// selects the range). The widget says which display the press is on: an item two displays show is ranged where it was pressed.
    /// </summary>
    void Press(string key, bool ctrl, bool shift, string? widgetId);

    /// <summary>
    /// [S-6621] The release of a press that was no drag. [S-23204] True for a second click on the one icon already selected:
    /// on its name, its rename box opens unless the click becomes a double-click.
    /// </summary>
    bool Release(string key);

    /// <summary>
    /// [S-5548] A right click on <paramref name="key"/>: it joins the selection as Explorer's does, and the
    /// menu for the selection opens at the screen point (physical pixels) over <paramref name="owner"/>: the
    /// Windows 11 menu, or with <paramref name="classic"/> (Shift held) the shell's classic one at once.
    /// </summary>
    void Context(string key, int screenX, int screenY, nint owner, bool classic);

    /// <summary>[S-5541] [S-5545] A key with the keyboard lease, from the widget <paramref name="widgetId"/>: true when the desktop used it.</summary>
    bool Key(WidgetKey key, bool shift, string? widgetId);

    /// <summary>[S-5542] A character typed with the lease: type-to-find. True when it found an item.</summary>
    bool Type(char character);

    /// <summary>[S-5530] A double-click on <paramref name="key"/>: the selection opens (the item alone when it is not selected).</summary>
    void Open(string key);

    /// <summary>
    /// [S-5549] The pointer left the dead zone with the left button held on <paramref name="key"/>: the
    /// drag of the selection (the icon alone when it is not selected) begins from <paramref name="window"/>.
    /// Returns what it offers other targets ([S-5586]), which the view starts with
    /// <see cref="ItemDrag.StartAsync"/> in the same pointer handler and ends with <see cref="EndDrag"/>
    /// on every exit; null when there is nothing to drag. A drag that never ended is replaced, never a
    /// reason to refuse this one.
    /// </summary>
    ItemDragOffer? BeginDrag(string key, nint window);

    /// <summary>
    /// [S-5549] [S-13047] [S-13048] The picture <paramref name="drag"/> shows, at once: the one the move it
    /// came from showed, the held icon alone (never the others stacked behind it nor their number), composed
    /// from the picture its view holds, the pointer where it grabbed the icon. Null when it is not the running
    /// drag or the held icon has no picture yet.
    /// </summary>
    DragPicture? DragPicture(ItemDragOffer drag);

    /// <summary>[S-5549] <paramref name="drag"/> is over (dropped, cancelled, or never started): the desktop's drag state is cleared. Another drag's state is left alone.</summary>
    void EndDrag(ItemDragOffer drag);

    /// <summary>[S-5549] Whether <paramref name="key"/> is in the drag that is running from the desktop now (it takes no drop of itself).</summary>
    bool Dragging(string key);

    /// <summary>[S-5549] The widget <paramref name="widgetId"/> is a drag's target now (or no longer, null): every item widget redraws.</summary>
    void SetDropTarget(string? widgetId);

    /// <summary>
    /// [S-5543] The rename box's text is to be committed, the box left by <paramref name="end"/> ([S-23202]): null when the box
    /// may close (renamed through the shell's own operation, unchanged, or given up), else the sentence saying why it stays.
    /// </summary>
    string? CommitRename(string key, string text, RenameEnd end);

    /// <summary>[S-5543] The rename box closes without a rename (Escape).</summary>
    void CancelRename();

    /// <summary>
    /// [S-5570] Rename <paramref name="key"/> to <paramref name="name"/> without the box (a screen reader's
    /// value pattern), by F2's rules ([S-5543]): null when it was handed to the shell's rename (or
    /// unchanged), else the sentence saying why not.
    /// </summary>
    string? RenameTo(string key, string name);

    /// <summary>
    /// [S-5610] What the shell says of <paramref name="item"/> beyond its name, for its tip: its type's
    /// name, a file's size and dates, where a shortcut file points. Read off the UI thread when a tip
    /// asks (never per frame, never for a shell item or a network path); null when there is nothing to read.
    /// </summary>
    Task<DesktopItemFacts?> FactsAsync(DesktopItem item);

    /// <summary>[S-5512] The cached icon for <paramref name="item"/> at <paramref name="pixels"/> (physical), if there is one (no extraction).</summary>
    bool TryIcon(DesktopItem item, int pixels, out ImageSource? image);

    /// <summary>
    /// [S-23741] The thumbnail of a file's contents (a photo, a video's frame, a document's first page) with its overlay, as Explorer's
    /// desktop shows it in the icon's place; null when it has none. Once found, <see cref="TryIcon"/> and <see cref="IconAsync"/> give it.
    /// </summary>
    Task<ImageSource?> PictureAsync(DesktopItem item, int pixels);

    /// <summary>[S-5512] The shell's icon with its overlay (a share, a sync engine's state; never the shortcut arrow, WR-104), [S-21750] an own icon's as the desktop draws it, or null.</summary>
    Task<ImageSource?> IconAsync(DesktopItem item, int pixels);
}

/// <summary>
/// [S-13709] A surface of Themia's desktop icons are drawn on instead of the wallpaper: its words' brush (whose colour says
/// whether it is light, <see cref="SelectionLook.DesktopIconInk"/>) and its ground's, under a name drawn past the icon's cell.
/// </summary>
/// <param name="Name">[S-20215] What the icon's name is drawn in, with no shadow, a fence's chosen item text; null: the ground's rule.</param>
/// <param name="Radius">[S-20219] The corners of the card the icon alone stands on, which its highlight takes; null: the desktop icon's own.</param>
public sealed record IconSurface(Brush Text, Brush Ground, Brush? Name = null, double? Radius = null);
