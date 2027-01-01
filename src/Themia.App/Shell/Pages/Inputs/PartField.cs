using System.Runtime.CompilerServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using P = Themia.Sdk.Kit.ShellMetrics.Page;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>[S-3549] [S-3732] [S-20121] One part of a list the user keeps (a place, a counter): its tools, its dragging.</summary>
internal static class PartField
{
    /// <summary>
    /// [S-3549] [S-3732] One of the user's own things: its icon and name, what it holds ([S-24433]), its icon buttons at its end (their
    /// keys work while it has the keyboard: F2, Delete). [S-24900] One of a list with an order has a grip before its name and is dragged by any of it
    /// (<see cref="Draggable"/>, by who stands it in the list), or moved with Ctrl+Up / Down.
    /// </summary>
    public static ContentControl Row(IInputPage page, PageRow row)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 };
        if (row.Shows?.Invoke() is FrameworkElement shows)
        {
            shows.VerticalAlignment = VerticalAlignment.Center;
            shows.Margin = new Thickness(0, 0, Fluent.Space1, 0);
            tools.Children.Add(shows);
        }

        if (row.Value is { Length: > 0 } value)
        {
            var said = Said(value, FamilyType.Body, row.Disabled);
            said.Margin = new Thickness(0, 0, P.Label - Fluent.Space1, 0);
            said.MaxWidth = P.SlideWordsMost;
            said.TextTrimming = TextTrimming.CharacterEllipsis;
            tools.Children.Add(said);
        }

        foreach (var tool in row.Tools ?? [])
        {
            tools.Children.Add(ToolButton(page, row, tool, inside: row.Inside));
        }

        var item = new ContentControl
        {
            Content = Lay(row, tools, row.Caption, lead: row.Order is null ? null : Grip(row.Key)),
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
                page.UseTool(keyed);
                e.Handled = true;
            }
        };

        return item;
    }

    /// <summary>
    /// [S-2310] [S-2317] [S-24900] The grip one of an ordered list is dragged by (Windows' gripper, in the secondary text colour), at its start, 16 × 32
    /// (Karpo's §551 handle).
    /// </summary>
    public static Border Grip(string key)
    {
        var grip = new Border
        {
            Width = P.Handle,
            Height = P.Control,
            Background = new SolidColorBrush(), // hit-testable, clear
            Child = new FontIcon
            {
                Glyph = Glyphs.GripperVertical,
                FontSize = Fluent.IconSize,
                Foreground = Family.Brush(ColourRole.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
            Tag = key + "#grip",
        };
        ToolTipService.SetToolTip(grip, Str.Menu_ReorderHint.Text());
        return grip;
    }

    /// <summary>[S-22970] The list each dragged part stands in, by the part: those of one list give way to one another.</summary>
    private static readonly ConditionalWeakTable<UIElement, SettingsOrder> Ordered = [];

    /// <summary>
    /// [S-3732] [S-2310] [S-22970] One of a list's own dragged up or down among the list's: <paramref name="moved"/> (an item's row,
    /// a thing's whole card) follows the pointer pressed on <paramref name="handle"/> (the row itself, a card's grip) on a
    /// ground of its own, nothing seen through it, and the others give way as it passes them (<see cref="ReorderDrag"/>);
    /// where it is let go, it is moved to, once. <paramref name="gap"/> is the room between two of the list.
    /// </summary>
    public static void Draggable(UIElement ground, FrameworkElement moved, UIElement handle, SettingsOrder order, double gap)
    {
        Ordered.AddOrUpdate(moved, order);
        double? start = null;
        Held? held = null;

        handle.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(moved, handle) && e.OriginalSource is DependencyObject source && IsIn<Button>(source, moved))
            {
                return;
            }

            start = e.GetCurrentPoint(ground).Position.Y;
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
            if (held is null && Math.Abs(dy) > Fluent.Space1)
            {
                held = Held.Take(moved, order, gap);
            }

            held?.To(dy);
        };
        handle.PointerReleased += (_, e) =>
        {
            if (start is null)
            {
                return;
            }

            e.Handled = true;
            start = null;
            var let = held;
            held = null;
            handle.ReleasePointerCapture(e.Pointer);
            if (let is null)
            {
                return;
            }

            if (let.Place == order.Index)
            {
                let.PutBack();
                return;
            }

            // The move asks for the page in the new order (a posted drawing, [S-2346]): until it stands, the list stays as it was let
            // go, so nothing jumps back in between.
            let.Settle();
            Do(() => order.Move(order.Index, let.Place));
            if (!moved.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, let.PutBack))
            {
                let.PutBack();
            }
        };
        handle.PointerCaptureLost += (_, _) =>
        {
            // Taken away mid-drag: nothing moves. (Let go, it was over before the capture was.)
            start = null;
            held?.PutBack();
            held = null;
        };
    }

    /// <summary>[S-22970] One part held: the list's parts as they stood when it was taken.</summary>
    private sealed class Held
    {
        private readonly FrameworkElement[] _parts;
        private readonly int _from;
        private readonly ReorderDrag _drag;
        private readonly Action _ground;

        private Held(FrameworkElement[] parts, int from, double gap)
        {
            _parts = parts;
            _from = from;
            _drag = new ReorderDrag([.. parts.Select(p => ((double)p.ActualOffset.Y, p.ActualHeight))], from, gap);
            _ground = Solid(parts[from]);
            Place = from;
            foreach (var part in parts)
            {
                part.RenderTransform = new TranslateTransform();
            }

            Canvas.SetZIndex(parts[from], 1);
        }

        /// <summary>The place it takes where it is held now.</summary>
        public int Place { get; private set; }

        /// <summary>The list's parts beside <paramref name="moved"/>, in their order; null where they are not all drawn (nothing to drag among).</summary>
        public static Held? Take(FrameworkElement moved, SettingsOrder order, double gap)
        {
            if (VisualTreeHelper.GetParent(moved) is not Panel list)
            {
                return null;
            }

            // Outwards from the held one: before it the places down to the first, after it the ones up to the last. A row between them with no order of
            // its own (a column's detail, [S-20115]) has its place counted and gives way as they do.
            var drawn = list.Children.OfType<FrameworkElement>().ToList();
            var first = drawn.IndexOf(moved) - order.Index;
            if (first < 0 || first + order.Count > drawn.Count)
            {
                return null;
            }

            var parts = drawn.GetRange(first, order.Count);
            return parts.Select((part, place) => !Ordered.TryGetValue(part, out var own) || (own.Index == place && own.Count == order.Count)).All(stands => stands)
                ? new Held([.. parts], order.Index, gap)
                : null;
        }

        /// <summary>Held <paramref name="dy"/> from where it was taken: it follows the pointer, those it passed stand aside.</summary>
        public void To(double dy)
        {
            Place = _drag.Target(dy);
            for (var i = 0; i < _parts.Length; i++)
            {
                ((TranslateTransform)_parts[i].RenderTransform).Y = i == _from ? dy : _drag.Aside(i, Place);
            }
        }

        /// <summary>Let go: the held part in the place it takes.</summary>
        public void Settle() => ((TranslateTransform)_parts[_from].RenderTransform).Y = _drag.Settled(Place);

        /// <summary>Everything where the page drew it.</summary>
        public void PutBack()
        {
            foreach (var part in _parts)
            {
                part.RenderTransform = null;
            }

            Canvas.SetZIndex(_parts[_from], 0);
            _ground();
        }

        /// <summary>
        /// The held part's fill laid over the flyout's own sheet, so nothing under it shows through (a card's fill alone lets the
        /// page through); returns what puts its own back.
        /// </summary>
        private static Action Solid(FrameworkElement part)
        {
            switch (part)
            {
                case Border card:
                    var fill = card.Background;
                    card.Background = Over(fill);
                    return () => card.Background = fill;
                default:
                    return () => { };
            }
        }

        private static Brush Over(Brush? fill)
        {
            var sheet = ShellBrush.Of(ShellRole.Flyout);
            if (sheet is not SolidColorBrush { Color: var below } || fill is not SolidColorBrush { Color: var above })
            {
                return sheet;
            }

            var shown = below;
            (shown.R, shown.G, shown.B) = EditMarkers.Over((above.A, above.R, above.G, above.B), (below.R, below.G, below.B));
            return new SolidColorBrush(shown);
        }
    }

#if DEBUG
    /// <summary>[S-24900] For the sweep of every page: whether <paramref name="part"/>, one of an ordered list as it is drawn, can be taken and put a place on; null where it is none.</summary>
    internal static bool? DebugDrags(FrameworkElement part)
    {
        if (!Ordered.TryGetValue(part, out var order))
        {
            return null;
        }

        if (Held.Take(part, order, 0) is not { } held)
        {
            return false;
        }

        var on = order.Index + 1 < order.Count ? 1 : -1;
        held.To(on * (part.ActualHeight + 1) * (order.Count > 1 ? 1 : 0));
        var moved = held.Place == order.Index + (order.Count > 1 ? on : 0);
        held.PutBack();
        return moved;
    }
#endif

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
