using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitTracker;

namespace Themia.App.Widgets;

/// <summary>[S-20837] The habits as cells in a card too small for the list: a check that ticks the habit, and its name where about five letters of it stand.</summary>
internal sealed partial class HabitTrackerView
{
    /// <summary>The habits' cells on screen by habit, for the cursor's ring and the keys' menu.</summary>
    private readonly Dictionary<string, Border> _cellOf = new(StringComparer.Ordinal);

    /// <summary>What the cells' menus hold on to.</summary>
    private readonly List<IDisposable> _cellMenus = [];

    private void ClearCells()
    {
        foreach (var menu in _cellMenus)
        {
            menu.Dispose();
        }

        _cellMenus.Clear();
        _cellOf.Clear();
        _cells.Children.Clear();
    }

    /// <summary>Draw the cells: under the head or alone, after the count where not all of them stand, under it in a column.</summary>
    private void DrawCells(IReadOnlyList<Habit> habits)
    {
        var (width, height) = (_area.Width, _area.Height + FamilySpace.ContentTop);
        var top = _form == HabitForm.Column ? HabitForms.CountHeight : 0;
        var strip = _form == HabitForm.Strip;
        var cells = HabitForms.Cells(width, height - top, habits.Count, strip);
        var left = cells.Counted ? HabitForms.CountWidth : 0;

        // The room left over, half of it over the cells.
        var spare = (height - top - (cells.Down * cells.Height)) / 2;
        if (left > 0 || top > 0)
        {
            var done = habits.Count - HabitSpec.Open(habits, _current);
            var text = Family.Text(FamilyType.Caption, ColourRole.TextPrimary, $"{LocaleFormat.Integer(done)}/{LocaleFormat.Integer(habits.Count)}");
            text.FontWeight = FontWeights.SemiBold;
            text.TextTrimming = TextTrimming.None;
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;
            if (width < NarrowCount)
            {
                Family.Step(text, FamilyType.Caption with { FontSize = ScaleFloor.Text });
            }

            _cells.Children.Add(new Border
            {
                Child = text,
                Width = left > 0 ? left : width,
                Height = left > 0 ? height : top,
                Margin = new Thickness(0, left > 0 ? 0 : spare, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            });
        }

        // The cells from the head's foot; without a head in the card's middle. A strip's as wide as their names ask for.
        var y = top + (_form == HabitForm.Headed ? 0 : spare);
        var shown = HabitForms.Order(habits, _current, cells.Shown);
        var wants = strip ? shown.Select(h => FamilyShape.Icon + (3 * FamilySpace.S2) + 2 + Wide(NameOf(h))).ToList() : [];
        var tight = wants.Sum() > width - left;
        var widths = strip
            ? ColumnShares.Of(tight ? [.. wants.Select(w => w - (2 * FamilySpace.S1))] : wants, width - left)
            : [.. Enumerable.Repeat(cells.Width, cells.Across)];

        // [S-20937] Every habit on a line of its own has its last periods, as in the list.
        var dots = cells.Across == 1 && cells.Shown == habits.Count && cells.Named && !strip ? HabitSizing.HistoryFor(_config, cells.Width) : 0;
        for (var i = 0; i < shown.Count; i++)
        {
            var column = i / cells.Down;
            var cell = Cell(shown[i], cells with { Width = widths[column] }, dots, tight);
            cell.Margin = new Thickness(left + widths.Take(column).Sum(), y + (i % cells.Down * cells.Height), 0, 0);
            _cells.Children.Add(cell);
            _cellOf[shown[i].Id] = cell;
        }

        Ring(_focused);
    }

    /// <summary>The width under which a column's count is as small as text gets.</summary>
    private const double NarrowCount = 30;

    /// <summary>[S-20932] A name as wide as it is drawn.</summary>
    private static double Wide(string name)
    {
        var text = Family.Text(FamilyType.Body, ColourRole.TextPrimary, name);
        text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return text.DesiredSize.Width;
    }

    private static string NameOf(Habit habit) => string.IsNullOrWhiteSpace(habit.Name) ? HabitTrackerStr.WidgetsB_Habits_Untitled.Text() : habit.Name;

    // ---- the row's own actions ([S-20938]) ---------------------------------------------------------------

    /// <summary>The habit the keys are on: the list's cursor, which the cells share.</summary>
    private string? _focused;

    private void Ring(string? id)
    {
        foreach (var (habit, cell) in _cellOf)
        {
            cell.BorderBrush = Family.Brush(habit == id ? ColourRole.TextPrimary : ColourRole.Clear);
        }
    }

    /// <summary>
    /// [S-20938] The list's key map over the cells: its cursor steps past the habits that have no cell, the menu opens at the cell,
    /// Space and Enter tick.
    /// </summary>
    private bool CellKey(WidgetKey key)
    {
        if (key is WidgetKey.MoveUp or WidgetKey.MoveDown)
        {
            return false;
        }

        if (_focused is { } on && _cellOf.TryGetValue(on, out var cell))
        {
            if (KitKeys.Decide(key, 0, 1).Command == KitKeyCommand.Menu)
            {
                return _list.OpenMenu(on, cell);
            }

            if (key == WidgetKey.Enter)
            {
                key = WidgetKey.Space;
            }
        }

        var was = _focused;
        var used = _list.HandleKey(key);
        for (var i = 0; used && _focused is { } next && next != was && !_cellOf.ContainsKey(next) && i < _list.Items.Count; i++)
        {
            used = _list.HandleKey(key);
        }

        // The end of the list without a cell there: the cursor stays where it was.
        if (_focused is { } last && !_cellOf.ContainsKey(last) && was is not null)
        {
            Focus(was);
        }

        return used;
    }

    private void Focus(string id)
    {
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.Items[i].Id == id)
            {
                _list.Focus(i);
            }
        }
    }

    private Border Cell(Habit habit, HabitCells cells, int dots, bool tight)
    {
        var log = HabitRules.Log(habit.Log);
        var done = HabitRules.IsDone(log, _current);
        var name = NameOf(habit);
        var side = FamilyShape.Icon;
        var ring = new Border
        {
            Width = side,
            Height = side,
            CornerRadius = Family.Round(side, side),
            BorderBrush = Family.Brush(ColourRole.TextSecondary),
            BorderThickness = new Thickness(done ? 0 : FamilyShape.Stroke),
            Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Clear),
            Child = done ? Family.Glyph(Glyphs.Done, side, ColourRole.TextOnAccent) : null,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        // [S-1421] The check's box is the cell's height: the one part that ticks the habit.
        var check = new Border { Child = ring, Background = Family.Brush(ColourRole.Clear), Width = cells.Named ? side : cells.Width - (2 * FamilyShape.Hairline) };
        check.Tapped += (_, args) =>
        {
            args.Handled = true;
            Toggle(habit.Id);
        };
        WidgetItems.Mark(check);
        var state = (done ? HabitTrackerStr.WidgetsB_Habits_StateDone : HabitTrackerStr.WidgetsB_Habits_StateNotDone).Format(("name", name), ("when", HabitPeriods.CurrentNoun(_config.Cadence.Period)));
        AutomationProperties.SetName(check, state);

        FrameworkElement body = check;
        if (cells.Named)
        {
            var text = Family.Text(FamilyType.Body, done ? ColourRole.TextTertiary : ColourRole.TextPrimary, name);
            text.TextDecorations = done ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
            text.VerticalAlignment = VerticalAlignment.Center;
            var line = new Grid { ColumnSpacing = tight ? FamilySpace.S1 : FamilySpace.S2 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            SetColumn(text, 1);
            line.Children.Add(check);
            line.Children.Add(text);
            if (dots > 0 && Dots(habit, dots) is { } history)
            {
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                SetColumn(history.Part, 2);
                line.Children.Add(history.Part);
            }

            var run = HabitRules.Streak(log, _current, _config.Cadence, TimeZoneInfo.Local);
            if (_form != HabitForm.Strip && cells.Width >= HabitForms.StreakFrom && PartRules.Shows(_config, HabitTrackerPart.Streak) && run > 0)
            {
                var value = Family.Text(FamilyType.Body, ColourRole.TextSecondary, LocaleFormat.Integer(run));
                value.VerticalAlignment = VerticalAlignment.Center;
                value.TextAlignment = TextAlignment.Right;
                value.MinWidth = dots > 0 ? HabitLayout.StreakNumberWidth : 0;
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                SetColumn(value, line.ColumnDefinitions.Count - 1);
                line.Children.Add(value);
            }

            body = line;
        }

        var pad = cells.Named ? cells.Width >= HabitForms.LeastWidth && _form != HabitForm.Strip ? FamilySpace.Inset : FamilySpace.S1 : FamilyShape.Hairline;
        var cell = new Border
        {
            Child = body,
            Width = cells.Width,
            Height = cells.Height,
            Padding = new Thickness(pad - FamilyShape.Hairline, 0, pad - FamilyShape.Hairline, 0),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = Family.Radius,
            Background = Family.Brush(ColourRole.Clear),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        ItemMark.Mark(cell);
        ToolTipService.SetToolTip(cell, state);

        // [S-20938] A click takes the keys to the habit; a right click is its row's menu.
        cell.Tapped += (_, args) =>
        {
            args.Handled = true;
            Focus(habit.Id);
        };
        WidgetItems.Mark(cell);
        _cellMenus.Add(_list.Lend(cell, habit.Id));
        return cell;
    }
}
