using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using S = Themia.Sdk.Kit.ShellMetrics.Shadow;

namespace Themia.App.Shell;

/// <summary>
/// [S-24940] What sets the edit bar and the panels hung from it apart from the desktop, in place of an outline (owner, 2027-01-01: "just add the shadow around
/// the topbar and the setting pages"): a shadow all round (<see cref="PanelShadow"/>) at a flyout's measures.
/// WinUI's own shadow fell under the panel's foot alone. First in the panel's grid, under its ground. [S-24941] In high contrast
/// nothing is drawn here; <see cref="ContrastLine"/> is.
/// </summary>
internal sealed partial class PanelLift : Grid
{
    private readonly EdgeMelt _melt;

    /// <param name="top">Where the panel's own top lies in the grid: under its beak.</param>
    /// <param name="melt">The sides on the screen's edge: the shadow ends there as the panel does.</param>
    public PanelLift(double top = 0, EdgeMelt melt = default)
    {
        _melt = melt;
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Margin = new Thickness(0, top, 0, 0);
        ActualThemeChanged += (_, _) => Draw();
        Loaded += (_, _) => Draw();
        Draw();
    }

    /// <summary>[S-24941] The line round a panel in high contrast, in its own text's colour; not there otherwise. Its owner gives it the outline.</summary>
    public static Path ContrastLine()
    {
        var line = new Path { Stroke = Family.Brush(ColourRole.TextPrimary), StrokeThickness = FamilyShape.Stroke, IsHitTestVisible = false };
        void Show() => line.Visibility = SystemContrast.On ? Visibility.Visible : Visibility.Collapsed;
        line.Loaded += (_, _) => Show();
        Show();
        return line;
    }

    private void Draw()
    {
        Children.Clear();
        if (SystemContrast.On)
        {
            return;
        }

        foreach (var (spread, alpha) in PanelShadow.Rings(ActualTheme == ElementTheme.Dark ? S.OpacityDark : S.OpacityLight, S.Blur, S.OffsetY))
        {
            var round = Math.Max(0, ShellMetrics.OverlayRadius + spread);
            Children.Add(new Border
            {
                Margin = new Thickness(
                    _melt.Left ? 0 : -spread,
                    _melt.Top ? 0 : S.OffsetY - spread,
                    _melt.Right ? 0 : -spread,
                    _melt.Bottom ? 0 : -(spread + S.OffsetY)),
                CornerRadius = new CornerRadius(
                    _melt.Top || _melt.Left ? 0 : round,
                    _melt.Top || _melt.Right ? 0 : round,
                    _melt.Bottom || _melt.Right ? 0 : round,
                    _melt.Bottom || _melt.Left ? 0 : round),
                Background = new SolidColorBrush(HexBrush.Colour(LiquidGlass.Shade, alpha / 255.0)),
            });
        }
    }
}
