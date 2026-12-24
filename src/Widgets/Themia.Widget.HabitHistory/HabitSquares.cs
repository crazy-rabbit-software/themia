using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.HabitHistory;

/// <summary>
/// [S-21941] A grid of weeks: a square for each period since the first tick, the newest week at the right. The list's square is one of the five
/// shades of the share done (<see cref="HabitShades"/>), a habit's own the whole accent in its running streak, a quieter one on any other day done.
/// The current period has a ring; on a habit's own grid that ring ticks the habit.
/// </summary>
internal sealed partial class HabitSquares : Canvas
{
    /// <summary>A square's corner, and its ring's.</summary>
    public const double Radius = 2, RingRadius = 4;

    /// <summary>How far the ring stands from its square.</summary>
    private const double Around = HabitHistoryLayout.RingPast;

    private readonly List<Border> _squares = [];
    private readonly Border _ring = new()
    {
        BorderBrush = Family.Brush(ColourRole.TextPrimary),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = new CornerRadius(RingRadius),
    };

    private HabitHistoryFacts? _facts;
    private string? _habit;

    public HabitSquares()
    {
        _ring.Tapped += OnTapped;
        ItemMark.Mark(_ring);
    }

    /// <summary>[S-21932] One square's colour: a hairline round nothing for none, told apart on any ground, else the accent at the shade's strength.</summary>
    public static double Shade(Border square, int shade) => Shade(square, shade > 0, shade > 0 ? HabitShades.Strengths[shade] : 1);

    /// <summary>[S-21943] A habit's own square: a day missed is the track its done days stand on, quieter than any of them.</summary>
    private static void Own(Border square, bool done, bool running)
    {
        Shade(square, done, done && !running ? HabitShades.Quiet : 1);
        if (!done)
        {
            square.Background = Family.Brush(ColourRole.Track);
            square.BorderThickness = default;
        }
    }

    private static double Shade(Border square, bool filled, double strength)
    {
        square.Background = Family.Brush(filled ? ColourRole.Accent : ColourRole.Clear);
        square.BorderBrush = Family.Brush(filled ? ColourRole.Clear : ColourRole.TextTertiary);
        square.BorderThickness = new Thickness(filled ? 0 : FamilyShape.Hairline);
        return square.Opacity = strength;
    }

    /// <summary>Show the weeks <paramref name="weeks"/>, the current period on <paramref name="row"/>; <paramref name="habit"/>: one habit's own, or the list's (-1).</summary>
    public void Show(HabitWeeks weeks, int row, HabitHistoryFacts facts, int habit)
    {
        _facts = facts;
        var record = facts.Record;
        var many = weeks.Weeks * HabitHistoryLayout.Days;
        while (_squares.Count < many)
        {
            var square = new Border { CornerRadius = new CornerRadius(Radius) };
            _squares.Add(square);
            Children.Insert(_squares.Count - 1, square);
        }

        for (var i = 0; i < _squares.Count; i++)
        {
            var square = _squares[i];
            var (week, line) = (i / HabitHistoryLayout.Days, i % HabitHistoryLayout.Days);
            var ago = i < many ? HabitHistoryLayout.Ago(week, weeks.Weeks, line, row) : -1;

            // A period still to come, or one before anything was logged: no square.
            if (ago < 0 || ago >= Math.Max(1, record.Since) || ago >= record.Periods.Count)
            {
                square.Visibility = Visibility.Collapsed;
                facts.Forget(square);
                continue;
            }

            square.Visibility = Visibility.Visible;
            square.Width = square.Height = weeks.Cell;
            SetLeft(square, week * weeks.Step);
            SetTop(square, line * weeks.Step);

            var period = record.Periods[ago];
            var when = HabitPeriods.Describe(period, facts.Cadence);
            string label;
            if (habit < 0)
            {
                var done = record.DoneAt(ago);
                var strength = Shade(square, HabitShades.Of(done, record.Habits.Count));
                facts.Mark(square, period, strength); // [S-11924]
                label = HabitHistoryStr.HabitHistory_Cell.Format(("period", when), ("done", done), ("count", record.Habits.Count));
            }
            else
            {
                var done = record.Done(habit, ago);
                // The run may end in the period before while the current one is still open.
                var run = record.Runs[habit] + (record.Done(habit, 0) ? 0 : 1);
                Own(square, done, running: ago < run);
                label = (done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", when));
            }

            ToolTipService.SetToolTip(square, label);
            AutomationProperties.SetName(square, label);
            if (ago == 0)
            {
                Ring(weeks, week, line, label, habit);
            }
        }
    }

    /// <summary>Let go of the squares: their days leave the view's links.</summary>
    public void Clear()
    {
        foreach (var square in _squares)
        {
            _facts?.Forget(square);
        }
    }

    private void Ring(HabitWeeks weeks, int week, int line, string label, int habit)
    {
        if (!Children.Contains(_ring))
        {
            Children.Add(_ring);
        }

        _ring.Width = _ring.Height = weeks.Cell + (2 * Around);
        SetLeft(_ring, (week * weeks.Step) - Around);
        SetTop(_ring, (line * weeks.Step) - Around);

        // Only a habit's own takes the pointer: the list's lets it through to the square, which says its day.
        _habit = habit >= 0 && _facts?.Toggle is not null ? _facts.Record.Habits[habit].Id : null;
        _ring.IsHitTestVisible = _habit is not null;
        _ring.Background = Family.Brush(ColourRole.Clear);
        ToolTipService.SetToolTip(_ring, _habit is null ? null : label);
        AutomationProperties.SetName(_ring, _habit is null ? string.Empty : label);
    }

    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        if (_habit is { } habit && _facts?.Toggle is { } toggle)
        {
            args.Handled = true;
            toggle(habit);
        }
    }
}

/// <summary>[S-21940] The last days as bars: the share of the habits done, from the foot of its track; the current one in the whole accent.</summary>
internal sealed partial class HabitBars : Canvas
{
    private readonly List<(Border Track, Border Level)> _bars = [];

    public void Show(HabitBarsFit fit, HabitHistoryFacts facts)
    {
        var record = facts.Record;
        while (_bars.Count < fit.Count)
        {
            var level = new Border { VerticalAlignment = VerticalAlignment.Bottom, Background = Family.Brush(ColourRole.Accent) };
            var track = new Border { Child = level, Background = Family.Brush(ColourRole.Track), CornerRadius = new CornerRadius(HabitSquares.Radius) };
            _bars.Add((track, level));
            Children.Add(track);
        }

        for (var i = 0; i < _bars.Count; i++)
        {
            var (track, level) = _bars[i];
            track.Visibility = i < fit.Count ? Visibility.Visible : Visibility.Collapsed;
            if (i >= fit.Count)
            {
                continue;
            }

            var ago = fit.Count - 1 - i;
            var (done, count) = (record.DoneAt(ago), record.Habits.Count);
            track.Width = fit.Step - 2;
            track.Height = fit.Box.Height;
            SetLeft(track, i * fit.Step);
            level.Height = Math.Round(fit.Box.Height * done / count);
            var round = Math.Min(HabitSquares.Radius, level.Height / 2);
            level.CornerRadius = new CornerRadius(round);
            level.Opacity = ago == 0 ? 1 : HabitShades.Quiet;
            var label = HabitHistoryStr.HabitHistory_Cell.Format(("period", HabitPeriods.Describe(record.Periods[ago], facts.Cadence)), ("done", done), ("count", count));
            ToolTipService.SetToolTip(track, label);
            AutomationProperties.SetName(track, label);
        }
    }
}
