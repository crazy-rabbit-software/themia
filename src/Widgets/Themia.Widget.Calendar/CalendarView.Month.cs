using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24640]..[S-24648] The month in its two layouts: its days fill the card, as numbers with dots or as the cells of a wall calendar. Where every
/// part stands is <see cref="MonthGrid"/>'s, what a card too small for a month says <see cref="MonthCard"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    private MonthCard MonthOf(double width, double height, double band)
    {
        var card = MonthCard.Of(width, height, band);
        return _corner is { } mark && CalendarBar.Beside(card.Parts, mark) is { } beside ? new MonthCard(beside) : card;
    }

    private void DrawMonth(CardPanel panel, double width, double height, double band)
    {
        var (locale, today, now, zone) = (Strings.Current, Today, _clock(), TimeZoneInfo.Local);
        var card = MonthOf(width, height, band);
        var next = NextMeetingRules.Pick(Events, now);
        foreach (var part in card.Parts)
        {
            var room = part.Box.Width;
            switch (part.Part)
            {
                case MonthPart.Title:
                    Say(panel, part, new Said(CalendarForms.MonthTitle(_anchor, room, locale, t => _ruler.Wide(t, FamilyType.BodyStrong)), Strong: true));
                    break;

                case MonthPart.Day:
                    Say(panel, part, new Said(Number(today.Day), Strong: true));
                    break;

                case MonthPart.Weekday:
                    // Over the day's number the weekday has the month beside it where it stands: a line of one says both.
                    var (name, brief) = (CalendarText.WeekdayName(today.DayOfWeek), CalendarText.WeekdayShort(today.DayOfWeek));
                    var month = ScheduleWords.Dot + LocaleFormat.MonthName(locale, today.Month, NameWidth.Short);
                    var weekday = part.Side == PartSide.End ? CalendarText.WeekdayInitial(today.DayOfWeek) : Fitting(FamilyType.Caption, room, name + month, brief + month, brief);
                    Say(panel, part, new Said(weekday, ColourRole.TextSecondary));
                    break;

                case MonthPart.Date:
                    var date = LocaleFormat.Date(locale, today, DateStyle.WeekdayMonthDayShort);
                    Say(panel, Stepped(part, date), new Said(Fitting(Stepped(part, date).Step!.Value with { SemiBold = true }, room, date, LocaleFormat.Date(locale, today, DateStyle.MonthDayShort)), Strong: true));
                    break;

                case MonthPart.Next:
                    Say(panel, part, new Said(NextWords(next, room, alone: !card.Parts.Any(p => p.Part == MonthPart.Until)), ColourRole.TextSecondary));
                    break;

                case MonthPart.Until:
                    // Under "Now, 18m left" a second "now" says nothing.
                    var told = card.Parts.Any(p => p.Part == MonthPart.Next);
                    if (next is not null && !(told && next.Start <= now))
                    {
                        var when = ScheduleWords.When(locale, next, now, zone);
                        var said = told || next.Start <= now ? when
                            : CalendarRules.StartDay(next, zone) > today ? NextWords(next, room, alone: true)
                            : CalendarStr.Calendar_NextUntil.Format(("when", when));
                        Say(panel, part, new Said(Fitting(FamilyType.Caption, room, said, when), ColourRole.TextSecondary));
                    }

                    break;

                case MonthPart.Week:
                    Say(panel, part, new Said(WeekText(today), ColourRole.TextSecondary));
                    break;

                case MonthPart.Squares:
                    var (first, last) = (new DateOnly(_anchor.Year, _anchor.Month, 1), new DateOnly(_anchor.Year, _anchor.Month, 1).AddMonths(1).AddDays(-1));
                    Squares(panel, _anchor.Year, _anchor.Month, part.Box.X, part.Box.Y, Math.Round(MonthCard.Square * Unit), Math.Round(MonthCard.SquareGap * Unit), CalendarFit.ByDay(Events, Birthdays, first, last, zone));
                    break;

                case MonthPart.Grid:
                    DrawGrid(panel, part.Box);
                    break;
            }
        }
    }

    /// <summary>[S-24641] "Next at 11:00", with how long until then where nothing else says it; on a day with nothing left until when.</summary>
    private string NextWords(CalendarEvent? next, double room, bool alone)
    {
        var (locale, today, now, zone) = (Strings.Current, Today, _clock(), TimeZoneInfo.Local);
        if (next is null || CalendarRules.StartDay(next, zone) > today)
        {
            var free = CalendarStr.Calendar_FreeToday.Text();
            return next is null ? free
                : Fitting(FamilyType.Caption, room, CalendarStr.Calendar_NothingUntil.Format(("day", LocaleFormat.Date(locale, CalendarRules.StartDay(next, zone), DateStyle.MonthDayShort))), free);
        }

        if (next.Start <= now)
        {
            return Fitting(FamilyType.Caption, room, ScheduleWords.NowLeft(locale, next, now), Str.Schedule_Now.Text());
        }

        var at = CardWords.NextAt(locale, next.Start, zone);
        var brief = CardWords.NextAt(locale, next.Start, zone, brief: true);
        var clock = ScheduleWords.Clock(locale, next.Start, zone);
        return alone ? Fitting(FamilyType.Caption, room, $"{at}, {ScheduleWords.When(locale, next, now, zone)}", at, brief, clock) : Fitting(FamilyType.Caption, room, at, brief, clock);
    }

    /// <summary>[S-24640] The month in <paramref name="room"/>, from the back: today's cell, the lines, the days' rooms, what goes through several of them, then each day.</summary>
    private void DrawGrid(CardPanel panel, GraphBox room)
    {
        var (locale, today) = (Strings.Current, Today);
        var facts = new MonthFacts(_anchor, _config.EffectiveWeekStart, Events, Birthdays, _clock(), TimeZoneInfo.Local,
            (item, day) => item.Birthday is { } born ? ScheduleWords.Birthday(locale, born, day) : Title(item.Event!), _ruler.Wide);
        var grid = MonthGrid.Of(_config is CalendarWidgetConfig month ? month.Look : MonthLook.Numbers, facts, room, XamlRoot?.RasterizationScale ?? 1);
        var wall = grid.Look == MonthLook.Wall;
        foreach (var (day, box) in grid.Letters)
        {
            panel.Stand(Line(FamilyType.Caption, wall ? PartSide.Start : PartSide.Middle, 1, new Said(WeekdayText(day, grid.Weekdays), ColourRole.TextTertiary)), box);
        }

        if (wall && grid.Days.FirstOrDefault(d => d.Date == today) is { } now)
        {
            panel.Stand(EchoDay(new Border { Background = Shaded(Accent(), TodayShade), IsHitTestVisible = false }, today), now.Cell);
        }

        foreach (var line in grid.Lines)
        {
            panel.Stand(Bar(Family.Brush(ColourRole.Track), 1, 0), line);
        }

        foreach (var day in grid.Days)
        {
            // The day chosen is marked by its own circle or frame: the room itself says only that the pointer is on it.
            var target = new Border { Background = Family.Brush(ColourRole.Clear), CornerRadius = wall ? default : Family.Radius };
            LinkDay(target, day.Date);
            ChoosesDay(target, day.Date, CalendarRules.DayItems(Events, Birthdays, day.Date, TimeZoneInfo.Local));
            ItemMark.Mark(target);
            panel.Stand(target, day.Cell);
        }

        foreach (var span in grid.Spans)
        {
            DrawSpan(panel, span, facts.Own(span.First) || facts.Own(span.Last));
        }

        foreach (var day in grid.Days)
        {
            DrawDate(panel, grid, day);
        }
    }

    /// <summary>How strong today's cell is tinted, a trip's soft shape and the ground of a bar with its name.</summary>
    private const double TodayShade = 0.12, SoftShade = 0.26, NamedShade = 0.28;

    /// <summary>[S-24643] [S-24647] Something of several days in one week: round where it begins and ends, straight where it goes on.</summary>
    private void DrawSpan(CardPanel panel, MonthSpan span, bool own)
    {
        var over = CalendarFit.LastDay(span.Event, TimeZoneInfo.Local) < Today;
        var quiet = over || !own;
        var mark = MarkOf(new DayItem(span.Event, null), ShowColors);
        var radius = span.Look == MonthSpanLook.Named ? FamilyShape.Radius : span.Box.Height / 2;
        var (left, right) = (span.Starts ? radius : 0, span.Ends ? radius : 0);
        var shape = new Border { CornerRadius = new CornerRadius(left, right, right, left) };
        if (span.Look == MonthSpanLook.Named)
        {
            var strength = own ? 1 : NeighbourShade;
            shape.Background = Shaded(mark, NamedShade * strength);
            MakeOpenable(shape, span.Event);
            if (!Openable(span.Event))
            {
                var days = span.Last.DayNumber - span.First.DayNumber + 1;
                ChoosesUnder(shape, at => span.First.AddDays(Math.Clamp((int)(at * days), 0, days - 1)));
            }

            panel.Stand(shape, span.Box);
            var words = Line(FamilyType.Caption, PartSide.Start, 1, new Said(Named(Title(span.Event), FamilyType.Caption, Math.Floor(span.Words.Width)), !own ? ColourRole.TextDisabled : over ? ColourRole.TextSecondary : ColourRole.TextPrimary));
            LinkEvent(words, span.Event);
            panel.Stand(words, span.Words);
            return;
        }

        shape.IsHitTestVisible = false;
        if (span.Look == MonthSpanLook.Outline)
        {
            shape.BorderBrush = Shaded(mark, 0.7);
            shape.BorderThickness = new Thickness(span.Starts ? FamilyShape.Stroke : 0, FamilyShape.Stroke, span.Ends ? FamilyShape.Stroke : 0, FamilyShape.Stroke);
        }
        else
        {
            shape.Background = Shaded(mark, span.Look == MonthSpanLook.Soft ? SoftShade : quiet ? PastShade : 1);
        }

        LinkEvent(shape, span.Event);
        panel.Stand(shape, span.Box);
    }

    /// <summary>[S-24644] What stands over a day's room and opens nothing: a click on it chooses the day it is on, said by how far along it the click is.</summary>
    private void ChoosesUnder(FrameworkElement element, Func<double, DateOnly> day) => element.Tapped += (_, args) =>
    {
        args.Handled = true;
        ToggleDay(day(args.GetPosition(element).X / Math.Max(1, element.ActualWidth)));
    };

    /// <summary>What a neighbour month's events keep of their strength in a cell that names them.</summary>
    private const double NeighbourShade = 0.5;

    /// <summary>[S-24642] [S-24645] A day over its room: its number, today's circle, the chosen day's mark, and what it holds as dots or by name.</summary>
    private void DrawDate(CardPanel panel, MonthGrid grid, MonthDay day)
    {
        var today = day.Date == Today;
        var wall = grid.Look == MonthLook.Wall;
        if (day.Date == _selected)
        {
            var frame = new Border { BorderBrush = Accent(), BorderThickness = new Thickness(FamilyShape.Stroke), CornerRadius = wall ? Family.Radius : Family.Round(day.Disc.Width, day.Disc.Height), IsHitTestVisible = false };
            panel.Stand(frame, wall ? day.Cell : day.Disc);
        }

        if (today)
        {
            // Chosen too, today's circle stands inside the ring.
            var inside = day.Date == _selected && !wall ? 3 : 0;
            var disc = new GraphBox(day.Disc.X + inside, day.Disc.Y + inside, day.Disc.Width - (2 * inside), day.Disc.Height - (2 * inside));
            panel.Stand(EchoDay(new Border { Background = Accent(), CornerRadius = Family.Round(disc.Width, disc.Height), IsHitTestVisible = false }, day.Date), disc);
            var number = Line(grid.Step, PartSide.Middle, 1, new Said(Number(day.Date.Day), ColourRole.TextOnAccent, true));
            panel.Stand(EchoDay(number, day.Date), day.Disc with { Y = day.Number.Y, Height = day.Number.Height });
        }
        else
        {
            panel.Stand(EchoDay(Line(grid.Step, wall ? PartSide.Start : PartSide.Middle, 1, new Said(Number(day.Date.Day), day.Own ? ColourRole.TextPrimary : ColourRole.TextDisabled)), day.Date), day.Number);
        }

        foreach (var dot in day.Dots)
        {
            var over = day.Date < Today;
            var mark = new Ellipse { Fill = Shaded(MarkOf(dot.Item, ShowColors), over ? PastShade : 1), IsHitTestVisible = false };
            if (dot is { Stands: 1, Item.Event: { } only })
            {
                LinkEvent(mark, only, day.Date);
            }
            else
            {
                LinkOther(mark, day.Date);
            }

            panel.Stand(mark, dot.Box);
        }

        foreach (var name in day.Names)
        {
            var struck = name.Item.Event is { Declined: true };
            var (stripe, gap) = grid.Lead;
            var (wide, high) = (Math.Max(0, name.Box.Width - stripe - gap), name.Box.Height);
            var face = new CardPanel();
            face.Stand(Bar(MarkOf(name.Item, ShowColors), (name.Over || struck ? PastShade : 1) * (day.Own ? 1 : NeighbourShade), stripe / 2), 0, 2, stripe, high - 4);
            var words = Line(FamilyType.Caption, PartSide.Start, name.Lines, new Said(name.Lines == 1 ? Named(name.Text, FamilyType.Caption, Math.Floor(wide)) : name.Text,
                !day.Own ? ColourRole.TextDisabled : struck ? ColourRole.TextTertiary : name.Over ? ColourRole.TextSecondary : ColourRole.TextPrimary));
            words.TextDecorations = struck ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
            face.Stand(words, stripe + gap, grid.Tight ? -0.5 : 0, wide + 1, Math.Max(high, FamilyType.Caption.LineHeight));
            var element = new Border { Child = face, Background = Family.Brush(ColourRole.Clear) };
            if (name.Item.Event is { } e)
            {
                MakeOpenable(element, e, day.Date);
            }
            else
            {
                ToolTipService.SetToolTip(element, name.Text);
                LinkOther(element, day.Date);
                WidgetItems.Mark(element);
            }

            if (name.Item.Event is not { } opens || !Openable(opens))
            {
                ChoosesUnder(element, _ => day.Date);
            }

            panel.Stand(element, name.Box);
        }

        if (day.Rest > 0)
        {
            panel.Stand(EchoDay(Line(FamilyType.Caption, PartSide.End, 1, new Said("+" + Number(day.Rest), ColourRole.TextTertiary)), day.Date), day.RestBox);
        }
    }
}
