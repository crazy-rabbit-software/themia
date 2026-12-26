using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Readings;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-24200] [S-24202] The one drawing of a bar and of columns: the stretches a pure rule lays (<see cref="BarPiece"/>), each an outline on the whole pixels of the
/// display it is on. They are kept, and only what changed is written again: a tick moves one. A display of another scale draws them anew.
/// </summary>
public partial class BarView : Canvas
{
    private readonly List<(DrawnPath Path, BarPiece Shown)> _pieces = [];
    private double _scale;
    private bool _stale;

    public BarView() => IsHitTestVisible = false;

    /// <summary>Draw <paramref name="pieces"/>, each in the view's own box, the later over the earlier.</summary>
    public void Show(params IReadOnlyList<BarPiece> pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        for (var i = 0; i < pieces.Count; i++)
        {
            var fresh = i == _pieces.Count;
            if (fresh)
            {
                var made = new DrawnPath();
                _pieces.Add((made, default));
                Children.Add(made.Shape);
            }

            var ((path, shown), piece) = (_pieces[i], pieces[i]);
            if (!fresh && shown == piece)
            {
                continue;
            }

            if (fresh || shown.Role != piece.Role)
            {
                path.Shape.Fill = Family.Brush(piece.Role);
            }

            path.Shape.Opacity = piece.Strength;
            _pieces[i] = (path, piece);
            _stale = true;
        }

        while (_pieces.Count > pieces.Count)
        {
            Children.RemoveAt(_pieces.Count - 1);
            _pieces.RemoveAt(_pieces.Count - 1);
        }

        if (_stale)
        {
            InvalidateArrange();
        }
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // Here the display is known: a view that is not in a tree yet has none.
        var scale = XamlRoot?.RasterizationScale ?? 1;
        if (_stale || scale != _scale)
        {
            (_stale, _scale) = (false, scale);
            foreach (var (path, piece) in _pieces)
            {
                path.Show(piece.Outline(scale));
            }
        }

        return base.ArrangeOverride(finalSize);
    }
}
