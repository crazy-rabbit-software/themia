using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-3500] The look the placement line and a widget's toolbar in full screen ([S-23710]) share: a flyout's sheet, its stroke,
/// the overlay radius and its shadow, so each reads as one piece of Windows chrome. The solid sheet, not the acrylic: that brush is
/// Windows' theme's, so in Themia's other theme the bar was dark under dark glyphs.
/// </summary>
public static class ChromeFrame
{
    /// <summary>The frame's lift: the depth Windows gives a flyout, which casts its shadow.</summary>
    private const float Elevation = ShellMetrics.Shadow.Elevation;

    public static void Apply(Border border)
    {
        ArgumentNullException.ThrowIfNull(border);

        border.CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius);
        border.Background = ShellBrush.Of(ShellRole.Flyout);
        border.BorderBrush = ShellBrush.Of(ShellRole.FlyoutStroke);
        border.BorderThickness = new Thickness(FamilyShape.Hairline);
        border.Shadow = new ThemeShadow();
        border.Translation = new Vector3(0, 0, Elevation);
    }
}
