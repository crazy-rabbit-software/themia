using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>[S-13701] A count beside the words it counts: Windows' InfoBadge look, the accent pill.</summary>
internal sealed partial class CountPill : UserControl
{
    private readonly TextBlock _count = Fluent.Text(FamilyType.Caption);

    public CountPill()
    {
        _count.Foreground = ThemeBrush.Of("TextOnAccentFillColorPrimaryBrush", Colors.White);
        _count.HorizontalAlignment = HorizontalAlignment.Center;
        _count.VerticalAlignment = VerticalAlignment.Center;
        _count.TextLineBounds = TextLineBounds.TrimToCapHeight;
        _count.ClearValue(TextBlock.LineHeightProperty);
        IsHitTestVisible = false;
        IsTabStop = false;
        Content = new Border
        {
            MinWidth = ShellMetrics.Bar.Badge,
            Height = ShellMetrics.Bar.Badge,
            Padding = new Thickness(ShellMetrics.Bar.BadgePad, 0, ShellMetrics.Bar.BadgePad, 0),
            CornerRadius = new CornerRadius(ShellMetrics.Bar.BadgeRadius),
            Background = Family.Brush(ColourRole.Accent),
            Child = _count,
        };
    }

    /// <summary>What it says.</summary>
    public string? Text
    {
        get => _count.Text;
        set => _count.Text = value ?? string.Empty;
    }
}
