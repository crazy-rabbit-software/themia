using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-10902] [S-10903] [S-13023] The cells a fence draws itself, for what is no desktop icon: the files a search fence finds
/// and a picture's items (the sample, a render's states). Each is drawn as a desktop icon is (the shell's icon with its
/// overlay and its name, the desktop icon's highlight, a cut item faded), in the body's cells of the desktop icon grid
/// (<see cref="FenceGrid"/>, the one layout), in the fence's own item style ([S-19950]: the name below, beside, or in icon
/// only its tip) or as a List's rows ([S-19957]). A fence's desktop items are never drawn here: they are the desktop's icons.
/// </summary>
internal sealed partial class FenceView
{
    /// <summary>[S-19950] [S-19957] The fence's own kind of list, item size and style, never the desktop's: what its cells are made of.</summary>
    private DesktopLook ItemLook => DesktopLook.Of(_config);

    /// <summary>The cells by key, and the keys in the order they are shown.</summary>
    private readonly Dictionary<string, Cell> _cells = new(StringComparer.OrdinalIgnoreCase);
    private List<string> _shown = [];

    /// <summary>A left press on a found file that may become its drag: the file and where it was pressed (the view's DIPs).</summary>
    private (string Key, Point At)? _press;

    /// <summary>The icon loads under way, for a picture that waits for them (the sample).</summary>
    private readonly List<Task> _loads = [];

    /// <summary>One file's cell: the one desktop-icon cell ([S-6632]) and its name.</summary>
    private sealed class Cell
    {
        public required string Key { get; init; }

        /// <summary>[S-6632] Its chrome, its icon slot and its stack, in its own box (<see cref="Root"/>).</summary>
        public required FileIconCell Tile { get; init; }

        public required TextBlock Name { get; init; }

        public Grid Root => (Grid)Tile.Root;

        public DesktopItem Item { get; set; } = null!;

        public IDisposable? Hover { get; set; }

        public bool Hovered { get; set; }

        public int IconPixels { get; set; }
    }

    /// <summary>What the fence draws itself: a picture's items, or what a search found (the newest first); none for a fence of desktop icons.</summary>
    private List<DesktopItem> ShownItems()
    {
        if (_fixture.On)
        {
            return _config.Sort is null ? [.. _fixture.Items] : [.. DesktopItemOrder.Sort(_fixture.Items)];
        }

        return Searches ? [.. _found.Select(AsItem)] : [];
    }

    /// <summary>One cell per file shown: kept for one still there, made for a new one, taken down for one gone.</summary>
    private void SyncCells(IReadOnlyList<DesktopItem> items)
    {
        _loads.RemoveAll(task => task.IsCompleted);
        var keep = new HashSet<string>(items.Select(i => i.Key), StringComparer.OrdinalIgnoreCase);
        foreach (var gone in _cells.Keys.Where(k => !keep.Contains(k)).ToList())
        {
            DropCell(_cells[gone]);
            _cells.Remove(gone);
        }

        foreach (var item in items)
        {
            if (!_cells.TryGetValue(item.Key, out var cell))
            {
                cell = MakeCell(item.Key);
                _canvas.Children.Add(cell.Root);
                _cells[item.Key] = cell;

                // [S-20215] [S-24289] A file the fence draws itself wears its item text, as the desktop's icons in it do.
                ItemFill.OnItem(cell.Root);
            }

            var renamed = cell.Item is not null && !string.Equals(cell.Item.Name, item.Name, StringComparison.Ordinal);
            var first = cell.Item is null;
            cell.Item = item;
            cell.Name.Text = item.Name;
            LayCell(cell, ItemLook);
            if (first || renamed || cell.IconPixels != IconPixels())
            {
                _loads.Add(LoadIconAsync(cell));
            }
        }

        _shown = [.. items.Select(i => i.Key)];
    }

    private Cell MakeCell(string key)
    {
        var name = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        name.TextWrapping = TextWrapping.WrapWholeWords;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        var root = new Grid { Background = Fluent.Clear() };

        // [S-14263] A cell of the body is one of the fence's items (its box on the icon grid), reported as one.
        ItemMark.Mark(root);
        var tile = new FileIconCell(root, SelectionLook.DesktopIcon, ItemLook.IconSide, () => _host.IconTint);
        tile.Stack.Children.Add(name);
        var cell = new Cell { Key = key, Tile = tile, Name = name };

        root.PointerPressed += (_, e) => OnItemPressed(cell, e);
        root.PointerReleased += (_, e) => OnItemReleased(cell, e);
        root.Tapped += (_, e) => OnItemTapped(cell, e);
        root.DoubleTapped += (_, e) => OnItemDoubleTapped(cell, e);
        root.RightTapped += (_, e) => OnItemRightTapped(cell, e);
        cell.Hover = tile.Hover(hovered =>
        {
            cell.Hovered = hovered;
            PaintCell(cell);
        });
        return cell;
    }

    /// <summary>
    /// [S-13976] [S-19950] A cell in the fence's item style, laid as a desktop icon of that style is: the name under the icon or
    /// beside it; [S-20169] in icon only no name, neither in the cell nor in a tip (owner, 2026-12-22, WR-145);
    /// [S-19957] in a List a row. The name's width is its box's as laid (<c>Layout</c>).
    /// </summary>
    private static void LayCell(Cell cell, DesktopLook look)
    {
        var layout = look.Drawn;
        DesktopCellLayout.Arrange(cell.Tile.Stack, look);
        Family.Step(cell.Name, look.NameType);
        cell.Name.MaxLines = look.NameLines(2);

        // One line is cut by letters, as every list's row is; by words it would lose what still fits.
        cell.Name.TextWrapping = look.IsRow ? TextWrapping.NoWrap : TextWrapping.WrapWholeWords;
        var beside = layout == DesktopIconLayout.Beside;
        cell.Name.TextAlignment = DesktopCellLayout.NameAlignment(layout);
        cell.Name.HorizontalAlignment = beside ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        cell.Name.VerticalAlignment = beside ? VerticalAlignment.Center : VerticalAlignment.Top;
        cell.Name.Visibility = DesktopCell.NameOverhangs(layout) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void DropCell(Cell cell)
    {
        cell.Tile.Icon.Cancel();
        cell.Hover?.Dispose();
        cell.Hover = null;
        _canvas.Children.Remove(cell.Root);
    }

    private void ClearCells()
    {
        foreach (var cell in _cells.Values)
        {
            DropCell(cell);
        }

        _cells.Clear();
        _shown = [];
        _press = null;
    }

    /// <summary>[S-5563] [S-5593] The icon's pixels on this display at the fence's item size.</summary>
    private int IconPixels() => DesktopIconPixels.For(ItemLook.IconSide, XamlRoot?.RasterizationScale ?? 1.0);

    /// <summary>[S-5512] [S-6631] The shell's icon with its overlay, the cached one at once, else asked.</summary>
    private Task LoadIconAsync(Cell cell)
    {
        var pixels = IconPixels();
        cell.IconPixels = pixels;
        var icon = cell.Tile.Icon;
        icon.Side = ItemLook.IconSide;
        if (_host.DesktopItems.TryIcon(cell.Item, pixels, out var cached) && cached is not null)
        {
            icon.Cancel();
            icon.Show(cached);
            return Task.CompletedTask;
        }

        return icon.LoadAsync(() => _host.DesktopItems.IconAsync(cell.Item, pixels));
    }

    /// <summary>[S-20166] An item's icon in the rolled-up title bar's overview, as the desktop draws it.</summary>
    private IconSlot OverviewIcon(DesktopItem item, double side)
    {
        var icon = new IconSlot(side, () => _host.IconTint, item.Emoji is { } emoji ? IconPictures.Emoji(emoji, side, ColourRole.TextPrimary)
            : DesktopItemKeys.IsOwn(item.Key) ? Family.Glyph(item.Glyph ?? Glyphs.File, side) : null);
        var pixels = DesktopIconPixels.For(side, XamlRoot?.RasterizationScale ?? 1.0);
        if (_host.DesktopItems.TryIcon(item, pixels, out var cached) && cached is not null)
        {
            icon.Show(cached);
        }
        else
        {
            _ = icon.LoadAsync(() => _host.DesktopItems.IconAsync(item, pixels));
        }

        return icon;
    }

    /// <summary>[S-5602] Every cell's look: a search's own selection, a picture's set one.</summary>
    private void PaintCells()
    {
        foreach (var cell in _cells.Values)
        {
            PaintCell(cell);
        }
    }

    /// <summary>
    /// [S-13019] The desktop icon's own look (its strengths, the whole cell, its corners): its white wash on a dark card, the
    /// same wash in black on a light one, where white would not show (<see cref="SelectionLook.DesktopIconOver"/>); [S-20216] over
    /// an item background of the fence's own that covers the card, by that colour, as the desktop's icons in it.
    /// </summary>
    private SelectionPalette Look
        => SelectionLook.DesktopIconOver(ItemFill.For(this, ItemRole.Row) is SolidColorBrush { Opacity: >= SelectionLook.CoversFrom, Color: { A: 255 } fill }
            ? !SelectionLook.LightGround(new RgbColor(fill.R, fill.G, fill.B))
            : ThemeBrush.On(this, ColourRoles.WidgetKey(ColourRole.TextPrimary), default) is SolidColorBrush text
                && SelectionLook.LightGround(new RgbColor(text.Color.R, text.Color.G, text.Color.B)));

    private void PaintCell(Cell cell)
    {
        var key = cell.Key;
        var selected = _fixture.On ? _fixture.Selected.Contains(key) : _picks.IsSelected(key);
        var focus = _fixture.On ? _fixture.Focus == key : _picks.Cues && _picks.IsFocus(key);
        var active = !_fixture.On || !_fixture.Inactive;
        cell.Tile.Paint(new SelectionCue(selected, cell.Hovered, focus, focus, active, false), Look);
        cell.Tile.Chrome.CornerRadius = Apart ? _corners : new CornerRadius(Look.Radius);
        cell.Tile.Icon.Opacity = _fixture.On && _fixture.Faded.Contains(key) ? SelectionLook.Faded : 1;
    }

    // ---- a search's files ([S-13023]) --------------------------------------------------------------

    /// <summary>A left press selects in the fence's own selection (Ctrl toggles, Shift the range) and may become the file's drag; never the card's move.</summary>
    private void OnItemPressed(Cell cell, PointerRoutedEventArgs e)
    {
        if (!Acts || !Searches)
        {
            return;
        }

        e.Handled = true;
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        var keys = e.KeyModifiers;
        var (ctrl, shift) = (keys.HasFlag(Windows.System.VirtualKeyModifiers.Control), keys.HasFlag(Windows.System.VirtualKeyModifiers.Shift));
        _plain = !ctrl && !shift;
        OnFoundPressed(cell, point, ctrl, shift);
    }

    /// <summary>[S-5549] Past the dead zone with the button held, the press is the file's drag.</summary>
    private void OnPressMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_press is not { } press)
        {
            PointerMoved -= OnPressMoved;
            return;
        }

        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed)
        {
            _press = null;
            PointerMoved -= OnPressMoved;
            return;
        }

        if (!SelectionBand.PastThreshold(point.Position.X - press.At.X, point.Position.Y - press.At.Y))
        {
            return;
        }

        _press = null;
        PointerMoved -= OnPressMoved;
        e.Handled = true;
        if (_cells.TryGetValue(press.Key, out var cell))
        {
            _ = DragFoundAsync(cell, point);
        }
    }

    private void OnItemReleased(Cell cell, PointerRoutedEventArgs e)
    {
        if (_press is { } press && string.Equals(press.Key, cell.Key, StringComparison.OrdinalIgnoreCase))
        {
            OnFoundReleased(cell);
        }

        _press = null;
        PointerMoved -= OnPressMoved;
    }

    /// <summary>[S-24972] The last press had neither Ctrl nor Shift: those only ever select.</summary>
    private bool _plain;

    /// <summary>[S-24971] One click opens the file where the desktop opens with one; with Ctrl or Shift it only selects.</summary>
    private void OnItemTapped(Cell cell, TappedRoutedEventArgs e)
    {
        if (!Acts || !Searches || !_host.DesktopItems.OpensOnOneClick || !_plain)
        {
            return;
        }

        e.Handled = true;
        OpenFound(cell.Key);
    }

    /// <summary>[S-5530] A double-click opens the selection (the file alone when it is not selected).</summary>
    private void OnItemDoubleTapped(Cell cell, DoubleTappedRoutedEventArgs e)
    {
        if (!Acts || !Searches)
        {
            return;
        }

        e.Handled = true;
        if (!_host.DesktopItems.OpensOnOneClick)
        {
            OpenFound(cell.Key);
        }
    }

    /// <summary>[S-5548] A right-click is the shell's menu for the selection.</summary>
    private void OnItemRightTapped(Cell cell, RightTappedRoutedEventArgs e)
    {
        if (!Acts || !Searches || XamlRoot is not { } root)
        {
            return;
        }

        e.Handled = true;
        var scale = root.RasterizationScale > 0 ? root.RasterizationScale : 1.0;
        var at = e.GetPosition(null);
        var window = Window();
        var (x, y) = _host.ExplorerMenus.ToScreen(window, (int)Math.Round(at.X * scale), (int)Math.Round(at.Y * scale));
        FoundMenu(cell, x, y, window);
    }

    /// <summary>The window this view is drawn in, for the menus.</summary>
    private nint Window()
        => XamlRoot?.ContentIslandEnvironment is { } environment
            ? Microsoft.UI.Win32Interop.GetWindowFromWindowId(environment.AppWindowId)
            : 0;

    /// <summary>[S-5564] Explorer's ghost from this fence: the held icon in front, up to two more selected ones behind, the count in a badge.</summary>
    private DragPicture? Ghost(Cell held, double side, Point anchor, ItemDragOffer offer, Func<string, bool> isSelected)
    {
        if (held.Tile.Icon.Ghost is not { } front || side <= 0)
        {
            return null;
        }

        var selected = _shown.Where(isSelected).ToList();
        var icons = new List<GhostIcon> { front };
        foreach (var key in selected)
        {
            if (icons.Count >= DragGhost.MaxShown)
            {
                break;
            }

            if (!string.Equals(key, held.Key, StringComparison.OrdinalIgnoreCase) && _cells.TryGetValue(key, out var other) && other.Tile.Icon.Ghost is { } picture)
            {
                icons.Add(picture);
            }
        }

        var count = Math.Max(Math.Max(1, selected.Count), offer.Paths.Count);
        return ItemDrag.Ghost(icons, count, side, anchor, XamlRoot?.RasterizationScale ?? 1.0);
    }
}
