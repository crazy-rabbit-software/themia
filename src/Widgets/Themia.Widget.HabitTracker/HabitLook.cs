using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Widget.HabitTracker;

/// <summary>What the rows are drawn from, the same for all of them.</summary>
/// <param name="End">What stands at a row's end: the style's, or nothing in a card too narrow for it.</param>
internal sealed record HabitRows(HabitRecord Record, HabitCadence Cadence, HabitRowEnd End);

/// <summary>
/// [S-22681] A habit's row on the kit's check list ([S-7037]): its check, its name (secondary once done, never struck through), and at the row's
/// end, in the same place in every row, its last seven periods or its run.
/// </summary>
internal sealed class HabitLook : IKitLook
{
    public bool Checks => true;

    /// <summary>Set before the list draws.</summary>
    public HabitRows? Rows { get; set; }

    /// <summary>[S-24530] A square of the week was drawn: its place on the links, by its day.</summary>
    public Action<FrameworkElement, DateOnly>? Linked { get; set; }

    public RowBlock Draw(KitItem item, KitDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);
        var done = item.Lead.IsDone;
        var check = Check(done);
        draw.Check(check);

        var rows = Rows!;
        var index = Index(rows.Record, item.Id);
        var locale = Strings.Current;
        var block = new RowBlock(RowKind.List) { Lines = 1, Height = draw.Plan.RowHeight };
        block.Show(draw.Title(item), null, null);
        block.Lead(check);
        switch (rows.End)
        {
            case HabitRowEnd.Week:
                block.Meter(Week(rows, index), HabitWeek.Width);
                break;

            case HabitRowEnd.Run when rows.Record.Runs[index] is > 0 and var run:
                block.Meter(Run(rows, run, locale, out var width), width);
                break;
        }

        if (done)
        {
            block.NameText.Foreground = Family.Brush(ColourRole.TextSecondary);
        }

        return block;
    }

    public void Toggled(FrameworkElement check, KitItem item, bool done)
    {
        if (check is Border marker)
        {
            Paint(marker, done);
        }
    }

    /// <summary>[S-780] The check: a ring, or the accent's filled circle with the tick.</summary>
    public static Border Check(bool done, double side = FamilyShape.Icon)
    {
        var marker = new Border
        {
            Width = side,
            Height = side,
            CornerRadius = Family.Round(side, side),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Paint(marker, done);
        return marker;
    }

    /// <summary>The tick's part of a check larger than a row's.</summary>
    private const double BigTick = 0.55;

    private static void Paint(Border marker, bool done)
    {
        marker.BorderBrush = Family.Brush(ColourRole.TextSecondary);
        marker.BorderThickness = new Thickness(done ? 0 : FamilyShape.Stroke);
        marker.Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Clear);
        marker.Child = done ? Family.Glyph(Glyphs.Done, marker.Width > FamilyShape.Icon ? Math.Round(marker.Width * BigTick) : FamilyShape.Icon, ColourRole.TextOnAccent) : null;
    }

    private static int Index(HabitRecord record, string id)
    {
        for (var i = 0; i < record.Habits.Count; i++)
        {
            if (record.Habits[i].Id == id)
            {
                return i;
            }
        }

        throw new ArgumentException("the habit is not in the record its row is drawn from", nameof(id));
    }

    /// <summary>[S-22681] "7 days".</summary>
    private static TextBlock Run(HabitRows rows, int run, Locale locale, out double width)
    {
        var text = Family.Faced(Family.Text(FamilyType.Caption, ColourRole.TextSecondary, HabitPeriods.Units(locale, rows.Cadence.Period, run)));
        Family.Figures(text);
        text.VerticalAlignment = VerticalAlignment.Center;
        text.TextAlignment = TextAlignment.Right;
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        width = Math.Ceiling(text.DesiredSize.Width);
        return text;
    }

    /// <summary>[S-22681] The last seven periods as squares, the current one the last: done quiet, the current one in the whole accent, open the track.</summary>
    private Canvas Week(HabitRows rows, int index)
    {
        var week = new Canvas { Width = HabitWeek.Width, Height = HabitWeek.Side, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < HabitWeek.Days; i++)
        {
            var ago = HabitWeek.Days - 1 - i;
            var done = rows.Record.Done(index, ago);
            var square = new Border
            {
                Width = HabitWeek.Side,
                Height = HabitWeek.Side,
                CornerRadius = new CornerRadius(MeterMarkLayout.Radius),
                Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Track),
                Opacity = done && ago > 0 ? MeterMarkLayout.Quiet : 1,
            };
            Canvas.SetLeft(square, i * HabitWeek.Pitch);
            week.Children.Add(square);
            if (HabitPeriods.Day(rows.Record.Periods[ago], rows.Cadence.Period) is { } day)
            {
                Linked?.Invoke(square, day);
            }

            if (ago < Math.Max(1, rows.Record.Since))
            {
                // Before the first tick there is no data: nothing is said of such a day.
                var label = (done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", HabitPeriods.Describe(rows.Record.Periods[ago], rows.Cadence)));
                ToolTipService.SetToolTip(square, label);
                AutomationProperties.SetName(square, label);
            }
        }

        return week;
    }
}
