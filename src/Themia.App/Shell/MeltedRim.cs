using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.App.Shell;

/// <summary>
/// [S-24882] The edit bar's and add-view mode's ground on the screen's edge: the flyouts' (<see cref="EditBar.Frame"/>) with no line
/// on that edge, its corners there turned outward onto it. The box keeps the ground and the shadow; this layer over it draws
/// the corners past its ends and the accent's line round both.
/// </summary>
internal sealed partial class MeltedRim : Canvas
{
    private readonly EdgeMelt _melt;
    private readonly Path _flares = new() { Fill = ShellBrush.Of(ShellRole.CardBase) };
    private readonly Path _line = new() { Stroke = Family.Brush(ColourRole.Accent), StrokeThickness = FamilyShape.Stroke };

    public MeltedRim(Border frame, EdgeMelt melt)
    {
        ArgumentNullException.ThrowIfNull(frame);
        _melt = melt;
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Children.Add(_flares);
        Children.Add(_line);

        EditBar.Frame(frame);
        const double Round = ShellMetrics.OverlayRadius;
        frame.CornerRadius = new CornerRadius(
            melt.Top || melt.Left ? 0 : Round,
            melt.Top || melt.Right ? 0 : Round,
            melt.Bottom || melt.Right ? 0 : Round,
            melt.Bottom || melt.Left ? 0 : Round);
        frame.BorderThickness = new Thickness(0);
        Translation = frame.Translation;
        frame.SizeChanged += (_, e) => Draw(e.NewSize.Width, e.NewSize.Height);
    }

    private void Draw(double width, double height)
    {
        _flares.Data = OutlinePath.Of(_melt.Flares(width, height, ShellMetrics.OverlayRadius, FamilyShape.Stroke), filled: true);
        _line.Data = OutlinePath.Of(_melt.Stroke(width, height, ShellMetrics.OverlayRadius, FamilyShape.Stroke), filled: false);
    }
}
