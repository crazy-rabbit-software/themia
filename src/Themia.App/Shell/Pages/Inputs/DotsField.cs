using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-24351] A colour's row with the colours most people want as dots at its end, the one that holds ringed, and a plus for every other.</summary>
internal static class DotsField
{
    /// <summary>The dots of <paramref name="row"/> and the plus after them (the row's own click opens the picker).</summary>
    public static StackPanel Of(PageRow row, IReadOnlyList<ColorPreset> dots, MenuColour colour)
    {
        ArgumentNullException.ThrowIfNull(dots);
        ArgumentNullException.ThrowIfNull(colour);
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var dot in dots)
        {
            var holds = !colour.Mixed && (dot.Hex.Length == 0 ? colour.DefaultHolds : string.Equals(colour.Chosen, dot.Hex, StringComparison.OrdinalIgnoreCase));
            var fill = new Border { Width = P.Dot, Height = P.Dot };
            ColorChoice.PaintSwatch(fill, dot.Hex, colour.Options);
            fill.CornerRadius = new CornerRadius(P.DotRound);
            fill.HorizontalAlignment = HorizontalAlignment.Center;
            fill.VerticalAlignment = VerticalAlignment.Center;
            var ring = new Ellipse
            {
                Stroke = holds ? Family.Brush(ColourRole.TextPrimary) : null,
                StrokeThickness = FamilyShape.Stroke,
            };
            var button = RowFrame.Plain(new Button
            {
                Content = new Grid { Children = { fill, ring } },
                Width = P.DotRing,
                Height = P.DotRing,
                IsEnabled = !row.Disabled,
                Tag = row.Key + "#dot" + dot.Hex,
            });
            button.HorizontalAlignment = HorizontalAlignment.Center;
            button.CornerRadius = new CornerRadius(P.DotRingRound);
            ToolTipService.SetToolTip(button, dot.Name);
            AutomationProperties.SetName(button, row.Text + ", " + dot.Name);
            AutomationProperties.SetItemStatus(button, holds ? "selected" : string.Empty);
            button.Click += (_, _) => RowFrame.Do(dot.Hex.Length == 0 ? colour.ChooseDefault : () => colour.Choose(dot.Hex));
            line.Children.Add(button);
        }

        line.Children.Add(new Border
        {
            Width = P.Dot,
            Height = P.Dot,
            Margin = new Thickness(P.DotRingInset, 0, 0, 0),
            CornerRadius = new CornerRadius(P.DotRound),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            BorderBrush = Family.Brush(ColourRole.TextTertiary),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new FontIcon { Glyph = Glyphs.Add, FontSize = ShellMetrics.Chevron },
        });
        return line;
    }
}
