using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-1744] The menu of empty surface in edit mode: what a right-click on the desktop between
/// widgets offers while arranging them, the edit bar's way in first (Add widget, View, Display,
/// Settings: each the bar's own menu on this display). Same look as every other menu ([S-1740]);
/// which commands it has is <see cref="ShellMenus.ForSurface"/>'s.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>
    /// The right press that is about to raise this right-tap cancelled a placement ([S-1587]); that
    /// press was the whole gesture, so no menu follows it.
    /// </summary>
    private bool _rightPressCancelledPlacement;

    private void OnRootRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        try
        {
            var cancelled = _rightPressCancelledPlacement;
            _rightPressCancelledPlacement = false;

            // Only the surface itself: a card, the edit bar and the view bar have menus of their own,
            // or none, and a right-click on them is not a right-click on the desktop.
            if (e.Handled || cancelled || _closed || !ReferenceEquals(e.OriginalSource, _root))
            {
                return;
            }

            // [S-5548] Outside edit mode empty desktop's menu is the desktop's own.
            if (OpenDesktopBackgroundMenu(e.GetPosition(_root)) || OpenSurfaceMenu(e.GetPosition(_root)))
            {
                e.Handled = true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not open the surface menu", ex);
        }
    }

    /// <summary>[S-1744] The surface menu at a point of the surface (a right-click, or [S-1974] the Menu key).</summary>
    private bool OpenSurfaceMenu(Point at)
    {
        var facts = new SurfaceMenuFacts(
            EditMode: EditMode,
            Placing: _host.Placing is not null,
            CanPaste: _host.Clipboard.HasContent,
            HasWidgets: SelectionRules.All(Layout, HiddenIds()).Count > 0);

        return ItemMenu.ShowAt(_menuAnchor, OnMenuAnchor(at), SurfaceMenu(facts));
    }

    /// <summary>
    /// [S-5548] [S-5582] One of the desktop's own menus (an icon's, empty desktop's) at a point of the
    /// surface: the same <see cref="ItemMenu"/> every Themia menu is, opened as its own popup window at
    /// the pointer and kept inside the display's work area by the framework ([S-1500], [S-1748]).
    /// </summary>
    internal bool OpenMenuAt(Point at, IEnumerable<ItemMenuEntry> entries, Action? closed = null, Action<ShownMenu>? shown = null)
    {
        if (_closed || !ItemMenu.ShowAt(_menuAnchor, OnMenuAnchor(at), entries, Closed, shown))
        {
            return false;
        }

        _menus++;
        return true;

        void Closed()
        {
            _menus--;
            FadeAfterMenu();
            closed?.Invoke();
            _host.MenuClosed(this);
        }
    }

    /// <summary>
    /// [S-24959] A menu with a search box that has the keys as it opens (<see cref="ItemMenu.OpenSearched"/>), at a point of the surface;
    /// without one, in the middle of its upper part, where what was typed on the desktop is looked at.
    /// </summary>
    internal bool OpenSearchedMenu(Point? at, IReadOnlyList<ItemMenuEntry> entries, Func<string, IReadOnlyList<bool>> kept, Func<string, int> first, string prompt, Func<string>? typed)
    {
        if (_closed || !Metrics.IsUsable)
        {
            return false;
        }

        var point = at ?? new Point(Metrics.Width * 0.4, Metrics.Height * 0.2);
        if (!ItemMenu.OpenSearched(_menuAnchor, entries, kept, first, Closed, typed, OnMenuAnchor(point), prompt))
        {
            return false;
        }

        _menus++;
        return true;

        void Closed(bool open)
        {
            if (!open)
            {
                _menus--;
                FadeAfterMenu();
                _host.MenuClosed(this);
            }
        }
    }

    /// <summary>
    /// [S-23209] Whether one of this surface's menus is open or on its way out: closing, it hands the focus back to where it was,
    /// so a rename box a line of it opened would lose the caret, and with it the box.
    /// </summary>
    internal bool MenuOpen => _menus > 0;

    private int _menus;

    /// <summary>
    /// [S-14321] [S-1743] [S-1758] A widget card's menu at <paramref name="at"/> (a point of the card; null: from the keys, at
    /// its centre), in and outside edit mode, opened as the desktop's own menus are (<see cref="OpenMenuAt"/>: this surface's
    /// menu anchor at the pointer, its own popup), never on the card (owner, 2026-11-20: the card's menu should "look (in terms
    /// of style) the same as the one on the desktop"). Outside edit mode the desktop takes the keys first, as a right-click
    /// on empty desktop gives them ([S-5550]).
    /// </summary>
    public bool OpenCardMenu(WidgetCard card, Point? at)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (_closed)
        {
            return false;
        }

        var point = at is { } on ? card.TransformToVisual(_root).TransformPoint(on) : CentreOf(card);
        if (!EditMode)
        {
            _host.CardMenuOpening(this);
        }

        return OpenMenuAt(point, card.CardMenu(point));
    }

    /// <summary>[S-14321] Where a menu from the keys stands at <paramref name="card"/>: its centre, on this surface.</summary>
    internal Point CentreOf(WidgetCard card)
        => card.TransformToVisual(_root).TransformPoint(new Point(card.ActualWidth / 2, card.ActualHeight / 2));

    /// <summary>[S-23692] Outside edit mode: what a card menu's Desktop submenu holds, for a menu at <paramref name="at"/> on this surface.</summary>
    public IReadOnlyList<ItemMenuEntry> DesktopLines(WidgetCard card, Point at)
        => EditMode || _closed ? [] : _host.DesktopMenuLines(this, at, onWidget: true);

    /// <summary>[S-5582] <see cref="OpenMenuAt"/> for a screen point (physical pixels) over this surface.</summary>
    internal bool OpenMenuAtScreen(int screenX, int screenY, IEnumerable<ItemMenuEntry> entries)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable || Monitor.Bounds.Width <= 0)
        {
            return false;
        }

        var scale = Monitor.Bounds.Width / metrics.Display.Width;
        var (left, top) = Services.Files.ShellContextMenu.ToScreen(_hwnd, 0, 0);
        return OpenMenuAt(new Point((screenX - left) / scale, (screenY - top) / scale), entries);
    }

    /// <summary>[S-1744] The entries for this surface; [S-11707] its Add widget opens the add page under the bar.</summary>
    private List<ItemMenuEntry> SurfaceMenu(SurfaceMenuFacts facts)
        => SurfaceEntries(facts, new SurfaceMenuActions(
            AddWidget: OpenWidgetGallery,
            AddIcon: () => OpenIconGallery(),
            View: () => OpenPage(Core.Settings.SettingsPageId.Views, []),
            Display: () => OpenPage(Core.Settings.SettingsPageId.Display, []),
            Settings: () => OpenPage(Core.Settings.SettingsPageId.General, []),
            Paste: _host.Paste,
            SelectAll: SelectAll,
            Done: () => _host.SetEditMode(false)));

    /// <summary>[S-1744] The surface menu's entries, worded; what each does is the caller's (the menu render draws it too).</summary>
    internal static List<ItemMenuEntry> SurfaceEntries(SurfaceMenuFacts facts, SurfaceMenuActions actions)
    {
        var entries = new List<ItemMenuEntry>();

        foreach (var item in ShellMenus.ForSurface(facts))
        {
            var disabled = !item.Enabled;
            entries.Add(item.Command switch
            {
                ShellCommand.AddWidget => new(Glyphs.Apps, Str.Shell_Toolbar_AddWidget.Text(), actions.AddWidget,
                    Shortcut: KeyChord.Ctrl(ChordKey.N)),
                ShellCommand.AddIcon => new(Glyphs.AddIcon, Str.IconGallery_Add.Text(), actions.AddIcon),
                ShellCommand.View => new(Glyphs.View, Str.CtxMenu_View.Text(), actions.View),
                ShellCommand.Display => new(Glyphs.Display, Str.BarMenus_Display.Text(), actions.Display),
                ShellCommand.Settings => new(Glyphs.Settings, Str.Common_Settings.Text(), actions.Settings, Quick: item.Quick),
                ShellCommand.Paste => new(Glyphs.Paste, Str.CtxMenu_Paste.Text(), actions.Paste, Disabled: disabled, Quick: item.Quick,
                    Shortcut: KeyChord.Ctrl(ChordKey.V)),
                ShellCommand.SelectAll => new(Glyphs.SelectAll, Str.Shell_Menu_SelectAll.Text(), actions.SelectAll, Disabled: disabled,
                    Shortcut: KeyChord.Ctrl(ChordKey.A)),
                // [S-65] [S-24410] This menu is edit mode's: the line leaves it, in the words and with the check of the bar's button.
                ShellCommand.ToggleEditMode => new(Glyphs.Done, Str.Common_Done.Text(), actions.Done),
                _ => ItemMenuEntry.Separator,
            });
        }

        return entries;
    }

    /// <summary>
    /// [S-1998] The add page from a key (the global Ctrl+Alt+Shift+W, or Ctrl+N in edit mode), under this
    /// display's bar. The surface takes the foreground first — a hotkey press is what lets it — or the
    /// page's search box would get none of the keys typed into it ([S-11708]).
    /// </summary>
    internal void OpenAddMenuFromKeys()
    {
        if (_closed || !EditMode)
        {
            return;
        }

        try
        {
            if (!TakeForeground())
            {
                Log.Info(Scope, "could not take the foreground for the widget gallery; typing will not reach its search");
            }

            OpenWidgetGallery();
        }
        catch (Exception ex)
        {
            // Reached from a hotkey or a key press: nothing above may see it.
            Log.Error(Scope, "could not open the add menu from the keyboard", ex);
        }
    }

}

/// <summary>[S-1744] What each command of the surface menu does.</summary>
internal readonly record struct SurfaceMenuActions(
    Action AddWidget, Action AddIcon, Action View, Action Display, Action Settings, Action Paste, Action SelectAll, Action Done);
