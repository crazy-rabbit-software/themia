using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Shell;

/// <summary>
/// [S-3571] What is used of the free allowance, a gauge each side by side: the system widgets' gauge (<see cref="MeterLayout.Band"/>), its name
/// and its figures over it, in the page's own colours; one that is full is in the caution colour.
/// </summary>
internal sealed partial class UsageGauges : Grid
{
    /// <summary>How high a gauge's band is.</summary>
    private const double Tall = 64;

    public UsageGauges(IReadOnlyList<SettingsGauge> gauges)
    {
        ColumnSpacing = Fluent.Space6;
        foreach (var gauge in gauges)
        {
            var one = One(gauge);
            SetColumn(one, ColumnDefinitions.Count);
            ColumnDefinitions.Add(new ColumnDefinition());
            Children.Add(one);
        }
    }

    private static StackPanel One(SettingsGauge gauge)
    {
        var name = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        name.Text = gauge.Text;
        var value = Fluent.Text(FamilyType.Body, "TextFillColorSecondaryBrush");
        value.Text = gauge.Value;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var one = new StackPanel { Spacing = Fluent.Space2, Children = { new Grid { Children = { name, value } }, new Band(gauge.Share) } };
        AutomationProperties.SetName(one, $"{gauge.Text}, {gauge.Value}");
        return one;
    }

    /// <summary>The band, drawn for the width it is given.</summary>
    private sealed partial class Band : Canvas
    {
        private readonly DrawnPath _track = Line(ShellBrush.Of(ShellRole.ControlStrokeHover));
        private readonly DrawnPath _filled;
        private readonly double _share;

        public Band(double share)
        {
            _share = Math.Clamp(share, 0, 1);
            _filled = Line(ThemeBrush.Of(share >= 1 ? "SystemFillColorCautionBrush" : "AccentFillColorDefaultBrush", Colors.Gray));
            (Height, FlowDirection, IsHitTestVisible) = (Tall, FlowDirection.LeftToRight, false);
            Children.Add(_track.Shape);
            Children.Add(_filled.Shape);
            SizeChanged += (_, e) => Draw(Math.Floor(e.NewSize.Width));
        }

        private static DrawnPath Line(Brush brush)
        {
            var line = new DrawnPath();
            line.Shape.Stroke = brush;
            line.Shape.StrokeLineJoin = PenLineJoin.Round;
            line.Shape.StrokeStartLineCap = line.Shape.StrokeEndLineCap = PenLineCap.Round;
            return line;
        }

        private void Draw(double width)
        {
            if (width < 1)
            {
                return;
            }

            var band = MeterLayout.Band(new GraphBox(0, 0, width, Tall));
            _track.Shape.StrokeThickness = _filled.Shape.StrokeThickness = band.Stroke;
            _track.Show(DrawnPath.Line(MeterArches.Line(band, 0, 1)));
            _filled.Show(_share > 0 ? DrawnPath.Line(MeterArches.Line(band, 0, _share)) : string.Empty);
        }
    }
}
