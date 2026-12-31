using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Themia.App.Shell;

/// <summary>
/// [S-23820] A card changed round the box being typed in: every row of it takes its new drawing's place but the row the box
/// stands in, which stays as it is, with its keyboard, its caret, its selection and what an input method composes in it.
/// </summary>
internal static class CardSplice
{
    /// <summary>
    /// <paramref name="card"/>'s rows made <paramref name="fresh"/>'s, round the row holding <paramref name="box"/>; false (nothing
    /// changed) where the two do not hold that row in the same place, which draws the card anew.
    /// </summary>
    public static bool Round(FrameworkElement card, FrameworkElement fresh, FrameworkElement box)
    {
        ArgumentNullException.ThrowIfNull(box);
        if (box.Tag is not string tag || !tag.EndsWith("#box", StringComparison.Ordinal))
        {
            return false;
        }

        return Round(card, fresh, box, tag[..^"#box".Length] + "#row");
    }

    /// <summary>[S-24847] The same round the part tagged <paramref name="tag"/>, which holds (or is) <paramref name="stays"/>.</summary>
    public static bool Round(FrameworkElement card, FrameworkElement fresh, FrameworkElement stays, string tag)
    {
        var steps = new List<(StackPanel Old, int At, StackPanel New, int To)>();
        if (!Follow(card, fresh, stays, tag, steps))
        {
            return false;
        }

        foreach (var (old, at, renewed, to) in steps)
        {
            var parts = renewed.Children.ToList();
            renewed.Children.Clear();
            for (var i = old.Children.Count - 1; i >= 0; i--)
            {
                if (i != at)
                {
                    old.Children.RemoveAt(i);
                }
            }

            for (var i = 0; i < parts.Count; i++)
            {
                if (i != to)
                {
                    old.Children.Insert(i, parts[i]);
                }
            }
        }

        return true;
    }

    /// <summary>The panels from the card down to the row, in both drawings, with the child each goes on through.</summary>
    private static bool Follow(UIElement? old, UIElement? renewed, FrameworkElement box, string row, List<(StackPanel, int, StackPanel, int)> steps)
    {
        while (true)
        {
            if (old is FrameworkElement { Tag: string at } && at == row)
            {
                return renewed is FrameworkElement { Tag: string to } && to == row;
            }

            switch (old, renewed)
            {
                case (Border was, Border now):
                    (old, renewed) = (was.Child, now.Child);
                    continue;
                case (StackPanel was, StackPanel now):
                    var i = IndexOf(was, child => Holds(child, box));
                    if (i < 0)
                    {
                        return false;
                    }

                    // A row by its key, any other part by its place.
                    var key = (was.Children[i] as FrameworkElement)?.Tag as string;
                    var j = key is not null ? IndexOf(now, child => (child as FrameworkElement)?.Tag as string == key) : was.Children.Count == now.Children.Count ? i : -1;
                    if (j < 0)
                    {
                        return false;
                    }

                    steps.Add((was, i, now, j));
                    (old, renewed) = (was.Children[i], now.Children[j]);
                    continue;
                default:
                    return false;
            }
        }
    }

    private static int IndexOf(StackPanel panel, Func<UIElement, bool> matches)
    {
        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (matches(panel.Children[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool Holds(UIElement part, DependencyObject box)
    {
        for (var node = box; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, part))
            {
                return true;
            }
        }

        return false;
    }
}
