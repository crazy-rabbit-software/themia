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
    /// <summary>Draw the cells: under the head or alone, after the count in a strip, under it in a column.</summary>
    private void DrawCells(IReadOnlyList<Habit> habits)
    {
        var (width, height) = (_area.Width, _area.Height + FamilySpace.ContentTop);
        var (left, top) = (_form == HabitForm.Strip ? HabitForms.CountWidth : 0, _form == HabitForm.Column ? HabitForms.CountHeight : 0);
        var cells = HabitForms.Cells(width - left, height - top, habits.Count, _form == HabitForm.Strip ? HabitForms.StripCell : HabitForms.CellWidth);
        var used = cells.Down * cells.Height;
        // The room left over, half of it over the cells.
        var spare = (height - top - used) / 2;

        // The count, where the card shows it: always in a strip and a column, in the head while habits are missing.
        var done = habits.Count - HabitSpec.Open(habits, _current);
        var count = $"{LocaleFormat.Integer(done)}/{LocaleFormat.Integer(habits.Count)}";
        _done.Text = count;
        _trail.Want(_doneCount, _form == HabitForm.Headed && cells.Shown < habits.Count);
        if (left > 0 || top > 0)
        {
            var text = Family.Text(FamilyType.Caption, ColourRole.TextPrimary, count);
            text.FontWeight = FontWeights.SemiBold;
            text.TextTrimming = TextTrimming.None;
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;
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

        // The cells from the head's foot; without a head in the card's middle.
        var y = top + (_form == HabitForm.Headed ? 0 : spare);
        var shown = HabitForms.Order(habits, _current, cells.Shown);
        for (var i = 0; i < cells.Shown; i++)
        {
            var cell = Cell(shown[i], cells);
            cell.Margin = new Thickness(left + (i / cells.Down * cells.Width), y + (i % cells.Down * cells.Height), 0, 0);
            _cells.Children.Add(cell);
        }
    }

    private Border Cell(Habit habit, HabitCells cells)
    {
        var log = HabitRules.Log(habit.Log);
        var done = HabitRules.IsDone(log, _current);
        var name = string.IsNullOrWhiteSpace(habit.Name) ? HabitTrackerStr.WidgetsB_Habits_Untitled.Text() : habit.Name;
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
        var check = new Border { Child = ring, Background = Family.Brush(ColourRole.Clear), Width = cells.Named ? side : cells.Width };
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
            var line = new Grid { ColumnSpacing = FamilySpace.S2 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            SetColumn(text, 1);
            line.Children.Add(check);
            line.Children.Add(text);
            var run = HabitRules.Streak(log, _current, _config.Cadence, TimeZoneInfo.Local);
            if (cells.Width >= HabitForms.StreakFrom && PartRules.Shows(_config, HabitTrackerPart.Streak) && run > 0)
            {
                var value = Family.Text(FamilyType.Body, ColourRole.TextSecondary, LocaleFormat.Integer(run));
                value.VerticalAlignment = VerticalAlignment.Center;
                SetColumn(value, 2);
                line.Children.Add(value);
            }

            body = line;
        }

        var pad = cells.Named ? cells.Width >= HabitForms.LeastWidth && _form != HabitForm.Strip ? FamilySpace.Inset : FamilySpace.S1 : 0;
        var cell = new Border
        {
            Child = body,
            Width = cells.Width,
            Height = cells.Height,
            Padding = new Thickness(pad, 0, pad, 0),
            Background = Family.Brush(ColourRole.Clear),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        ItemMark.Mark(cell);
        ToolTipService.SetToolTip(cell, state);
        return cell;
    }
}
