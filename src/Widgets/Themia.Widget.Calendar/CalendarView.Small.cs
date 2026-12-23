using System.Globalization;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>[S-20820] What a calendar draws in a card too small for its face: the week as a row or a column, one day, the next events.</summary>
internal sealed partial class CalendarView
{
    /// <summary>[S-20827] Whether a failed sync's mark stands in the card itself: there is no head to hold it.</summary>
    private bool Marked => _problems.Count > 0 && _shape.Form != CalendarForm.Headed;

    /// <summary>[S-20827] Stand the mark on the card's face: <paramref name="x"/> and <paramref name="y"/> its top left corner in the card.</summary>
    private void MarkAt(double x, double y, double width)
    {
        // The status hangs from the view's top, the card's inset under the card's edge; the frame hides it on a card without a head.
        KitStatus.Quiet(_frame, false);
        _status.StandAt(y - FamilySpace.ContentTop, width - x - KitStatus.Side);
        _status.Show(_problems, busy: false, Screen.OffersAccounts);
    }

    /// <summary>
    /// [S-20820] The small forms in a card of <paramref name="width"/> by <paramref name="height"/>. [S-20827] A failed sync's
    /// mark has its own room at the card's end or top; a week that no longer stands beside it is its one day.
    /// </summary>
    private void DrawSmall(CalendarForm form, double width, double height)
    {
        var (end, top) = Marked ? CalendarForms.MarkAt(form, width, height) : (0, 0);
        if (end > 0)
        {
            MarkAt(width - KitStatus.Side - 1, height < 2 * KitStatus.Side + FamilySpace.S2 ? (height - KitStatus.Side) / 2 : FamilySpace.S1, width);
        }
        else if (top > 0)
        {
            MarkAt(form == CalendarForm.WeekRow ? width - KitStatus.Side - 2 : (width - KitStatus.Side) / 2, 1, width);
        }

        (width, height) = (width - end, height - top);
        var room = new Grid { Width = width, Height = height, Margin = new Thickness(0, top, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        _content.Children.Add(room);
        if (Layout is CalendarStyle.Day or CalendarStyle.Agenda)
        {
            DrawEvents(room, width, height);
        }
        else if (form == CalendarForm.WeekRow && width + LayoutMath.Tolerance >= CalendarForms.LeastWeek)
        {
            DrawSmallWeek(room, width, height, across: true);
        }
        else if (form is CalendarForm.WeekRow or CalendarForm.WeekColumn && height + LayoutMath.Tolerance >= CalendarForms.LeastWeekHeight)
        {
            DrawSmallWeek(room, width, height, across: false);
        }
        else
        {
            DrawOneDay(room, Today, width, height);
        }
    }

    /// <summary>[S-20826] The next events of the day on view or of the agenda; where there are none, that; where neither fits, the date.</summary>
    private void DrawEvents(Grid room, double width, double height)
    {
        var zone = TimeZoneInfo.Local;
        var now = _clock();
        var (first, last) = Range();
        IReadOnlyList<(DateOnly, IReadOnlyList<DayItem>)> days = Layout == CalendarStyle.Day
            ? [(_anchor, CalendarRules.DayItems(Events, Birthdays, _anchor, zone))]
            : CalendarRules.Agenda(Events, Birthdays, first, last, zone, CalendarPeriod.AgendaDefaultCount, now);
        var none = Layout == CalendarStyle.Agenda ? CalendarStr.Calendar_NoUpcoming.Text() : NothingOn(_anchor);
        if (!DrawCells(room, CalendarShown.Words(_config, _card.Width, _card.Height + FamilySpace.ContentTop, days, Today, now, Strings.Current), Ready ? none : null, width, height))
        {
            DrawOneDay(room, Layout == CalendarStyle.Day ? _anchor : Today, width, height);
        }
    }

    /// <summary>"No events today", or another day's.</summary>
    private string NothingOn(DateOnly day) => (day == Today ? CalendarStr.Calendar_NoEventsToday : CalendarStr.WidgetsA_Calendar_NoEvents).Text();

    /// <summary>
    /// [S-20826] [S-20829] <paramref name="words"/> as cells in <paramref name="room"/>, or <paramref name="none"/> where there are
    /// none; whether anything of either stood.
    /// </summary>
    private bool DrawCells(Grid room, IReadOnlyList<EventWords> words, string? none, double width, double height)
    {
        if (words.Count == 0)
        {
            return none is not null && DrawSentence(room, none, width, height);
        }

        // Times alone name no event, so they are one day's.
        var cells = CalendarShown.Cells(width, height, words, Measured);
        if (cells.Count == 0)
        {
            return false;
        }

        var showColors = ShowColors;
        var canvas = new Canvas();
        foreach (var (said, place) in cells)
        {
            var cell = EventCell(said, place, EventCells.Pad(width), showColors, cells.Count == 1);
            Canvas.SetLeft(cell, place.X);
            Canvas.SetTop(cell, place.Y);
            canvas.Children.Add(cell);
        }

        room.Children.Add(canvas);
        return true;
    }

    /// <summary>[S-20932] An event's words, its name as wide as it is drawn: the letters' estimate would cut a name that has the room.</summary>
    private static EventEms Measured(EventWords words)
    {
        var name = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, words.Name);
        name.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return EventEms.Of(words) with { Name = name.DesiredSize.Width / EventCells.NameSize };
    }

    /// <summary>[S-20826] A sentence in the middle of <paramref name="room"/>, on as many lines as it takes; whether it fits whole.</summary>
    private static bool DrawSentence(Grid room, string sentence, double width, double height)
        => DrawSentence(room, sentence, width, height, FamilyType.Caption)
            || DrawSentence(room, sentence, width, height, CalendarForms.SmallWords);

    private static bool DrawSentence(Grid room, string sentence, double width, double height, TypeStep step)
    {
        var inner = width - (2 * EventCells.Pad(width));
        var longest = sentence.Split(' ').Max(w => HeroFit.Ems(w)) * step.FontSize;
        var lines = Math.Ceiling(HeroFit.Ems(sentence) * step.FontSize * (HeroFit.Ems(sentence) * step.FontSize > inner ? 1.2 : 1) / Math.Max(1, inner));
        if (longest > inner || lines * step.LineHeight > height)
        {
            return false;
        }

        var text = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, sentence);
        Family.Step(text, step);
        text.TextWrapping = TextWrapping.WrapWholeWords;
        text.TextAlignment = TextAlignment.Center;
        text.Width = inner;
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;
        room.Children.Add(text);
        return true;
    }

    private Border EventCell(EventWords words, EventPlace place, double pad, bool showColors, bool alone)
    {
        var step = FamilyType.Caption;
        var time = Family.Text(step, ColourRole.TextPrimary, words.Time);
        Family.Step(time, step with { FontSize = place.TimeSize, LineHeight = CalendarForms.LineOf(place.TimeSize) });
        time.FontWeight = FontWeights.SemiBold;
        time.TextTrimming = TextTrimming.None;
        FrameworkElement body = time;
        if (place.Form == EventCellForm.Time)
        {
            time.TextWrapping = place.TimeLines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
            time.TextAlignment = place.TimeLines > 1 ? TextAlignment.Center : TextAlignment.Left;
            time.HorizontalAlignment = alone || place.Width < EventCells.CellWidth ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            time.VerticalAlignment = VerticalAlignment.Center;

            // Beside its calendar's bar where that has room.
            if (place.TimeLines == 1 && place.Width - (2 * pad) >= (HeroFit.Ems(words.Time) * place.TimeSize) + (2 * EventCells.Bar))
            {
                time.Margin = default;
                body = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = FamilySpace.S1,
                    HorizontalAlignment = time.HorizontalAlignment,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new Border
                        {
                            Width = FamilyShape.Stroke,
                            Height = CalendarForms.LineOf(place.TimeSize) - FamilySpace.S1,
                            CornerRadius = Family.Round(FamilyShape.Stroke, FamilyShape.Stroke),
                            Background = MarkOf(words.Item, showColors),
                        },
                        time,
                    },
                };
            }
        }
        else
        {
            var name = Family.Text(step, ColourRole.TextSecondary, words.Name);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            var bar = new Border
            {
                Width = FamilyShape.Stroke,
                CornerRadius = Family.Round(FamilyShape.Stroke, FamilyShape.Stroke),
                Background = MarkOf(words.Item, showColors),
                Margin = new Thickness(0, EventCells.BarInset, 0, EventCells.BarInset),
            };
            var grid = new Grid { ColumnSpacing = FamilySpace.S1 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(bar);
            if (place.Form == EventCellForm.Stacked)
            {
                name.TextWrapping = place.NameLines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
                name.MaxLines = place.NameLines;
                var stack = new StackPanel { Children = { time, name } };
                SetColumn(stack, 1);
                grid.Children.Add(stack);
            }
            else
            {
                bar.Height = Math.Min(place.Height - FamilySpace.S1, step.LineHeight);
                bar.VerticalAlignment = VerticalAlignment.Center;
                var line = new Grid { ColumnSpacing = FamilySpace.S2, VerticalAlignment = VerticalAlignment.Center };
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                time.VerticalAlignment = VerticalAlignment.Center;
                name.VerticalAlignment = VerticalAlignment.Center;
                SetColumn(name, 1);
                line.Children.Add(time);
                line.Children.Add(name);
                SetColumn(line, 1);
                grid.Children.Add(line);
            }

            body = grid;
        }

        var cell = new Border
        {
            Child = body,
            Width = place.Width,
            Height = place.Height,
            Padding = new Thickness(pad, 0, pad, 0),
            Background = Family.Brush(ColourRole.Clear),
        };
        ItemMark.Mark(cell);
        if (words.Item.Event is { } ev)
        {
            MakeOpenable(cell, ev);
        }
        else
        {
            ToolTipService.SetToolTip(cell, words.Name);
        }

        return cell;
    }

    /// <summary>[S-20821] One day alone in its card, its weekday and its dots with it as far as they stand.</summary>
    private void DrawOneDay(Grid room, DateOnly day, double width, double height)
    {
        var items = CalendarRules.DayItems(Events, Birthdays, day, TimeZoneInfo.Local);
        var cell = new Border
        {
            Child = DayFace(day, items, CalendarForms.CellOf(width, height, CalendarForms.MostAlone), width, WidestWeekday([day]), isToday: false, ShowColors),
            Background = Family.Brush(ColourRole.Clear),
        };
        ItemMark.Mark(cell);
        ToolTipService.SetToolTip(cell, items.Count > 0 ? DayTooltip(day, items) : LocaleFormat.Date(Strings.Current, day, DateStyle.Full));
        LinkDay(cell, day);
        room.Children.Add(cell);
    }

    /// <summary>
    /// [S-20821] [S-20828] The week's seven days sharing the card, beside or under each other, each its weekday, its number and its
    /// dots as far as its cell holds them (<see cref="CalendarForms.CellOf"/>), alike for all; a click chooses a day.
    /// </summary>
    private void DrawSmallWeek(Grid room, double width, double height, bool across)
    {
        var today = Today;
        var (from, last) = Range();
        var month = today.Year == _anchor.Year && today.Month == _anchor.Month ? today : _anchor;
        var start = Layout switch
        {
            CalendarStyle.Month => MonthPlan.Weeks(_anchor, _config.EffectiveWeekStart).Last(w => w <= month),
            CalendarStyle.Year => MonthPlan.Weeks(today, _config.EffectiveWeekStart).Last(w => w <= today),
            _ => from,
        };
        var days = Layout is CalendarStyle.Month or CalendarStyle.Year ? CalendarSizing.WeekDays : Math.Min(CalendarSizing.WeekDays, last.DayNumber - start.DayNumber + 1);
        var showColors = ShowColors;
        var sizes = ItemSize.Columns(across ? width : height, days, _area.Grid(XamlRoot?.RasterizationScale ?? 1));
        var form = CalendarForms.CellOf(across ? sizes.Min() : width, across ? height : sizes.Min());
        var names = WidestWeekday([.. Enumerable.Range(0, days).Select(start.AddDays)]);
        for (var c = 0; c < days; c++)
        {
            if (across)
            {
                room.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(sizes[c]) });
            }
            else
            {
                room.RowDefinitions.Add(new RowDefinition { Height = new GridLength(sizes[c]) });
            }

            var day = start.AddDays(c);
            var items = CalendarRules.DayItems(Events, Birthdays, day, TimeZoneInfo.Local);
            var cell = new Border
            {
                Child = DayFace(day, items, form, across ? sizes.Min() : width, names, day == today, showColors),
                Background = Family.Brush(ColourRole.Clear),
            };
            ItemMark.Mark(cell);

            // [S-3620] The selected day is ringed, as in the month.
            if (_selected == day)
            {
                var face = cell.Child;
                cell.Child = null;
                cell.Child = new Grid { Children = { face, DayRing(Ringed) } };
            }

            ChoosesDay(cell, day, items);
            LinkDay(cell, day);
            SetColumn(cell, across ? c : 0);
            SetRow(cell, across ? 0 : c);
            room.Children.Add(cell);
        }
    }

    /// <summary>[S-20935] What a chosen day's ring keeps from its cell's edges where those are the card's.</summary>
    private const double Ringed = FamilyShape.Hairline;

    /// <summary>[S-3620] The ring of the chosen day, laid over its cell so its number does not move.</summary>
    private static Border DayRing(double inset) => new()
    {
        BorderThickness = new Thickness(FamilyShape.Hairline),
        BorderBrush = Accent(),
        CornerRadius = Family.Radius,
        Margin = new Thickness(inset),
        IsHitTestVisible = false,
    };

    /// <summary>The widest short weekday name of <paramref name="days"/>, in ems: all of them are short, or none.</summary>
    private static double WidestWeekday(IReadOnlyList<DateOnly> days) => days.Max(d => HeroFit.Ems(WeekdayText(d.DayOfWeek, WeekdayLabel.Short)));

    private StackPanel DayFace(DateOnly day, IReadOnlyList<DayItem> items, DayCell form, double width, double names, bool isToday, bool showColors)
    {
        var flat = form.Form is DayCellForm.Line or DayCellForm.Beside;
        var dotted = form.Form is DayCellForm.Line or DayCellForm.Marked;
        var stack = new StackPanel
        {
            Orientation = flat ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = flat ? FamilySpace.S1 : 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (form.Form != DayCellForm.Number)
        {
            // The name as long as the cell holds beside, or over, the number.
            var room = width - FamilySpace.S1 - (flat ? CalendarForms.FiguresOf(form.Number) + FamilySpace.S1 : 0) - (form.Form == DayCellForm.Line ? CalendarForms.DotsBeside + FamilySpace.S1 : 0);
            var label = room >= names * form.Letters ? WeekdayLabel.Short : room >= CalendarForms.InitialsEms * form.Letters ? WeekdayLabel.Initials : WeekdayLabel.Narrow;
            var weekday = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, WeekdayText(day.DayOfWeek, label));
            Family.Step(weekday, FamilyType.Caption with { FontSize = form.Letters, LineHeight = CalendarForms.LineOf(form.Letters) });
            weekday.TextTrimming = TextTrimming.None;
            weekday.HorizontalAlignment = HorizontalAlignment.Center;
            weekday.VerticalAlignment = VerticalAlignment.Center;
            stack.Children.Add(weekday);
        }

        var line = CalendarForms.LineOf(form.Number);
        var number = Family.Text(FamilyType.BodyStrong, isToday ? ColourRole.TextOnAccent : ColourRole.TextPrimary, LocaleFormat.Digits(Strings.Current, day.Day.ToString(CultureInfo.InvariantCulture)));
        Family.Step(number, FamilyType.BodyStrong with { FontSize = form.Number, LineHeight = line });
        number.FontWeight = items.Count > 0 || isToday ? FontWeights.SemiBold : FontWeights.Normal;
        number.TextTrimming = TextTrimming.None;
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.VerticalAlignment = VerticalAlignment.Center;
        FrameworkElement face = number;
        if (isToday)
        {
            face = TodayPill(number, line, width, FamilySpace.S1 / 2);
            face.Margin = default;
            face.HorizontalAlignment = HorizontalAlignment.Center;
            face.VerticalAlignment = VerticalAlignment.Center;
        }

        stack.Children.Add(face);

        if (dotted)
        {
            // The dots' room is kept on a day without any, so every number stands alike.
            var dots = new Grid { Height = CalendarFit.Dot, Margin = new Thickness(0, flat ? 0 : MonthLayouts.DotGap, 0, 0) };
            if (flat)
            {
                dots.Width = CalendarForms.DotsBeside;
            }

            if (items.Count > 0)
            {
                var marks = Dots(items, showColors, flat ? 3 : MonthLayouts.DotSlots(width));
                marks.HorizontalAlignment = flat ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                dots.Children.Add(marks);
            }

            stack.Children.Add(dots);
        }

        return stack;
    }
}
