using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-24261] What a display says whose widgets are paused where the user sees its desktop (owner, 2026-12-26: "it should show something for
/// that on the screen, otherwise it looks to people as if themia crashed"): the pause mark and one line, a small pill at the top. Words
/// alone: nothing to press, nothing that moves.
/// </summary>
internal static class PausePill
{
    /// <summary>How far its shadow reaches round it.</summary>
    public const double Lift = ShellMetrics.Shadow.Elevation;

    public static Border Of(PauseSign sign)
    {
        var said = (sign == PauseSign.Presenting ? Str.Shell_Paused_Presenting : Str.Shell_Paused_FullScreen).Text();
        var mark = Family.Glyph(Glyphs.Pause, FamilyShape.Icon, ColourRole.TextSecondary);
        var words = Family.Text(FamilyType.Body, ColourRole.TextPrimary, said);
        words.VerticalAlignment = VerticalAlignment.Center;
        mark.VerticalAlignment = VerticalAlignment.Center;
        var pill = new Border
        {
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S2, Children = { mark, words } },
            Height = ShellMetrics.PauseSign.Height,
            Padding = new Thickness(FamilySpace.S4, 0, FamilySpace.S4, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
        };
        ChromeFrame.Apply(pill);
        pill.CornerRadius = new CornerRadius(ShellMetrics.PauseSign.Radius);
        AutomationProperties.SetName(pill, said);
        return pill;
    }
}
