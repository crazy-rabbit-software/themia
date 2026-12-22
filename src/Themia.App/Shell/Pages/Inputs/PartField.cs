using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>[S-3549] [S-3732] [S-20121] One part of a list the user keeps (a place, a counter): its tools, its dragging.</summary>
internal static class PartField
{
    /// <summary>
    /// [S-3549] [S-3732] One of the user's own things: its icon and name, its icon buttons at its end (their
    /// keys work while it has the keyboard: F2, Delete), dragged up or down, or Ctrl+Up / Down, to reorder.
    /// </summary>
    public static ContentControl Row(IInputPage page, PageRow row)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 };
        foreach (var tool in row.Tools ?? [])
        {
            tools.Children.Add(ToolButton(page, row, tool, inside: row.Level > 0));
        }

        var item = new ContentControl
        {
            Content = Lay(row, tools, row.Caption),
            IsTabStop = true,
            UseSystemFocusVisuals = true,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Tag = row.Key + "#head",
        };
        AutomationProperties.SetName(item, row.Text);
        item.KeyDown += (_, e) =>
        {
            var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            if (ctrl && row.Order is { } order && e.Key is VirtualKey.Up or VirtualKey.Down)
            {
                var to = order.Index + (e.Key == VirtualKey.Up ? -1 : 1);
                if (to >= 0 && to < order.Count)
                {
                    Do(() => order.Move(order.Index, to));
                    page.FocusHead(row.Key);
                }

                e.Handled = true;
                return;
            }

            if (row.Tools?.FirstOrDefault(t => t.Shortcut == e.Key && !t.Disabled) is { } keyed)
            {
                page.UseTool(row, keyed, inside: row.Level > 0);
                e.Handled = true;
            }
        };

        if (row.Order is { } list)
        {
            Draggable(page.Ground, item, item, list, 0);
        }

        return item;
    }

    /// <summary>
    /// [S-3732] [S-2310] One of a list's own dragged up or down among the list's: <paramref name="moved"/> (an item's row,
    /// a thing's whole card) follows the pointer pressed on <paramref name="handle"/> (the row itself, a card's grip);
    /// where it is let go, it is moved to, once, a step being its height and <paramref name="gap"/>.
    /// </summary>
    public static void Draggable(UIElement ground, FrameworkElement moved, UIElement handle, SettingsOrder order, double gap)
    {
        double? start = null;
        var moving = false;
        var shift = new TranslateTransform();
        moved.RenderTransform = shift;

        handle.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(moved, handle) && e.OriginalSource is DependencyObject source && IsIn<Button>(source, moved))
            {
                return;
            }

            start = e.GetCurrentPoint(ground).Position.Y;
            moving = false;
            handle.CapturePointer(e.Pointer);

            // A card's grip stands in its head's button: the press is the grip's, never the head's click.
            e.Handled = true;
        };
        handle.PointerMoved += (_, e) =>
        {
            if (start is not { } from)
            {
                return;
            }

            var dy = e.GetCurrentPoint(ground).Position.Y - from;
            moving |= Math.Abs(dy) > Fluent.Space1;
            if (moving)
            {
                shift.Y = dy;
                Canvas.SetZIndex(moved, 1);
            }
        };
        handle.PointerReleased += (_, e) =>
        {
            if (start is not { } from)
            {
                return;
            }

            start = null;
            handle.ReleasePointerCapture(e.Pointer);
            shift.Y = 0;
            e.Handled = true;
            if (!moving)
            {
                return;
            }

            var height = Math.Max(1, moved.ActualHeight + gap);
            var steps = (int)Math.Round((e.GetCurrentPoint(ground).Position.Y - from) / height);
            var to = Math.Clamp(order.Index + steps, 0, order.Count - 1);
            if (to != order.Index)
            {
                Do(() => order.Move(order.Index, to));
            }
        };
        handle.PointerCaptureLost += (_, _) =>
        {
            start = null;
            shift.Y = 0;
        };
    }

    /// <summary>Whether <paramref name="source"/> is inside a <typeparamref name="T"/> within <paramref name="root"/>.</summary>
    public static bool IsIn<T>(DependencyObject source, DependencyObject root)
        where T : DependencyObject
    {
        for (var node = source; node is not null && !ReferenceEquals(node, root); node = VisualTreeHelper.GetParent(node))
        {
            if (node is T)
            {
                return true;
            }
        }

        return false;
    }
}
