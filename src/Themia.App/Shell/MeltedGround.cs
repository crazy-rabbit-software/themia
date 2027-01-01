using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.App.Shell;

/// <summary>
/// [S-24882] The edit bar's and add-view mode's ground on the screen's edge, under what stands on it: the flyouts' ground and
/// [S-24940] shadow, its corners on that edge turned outward onto it. As large as the bar; the corners reach past its ends.
/// </summary>
internal sealed partial class MeltedGround : Grid
{
    private readonly EdgeMelt _melt;
    private readonly Path _ground = new() { Fill = ShellBrush.Of(ShellRole.CardBase) };
    private readonly Path _line = PanelLift.ContrastLine();

    public MeltedGround(EdgeMelt melt)
    {
        _melt = melt;
        FlowDirection = FlowDirection.LeftToRight;
        Children.Add(new PanelLift(melt: melt));
        Children.Add(new Canvas { Children = { _ground, _line } });
        SizeChanged += (_, e) => Draw(e.NewSize.Width, e.NewSize.Height);

        // A press on the bar is the bar's: it must not reach the surface, whose press on empty space
        // starts a rubber band and clears the selection.
        PointerPressed += (_, e) => e.Handled = true;
    }

    private void Draw(double width, double height)
    {
        _ground.Data = OutlinePath.Of([_melt.Fill(width, height, ShellMetrics.OverlayRadius)], filled: true);
        _line.Data = OutlinePath.Of(_melt.Stroke(width, height, ShellMetrics.OverlayRadius, FamilyShape.Stroke), filled: false);
    }
}
