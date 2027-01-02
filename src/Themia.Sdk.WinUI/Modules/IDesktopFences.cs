using Themia.Core.Files;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-13040] A fence's cells on its display, in its own DIPs: the title bar's height (whole rows of the widget grid) and
/// one icon box under it (a desktop icon's box on that grid), so what the fence draws stands on the desktop icon grid;
/// [S-20210] <paramref name="Gap"/> the room between two boxes, a cell of that grid both ways on a Transparent fence, else none.
/// </summary>
public readonly record struct FenceCellsDip(double Title, SizeDip Box, SizeDip Gap = default);

/// <summary>
/// [S-13000]..[S-13014] [S-13040]..[S-13043] What a fence widget asks of the host's desktop (<see cref="IDesktopItems.Fences"/>).
/// The fence's items are the desktop's own icons, laid by the host on cells of the desktop icon grid in the fence's body
/// (Core's <c>DesktopFences.Lay</c>): every gesture on one is a desktop icon's, the fence draws none of them. What is the
/// fence's alone (rolling up, scrolling, its title, its removal, drops of files into it, a paste or a new folder into it)
/// is asked here, by the fence's widget id, and carried out as one change of the state ([S-13010]: membership is undone
/// with the arrangement). A fence never edits its own items. UI thread.
/// </summary>
public interface IDesktopFences
{
    /// <summary>
    /// [S-21750] The icon <paramref name="key"/> names, of either source, as the desktop names it: a desktop item as it is listed,
    /// an own icon under its own name. What a fence says and searches of what it holds; its picture is
    /// <see cref="IDesktopItems.IconAsync"/>'s. An item the listing does not hold is named from its key.
    /// </summary>
    DesktopItem ItemOf(string key);

    /// <summary>[S-13043] Scroll the fence's body by <paramref name="rows"/> whole rows (down is positive), kept between its top and its last row. Not an undo step.</summary>
    void Scroll(string fenceId, int rows);

    /// <summary>[S-10910] The fence's title becomes <paramref name="name"/> (trimmed; empty is the kind's own word).</summary>
    void Rename(string fenceId, string name);

    /// <summary>[S-25075] Whether there is a view beside the one shown: what a fence could stand on too.</summary>
    bool SeveralViews { get; }

    /// <summary>[S-25075] The fence stands on every view from now on, its icons with it, or on this one alone again. One undo step.</summary>
    void ShowOnEveryView(string fenceId, bool on);

    /// <summary>[S-25051] The tab <paramref name="tabId"/> is the one its frame shows. A look: no undo step.</summary>
    void ShowTab(string tabId);

    /// <summary>[S-25053] A new, empty fence as a tab of the frame <paramref name="fenceId"/>, after the one it shows, and shown. One undo step.</summary>
    void AddTab(string fenceId);

    /// <summary>[S-25054] The tab <paramref name="tabId"/> stands at <paramref name="to"/> among its frame's. One undo step.</summary>
    void MoveTab(string tabId, int to);

    /// <summary>[S-25055] The tab <paramref name="tabId"/> is a fence on its own again, beside its frame. One undo step.</summary>
    void SeparateTab(string tabId);

    /// <summary>[S-25056] The tab <paramref name="tabId"/> goes, never a file: its items are back on the free desktop. One undo step.</summary>
    void RemoveTab(string tabId);

    /// <summary>[S-25058] Something is held over the tab <paramref name="tabId"/>, not shown: it is after a moment. Null: over none.</summary>
    void HoldOverTab(string? tabId);

    /// <summary>
    /// [S-18810] The fence's head searches for <paramref name="query"/>: it shows the items whose name holds every word of it, on
    /// its first cells in its order, the others not drawn; empty shows them all again. A look, never stored and no undo step;
    /// a searched fence takes no drop.
    /// </summary>
    void Search(string fenceId, string query);

    /// <summary>
    /// [S-13009] Take the fence away, never a file: its items stay on the free desktop of its view where it
    /// showed them (the ones it did not show at free spots nearest its corner). One undo step that brings the fence back with its items.
    /// </summary>
    void Remove(string fenceId);

    /// <summary>
    /// [S-13005] Files from outside over the fence, whose title is <paramref name="title"/>: what letting go would do, and the
    /// caption that says so. [S-24490] Those that lie on the desktop already would only be placed in the fence.
    /// </summary>
    DropEffect FilesOver(string fenceId, Themia.App.Widgets.IWidgetDrag drag, string title);

    /// <summary>
    /// [S-13005] Files from outside dropped on the fence: into the user's desktop folder through the shell's own drop
    /// target (as a drop on empty desktop: copy, move, link, the right-drag menu, virtual files), and what arrives under
    /// their names lands in the fence, not on the free desktop. [S-13102] What the drop did is one step of the undo log.
    /// [S-24490] Those that lie on the desktop already are placed in the fence, no file touched.
    /// Returns what it did.
    /// </summary>
    DropEffect DropFiles(string fenceId, Themia.App.Widgets.IWidgetDrag drag);

    /// <summary>[S-13005] Ctrl+V or the fence's Paste: the clipboard's files into the desktop folder, landing in the fence.</summary>
    void Paste(string fenceId);

    /// <summary>[S-13005] A new folder on the desktop, landing in the fence with its rename box open, as New › Folder.</summary>
    void NewFolder(string fenceId);

    /// <summary>
    /// [S-13040] The fence's title bar and one icon box on the display it is on, in DIPs: whole grid rows and the box
    /// of its own item size and style on the widget grid ([S-19950]). A picture's (no display): the title bar as the sizing states it
    /// (<c>FenceGrid.TitleDip</c>) and a new fence's plain cell.
    /// </summary>
    FenceCellsDip Cells(string fenceId);

    /// <summary>
    /// [S-13020] A left press on empty body of the fence: the desktop's own band starts there, on the surface it is drawn
    /// on, by the desktop's rules (no Ctrl or Shift: the selection goes first; it reaches the items of this fence, of other
    /// fences and the free icons alike, never the fence itself). Returns whether it started (the press is then the band's).
    /// </summary>
    bool Band(string fenceId, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs press);

    /// <summary>
    /// [S-13023] The files <paramref name="rules"/> and <paramref name="query"/> find (Windows Search over the query's folder,
    /// or the user's own folder, for <c>FenceSearch.Aqs</c>), checked against the rules, the newest first, at most the query's
    /// count (<c>FenceSearch.Shown</c>). Background work; never throws: a failed search is no file (logged).
    /// </summary>
    Task<IReadOnlyList<FoundFile>> SearchAsync(FenceRuleSet rules, FenceQuery query, CancellationToken token);
}
