using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-20794] A list's row in a narrow list: the parts <see cref="RowNarrow"/> keeps, inside the family's inset for that width.
/// Its list (<see cref="ItemList"/>, the kit's) says which, the same for all its rows, after every draw.
/// </summary>
public sealed partial class ItemView
{
    private (RowKeep Keep, double Width)? _kept;
    private Thickness? _built;

    /// <summary>It was drawn since its list last narrowed it: every part of it stands.</summary>
    internal bool Whole => _kept is null;

    /// <summary>What its row has across it, as last drawn; read before <see cref="Narrow"/> takes any of it.</summary>
    internal RowWidths Widths()
    {
        var lead = _drawnLead ? _lead.Width : 0;
        var controls = _controls is { Shown.Count: > 0 } shown ? Wide(shown) + FamilySpace.S3 : 0;
        var end = _drawnBlock ? EndWidth() : 0;
        return new RowWidths(
            lead,
            end,
            _drawnBar && _atValue ? Math.Min(end, _line.DesiredSize.Width + FamilySpace.S3) : end,
            controls,
            _drawnSlider && _style == ItemStyle.ColumnList ? RowNarrow.NameLeast + ItemSliders.Gap + ItemSliders.Least : _drawnSlider ? ItemSliders.Least : 0);

        static double Wide(FrameworkElement part)
        {
            part.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            return part.DesiredSize.Width;
        }
    }

    /// <summary>Keep <paramref name="keep"/> of its parts in a list <paramref name="width"/> wide; whether that is anything new.</summary>
    internal bool Narrow(RowKeep keep, double width)
    {
        if (_fit is not null || _kept == (keep, width))
        {
            return false;
        }

        var fresh = _kept is null || _kept.Value.Keep != keep;
        _kept = (keep, width);
        var mark = keep == RowKeep.Mark;
        var side = mark ? RowNarrow.LeadSide(width, _lead.Width) : _lead.Width;
        _built ??= _padding ?? Padding;
        var inset = mark ? Math.Max(0, (width - side) / 2) : Math.Min(_built.Value.Left, FamilySpace.InsetAt(width));
        _padding = _built.Value with { Left = inset, Right = mark ? 0 : inset };
        Pad();
        if (fresh || mark)
        {
            // A mark smaller than its slot: drawn at its scale, its column as wide as it is drawn.
            var grown = side / Math.Max(1, _lead.Width);
            _lead.RenderTransformOrigin = new Windows.Foundation.Point(0, 0.5);
            _lead.RenderTransform = grown < 1 ? new ScaleTransform { ScaleX = grown, ScaleY = grown } : null;
            _lead.Margin = _lead.Margin with { Right = mark ? side - _lead.Width : FamilySpace.GlyphGap };
        }

        if (!fresh)
        {
            return true;
        }

        Keeps(_drawnBlock && keep is not (RowKeep.Name or RowKeep.Mark), _block);
        if (_drawnBar && _atValue)
        {
            Keeps(keep == RowKeep.All, _bar);
        }

        Keeps(keep != RowKeep.Mark, Texts);
        if (_slider is not null)
        {
            Keeps(_drawnSlider && keep == RowKeep.All, _slider);
        }

        if (_controls is { } controls)
        {
            Keeps(controls.Shown.Count > 0 && keep <= RowKeep.Slim, controls);
        }

        _endLeft = keep != RowKeep.All;
        ApplyHeld();
        Rule();
        return true;
    }

    /// <summary>Its end left with the room, or its bar did: the column held for the widest goes too.</summary>
    private bool _endLeft;

    private static void Keeps(bool kept, FrameworkElement? part)
    {
        if (part is null)
        {
            return;
        }

        var stands = kept ? Visibility.Visible : Visibility.Collapsed;
        if (part.Visibility != stands)
        {
            part.Visibility = stands;
        }
    }

    /// <summary>A table's row inside the family's inset for its width.</summary>
    internal void Inset(double inset)
    {
        if (Padding.Left != inset)
        {
            _padding = (_padding ?? Padding) with { Left = inset, Right = inset };
            Pad();
        }
    }
}
