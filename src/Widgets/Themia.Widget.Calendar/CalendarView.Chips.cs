using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>[S-2703] The parts the week's faces draw their days with: today's pill, an event's chip, a dot.</summary>
internal sealed partial class CalendarView
{
    /// <summary>[S-16449] A day's items as dots, <paramref name="limit"/> of them at most.</summary>
    private StackPanel Dots(IReadOnlyList<DayItem> items, bool showColors, int limit)
    {
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, HorizontalAlignment = HorizontalAlignment.Center };

        // [S-16449] Every item where they all stand in the slots; else one slot short, the "more" dot in the last.
        var take = items.Count <= limit ? limit : Math.Max(1, limit - 1);
        foreach (var item in items.Take(take))
        {
            // [S-15791] A dot is its event's mark: the event pointed at elsewhere keeps it whole, every other dot dims.
            var dot = Dot(MarkOf(item, showColors));
            if (item.Event is { } ev)
            {
                LinkEvent(dot, ev);
            }
            else
            {
                LinkOther(dot);
            }

            dots.Children.Add(dot);
        }

        if (items.Count > take && take < limit)
        {
            dots.Children.Add(Dot(Family.Brush(ColourRole.TextTertiary)));
        }

        return dots;
    }

    /// <summary>[S-572] A day's dot: the track's 4, round.</summary>
    private static Ellipse Dot(Brush fill) => new() { Width = CalendarFit.Dot, Height = CalendarFit.Dot, Fill = fill };
}
