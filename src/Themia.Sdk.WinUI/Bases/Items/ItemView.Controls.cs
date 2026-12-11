using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18690]..[S-18693] The item's controls part, where its base puts it (<see cref="ItemControls.Place"/>, from the most its kind
/// states, <see cref="ItemShape.Controls"/>, so the place never changes with a state), at the item's right edge wherever it stands
/// (WR-64, owner 2026-12-11: "the buttons generally should be all the way on the right side"): the row item's slot after the value
/// block, 12 from it, ending on the item's right inset; its line under the face, ending on that inset; inline in the thin row the
/// same way as the slot; the tile's band over its bar, ending on the tile's right inset (<see cref="TilePanel"/>'s sixth part).
/// </summary>
public sealed partial class ItemView
{
    private ItemControlsPanel? _controls;

    /// <summary>The controls it draws (the item's, as many as its place holds), or null where its item has none.</summary>
    public ItemControlsPanel? ControlsPart => _controls;

    private void ShowControls(Item item, ItemDraw draw)
    {
        var stated = draw.Shape.Controls > 0 ? draw.Shape.Controls : item.Controls.Count;
        var place = _vertical || _style is ItemStyle.Table or ItemStyle.DenseList ? ControlsPlace.None
            : ItemBases.Of(_style) is { } itemBase ? ItemControls.Place(itemBase, stated) : ControlsPlace.None;
        if (place == ControlsPlace.None)
        {
            _controls?.Show([], ControlsPlace.None);
            return;
        }

        if (_controls is null)
        {
            _controls = new ItemControlsPanel();
            Attach(place, draw.Shape);
        }

        _controls.Show(ItemControls.Shown(item.Controls, place), place);
    }

    /// <summary>Stand the controls where <paramref name="place"/> puts them, once: an item's place is its kind's.</summary>
    private void Attach(ControlsPlace place, ItemShape shape)
    {
        var controls = _controls!;
        switch (place)
        {
            case ControlsPlace.Band:
                if (Children.OfType<TilePanel>().FirstOrDefault() is { } panel)
                {
                    panel.Children.Add(controls);
                }

                return;

            case ControlsPlace.Line:
                // [S-18691] The face keeps its 60; the line stands 8 under its texts and ends on the item's right inset (WR-64).
                controls.VerticalAlignment = VerticalAlignment.Top;
                controls.HorizontalAlignment = HorizontalAlignment.Right;
                if (_atValue)
                {
                    var face = ItemLayout.ListNatural(shape with { Controls = 0 });
                    RowDefinitions[0].Height = new GridLength(face);
                    RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    controls.Margin = new Thickness(0, FamilySpace.S2 - FamilySpace.Inset, 0, 0);
                    Place(controls, 1, 0, 3);
                }
                else
                {
                    // [S-18695] A bar under the row lies under the controls line, the item's last part (WR-65): the face, the
                    // line, the bar.
                    RowDefinitions[^1].Height = GridLength.Auto;
                    RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    SetRow(_bar, 2);
                    controls.Margin = new Thickness(0, FamilySpace.S2, 0, 0);
                    Place(controls, 1, 0, 3);
                }

                return;

            default:
                // [S-18691] [S-18692] The slot and the thin row's inline controls: after the value block, 12 from it, on the
                // item's right inset (WR-64); a bar under the row runs under them too.
                ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                controls.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
                if (Children.Contains(_bar))
                {
                    SetColumnSpan(_bar, ColumnDefinitions.Count);
                }

                Place(controls, 0, ColumnDefinitions.Count - 1);
                return;
        }
    }
}
