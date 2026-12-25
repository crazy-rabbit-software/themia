using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-23426]..[S-23428] A button says its command is done (owner, 2026-12-25: "when clicking copy / cut in the settings menu of
/// a widget there should be a little success animation that says copied or cut"): for a moment its picture is a check, the
/// word beside it (a button of words) or under it (an icon button). The button keeps its size, nothing round it moves, and a
/// screen reader is told the word.
/// </summary>
internal static class DoneMark
{
    /// <summary>How long it stands before the button is itself again.</summary>
    private static readonly TimeSpan Stands = TimeSpan.FromMilliseconds(1600);

    /// <summary>The check's and the word's way in, and out.</summary>
    private static readonly TimeSpan Way = TimeSpan.FromMilliseconds(200);

#if DEBUG
    /// <summary>Debug only: a render draws the mark: it stands until the render is over, with no move.</summary>
    public static bool Holds { get; set; }
#endif

    /// <summary>What the check grows from.</summary>
    private const double Small = 0.4;

    /// <summary>
    /// An icon button (<paramref name="button"/>) on <paramref name="layer"/>, a canvas over its strip that takes no room:
    /// the word is centred under the button there, one at a time for the strip.
    /// </summary>
    public static void Under(Button button, Canvas layer, string word)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(layer);

        // Another button of the strip still says its own: its word goes, its check ends by itself.
        layer.Children.Clear();
        var said = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
        said.Text = word;
        said.IsHitTestVisible = false;

        // Told by the button's own notification, never read a second time where it stands.
        AutomationProperties.SetAccessibilityView(said, AccessibilityView.Raw);
        said.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var at = button.TransformToVisual(layer).TransformPoint(new Point(button.ActualWidth / 2, button.ActualHeight));
        Canvas.SetLeft(said, Math.Round(at.X - (said.DesiredSize.Width / 2)));
        Canvas.SetTop(said, at.Y);
        layer.Children.Add(said);
        Show(button, Check(), word, said, () => layer.Children.Remove(said));
    }

    /// <summary>A button of words: the check and the word in place of its picture and its words, the button as wide as it was.</summary>
    public static void In(Button button, string word)
    {
        ArgumentNullException.ThrowIfNull(button);
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        var words = Fluent.Text(FamilyType.Body);
        words.Text = word;
        words.VerticalAlignment = VerticalAlignment.Center;
        content.Children.Add(Check());
        content.Children.Add(words);
        button.Width = button.ActualWidth;
        Show(button, content, word, null, () => button.ClearValue(FrameworkElement.WidthProperty));
    }

    private static FontIcon Check() => new() { Glyph = Glyphs.Done, FontSize = Fluent.IconSize, Foreground = Family.Brush(ColourRole.Gain) };

    /// <summary>What a button showing its mark holds until then: its own content, and the timer that gives it back.</summary>
    private sealed record Held(object Content, DispatcherQueueTimer Timer);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, Held> Marks = [];

    private static void Show(Button button, FrameworkElement mark, string word, UIElement? under, Action over)
    {
        // Pressed again while it still says so: said again, from the start; its own content stays what it held first.
        var own = button.Content;
        if (Marks.TryGetValue(button, out var held))
        {
            held.Timer.Stop();
            own = held.Content;
            _ = Marks.Remove(button);
        }

        button.Content = mark;
        var moves = Motion.SystemMotion.AnimationsEnabled;
#if DEBUG
        moves = moves && !Holds;
#endif
        if (moves)
        {
            Grow(mark);
            if (under is not null)
            {
                Fade(under, 0, 1);
            }
        }

        var timer = button.DispatcherQueue.CreateTimer();
        timer.Interval = Stands;
        timer.IsRepeating = false;
        timer.Tick += (_, _) =>
        {
            try
            {
                _ = Marks.Remove(button);
                button.Content = own;
                over();
                if (moves && own is UIElement back)
                {
                    Fade(back, 0, 1);
                }
            }
            catch (Exception ex)
            {
                Log.Error("pages", "a button could not be given back its own words", ex);
            }
        };
        Marks.Add(button, new Held(own, timer));
#if DEBUG
        if (Holds)
        {
            return;
        }
#endif
        timer.Start();
        Tell(button, word);
    }

    /// <summary>[S-23428] A screen reader says it: the button's notification, after what it was saying.</summary>
    private static void Tell(Button button, string word)
        => (FrameworkElementAutomationPeer.FromElement(button) ?? FrameworkElementAutomationPeer.CreatePeerForElement(button))
            ?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.ImportantMostRecent, word, "themia.done");

    private static void Grow(FrameworkElement mark)
    {
        var scale = new ScaleTransform();
        mark.RenderTransformOrigin = new Point(0.5, 0.5);
        mark.RenderTransform = scale;
        var board = new Storyboard();
        foreach (var axis in new[] { nameof(ScaleTransform.ScaleX), nameof(ScaleTransform.ScaleY) })
        {
            Add(board, scale, axis, Small, 1, new BackEase { EasingMode = EasingMode.EaseOut });
        }

        Add(board, mark, nameof(UIElement.Opacity), 0, 1, null);
        board.Begin();
    }

    private static void Fade(UIElement element, double from, double to)
    {
        var board = new Storyboard();
        Add(board, element, nameof(UIElement.Opacity), from, to, null);
        board.Begin();
    }

    private static void Add(Storyboard board, DependencyObject target, string property, double from, double to, EasingFunctionBase? easing)
    {
        var move = new DoubleAnimation { From = from, To = to, Duration = new Duration(Way), EasingFunction = easing };
        Storyboard.SetTarget(move, target);
        Storyboard.SetTargetProperty(move, property);
        board.Children.Add(move);
    }
}
