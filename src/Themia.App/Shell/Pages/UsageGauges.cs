using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-3571] What is used of the free allowance, a gauge each side by side: the system widgets' gauge (<see cref="MeterLayout.Band"/>), its name
/// and its figures over it, in the page's own colours; one that is full is in the caution colour. [S-23621] One of no limit is full of a
/// rainbow that moves slowly along it while it stands on an open page (still where the page stands still).
/// </summary>
internal sealed partial class UsageGauges : Grid
{
    /// <summary>How high a gauge's band is.</summary>
    private const double Tall = 64;

    /// <summary>[S-23621] How long the rainbow takes to pass once: slow enough to be seen moving only when looked at.</summary>
    private static readonly TimeSpan Pass = TimeSpan.FromSeconds(14);

    /// <summary>[S-23621] The rainbow passing along every gauge of no limit; it runs only while they are on a page.</summary>
    private readonly Storyboard _passing = new();

    public UsageGauges(IReadOnlyList<SettingsGauge> gauges)
    {
        Loaded += (_, _) =>
        {
            if (_passing.Children.Count > 0 && Moves())
            {
                _passing.Begin();
            }
        };
        Unloaded += (_, _) => _passing.Stop();
        ColumnSpacing = Fluent.Space6;
        foreach (var gauge in gauges)
        {
            var one = One(gauge);
            SetColumn(one, ColumnDefinitions.Count);
            ColumnDefinitions.Add(new ColumnDefinition());
            Children.Add(one);
        }
    }

    /// <summary>[S-23621] Whether the page they stand on moves (Windows' animation effects; never a render's).</summary>
    private bool Moves()
    {
        for (DependencyObject? node = this; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is PageFlyout page)
            {
                return page.Glides;
            }
        }

        return false;
    }

    /// <summary>[S-23621] How far the rainbow has passed since it was let go; null while it stands still.</summary>
    internal TimeSpan? Passed => _passing.Children.Count > 0 && _passing.GetCurrentState() == ClockState.Active ? _passing.GetCurrentTime() : null;

    /// <summary>
    /// [S-23621] The rainbow twice, one of them left of the gauge, passing from left to right until the first stands where the second
    /// did: no seam. Never by <c>GradientSpreadMethod.Repeat</c>: XAML drew every solid colour of the flyout at half its strength beside one.
    /// </summary>
    private LinearGradientBrush Rainbow()
    {
        var at = new TranslateTransform();
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(-1, 0),
            EndPoint = new Point(1, 0),
            RelativeTransform = at,
        };
        var colours = ShellColours.Rainbow;
        for (var i = 0; i <= 2 * colours.Count; i++)
        {
            brush.GradientStops.Add(new GradientStop { Color = colours[i % colours.Count], Offset = i / (2.0 * colours.Count) });
        }

        // A brush is not the compositor's to move: the storyboard is let draw it.
        var pass = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(Pass), RepeatBehavior = RepeatBehavior.Forever, EnableDependentAnimation = true };
        Storyboard.SetTarget(pass, at);
        Storyboard.SetTargetProperty(pass, "X");
        _passing.Children.Add(pass);
        return brush;
    }

    private StackPanel One(SettingsGauge gauge)
    {
        var name = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        name.Text = gauge.Text;
        var value = Fluent.Text(FamilyType.Body, "TextFillColorSecondaryBrush");
        value.Text = gauge.Value;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var one = new StackPanel { Spacing = Fluent.Space2, Children = { new Grid { Children = { name, value } }, new Band(gauge.Share, Fill(gauge)) } };
        AutomationProperties.SetName(one, $"{gauge.Text}, {gauge.Value}");
        return one;
    }

    private Brush Fill(SettingsGauge gauge) => gauge switch
    {
        { Unlimited: true } => Rainbow(),
        { Share: >= 1 } => ThemeBrush.Of("SystemFillColorCautionBrush", Colors.Gray),
        _ => ThemeBrush.Of("AccentFillColorDefaultBrush", Colors.Gray),
    };

    /// <summary>The band, drawn for the width it is given.</summary>
    private sealed partial class Band : Canvas
    {
        private readonly DrawnPath _track = Line(ShellBrush.Of(ShellRole.ControlStrokeHover));
        private readonly DrawnPath _filled;
        private readonly double _share;
        private double _scale;

        public Band(double share, Brush fill)
        {
            _share = Math.Clamp(share, 0, 1);
            _filled = Line(fill);
            (Height, FlowDirection, IsHitTestVisible) = (Tall, FlowDirection.LeftToRight, false);
            Children.Add(_track.Shape);
            Children.Add(_filled.Shape);
            SizeChanged += (_, e) => Draw(e.NewSize.Width);
        }

        private static DrawnPath Line(Brush brush)
        {
            var line = new DrawnPath();
            line.Shape.Fill = brush;
            return line;
        }

        /// <summary>A display of another scale: the band stands on its pixels.</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_scale != (XamlRoot?.RasterizationScale ?? 1))
            {
                Draw(finalSize.Width);
            }

            return base.ArrangeOverride(finalSize);
        }

        private void Draw(double width)
        {
            if (width < 1)
            {
                return;
            }

            _scale = XamlRoot?.RasterizationScale ?? 1;
            var band = MeterArches.OnPixels(MeterLayout.Band(new GraphBox(0, 0, width, Tall)), _scale);
            _track.Show(MeterArches.Outline(band, new(0, 1, null, true, true), _scale));
            _filled.Show(_share > 0 ? MeterArches.Outline(band, new(0, Math.Max(_share, BarPiece.Least / MeterArches.Length(band)), null, true, true), _scale) : string.Empty);
        }
    }
}
