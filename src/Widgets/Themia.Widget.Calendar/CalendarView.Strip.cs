using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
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
/// [S-21836] The week strip: seven columns as high as their days are booked, the busiest filling its column, and the chosen day's events. Where
/// each part stands is <see cref="StripCard"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    private StripCard StripOf(double width, double height, double band)
    {
        var card = StripCard.Of(width, height, band);
        return _corner is { } mark && CalendarBar.Beside(card.Parts, mark) is { } beside ? card with { Parts = beside } : card;
    }

    private void DrawStrip(CardPanel panel, double width, double height, double band)
    {
        var (locale, today, zone) = (Strings.Current, Today, TimeZoneInfo.Local);
        var card = StripOf(width, height, band);
        var (first, last) = Range();
        IReadOnlyList<DateOnly> days = [.. Enumerable.Range(0, last.DayNumber - first.DayNumber + 1).Select(first.AddDays)];
        var items = days.Select(d => CalendarRules.DayItems(Events, Birthdays, d, zone)).ToList();
        var booked = days.Select(d => BusyTime.Booked(Events, d, zone)).ToList();
        var chosen = CalendarFit.ChosenDay(_selected, first, days.Count, today);
        var own = BusyTime.Booked(Events, today, zone);
        var columns = card.Parts.FirstOrDefault(p => p.Part == StripPart.Columns).Box;

        // [S-3620] The day's whole column chooses it, from its head to its foot.
        var tops = card.Parts.Where(p => p.Part is StripPart.Heads or StripPart.Columns).Select(p => p.Box.Y).DefaultIfEmpty(0).Min();
        if (columns.Width > 0)
        {
            for (var i = 0; i < days.Count; i++)
            {
                var (left, right) = Day(columns, i);
                var target = DayTarget(days[i], items[i]);
                ItemMark.Mark(target);
                panel.Stand(target, left, tops, right - left, columns.Y + columns.Height - tops);
            }
        }

        foreach (var part in card.Parts)
        {
            var room = part.Box.Width;
            switch (part.Part)
            {
                case StripPart.Today:
                    var spoken = Stepped(part, CardWords.BookedToday(locale, own));
                    Say(panel, spoken, TodayWords(own, spoken));
                    break;

                case StripPart.Letters:
                    for (var i = 0; i < days.Count; i++)
                    {
                        var (left, right) = Day(part.Box, i);
                        panel.Stand(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(WeekdayText(days[i].DayOfWeek, WeekdayLabel.Narrow), days[i] == today ? ColourRole.TextPrimary : ColourRole.TextTertiary, days[i] == today)), left, part.Box.Y, right - left, part.Box.Height);
                    }

                    break;

                case StripPart.Heads:
                    Heads(panel, part.Box, days);
                    break;

                case StripPart.Hours:
                    Hours(panel, part.Box, days, items, booked);
                    break;

                case StripPart.Columns:
                    Columns(panel, part.Box, card.Bar, days, items, booked);
                    break;

                case StripPart.Events:
                    var beside = width >= StripCard.BesideWidth * Unit;
                    var row = width < CalendarBar.LeastWidth * Unit ? EventRowLayout.Regular : EventRowLayout.Dense;
                    List(panel, part.Box, EventLines(room, row, part.Box.Height, chosen, Asked().Last, gaps: beside && height >= 380 * Unit, heading: beside && height >= 260 * Unit, wholeTo: card.Parts.Any(p => p.Part == StripPart.AllDay) ? last : null, told: true));
                    break;

                case StripPart.AllDay:
                    // The chosen day's own stand among its events.
                    var coming = ComingRules.Of(Events, Birthdays, first.AddDays(-1), days.Count);
                    var whole = ComingLines(room, (CalendarStr.Calendar_AllDayWeek.Text(), [.. ((ComingItem[])(coming.Next is { } lead ? [lead, .. coming.After] : [])).Where(i => i.First > chosen || i.Last < chosen)]));
                    if (whole.Count > 0)
                    {
                        List(panel, part.Box, whole);
                    }

                    break;
            }
        }
    }

    /// <summary>The day at <paramref name="index"/> across <paramref name="box"/>, whole DIPs.</summary>
    private static (double Left, double Right) Day(GraphBox box, int index)
        => (Math.Round(box.X + (index * box.Width / 7)), Math.Round(box.X + ((index + 1) * box.Width / 7)));

    /// <summary>[S-21836] Today's booked time as much as its place holds: "<b>3h</b> today", "3h".</summary>
    private Said[] TodayWords(TimeSpan own, CardPart<StripPart> part)
    {
        var locale = Strings.Current;
        var strong = part.Step!.Value with { SemiBold = true };
        var room = part.Box.Width;
        if (own <= TimeSpan.Zero)
        {
            return [new Said(Fitting(strong, room, CalendarStr.Calendar_FreeToday.Text(), ComingRules.Headline(CalendarStr.Calendar_Free.Text()), Str.WidgetsB_Units_Hours.Format(("hours", 0L))), Strong: true)];
        }

        var length = ScheduleWords.Length(locale, own);
        var whole = CardWords.BookedToday(locale, own);
        return _ruler.Wide(whole, strong) <= room && room >= 56 * Unit
            ? Figured(whole, length)
            : [new Said(Fitting(strong, room, length, CardWords.Hours(locale, own)), Strong: true)];
    }

    private void Heads(CardPanel panel, GraphBox box, IReadOnlyList<DateOnly> days)
    {
        var (today, step) = (Today, FamilyType.Caption);
        for (var i = 0; i < days.Count; i++)
        {
            var (day, (left, right)) = (days[i], Day(box, i));
            var name = right - left > 50 * Unit ? CalendarText.WeekdayShort(day.DayOfWeek) : CalendarText.WeekdayInitial(day.DayOfWeek);
            panel.Stand(Line(step, PartSide.Middle, 1, new Said(name, ColourRole.TextTertiary)), left, box.Y, right - left, step.LineHeight);
            if (day == today)
            {
                Round(panel, Number(day.Day), step, (left + right) / 2, box.Y + step.LineHeight);
            }
            else
            {
                panel.Stand(Line(step, PartSide.Middle, 1, new Said(Number(day.Day), day < today ? ColourRole.TextSecondary : ColourRole.TextPrimary, day > today)), left, box.Y + step.LineHeight, right - left, step.LineHeight);
            }
        }
    }

    /// <summary>A day's booked time in <paramref name="room"/>: whole, else its hours alone.</summary>
    private string HoursIn(TimeSpan booked, double room) => Fitting(StrongCaption, room, ScheduleWords.Length(Strings.Current, booked), CardWords.Hours(Strings.Current, booked));

    /// <summary>[S-21836] The hours over every column where each stands whole over its own, else today's alone, which has its neighbours' room.</summary>
    private void Hours(CardPanel panel, GraphBox box, IReadOnlyList<DateOnly> days, IReadOnlyList<IReadOnlyList<DayItem>> items, IReadOnlyList<TimeSpan> booked)
    {
        var today = Today;
        var column = box.Width / 7;

        // Whether they stand is asked of the longest a working day says, never of this week's hours: paging changes no part.
        string[] longest = [ScheduleWords.Length(Strings.Current, CardWords.LongDay), Str.Schedule_AllDay.Text(), CalendarStr.Calendar_Free.Text()];
        var all = longest.All(s => _ruler.Wide(s, StrongCaption) + FamilySpace.S1 <= column);
        for (var i = 0; i < days.Count; i++)
        {
            if (!all && days[i] != today)
            {
                continue;
            }

            var (left, right) = Day(box, i);
            var spare = all ? 1 : Math.Min(20, Math.Min(left, box.X + box.Width - right + FamilySpace.Inset));
            var room = right - left + (2 * spare);
            var said = booked[i] > TimeSpan.Zero ? HoursIn(booked[i], room)
                : WholeDay(items[i]) is not null ? Str.Schedule_AllDay.Text() : CalendarStr.Calendar_Free.Text();
            var role = days[i] < today ? ColourRole.TextTertiary : days[i] == today ? ColourRole.TextPrimary : ColourRole.TextSecondary;
            panel.Stand(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(said, role, days[i] == today)), left - spare, box.Y, room, box.Height);
        }
    }

    /// <summary>[S-21836] The columns on their rails: each day's booked time by calendar from the foot up; a day of something that lasts it whole tinted in its colour.</summary>
    private void Columns(CardPanel panel, GraphBox box, double bar, IReadOnlyList<DateOnly> days, IReadOnlyList<IReadOnlyList<DayItem>> items, IReadOnlyList<TimeSpan> booked)
    {
        var today = Today;
        var most = booked.Max();
        var radius = Math.Min(FamilyShape.Stroke, bar / 4);
        for (var i = 0; i < days.Count; i++)
        {
            var (left, right) = Day(box, i);
            var x = Math.Round(((left + right) / 2) - (bar / 2));
            var shade = days[i] < today ? PastShade : 1;
            if (WholeDay(items[i]) is { } entry)
            {
                var colour = MarkOf(new DayItem(entry, null), ShowColors);
                panel.Stand(Bar(colour, FamilyShape.Wash, radius), x, box.Y, bar, box.Height);
                panel.Stand(Bar(colour, PastShade, 0), x, box.Y + box.Height - FamilyShape.Stroke, bar, FamilyShape.Stroke);
            }
            else
            {
                panel.Stand(Bar(Family.Brush(ColourRole.Subtle), 1, radius), x, box.Y, bar, box.Height);
            }

            if (booked[i] <= TimeSpan.Zero)
            {
                continue;
            }

            var sources = BusyTime.BookedBySource(Events, days[i], TimeZoneInfo.Local);
            var high = Math.Max(2, Math.Round(box.Height * booked[i].TotalMinutes / most.TotalMinutes));
            var parts = BookedMark.Split(high, [.. sources.Select(s => s.Time)]);
            foreach (var (index, from, length) in parts)
            {
                panel.Stand(Bar(SourceBrush(sources[index].Source), shade, radius), x, box.Y + box.Height - from - length, bar, length);
            }
        }
    }
}
