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
    /// <summary>
    /// [S-2703] [S-11547] A chip, one Caption line tall, 4 in from the day's edge at both ends. A span
    /// (all-day, several days, a birthday) is a bar: on the item layer's chip fill, the item's mark as a
    /// 2 px bar at its start (none where it continues from the week before), the one radius at the ends
    /// it has. A timed event is a line on no fill: its calendar's dot, its start where the column holds
    /// it, its title, as a month view lists a day's meetings.
    /// </summary>
    private Border MonthChip(LaneItem bar, bool showColors, bool times, TimeZoneInfo zone)
    {
        var item = bar.Item;
        var text = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        const ColourRole lead = ColourRole.TextSecondary;
        text.VerticalAlignment = VerticalAlignment.Center;

        if (MonthPlan.Look(bar, zone) == MonthChipLook.Timed)
        {
            var e = item.Event!;
            if (times)
            {
                text.Inlines.Add(Family.Run(FamilyType.Caption, lead, Clock(e.Start) + " "));
                text.Inlines.Add(new Run { Text = Title(e) });
            }
            else
            {
                text.Text = Title(e);
            }

            var dot = Dot(MarkOf(item, showColors));
            dot.VerticalAlignment = VerticalAlignment.Center;
            SetColumn(text, 1);
            var line = new Border
            {
                Child = new Grid
                {
                    ColumnSpacing = FamilySpace.S1,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    },
                    Children = { dot, text },
                },
                Height = FamilyType.Caption.LineHeight,
                VerticalAlignment = VerticalAlignment.Top,
                Padding = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0),
                Margin = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0),
                CornerRadius = Family.Radius,
                Background = Family.Brush(ColourRole.Clear),
            };
            MakeOpenable(line, e);
            return line;
        }

        var r = FamilyShape.Radius;
        var chip = new Border
        {
            Child = text,
            Height = FamilyType.Caption.LineHeight,
            VerticalAlignment = VerticalAlignment.Top,
            Padding = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0),
            Margin = new Thickness(bar.ContinuesBefore ? 0 : FamilySpace.S1, 0, bar.ContinuesAfter ? 0 : FamilySpace.S1, 0),
            CornerRadius = new CornerRadius(bar.ContinuesBefore ? 0 : r, bar.ContinuesAfter ? 0 : r, bar.ContinuesAfter ? 0 : r, bar.ContinuesBefore ? 0 : r),
            BorderThickness = new Thickness(bar.ContinuesBefore ? 0 : FamilyShape.Stroke, 0, 0, 0),
            BorderBrush = MarkOf(item, showColors),
        };
        ItemFill.Paint(chip, ItemRole.Chip);

        if (item.Birthday is { } b)
        {
            text.Text = BirthdayRules.FirstName(b.Name);
            LinkOther(chip);
            return chip;
        }

        // A timed span (an overnight train) leads with its start where it starts.
        var span = item.Event!;
        if (times && !span.AllDay && !bar.ContinuesBefore)
        {
            text.Inlines.Add(Family.Run(FamilyType.Caption, lead, Clock(span.Start) + " "));
            text.Inlines.Add(new Run { Text = Title(span) });
        }
        else
        {
            text.Text = Title(span);
        }

        MakeOpenable(chip, span);
        return chip;
    }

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
