using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.HabitTracker;

/// <summary>
/// [S-22682] One large round check a habit, side by side (<see cref="HabitCheckPlan"/>), the name under it, or its first word, where there is room. A click ticks it, its menu
/// is the list's own.
/// </summary>
internal sealed partial class HabitChecks : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<Cell> _cells = [];

    private HabitRecord? _record;
    private HabitCadence _cadence;
    private string? _focused;

    /// <summary>Ticks a habit.</summary>
    public required Action<string> Toggle { get; init; }

    /// <summary>Takes the keys to a habit.</summary>
    public required Action<string> Pick { get; init; }

    /// <summary>Lends a check the menu of the list's own row for a habit.</summary>
    public required Func<FrameworkElement, string, IDisposable> Lend { get; init; }

    /// <summary>The habit's place here, if it has one.</summary>
    public FrameworkElement? CellOf(string id) => _cells.FirstOrDefault(cell => cell.Habit == id && Shows(cell.Box))?.Box;

    /// <summary>The habit the keys are on.</summary>
    public string? Focused
    {
        set
        {
            _focused = value;
            Ring();
        }
    }

    /// <summary>Draw <paramref name="record"/>; null draws nothing and lets the menus go.</summary>
    public void Show(HabitRecord? record, HabitCadence cadence)
    {
        (_record, _cadence) = (record, cadence);
        if (record is null)
        {
            Release();
        }

        Again();
    }

    /// <summary>Let the checks' menus go.</summary>
    public void Release()
    {
        foreach (var cell in _cells)
        {
            cell.Release();
        }
    }

    protected override void Lay(double width, double height)
    {
        if (_record is not { Habits.Count: > 0 } record)
        {
            return;
        }

        var plan = HabitCheckPlan.Of(width, height, record.Habits.Count);

        // In the list's own order while all of them stand: a tick moves none of them.
        var order = HabitOrder.Of(record.Habits, record.Periods[0], openFirst: plan.Cells.Count < record.Habits.Count);
        for (var i = 0; i < plan.Cells.Count; i++)
        {
            if (_cells.Count <= i)
            {
                _cells.Add(new Cell(this));
            }

            _cells[i].Show(order[i], record, plan, plan.Cells[i]);
            Put(_cells[i].Box, plan.Cells[i]);
        }

        // One the card has no room for now stands for no habit.
        foreach (var cell in _cells.Skip(plan.Cells.Count))
        {
            cell.Release();
        }

        Ring();
    }

    private void Ring()
    {
        foreach (var cell in _cells)
        {
            cell.Box.BorderBrush = Family.Brush(cell.Habit is not null && cell.Habit == _focused ? ColourRole.Accent : ColourRole.Clear);
        }
    }

    /// <summary>A habit's check, and its name under it.</summary>
    private sealed class Cell
    {
        private readonly HabitChecks _checks;
        // Not what a press lands on: a check drawn anew under a held press would take the click with it ([S-23842]).
        private readonly Grid _part = new() { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        private readonly TextBlock _name = Family.Text(FamilyType.Caption);
        private IDisposable? _menu;

        public Cell(HabitChecks checks)
        {
            _checks = checks;
            _part.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _part.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _name.TextAlignment = TextAlignment.Center;
            _name.HorizontalAlignment = HorizontalAlignment.Stretch;
            _name.Margin = new Thickness(0, FamilySpace.S1, 0, 0);
            Grid.SetRow(_name, 1);

            // The ring's line stands outside the content, so it takes no room from it.
            _part.Margin = new Thickness(-FamilyShape.Stroke);
            Box = new Border
            {
                Child = _part,
                BorderThickness = new Thickness(FamilyShape.Stroke),
                CornerRadius = Family.Radius,
                Background = Family.Brush(ColourRole.Clear),
            };
            WidgetItems.Mark(Box);
            Taps.Each(Box, () =>
            {
                if (Habit is { } id)
                {
                    _checks.Pick(id);
                    _checks.Toggle(id);
                }

                return true;
            });
        }

        public Border Box { get; }

        public string? Habit { get; private set; }

        /// <summary>Stand for no habit, its menu let go.</summary>
        public void Release()
        {
            _menu?.Dispose();
            (_menu, Habit) = (null, null);
        }

        public void Show(Habit habit, HabitRecord record, HabitCheckPlan plan, GraphBox at)
        {
            var locale = Strings.Current;
            var done = HabitRules.IsDone(HabitRules.Log(habit.Log), record.Periods[0]);
            var name = HabitSpec.Name(habit, locale);
            var check = HabitLook.Check(done, plan.Side);
            check.HorizontalAlignment = HorizontalAlignment.Center;
            _part.Children.Clear();
            _part.Children.Add(check);
            if (plan.Named)
            {
                _name.Text = HabitCheckPlan.Short(name, at.Width - FamilySpace.S1, text => _checks._ruler.Wide(text, FamilyType.Caption));
                _name.Foreground = Family.Brush(done ? ColourRole.TextSecondary : ColourRole.TextPrimary);
                _part.Children.Add(_name);
            }

            var state = (done ? HabitTrackerStr.WidgetsB_Habits_StateDone : HabitTrackerStr.WidgetsB_Habits_StateNotDone).Format(("name", name), ("when", HabitPeriods.CurrentNoun(_checks._cadence.Period)));
            ToolTipService.SetToolTip(Box, state);
            AutomationProperties.SetName(Box, state);
            if (Habit != habit.Id)
            {
                Release();
                Habit = habit.Id;
                _menu = _checks.Lend(Box, habit.Id);
            }
        }
    }
}
