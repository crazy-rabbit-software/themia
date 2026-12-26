using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Themia.App.Shell;

/// <summary>
/// [S-23952] What goes round in a layout Windows gave up on. The exception that reaches the app says nothing of it, so the surface is laid
/// once more with every part of it listened to: a part given another size again and again in one layout is what goes round, or stands in what does.
/// One that goes round before any size is told is found by leaving parts out: the deepest one without which the layout ends.
/// Said by their types and a widget's kind, never by a name or a word they show.
/// </summary>
internal static class RestlessParts
{
    /// <summary>A layout without end where the UI framework's frame lays, and where <see cref="UIElement.UpdateLayout"/> does.</summary>
    private const int InFrame = unchecked((int)0x802B0014);
    private const int InUpdate = unchecked((int)0x88000FA8);

    private const int Named = 4;
    private const int Deep = 7;

    /// <summary>How long the parts are left out one after the other at the most: nothing is drawn meanwhile.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(2);

    public static bool IsCycle(Exception? error) => error?.HResult is InFrame or InUpdate;

    /// <summary>The parts under <paramref name="root"/> that change their size most while it is laid now, the busiest first; and whether that layout ends.</summary>
    public static string Of(UIElement root)
    {
        List<(FrameworkElement Part, SizeChangedEventHandler Heard)> watched = [];
        Dictionary<FrameworkElement, int> times = [];
        foreach (var part in Under(root))
        {
            SizeChangedEventHandler heard = (_, _) => times[part] = times.GetValueOrDefault(part) + 1;
            part.SizeChanged += heard;
            watched.Add((part, heard));
        }

        var error = LayoutRescue.Lay(root);
        foreach (var (part, heard) in watched)
        {
            part.SizeChanged -= heard;
        }

        var ended = error is null ? "laid once more it ends" : $"laid once more it throws 0x{error.HResult:X8}";
        var most = times.Where(t => t.Value > 1).OrderByDescending(t => t.Value).Take(Named).Select(t => $"{t.Value} times {Path(t.Key)}").ToList();
        return most.Count > 0 ? $"{ended}; changing their size: {string.Join("; ", most)}"
            : error is not null && Culprit(root) is { } without ? $"{ended}; it ends without {Path(without)}"
            : $"{ended}; none of its {watched.Count} parts changes its size over and over";
    }

    /// <summary>The deepest part without which the layout of <paramref name="root"/> ends, as far as the time goes; null: there is none. Every part stands as it did after it.</summary>
    private static UIElement? Culprit(UIElement root)
    {
        var clock = Stopwatch.StartNew();
        UIElement? found = null;
        for (var at = root; ;)
        {
            var next = Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(at)).Select(i => VisualTreeHelper.GetChild(at, i)).OfType<UIElement>()
                .FirstOrDefault(child => child.Visibility == Visibility.Visible && clock.Elapsed < Longest && EndsWithout(root, child));
            if (next is null)
            {
                return found;
            }

            found = at = next;
        }
    }

    private static bool EndsWithout(UIElement root, UIElement part)
    {
        var was = part.ReadLocalValue(UIElement.VisibilityProperty);
        part.Visibility = Visibility.Collapsed;
        var ends = LayoutRescue.Lay(root) is null;
        if (was == DependencyProperty.UnsetValue)
        {
            part.ClearValue(UIElement.VisibilityProperty);
        }
        else
        {
            part.Visibility = Visibility.Visible;
        }

        return ends;
    }

    private static string Path(DependencyObject part)
    {
        List<string> names = [];
        for (DependencyObject? at = part; at is not null; at = VisualTreeHelper.GetParent(at))
        {
            if (at is WidgetCard card)
            {
                names.Add($"WidgetCard({card.Model.Kind})");
                break;
            }

            if (names.Count < Deep)
            {
                names.Add(at.GetType().Name);
            }
        }

        names.Reverse();
        return string.Join('>', names);
    }

    private static IEnumerable<FrameworkElement> Under(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element)
            {
                yield return element;
            }

            foreach (var deeper in Under(child))
            {
                yield return deeper;
            }
        }
    }
}
