using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-19900] The icon face of an item (owner, 2026-12-22, WR-116: "the grid items should be redesigned, the should have the same
/// size as the desktop icons"): a grid's cell, or [S-19940] a horizontal list's, drawn as the desktop draws an icon, in the desktop's own cell
/// (<see cref="ItemIconCell"/>, every measure <see cref="DesktopCell"/>'s, laid by <see cref="DesktopCellLayout"/>): the lead
/// as the icon at the icon size (a person's monogram round, a picture, else the glyph), the title as its name in Caption on
/// its one or two lines, below the icon and centred, beside it from its start, or left out (icon only: the name is the
/// tooltip's). [S-19941] Where the cell asks for it (<see cref="ItemIconCell.Value"/>) an item's value stands under its name,
/// each on one line. No other part is drawn: the item's other words are its tooltip's.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-19900] The desktop icon cell it is drawn in; null for every other face.</summary>
    private readonly ItemIconCell? _icon;

    /// <summary>[S-19900] The icon and its name on the desktop cell's stack, in the cell's layout.</summary>
    private void BuildIcon(ItemIconCell cell)
    {
        _title.TextWrapping = TextWrapping.Wrap;
        _title.MaxLines = ItemIconCell.NameLines;
        _title.TextTrimming = TextTrimming.CharacterEllipsis;
        _title.TextAlignment = DesktopCellLayout.NameAlignment(cell.Layout);
        _title.VerticalAlignment = cell.Layout == DesktopIconLayout.Beside ? VerticalAlignment.Center : VerticalAlignment.Top;
        _title.MaxWidth = cell.NameWidth(0);
        Family.Step(_title, FamilyType.Caption);
        _lead.VerticalAlignment = VerticalAlignment.Center;
        _lead.HorizontalAlignment = HorizontalAlignment.Center;

        var stack = new StackPanel { Children = { _lead } };
        if (cell.Named && cell.Value)
        {
            // [S-19941] The name and the value under it are one block where the name stands alone: no gap between their lines.
            _subtitle.TextAlignment = _title.TextAlignment;
            _subtitle.MaxWidth = _title.MaxWidth;
            Family.Figures(_subtitle);
            stack.Children.Add(new StackPanel { VerticalAlignment = _title.VerticalAlignment, Children = { _title, _subtitle } });
        }
        else if (cell.Named)
        {
            stack.Children.Add(_title);
        }

        DesktopCellLayout.Arrange(stack, cell.Layout);
        Children.Add(stack);

        // The name wraps in the cell as it is drawn (a grid's cell is whole grid cells: a little wider than the desktop's own).
        SizeChanged += (_, args) => _title.MaxWidth = _subtitle.MaxWidth = cell.NameWidth(args.NewSize.Width);
    }

    /// <summary>
    /// [S-19900] Show <paramref name="item"/> as an icon: its lead and its name, [S-19941] its value under it where
    /// <paramref name="cell"/> asks for one; everything it says in its tooltip.
    /// </summary>
    private void ShowIcon(ItemIconCell cell, Item item, ItemDraw draw)
    {
        // The icon is the face: an item without a lead keeps the slot (its glyph empty), so every cell's name stands at one place.
        _lead.Visibility = Visibility.Visible;
        _lead.Show(item.Lead ?? new ItemLead(string.Empty), draw.Stock);

        _title.Text = item.Title;
        Family.Step(_title, item.Strong ? FamilyType.Caption with { SemiBold = true } : FamilyType.Caption);
        _title.Foreground = Family.Brush(item.Muted ? ColourRole.TextSecondary : ColourRole.TextPrimary);

        // [S-19941] A value takes the cell's second line, so the name is cut on its one; an item without keeps both for its name.
        var value = cell.ValueText(item, draw.Hidden);
        _title.MaxLines = ItemIconCell.NameLinesOver(value);
        _title.TextWrapping = value.Length > 0 ? TextWrapping.NoWrap : TextWrapping.Wrap;
        _subtitle.Text = value;
        _subtitle.Foreground = Family.Brush(ItemIconCell.ValueRole(item, draw.Hidden));
        _subtitle.Visibility = Shown(value.Length > 0);

        var tooltip = ItemIconCell.TooltipOf(item, value);
        ToolTipService.SetToolTip(this, tooltip.Length > 0 ? tooltip : null);
    }
}
