using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-25109] The cells of the icon grid that the icons held now land in: a quiet outline each, under the widgets, where a move elsewhere has the
/// local grid (<see cref="LocalGridOverlay"/>). The outlines are kept and moved, and fade as that one does.
/// </summary>
internal sealed partial class IconCellsOverlay : Canvas
{
    private readonly List<Rectangle> _outlines = [];
    private IReadOnlyList<FracRect> _shown = [];

    public IconCellsOverlay()
    {
        IsHitTestVisible = false;
        Opacity = 0;
    }

    /// <summary>Outline <paramref name="cells"/> on a screen of <paramref name="metrics"/> drawn at <paramref name="scale"/>; none: fade away.</summary>
    public void Show(IReadOnlyList<FracRect> cells, ScreenMetrics metrics, double scale)
    {
        if (cells.Count == 0 || !metrics.IsUsable)
        {
            Fade(LocalGrid.FadeOutMs, 0);
            return;
        }

        if (Opacity == 0 || !cells.SequenceEqual(_shown))
        {
            _shown = [.. cells];
            while (_outlines.Count < cells.Count)
            {
                var outline = new Rectangle { StrokeThickness = 1, RadiusX = FamilyShape.Radius, RadiusY = FamilyShape.Radius, IsHitTestVisible = false };
                _outlines.Add(outline);
                Children.Add(outline);
            }

            var (stroke, fill) = (Family.Brush(ColourRole.Accent), HexBrush.Wash(ColourRole.Accent));
            for (var i = 0; i < _outlines.Count; i++)
            {
                var outline = _outlines[i];
                outline.Visibility = i < cells.Count ? Visibility.Visible : Visibility.Collapsed;
                if (i < cells.Count)
                {
                    var at = LocalGrid.Lit(cells[i], metrics, scale);
                    (outline.Stroke, outline.Fill) = (stroke, fill);
                    (outline.Width, outline.Height) = (at.Width, at.Height);
                    SetLeft(outline, at.X);
                    SetTop(outline, at.Y);
                }
            }
        }

        Fade(LocalGrid.FadeInMs, 1);
    }

#if DEBUG
    /// <summary>Debug checks: the cells outlined now.</summary>
    internal IReadOnlyList<FracRect> ShownForCheck => Opacity > 0 ? _shown : [];
#endif

    private void Fade(double ms, double to)
    {
        if (Math.Abs(Opacity - to) < 1e-9)
        {
            return;
        }

        OpacityTransition = Motion.SystemMotion.AnimationsEnabled ? new ScalarTransition { Duration = TimeSpan.FromMilliseconds(ms) } : null;
        Opacity = to;
    }
}
