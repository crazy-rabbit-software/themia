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
/// [S-21821]..[S-21825] The month: its days with their booked time as a mark, what is next and what comes; in its Events style a large card's
/// cells name their events. Where each part stands is <see cref="MonthCard"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    private MonthCard MonthOf(double width, double height, double band)
    {
        var card = MonthCard.Of(width, height, band, MonthPlan.Shown(_anchor, _config.EffectiveWeekStart).Count, _config is CalendarWidgetConfig { ListsEvents: true });
        return _corner is { } mark && CalendarBar.Beside(card.Parts, mark) is { } beside ? card with { Parts = beside } : card;
    }

    private void DrawMonth(CardPanel panel, double width, double height, double band)
    {
        var (locale, today, now, zone) = (Strings.Current, Today, _clock(), TimeZoneInfo.Local);
        var weeks = MonthPlan.Shown(_anchor, _config.EffectiveWeekStart);
        var card = MonthOf(width, height, band);
        var next = NextMeetingRules.Pick(Events, now);
        var chosen = SelectedInView ? _selected!.Value : InView(today) ? today : new DateOnly(_anchor.Year, _anchor.Month, 1);
        var until = Asked().Last;
        var coming = ComingRules.Of(Events, Birthdays, today);
        var thirds = card.Parts.Any(p => p.Part == MonthPart.Coming);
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

                case MonthPart.Days:
                    DrawDays(panel, card.Days!.Value, weeks);
                    break;

                case MonthPart.Events:
                    // The height of a row is one in a list: one line where a second would be cut, three where it stands narrow under its page.
                    var narrow = width < CalendarBar.LeastWidth * Unit;
                    var beside = width >= MonthCard.BesideWidth * Unit;
                    var row = narrow ? EventRowLayout.Regular : part.Box.Height < EventRowLayout.Dense ? EventRowLayout.Compact : EventRowLayout.Dense;
                    var tall = height >= 260 * Unit;
                    List(panel, part.Box, EventLines(room, row, part.Box.Height, chosen, until, gaps: beside && height >= 380 * Unit, heading: beside && tall, wholeTo: thirds ? until : null, days: part.Box.Height >= HeadingHeight + row));
                    break;

                case MonthPart.Coming:
                    var lines = ComingLines(room, (CalendarStr.Calendar_ComingAllDay.Text(), coming.Next is { } lead ? [lead, .. coming.After] : []));
                    if (lines.Count > 0)
                    {
                        List(panel, part.Box, lines);
                    }

                    break;

                case MonthPart.Lines:
                    DrawLines(panel, part.Box, weeks);
                    break;
            }
        }
    }

    /// <summary>[S-21821] "Next at 11:00", with how long until then where nothing else says it; on a day with nothing left until when.</summary>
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

    /// <summary>[S-21822] [S-21823] The month's days in their box: the letters, the weeks' numbers, each day's number over the mark of its booked time.</summary>
    private void DrawDays(CardPanel panel, MonthDays days, IReadOnlyList<DateOnly> weeks)
    {
        var (today, zone, box) = (Today, TimeZoneInfo.Local, days.Box);
        var start = _config.EffectiveWeekStart;
        var byDay = CalendarFit.ByDay(Events, Birthdays, weeks[0], weeks[^1].AddDays(6), zone);
        double X(int column) => Math.Round(box.X + days.Numbers + (column * days.Column));
        var order = CalendarRules.WeekdayOrder(start);
        for (var c = 0; c < 7; c++)
        {
            panel.Stand(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(CalendarText.WeekdayInitial(order[c]), ColourRole.TextTertiary)), X(c), box.Y, X(c + 1) - X(c), days.Letters);
        }

        var line = days.Step.LineHeight;
        for (var r = 0; r < days.Weeks; r++)
        {
            var row = Math.Round(box.Y + days.Letters + (r * days.Row));
            var bottom = Math.Round(box.Y + days.Letters + ((r + 1) * days.Row));
            var gap = Math.Clamp(Math.Floor(bottom - row - line - MonthCard.Mark), 0, 2);
            var top = row + Math.Max(0, Math.Floor((bottom - row - line - MonthCard.Mark - gap) / 2));
            var mark = top + line + gap;
            if (days.Numbers > 0)
            {
                panel.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(Number(WeekOfYear.Of(weeks[r].AddDays(3), RegionFormat.Current)), ColourRole.TextTertiary)),
                    box.X, top + Math.Floor((line - FamilyType.Caption.LineHeight) / 2), days.Numbers, FamilyType.Caption.LineHeight);
            }

            for (var c = 0; c < 7; c++)
            {
                var day = weeks[r].AddDays(c);
                var items = byDay.TryGetValue(day, out var held) ? held : [];
                var (left, right) = (X(c), X(c + 1));
                var other = day.Month != _anchor.Month;
                var shade = other || day < today ? PastShade : 1;
                var target = DayTarget(day, items);
                ItemMark.Mark(target);
                panel.Stand(target, left, row, right - left, bottom - row);
                var number = Number(day.Day);
                if (day == today)
                {
                    Round(panel, day, number, days.Step, (left + right) / 2, top);
                }
                else
                {
                    panel.Stand(EchoDay(Line(days.Step, PartSide.Middle, 1, new Said(number, other ? ColourRole.TextTertiary : day < today ? ColourRole.TextSecondary : ColourRole.TextPrimary, !other && day > today)), day), left, top, right - left, line);
                }

                if (items.Any(i => i.IsBirthday) && right - left >= 36 * Unit)
                {
                    var half = Math.Max(days.Step.LineHeight, _ruler.Wide(number, days.Step with { SemiBold = true }) + FamilySpace.S2) / 2;
                    panel.Stand(EchoDay(new Ellipse { Fill = Family.Brush(ColourRole.TextSecondary), Opacity = shade, IsHitTestVisible = false }, day), Math.Round(((left + right) / 2) + half + 2), top + Math.Round(line / 2) - 2, 4, 4);
                }

                Marks(panel, days, day, items, left, right, mark, shade);
            }
        }
    }

    /// <summary>[S-21823] A day's mark: an entry of whole days a line on to its next day, else its booked time as long as it is, split by calendar.</summary>
    private void Marks(CardPanel panel, MonthDays days, DateOnly day, IReadOnlyList<DayItem> items, double left, double right, double top, double shade)
    {
        var middle = (left + right) / 2;
        if (WholeDay(items) is { } entry)
        {
            var half = days.FullMark / 2;
            var from = day == entry.FirstDay ? Math.Round(middle - half) : left;
            var to = day == entry.EndDay.AddDays(-1) ? Math.Round(middle + half) : right;
            var line = Bar(MarkOf(new DayItem(entry, null), ShowColors), shade, 0);
            LinkEvent(line, entry, day);
            panel.Stand(line, from, top, to - from, MonthCard.Mark);
            return;
        }

        var booked = BusyTime.BookedBySource(Events, day, TimeZoneInfo.Local);
        var total = booked.Aggregate(TimeSpan.Zero, (sum, b) => sum + b.Time);
        var length = days.MarkOf(total);
        if (length <= 0)
        {
            return;
        }

        var x = Math.Round(middle - (length / 2));
        var cells = BookedMark.Split(length, [.. booked.Select(b => b.Time)]);
        foreach (var (index, start, size) in cells)
        {
            panel.Stand(EchoDay(Bar(SourceBrush(booked[index].Source), shade), day), x + start, top, size, MonthCard.Mark);
        }
    }

    /// <summary>[S-21825] The Events style in a large card: every cell its number over its events by name, what lasts several days one bar over its days.</summary>
    private void DrawLines(CardPanel panel, GraphBox box, IReadOnlyList<DateOnly> weeks)
    {
        var (today, zone, now, locale) = (Today, TimeZoneInfo.Local, _clock(), Strings.Current);
        var column = box.Width / 7;
        var caption = FamilyType.Caption;
        var lineHeight = Math.Round(MonthLines.Line * Unit);
        var head = lineHeight + 2;
        var row = Math.Floor((box.Height - head) / weeks.Count);
        var over = 3 + lineHeight + 2;
        var room = (int)Math.Floor((row - over - 1) / lineHeight);
        var showColors = ShowColors;
        double X(int c) => Math.Round(box.X + (c * column));
        var order = CalendarRules.WeekdayOrder(_config.EffectiveWeekStart);
        for (var c = 0; c < 7; c++)
        {
            panel.Stand(Line(caption, PartSide.Start, 1, new Said(CalendarText.WeekdayShort(order[c]), ColourRole.TextTertiary)), X(c), box.Y + 2, column - 8, lineHeight);
        }

        // The spans first: a day's own events have the lines they leave.
        var spans = weeks.Select(Spans).ToList();
        var said = weeks.Select(week => Enumerable.Range(0, 7).Select(c => DaySaid(week.AddDays(c))).ToList()).ToList();

        // Every start of the month or none: a start never costs a name its room.
        // Whole units, as the ruler's widths are: a name counted on two lines is drawn on two.
        var wide = Math.Floor(column - FamilySpace.S2 - 6);
        var timed = column >= MonthLines.TimesFrom * Unit
            && said.Select((days, r) => days.Select((day, c) => MonthLines.StandWhole([.. day.Select(s => LinesOf(s.Time + s.Name))], room - spans[r].Under[c])).All(whole => whole)).All(whole => whole);

        for (var r = 0; r < weeks.Count; r++)
        {
            var y = box.Y + head + (r * row);
            if (r > 0)
            {
                panel.Stand(Bar(Family.Brush(ColourRole.Track), 1, 0), box.X, y - 1, box.Width, FamilyShape.Hairline);
            }

            var daily = MonthLines.Repeated(Events, weeks[r], zone);
            var under = spans[r].Under;
            for (var c = 0; c < 7; c++)
            {
                var day = weeks[r].AddDays(c);
                var target = DayTarget(day, CalendarRules.DayItems(Events, Birthdays, day, zone));
                ItemMark.Mark(target);
                panel.Stand(target, X(c) - 4, y, X(c + 1) - X(c) - 1, row - 1);
            }

            foreach (var (bar, at, lines) in spans[r].Bars)
            {
                var entry = bar.Item.Event!;
                var length = Length(bar);
                var past = entry.EndDay <= today;
                var face = new CardPanel();
                face.Stand(Bar(MarkOf(bar.Item, showColors), past ? PastShade : 1), 0, 0, FamilyShape.Stroke, (lines * lineHeight) - 1);
                face.Stand(Line(caption, PartSide.Start, lines, new Said(lines == 1 ? Named(Title(entry), caption, RoomOf(bar)) : Title(entry), past ? ColourRole.TextTertiary : ColourRole.TextPrimary)), 6, 0, RoomOf(bar), lines * lineHeight);
                var chip = new Border { Child = face, Background = Family.Brush(ColourRole.Subtle) };
                MakeOpenable(chip, entry);
                panel.Stand(chip, X(bar.First), y + over + (at * lineHeight), length, (lines * lineHeight) - 1);
            }

            for (var c = 0; c < 7; c++)
            {
                var day = weeks[r].AddDays(c);
                var other = day.Month != _anchor.Month;
                var past = day < today;
                var quiet = other || past;
                if (day == today)
                {
                    var half = Math.Max(caption.LineHeight, _ruler.Wide(Number(day.Day), StrongCaption) + FamilySpace.S2) / 2;
                    Round(panel, day, Number(day.Day), caption, X(c) + half, y + 3);
                }
                else
                {
                    panel.Stand(EchoDay(Line(caption, PartSide.Start, 1, new Said(Number(day.Day), other ? ColourRole.TextTertiary : past ? ColourRole.TextSecondary : ColourRole.TextPrimary, !quiet)), day), X(c), y + 3, 28 * Unit, lineHeight);
                }

                var items = said[r][c];
                var needs = items.Select(s => (timed ? LinesOf(s.Time + s.Name) : Math.Min(2, LinesOf(s.Name)), s.Item.Event is { } e && daily.Contains(e.Subject))).ToList();
                var kept = MonthLines.Kept(needs, room - under[c]);
                var top = y + over + (under[c] * lineHeight);
                foreach (var (i, lines) in kept)
                {
                    var face = new CardPanel();
                    face.Stand(Bar(MarkOf(items[i].Item, showColors), quiet ? PastShade : 1), 0, 2, FamilyShape.Stroke, (lines * lineHeight) - 4);
                    var struck = items[i].Item.Event is { Declined: true };
                    var text = Line(caption, PartSide.Start, lines, new Said(timed ? items[i].Time : string.Empty, quiet || struck ? ColourRole.TextTertiary : ColourRole.TextSecondary), new Said(lines == 1 ? Named(items[i].Name, caption, wide - (timed ? _ruler.Wide(items[i].Time, caption) : 0)) : items[i].Name, quiet || struck ? ColourRole.TextTertiary : ColourRole.TextPrimary));
                    text.TextDecorations = struck ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
                    face.Stand(text, 6, 0, wide, lines * lineHeight);
                    var element = new Border { Child = face, Background = Family.Brush(ColourRole.Clear) };
                    if (items[i].Item.Event is { } e)
                    {
                        MakeOpenable(element, e, day);
                    }
                    else
                    {
                        LinkOther(element, day);
                    }

                    panel.Stand(element, X(c), top, column - FamilySpace.S2, lines * lineHeight);
                    top += lines * lineHeight;
                }

                if (items.Count > kept.Count)
                {
                    panel.Stand(EchoDay(Line(caption, PartSide.End, 1, new Said("+" + Number(items.Count - kept.Count), ColourRole.TextTertiary)), day), X(c) + (28 * Unit), y + 3, column - (28 * Unit) - FamilySpace.S2, lineHeight);
                }
            }
        }

        double Length(LaneItem bar) => X(bar.Last + 1) - X(bar.First) - (bar.ContinuesAfter ? 0 : FamilySpace.S2);

        // The room of a span's name, whole units too.
        double RoomOf(LaneItem bar) => Math.Floor(Length(bar) - 8);

        int LinesOf(string words) => CardWords.Lines(words, wide, t => _ruler.Wide(t, caption));

        // A week's spans with the line each starts on and the lines it takes, and the lines they take of each day.
        (List<(LaneItem Bar, int At, int Lines)> Bars, int[] Under) Spans(DateOnly week)
        {
            var under = new int[7];
            var placed = new List<(LaneItem, int, int)>();
            foreach (var bar in CalendarFit.Bars(Events.Where(e => e.AllDay && !e.Declined), [], week, 7, zone, singleTimed: false).OrderBy(b => b.Lane))
            {
                var at = Enumerable.Range(bar.First, bar.Last - bar.First + 1).Max(c => under[c]);
                var lines = _ruler.Wide(Title(bar.Item.Event!), caption) > RoomOf(bar) && room - at > 1 ? 2 : 1;
                if (at + lines > room)
                {
                    continue;
                }

                placed.Add((bar, at, lines));
                for (var c = bar.First; c <= bar.Last; c++)
                {
                    under[c] = at + lines;
                }
            }

            return (placed, under);
        }

        // What a day says under its spans. What is over today is left out; a declined event stands struck.
        List<(DayItem Item, string Time, string Name)> DaySaid(DateOnly day)
            => [.. CalendarRules.DayItems(Events, Birthdays, day, zone)
                .Where(i => i.Event is not { AllDay: true, Declined: false } && !(day == today && i.Event is { } e && BusyTime.Over(e, now, zone)))
                .OrderBy(i => i.IsBirthday)
                .Select(i => (i, i.Event is { AllDay: false } e ? ScheduleWords.Clock(locale, e.Start, zone) + " " : string.Empty,
                    i.Birthday is { } b ? ScheduleWords.Birthday(locale, b, day) : Title(i.Event!)))];
    }
}
