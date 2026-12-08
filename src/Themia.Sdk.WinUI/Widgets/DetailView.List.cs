using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-2404] A detail widget's list (processes, adapters): the family's list rows ([S-6711]: the name
/// primary, its figure secondary, a second and a third line by the tier, [S-6712]) in a scroller of
/// whole rows that fades at its foot while there is more ([S-1281]), a focus ring ([S-1288]) walked
/// with the keys of the shell's keyboard lease ([S-800]): Up/Down, Page Up/Down, Home/End, Enter to
/// open where a row opens, Escape to let go. The focus follows its row's key across reads, so a list
/// that reorders (processes) keeps the ring on the same process. Rows are reused by position.
/// <para>
/// [S-6603] Only the rows in view and one viewport below are built (<see cref="FolderRealize"/>, the
/// folder widget's rule); the rest is a spacer of their height, so the scroll range is right. A
/// scroll, the keyboard cursor or a taller tile builds more; nothing built is taken down.
/// </para>
/// </summary>
public sealed partial class DetailView : IWidgetKeys
{
    private readonly ScrollViewer _scroll = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalAlignment = VerticalAlignment.Top,
    };

    private readonly StackPanel _list = new();
    private readonly List<ListRow> _rows = [];

    /// <summary>[S-6603] The height of the rows not built yet; always the list's last child.</summary>
    private readonly Border _tail = new() { IsHitTestVisible = false };
    private ScrollFade? _fade;
    private int _focus = -1;
    private string? _focusKey;
    private int _lines = 1;

    /// <summary>[S-17330] The density the list's rows are drawn in (the item base's one row), or null: the part's own lines.</summary>
    private ItemDensity? _density;

    /// <summary>[S-12807] [S-14810] A list row's height: its lines' natural one in whole cells, its one fixed size.</summary>
    private RowReach _reach = new(FamilyShape.Row1, 1);

    private void BuildList()
    {
        _scroll.Content = _list;
        _list.Children.Add(_tail);
        _scroll.ViewChanged += (_, _) => GrowList();
        _scroll.Visibility = Visibility.Collapsed;
        SetRow(_scroll, 2);
        Children.Add(_scroll);
        _fade = new ScrollFade(_scroll, _list);
    }

    private void DetachList()
    {
        _fade?.Dispose();
        _fade = null;

        foreach (var row in _rows)
        {
            row.Block.Tapped -= OnRowTapped;
            row.Block.RightTapped -= OnRowRightTapped;
            row.Block.Detach();
        }
    }

    /// <summary>Show the list for a plan (its whole rows, under the facts or beside the figure), or hide it.</summary>
    private void ShowList(DetailFacePlan? plan)
    {
        var shown = plan is { List: true };
        _scroll.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (plan is not { List: true } p)
        {
            return;
        }

        // [S-6712] [S-14810] The rows at their one fixed size from the card's top edge; the viewport is the card's room, the
        // last row in sight cut by its foot.
        _lines = p.ListLines;
        var grid = _area.Grid(XamlRoot?.RasterizationScale ?? 1);
        var density = Density;
        if (density != _density)
        {
            // [S-17330] Another density is another row: the rows built for the old one go.
            DropRows();
            _density = density;
        }

        _reach = _density is { } d ? ItemSize.RowsOf(_area.Height, ItemLayout.RowNatural(d), grid) : ItemSize.Rows(_area.Height, _lines, grid);
        _scroll.Height = _reach.Room;
        ListEdge.Apply(_scroll);
        SetRow(_scroll, 2);
    }

    /// <summary>[S-17330] The density the config draws its list in, where it offers one.</summary>
    private ItemDensity? Density => _config is IListDensity { OffersDensity: true } list ? list.Density : null;

    /// <summary>Take down every row built (they are built again in the new density).</summary>
    private void DropRows()
    {
        foreach (var row in _rows)
        {
            row.Block.Tapped -= OnRowTapped;
            row.Block.RightTapped -= OnRowRightTapped;
            row.Block.Detach();
            _list.Children.Remove(row.Block);
        }

        _rows.Clear();
    }

    private int ListCount => _scroll.Visibility != Visibility.Visible ? 0 : _sheet.Rows.Count;

    /// <summary>The rows for the sheet: reused by position, created as needed, extra ones hidden.</summary>
    private void FillList()
    {
        if (_scroll.Visibility != Visibility.Visible)
        {
            return;
        }

        var count = ListCount;
        var rowHeight = _reach.Pitch + _list.Spacing;
        var lead = _sheet.Rows.Any(r => r.Symbol != RowSymbol.None || r.IconPath is not null);
        var built = FolderRealize.Target(count, _rows.Count, _scroll.VerticalOffset, _scroll.ViewportHeight, rowHeight, 1, _focus);

        while (_rows.Count < built)
        {
            var row = new ListRow(_host, _density);
            row.Block.Tag = _rows.Count;
            row.Block.Tapped += OnRowTapped;
            row.Block.RightTapped += OnRowRightTapped;
            _rows.Add(row);
            _list.Children.Insert(_list.Children.Count - 1, row.Block);
        }

        _tail.Height = FolderRealize.SpacerHeight(count, _rows.Count, rowHeight, 1);

        for (var i = 0; i < _rows.Count; i++)
        {
            var shown = i < count;
            _rows[i].Block.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;

            if (shown)
            {
                _rows[i].Show(_sheet.Rows[i], _lines, lead, !_sheet.Absent);
                _rows[i].Block.Height = _reach.Height(i);
            }
        }

        LinkRows(count);

        // The ring stays on its row's key; a row that left the list gives it to the one in its place.
        if (_focusKey is not null)
        {
            var at = -1;
            for (var i = 0; i < count; i++)
            {
                if (_sheet.Rows[i].Key == _focusKey)
                {
                    at = i;
                    break;
                }
            }

            Focus(at >= 0 ? at : ListKeys.AfterRemoval(_focus, count), bringIntoView: false);
        }

        _fade?.Refresh();
    }

    /// <summary>[S-6603] A scroll came near the end of what is built: build further.</summary>
    private void GrowList()
    {
        if (!_detached && _scroll.Visibility == Visibility.Visible && _tail.Height > 0)
        {
            FillList();
        }
    }

    /// <summary>[S-1564] Only a list on screen takes the keyboard.</summary>
    public bool WantsKeys => !_detached && ListCount > 0;

    public bool HandleKey(WidgetKey key)
    {
        if (_detached)
        {
            return false;
        }

        var decision = ListKeys.Decide(key, _focus, ListCount);

        switch (decision.Command)
        {
            case ListCommand.Focus:
                Focus(decision.Index, bringIntoView: true);
                PointCursor(decision.Index);
                return true;

            case ListCommand.Open when _part.RowsOpen && decision.Index >= 0 && decision.Index < _sheet.Rows.Count:
                _part.Open(_sheet.Rows[decision.Index]);
                return true;

            case ListCommand.Menu when decision.Index >= 0 && decision.Index < _sheet.Rows.Count && decision.Index < _rows.Count:
                return ItemMenu.Open(_rows[decision.Index].Block, _part.RowMenu(_sheet.Rows[decision.Index]));

            case ListCommand.Release:
                var had = _focus >= 0;
                Focus(-1, bringIntoView: false);
                PointCursor(-1);
                return had;

            default:
                return false;
        }
    }

    private void Focus(int index, bool bringIntoView)
    {
        _focus = index;
        _focusKey = index >= 0 && index < _sheet.Rows.Count ? _sheet.Rows[index].Key : null;

        // [S-6603] The cursor moved past what is built (End, Page down): build through it first.
        if (index >= _rows.Count && index < ListCount)
        {
            FillList();
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var focused = i == index;
            if (_rows[i].Block.Focused != focused)
            {
                _rows[i].Block.Focused = focused;
            }
            else if (focused && bringIntoView)
            {
                _rows[i].Block.StartBringIntoView();
            }
        }
    }

    /// <summary>
    /// [S-2004] A click on a row puts the ring on it (the card takes the keyboard lease for the press); it is the row's and
    /// never reaches the card. [S-13060] On the tap, never the press: a press that becomes the card's move focuses nothing.
    /// </summary>
    private void OnRowTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;
        if (sender is RowBlock { Tag: int index } && !_detached)
        {
            Focus(index, bringIntoView: false);
        }
    }

    /// <summary>
    /// [S-2437] A right-click on a row opens the row's own menu when its part has one, with the ring on
    /// the row; with none the event goes on to the card's menu, as before.
    /// </summary>
    private void OnRowRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        try
        {
            if (_detached || sender is not RowBlock { Tag: int index } block || index >= ListCount || index >= _sheet.Rows.Count)
            {
                return;
            }

            var entries = _part.RowMenu(_sheet.Rows[index]);
            if (entries.Count == 0)
            {
                return;
            }

            Focus(index, bringIntoView: false);
            ItemMenu.Show(block, args, entries);
        }
        catch (Exception ex)
        {
            Log.Error("details", "could not open a row's menu", ex);
        }
    }

    /// <summary>
    /// One list row (<see cref="RowBlock"/>): a 16 lead (an adapter's kind, a program's own icon,
    /// [S-2416], [S-2433]) where the list has any, the name, its figure at the end, a second figure on
    /// the second line and a detail on the third, as the tier allows. [S-17330] In a density (the
    /// processes) the row is the item base's one row instead (<see cref="ItemView"/> as the block's face):
    /// Regular the name over the second figure with the app's icon at 28, Compact one line with it at 16.
    /// </summary>
    private sealed class ListRow
    {
        private readonly FontIcon _symbol = Family.Glyph(Glyphs.Program);
        private readonly Grid? _icon;
        private readonly AppIconLead? _appIcon;
        private readonly ItemView? _view;
        private readonly double _leadSize;
        private DetailRow? _shown;
        private int _lines;
        private bool _available = true;

        public ListRow(IWidgetHost host, ItemDensity? density)
        {
            if (density is { } d)
            {
                // [S-17332] The item base's row standing as the block's face: the block keeps the ring, the pointer and the menu.
                _leadSize = KitItemFace.LeadSize(d);
                _view = new ItemView(host, ItemDensities.Style(d), ItemBarAt.Value);
                Block = new RowBlock(RowKind.List, 0) { Interactive = true };
                Block.Face(_view, _view.TitleText, KitItemFace.LeadSide(d));
                _view.Lead.Own = (lead, _) => AppIcon(lead);
            }
            else
            {
                Block = new RowBlock(RowKind.List) { Interactive = true };

                // Decoded at the row's size on this display, so a 16 DIP icon stays sharp at 200%.
                _appIcon = new AppIconLead(_symbol, () => Block, () => (int)Math.Ceiling(FamilyShape.Icon * Math.Max(1, Block.XamlRoot?.RasterizationScale ?? 2)));
                _appIcon.Image.Width = FamilyShape.Icon;
                _appIcon.Image.Height = FamilyShape.Icon;
                _icon = new Grid { Width = FamilyShape.Icon, Height = FamilyShape.Icon, Children = { _symbol, _appIcon.Image } };
                Block.Lead(_icon);
            }

            // [S-814] A row is an item: a press on it is not a press on the background.
            WidgetItems.Mark(Block);
        }

        public RowBlock Block { get; }

        public void Show(DetailRow row, int lines, bool lead, bool available)
        {
            // [S-6332] Rows are reused by position: one showing this row already is not touched.
            if (_shown == row && _lines == lines && _available == available)
            {
                return;
            }

            _shown = row;
            _lines = lines;
            _available = available;
            ToolTipService.SetToolTip(Block, row.Detail is null ? null : $"{row.Name} · {row.Detail}");
            var on = available && row.Value != "--";

            if (_view is not null)
            {
                // The program's own icon where it has one (the lead's key its path), else its kind's glyph.
                var itemLead = lead ? new ItemLead(Glyph(row.Symbol), on ? ColourRole.TextSecondary : ColourRole.TextDisabled, Key: row.IconPath) : null;
                _view.Show(
                    new Item(row.Key, row.Name, itemLead, row.Second ?? string.Empty, row.Value is { Length: > 0 } value ? ItemEnd.Text(value) : null, Muted: !on),
                    new ItemDraw([], default));
                return;
            }

            Block.Show(row.Name, row.Value, row.Second, row.Detail);
            Block.Lines = lines;
            Block.Available = on;
            _icon!.Visibility = lead ? Visibility.Visible : Visibility.Collapsed;
            ShowIcon(row);
        }

        /// <summary>
        /// [S-2433] The program's icon at the density's lead size over its kind's glyph, the glyph standing until the icon is
        /// extracted (<see cref="AppIconLead"/>, cached by path and size).
        /// </summary>
        private FrameworkElement AppIcon(ItemLead lead)
        {
            var size = _leadSize;
            var fallback = Family.Glyph(lead.Glyph, size, lead.Role);
            var icon = new AppIconLead(fallback, () => Block, () => (int)Math.Ceiling(size * Math.Max(1, Block.XamlRoot?.RasterizationScale ?? 2)));
            icon.Image.Width = size;
            icon.Image.Height = size;
            var held = new Grid
            {
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { fallback, icon.Image },
            };
            icon.Show(lead.Key);
            return new Grid { Children = { held } };
        }

        /// <summary>
        /// [S-2433] The row's symbol at once, and the file's own icon over it once it is extracted —
        /// asked only when the row shows another file than before (rows are reused by position and a
        /// list reorders every read), cached by path and size (<see cref="AppIconLead"/>).
        /// </summary>
        private void ShowIcon(DetailRow row)
        {
            _symbol.Glyph = Glyph(row.Symbol);
            _appIcon!.Show(row.IconPath);
        }

        private static string Glyph(RowSymbol symbol) => symbol switch
        {
            RowSymbol.Wired => Glyphs.Ethernet,
            RowSymbol.Wireless => Glyphs.Wifi,
            RowSymbol.Cellular => Glyphs.Signal,
            RowSymbol.Network => Glyphs.Network,
            _ => Glyphs.Program,
        };
    }
}
