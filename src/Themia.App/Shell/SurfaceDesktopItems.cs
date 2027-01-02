using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Desktop;
using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-19345] The desktop's items as the cards of one display read them: the host's one listing and selection
/// (<paramref name="inner"/>) in every member, but a fence's cells counted on this display (<see cref="IDesktopFences.Cells"/>):
/// each display shows a layout of its own size ([S-19602]), so a fence's title rows and boxes are counted on this display's
/// grid, never the first display's that shows the view. [S-23201] What the user does on a card is said to be on this display
/// before it is handed on, and the rename box and a drag's target are this display's alone: one view on two displays has every
/// icon twice, one widget id for both.
/// </summary>
internal sealed class SurfaceDesktopItems(IDesktopItems inner, DesktopWindow surface) : IDesktopItems
{
    private IDesktopFences? _fences;
    private IDesktopFences? _fencesOf;

    public IReadOnlyList<DesktopItem> Items => inner.Items;

    public bool Active => inner.Active;

    public bool OpensOnOneClick => inner.OpensOnOneClick;

    public string? RenamingWidget => surface.RenamesHere ? inner.RenamingWidget : null;

    public string? DropTargetWidget => surface.DropsHere ? inner.DropTargetWidget : null;

    /// <summary>The host's fences, their cells asked on this display.</summary>
    public IDesktopFences Fences
    {
        get
        {
            var now = inner.Fences;
            if (!ReferenceEquals(now, _fencesOf) || _fences is null)
            {
                (_fencesOf, _fences) = (now, new SurfaceFences(now, surface));
            }

            return _fences;
        }
    }

    public event Action? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }

    public event Action<IReadOnlySet<string>>? Picked
    {
        add => inner.Picked += value;
        remove => inner.Picked -= value;
    }

    public event Action<string>? IconDrawn
    {
        add => inner.IconDrawn += value;
        remove => inner.IconDrawn -= value;
    }

    public void Drew(string key, GhostIcon picture) => inner.Drew(key, picture);

    public DesktopItem? Find(string? key) => inner.Find(key);

    public bool IsSelected(string key) => inner.IsSelected(key);

    public bool ShowsFocus(string key) => inner.ShowsFocus(key);

    public bool IsFocused(string key) => inner.IsFocused(key);

    public (int Position, int Count)? PositionOf(string key) => inner.PositionOf(key);

    public bool IsCut(string key) => inner.IsCut(key);

    public IconSurface? GroundOf(string? widgetId) => inner.GroundOf(widgetId);

    public void Press(string key, bool ctrl, bool shift, string? widgetId) => Here().Press(key, ctrl, shift, widgetId);

    public bool Release(string key) => Here().Release(key);

    public void Context(string key, int screenX, int screenY, nint owner, bool classic) => Here().Context(key, screenX, screenY, owner, classic);

    public bool Key(WidgetKey key, bool shift, string? widgetId) => Here().Key(key, shift, widgetId);

    public bool Type(char character) => Here().Type(character);

    public void Open(string key) => Here().Open(key);

    public ItemDragOffer? BeginDrag(string key, nint window) => Here().BeginDrag(key, window);

    /// <summary>[S-23201] The desktop, told that the gesture it is handed is on this display.</summary>
    private IDesktopItems Here()
    {
        surface.DeskGestureHere();
        return inner;
    }

    public DragPicture? DragPicture(ItemDragOffer drag) => inner.DragPicture(drag);

    public void EndDrag(ItemDragOffer drag) => inner.EndDrag(drag);

    public bool Dragging(string key) => inner.Dragging(key);

    public void SetDropTarget(string? widgetId) => surface.SetDropTargetHere(widgetId);

    public string? CommitRename(string key, string text, RenameEnd end) => inner.CommitRename(key, text, end);

    public void CancelRename() => inner.CancelRename();

    public string? RenameTo(string key, string name) => inner.RenameTo(key, name);

    public bool ShowThing(DeskThing thing) => surface.ShowThingHere(thing);

    public Task<DesktopItemFacts?> FactsAsync(DesktopItem item) => inner.FactsAsync(item);

    public bool TryIcon(DesktopItem item, int pixels, out ImageSource? image) => inner.TryIcon(item, pixels, out image);

    public Task<ImageSource?> IconAsync(DesktopItem item, int pixels) => inner.IconAsync(item, pixels);

    public Task<ImageSource?> PictureAsync(DesktopItem item, int pixels) => inner.PictureAsync(item, pixels);

    /// <summary>[S-19345] The host's fences, a fence's cells counted on <paramref name="surface"/>'s display.</summary>
    private sealed class SurfaceFences(IDesktopFences inner, DesktopWindow surface) : IDesktopFences
    {
        public FenceCellsDip Cells(string fenceId) => surface.FenceCellsHere(fenceId) ?? inner.Cells(fenceId);

        public DesktopItem ItemOf(string key) => inner.ItemOf(key);

        public void Scroll(string fenceId, int rows) => surface.ScrollFenceHere(fenceId, rows);

        public void Rename(string fenceId, string name) => inner.Rename(fenceId, name);

        public bool SeveralViews => inner.SeveralViews;

        public void ShowOnEveryView(string fenceId, bool on) => inner.ShowOnEveryView(fenceId, on);

        public void ShowTab(string tabId) => inner.ShowTab(tabId);

        public void AddTab(string fenceId) => inner.AddTab(fenceId);

        public void MoveTab(string tabId, int to) => inner.MoveTab(tabId, to);

        public void SeparateTab(string tabId) => inner.SeparateTab(tabId);

        public void RemoveTab(string tabId) => inner.RemoveTab(tabId);

        public void HoldOverTab(string? tabId) => inner.HoldOverTab(tabId);

        public void Search(string fenceId, string query) => inner.Search(fenceId, query);

        public void Remove(string fenceId) => inner.Remove(fenceId);

        public DropEffect FilesOver(string fenceId, Themia.App.Widgets.IWidgetDrag drag, string title) => inner.FilesOver(fenceId, drag, title);

        public DropEffect DropFiles(string fenceId, Themia.App.Widgets.IWidgetDrag drag) => inner.DropFiles(fenceId, drag);

        public void Paste(string fenceId) => inner.Paste(fenceId);

        public void NewFolder(string fenceId) => inner.NewFolder(fenceId);

        public bool Band(string fenceId, PointerRoutedEventArgs press) => inner.Band(fenceId, press);

        public Task<IReadOnlyList<FoundFile>> SearchAsync(FenceRuleSet rules, FenceQuery query, CancellationToken token) => inner.SearchAsync(rules, query, token);
    }
}
