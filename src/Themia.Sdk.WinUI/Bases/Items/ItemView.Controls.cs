using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18690]..[S-18693] The item's controls part, where its base puts it (<see cref="ItemControls.Place"/>, from the most its kind
/// states, <see cref="ItemShape.Controls"/>, so the place never changes with a state), at the item's right edge wherever it stands
/// (WR-64, owner 2026-12-11: "the buttons generally should be all the way on the right side"): the row item's slot on the value's
/// row after the value block, 12 from it, ending on the item's right inset, however many the kind has (WR-67: "they should be on
/// the same row as the time all the way on the right side"), at most three (WR-69); inline in the thin row the same way; the tile's
/// one at its top right corner (WR-68, <see cref="TilePanel"/>'s sixth part).
/// </summary>
public sealed partial class ItemView
{
    private ItemControlsPanel? _controls;

    /// <summary>The controls it draws (the item's, as many as its place holds), or null where its item has none.</summary>
    public ItemControlsPanel? ControlsPart => _controls;

    private void ShowControls(Item item, ItemDraw draw)
    {
        var stated = draw.Shape.Controls > 0 ? draw.Shape.Controls : item.Controls.Count;
        var place = _vertical ? ControlsPlace.None
            : ItemBases.Of(_style) is { } itemBase ? ItemControls.Place(itemBase, stated) : ControlsPlace.None;
        if (place == ControlsPlace.None)
        {
            _controls?.Show([], ControlsPlace.None);
            return;
        }

        if (_controls is null)
        {
            _controls = new ItemControlsPanel();
            Attach(place);
        }

        _controls.Show(ItemControls.Shown(item.Controls, place), place);
    }

    /// <summary>[S-18656] What the name and the gap before the controls share across <paramref name="width"/>: the rest of the columns.</summary>
    private double NameRoom(double width, FrameworkElement controls)
    {
        var taken = Padding.Left + Padding.Right - controls.Margin.Left;
        for (var i = 0; i < ColumnDefinitions.Count; i++)
        {
            taken += ColumnDefinitions[i].Width.IsStar ? 0 : ColumnDefinitions[i].ActualWidth;
        }

        return width - taken;
    }

    /// <summary>Stand the controls where <paramref name="place"/> puts them, once: an item's place is its kind's.</summary>
    private void Attach(ControlsPlace place)
    {
        var controls = _controls!;
        switch (place)
        {
            case ControlsPlace.Corner:
                if (Children.OfType<TilePanel>().FirstOrDefault() is { } panel)
                {
                    panel.Children.Add(controls);
                }

                return;

            default:
                // [S-18691] [S-18692] The slot and the thin row's inline controls: on the value's row after the value block, 12
                // from it, on the item's right inset (WR-64, WR-67); a bar under the row runs under them too (WR-65).
                ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                controls.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
                if (Children.Contains(_bar))
                {
                    SetColumnSpan(_bar, ColumnDefinitions.Count);
                }

                Place(controls, 0, ColumnDefinitions.Count - 1);

                // [S-18656] Where the name before them is gone, the 12 before them gives way.
                // After every layout pass (the item's parts change after its first one): set only when it changes, so it settles.
                LayoutUpdated += (_, _) =>
                {
                    if (_fit is { Across: false })
                    {
                        // [S-20604] Under the other parts: nothing stands before them.
                        return;
                    }

                    // The slot its card gives it: arranged narrower than it asks, its own width stays what it asked.
                    var width = Math.Min(ActualWidth, Microsoft.UI.Xaml.Controls.Primitives.LayoutInformation.GetLayoutSlot(this).Width - Margin.Left - Margin.Right);
                    var gap = BaseStyles.BeforeControls(NameRoom(width, controls));

                    // [S-22620] By a whole DIP: the columns are rounded to the screen's pixels, and a gap that followed the rounding never settled.
                    if (width > 0 && Math.Abs(gap - controls.Margin.Left) >= 1)
                    {
                        controls.Margin = new Thickness(gap, 0, 0, 0);
                    }
                };
                return;
        }
    }
}
