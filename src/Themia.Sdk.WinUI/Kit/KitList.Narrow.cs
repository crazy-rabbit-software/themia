using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-20791] [S-20794] The kit's list in a small card: the room its first row needs, and its rows down to what a narrow list keeps.</summary>
public sealed partial class KitList
{
    private RowWidths _widths;
    private HeadItem? _needed;

    internal IWidgetHost Host => _host;

    /// <summary>[S-20791] The room one row needs; a row of a density goes down to its lead, any other, and a check, which is the same on every row, to the start of its words.</summary>
    internal HeadItem Need
    {
        get
        {
            var density = _plan.Density ?? ItemDensity.Dense;
            var height = _plan.RowHeight > 0 ? _plan.RowHeight : ItemGrid.Default().Whole(ItemLayout.RowNatural(density));
            return HeadItem.Row(RowNarrow.Named(ItemLayout.LeadSide(density)), height, _plan.Density is not null && _plan.Lead && !Checked && (_items.Count < 2 || _items.Any(i => i.Lead.Value != _items[0].Lead.Value)));
        }
    }

    /// <summary>[S-20791] <see cref="Need"/> is another: the rows have another height or lost their lead.</summary>
    internal event Action? NeedChanged;

    private void TellNeed()
    {
        var need = Need;
        if (_needed != need)
        {
            _needed = need;
            NeedChanged?.Invoke();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsFinite(availableSize.Width))
        {
            Narrow(availableSize.Width / Math.Max(1, _plan.Columns));
        }

        if (!Checked && !Paged && double.IsFinite(availableSize.Height) && _plan.RowHeight > 0)
        {
            // [S-20795] A sliver of a row at the foot is not drawn; the check look caps its own viewport.
            var whole = Math.Floor((availableSize.Height + LayoutMath.Tolerance) / _plan.RowHeight);
            var end = whole * _plan.RowHeight;
            var left = availableSize.Height - end;
            var most = whole >= 1 && whole * Math.Max(1, _plan.Columns) < _items.Count && ItemSize.IsSliver(left, _plan.RowHeight) ? end : double.PositiveInfinity;
            if (_scroll.MaxHeight != most)
            {
                _scroll.MaxHeight = most;
            }
        }

        return base.MeasureOverride(availableSize);
    }

    private void Narrow(double width)
    {
        var faces = _rowElements.Select(r => r.Child is RowBlock block ? KitItemFace.FaceOf(block) : null).OfType<ItemView>().ToList();
        foreach (var face in faces.Where(f => f.Whole))
        {
            _widths = _widths.With(face.Widths());
        }

        var keep = RowNarrow.Fit(width, _widths);
        foreach (var face in faces)
        {
            face.Narrow(keep, width);
        }

        // [S-20794] A group's heading over a column of marks is only its room: no word of it would be whole.
        if (_checks is { } panel)
        {
            foreach (var heading in panel.Children.OfType<Grid>())
            {
                heading.Opacity = keep == RowKeep.Mark ? 0 : 1;
            }
        }
    }
}
