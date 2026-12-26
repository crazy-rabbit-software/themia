using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.Kit;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;

namespace Themia.App.Shell;

/// <summary>
/// [S-24101] What stands where a lookup's answers will while it asks: a few rows with the circle and the words of a result as bare shapes, breathing one
/// after the other. They come in after a moment, so an answer that is there at once is not announced; with Windows' animation effects off they stand still.
/// Nothing to a reader: the status line says it. In the settings' lookups, and in a list of files that is searched for.
/// </summary>
public sealed partial class WaitingRows : StackPanel
{
    private const double Circle = 18;
    private const double Words = 10;
    private const double Ends = Words / 2;

    /// <summary>How strong the words' shapes are beside the circle.</summary>
    private const double Soft = 0.6;

    /// <summary>What a row fades to and from.</summary>
    private const double Faint = 0.35;

    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan Breath = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(140);

    /// <summary>The words' lengths, no two alike, as names are.</summary>
    private static readonly double[] Lengths = [190, 130, 160];

    private readonly Storyboard _moves = new();
    private readonly double _height;

#if DEBUG
    /// <summary>Debug renders: the rows as they stand after the moment, still.</summary>
    internal static bool Holds { get; set; }

    /// <summary>Debug checks: how strong the rows, and the first of them, are drawn now.</summary>
    internal (double Rows, double First) DebugSeen => (Opacity, Children[0].Opacity);
#endif

    /// <param name="margin">A row's own.</param>
    /// <param name="height">A row's height: an option's of a lookup, unless its list has another.</param>
    public WaitingRows(Thickness margin, double height = I.Option)
    {
        _height = height;
        Opacity = 0;
        IsHitTestVisible = false;
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);

        var moves = SystemMotion.AnimationsEnabled;
        Add(this, new DoubleAnimation { From = 0, To = 1, BeginTime = Moment, Duration = new Duration(moves ? Fade : TimeSpan.Zero) });
        for (var i = 0; i < Lengths.Length; i++)
        {
            var ink = ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray);
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Height = height,
                Margin = margin,
                Spacing = Fluent.Space2,
                Children =
                {
                    new Ellipse { Width = Circle, Height = Circle, Stroke = ink, StrokeThickness = FamilyShape.Hairline, VerticalAlignment = VerticalAlignment.Center },
                    new Rectangle { Width = Lengths[i], Height = Words, RadiusX = Ends, RadiusY = Ends, Fill = ink, Opacity = Soft, VerticalAlignment = VerticalAlignment.Center },
                },
            };
            Children.Add(row);
            if (moves)
            {
                Add(row, new DoubleAnimation
                {
                    From = 1,
                    To = Faint,
                    BeginTime = Moment + (i * Step),
                    Duration = new Duration(Breath),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                });
            }
        }

#if DEBUG
        if (Holds)
        {
            Opacity = 1;
            return;
        }
#endif

        // Only while they are seen: a page taken away leaves no animation running.
        Loaded += (_, _) => _moves.Begin();
        Unloaded += (_, _) => _moves.Stop();
    }

    /// <summary>Only the rows that stand whole in the room there is: one cut by the card's foot would read as a mark there.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Visibility = (i + 1) * _height <= availableSize.Height ? Visibility.Visible : Visibility.Collapsed;
        }

        return base.MeasureOverride(availableSize);
    }

    private void Add(UIElement of, DoubleAnimation move)
    {
        Storyboard.SetTarget(move, of);
        Storyboard.SetTargetProperty(move, "Opacity");
        _moves.Children.Add(move);
    }
}
