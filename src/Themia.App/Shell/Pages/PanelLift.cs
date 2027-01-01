using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using S = Themia.Sdk.Kit.ShellMetrics.Shadow;

namespace Themia.App.Shell;

/// <summary>
/// [S-24901] The faint shadow all round a panel hung from the edit bar (owner, 2027-01-01: "the settings should get a faint shadow around it so that they are
/// more visible / different from the background"): the glass cards' rings (<see cref="LiquidGlass.LiftRings(double, double)"/>) at a flyout's
/// measures. WinUI's own shadow fell under the panel's foot alone. First in the panel's grid, under its ground.
/// </summary>
internal sealed partial class PanelLift : Grid
{
    /// <param name="top">Where the panel's own top lies in the grid: under its beak.</param>
    public PanelLift(double top)
    {
        IsHitTestVisible = false;
        Margin = new Thickness(0, top, 0, 0);
        ActualThemeChanged += (_, _) => Draw();
        Loaded += (_, _) => Draw();
        Draw();
    }

    private void Draw()
    {
        Children.Clear();
        foreach (var (spread, alpha) in LiquidGlass.LiftRings(ActualTheme == ElementTheme.Dark ? S.OpacityDark : S.OpacityLight, S.Blur))
        {
            Children.Add(new Border
            {
                Margin = new Thickness(-spread, S.OffsetY - spread, -spread, -(spread + S.OffsetY)),
                CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius + spread),
                Background = new SolidColorBrush(HexBrush.Colour(LiquidGlass.Shade, alpha)),
            });
        }
    }
}
