using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-22930] [S-21835] The year: small months whose days are coloured where something lasts them whole, and in one line over them the next trip,
/// holiday or birthday. Where each stands is <see cref="YearCard"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    /// <summary>[S-22930] Draw the year into <paramref name="room"/>, the body inside its margins.</summary>
    private void DrawYear(CardPanel panel, GraphBox room)
    {
        var card = YearCard.Of(room, _config is CalendarYearConfig { DrawsNumbers: true });
        var coming = YearsDays();

        // A year gone by says what it ended on.
        var gone = coming.Next is null && _anchor.Year < Today.Year && coming.Earlier.Count > 0;
        ComingItem? lead = gone ? coming.Earlier[0] : coming.Next;
        if (card.Months is not null)
        {
            DrawMonths(panel, card);
        }

        if (card.Next is not { } next)
        {
            return;
        }

        if (card.Months is not null)
        {
            // [S-22931] When, then what: "Tomorrow  Weekend in the mountains, Dec 26 – 27".
            var when = Headline(lead, gone);
            var line = Line(FamilyType.Body, PartSide.Start, 1, new Said(when, Strong: true));
            var left = next.Width - _ruler.Wide(when, FamilyType.BodyStrong) - FamilySpace.S2;
            if (lead is { } item && left >= 40 * Unit)
            {
                line.Inlines.Add(Family.Run(FamilyType.Caption, ColourRole.TextSecondary, "  " + Named(DatedName(item, left), FamilyType.Caption, left)));
            }

            panel.Stand(line, next with { Height = FamilyType.Body.LineHeight });
            return;
        }

        // A card too small for a month: how far off, over its name where two lines stand.
        var small = FamilyType.Caption.LineHeight;
        var two = lead is not null && next.Height >= 2 * small && next.Width >= 60 * Unit;
        var top = next.Y + Math.Max(0, (next.Height - (two ? 2 : 1) * small) / 2);
        var part = new CardPart<YearPart>(YearPart.When, new GraphBox(next.X, top, next.Width, small), FamilyType.Caption, two ? PartSide.Start : PartSide.Middle, 1);
        Say(panel, part, WhenWords(lead, gone, part));
        if (two)
        {
            var under = part with { Part = YearPart.Name, Box = part.Box with { Y = top + small } };
            Say(panel, under, new Said(Named(NameOf(lead!.Value), FamilyType.Caption, next.Width), ColourRole.TextSecondary));
        }
    }

    /// <summary>[S-21830] What the year on view holds round today: this year's days and what comes after it, another year's its own.</summary>
    private ComingDays YearsDays()
    {
        var today = Today;
        if (_anchor.Year == today.Year)
        {
            return ComingRules.Of(Events, Birthdays, today);
        }

        var (first, last) = Range();
        var own = Events.Where(e => e.AllDay && e.EndDay > first && e.FirstDay <= last);
        return ComingRules.Of(own, _anchor.Year == today.Year + 1 ? Birthdays : [], today, Math.Max(0, last.DayNumber - today.DayNumber));
    }

    /// <summary>[S-22931] A name with its days in one line: the days whole, else the first of them, else the name alone; never a cut date.</summary>
    private string DatedName(ComingItem item, double room)
    {
        foreach (var days in new[] { ComingRules.Dates(Strings.Current, item), LocaleFormat.Date(Strings.Current, item.First, DateStyle.MonthDayShort) })
        {
            var said = $"{NameOf(item)}, {days.Replace(' ', '\u00A0')}";
            if (_ruler.Wide(said, FamilyType.Caption) <= room)
            {
                return said;
            }
        }

        return NameOf(item);
    }

    private string Headline(ComingItem? lead, bool gone)
        => lead is not { } item ? CalendarStr.Calendar_NothingPlanned.Text()
            : ComingRules.Headline(gone ? ComingRules.Ago(Strings.Current, item, Today) : WhenOf(item));

    /// <summary>[S-21831] How far off, as much of it as its place holds: "In 3 days", "in <b>3 days</b>", "3 days", "3d".</summary>
    private Said[] WhenWords(ComingItem? lead, bool gone, CardPart<YearPart> part)
    {
        var step = part.Step!.Value;
        var strong = step with { SemiBold = true };
        var room = part.Box.Width;
        if (lead is not { } item)
        {
            return [new Said(Fitting(strong, room, CalendarStr.Calendar_NothingPlanned.Text(), ComingRules.Headline(CalendarStr.Calendar_Free.Text()), Number(Today.Day)), Strong: true)];
        }

        var headline = Headline(lead, gone);
        if (step != FamilyType.Caption)
        {
            return [new Said(headline, Strong: true)];
        }

        var off = item.First.DayNumber - Today.DayNumber;
        var said = gone ? headline : WhenOf(item);
        if (off < 2 || gone)
        {
            // The least box says the unit with its figure, "1d", and where that does not stand today's date; what is on now is "now".
            var far = gone ? Today.DayNumber - item.Last.DayNumber : off;
            return [new Said(far <= 0 ? Fitting(strong, room, said, Str.Schedule_Now.Text()) : Fitting(strong, room, said, CalendarStr.Calendar_DaysShort.Format(("count", Number(far))), Number(Today.Day)), Strong: true)];
        }

        var days = Str.Schedule_Days.Plural(off);
        return room >= 52 * Unit && _ruler.Wide(said, strong) <= room
            ? Figured(said, off < ScheduleWords.WeeksFrom ? days : said)
            : [new Said(Fitting(strong, room, days, CalendarStr.Calendar_DaysShort.Format(("count", Number(off))), Number(Today.Day)), Strong: true)];
    }

    /// <summary>[S-21835] The small months, whole lines of them, today's the last of those shown where not all twelve stand.</summary>
    private void DrawMonths(CardPanel panel, YearCard card)
    {
        var today = Today;
        var year = _anchor.Year;
        var byDay = CalendarFit.ByDay(Events, Birthdays, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), TimeZoneInfo.Local);
        var from = YearCard.From(card.Shown, year == today.Year ? today.Month : null);
        for (var i = 0; i < card.Shown; i++)
        {
            var month = from + i;
            var (x, y) = card.At(i, (CalendarFit.MiniMonth(year, month, _config.EffectiveWeekStart).ToList().FindLastIndex(d => d is not null) / 7) + 1);
            (x, y) = (Math.Round(x), Math.Round(y));
            if (card.Named)
            {
                var current = year == today.Year && month == today.Month;
                panel.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(LocaleFormat.MonthName(Strings.Current, month, NameWidth.Short), current ? ColourRole.TextPrimary : ColourRole.TextSecondary, current)),
                    x, y, 7 * card.Pitch, FamilyType.Caption.LineHeight);
                y += Math.Round(CardForms.Of(YearCard.Name));
            }

            if (card.Written)
            {
                Numbers(panel, year, month, x, y, Math.Floor(card.Pitch), byDay);
            }
            else
            {
                Squares(panel, year, month, x, y, card.Pitch * YearCard.Square, card.Pitch * (1 - YearCard.Square), byDay);
            }
        }
    }

    /// <summary>[S-21835] A small month with its days' numbers under the weekday letters: what lasts whole days a stripe under its number, today in its round.</summary>
    private void Numbers(CardPanel panel, int year, int month, double x, double y, double side, IReadOnlyDictionary<DateOnly, IReadOnlyList<DayItem>> byDay)
    {
        var today = Today;
        var stripe = CalendarSizing.WholeLine(FamilyShape.Stroke, XamlRoot?.RasterizationScale ?? 1);
        var order = CalendarRules.WeekdayOrder(_config.EffectiveWeekStart);
        for (var c = 0; c < 7; c++)
        {
            panel.Stand(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(WeekdayText(order[c], WeekdayLabel.Narrow), ColourRole.TextTertiary)), x + (c * side), y, side, side);
        }

        var cells = CalendarFit.MiniMonth(year, month, _config.EffectiveWeekStart);
        for (var i = 0; i < cells.Count; i++)
        {
            if (cells[i] is not { } day)
            {
                continue;
            }

            var items = byDay.TryGetValue(day, out var held) ? held : [];
            var (left, top) = (x + (i % 7 * side), y + side + (i / 7 * side));
            var entry = WholeDay(items);
            panel.Stand(DayTarget(day, items, lit: day != today), left, top, side, side);
            if (day == today)
            {
                panel.Stand(EchoDay(new Border
                {
                    Child = Line(FamilyType.Caption, PartSide.Middle, 1, new Said(Number(day.Day), ColourRole.TextOnAccent, true)),
                    Background = Accent(),
                    CornerRadius = Family.Round(side, side),
                    IsHitTestVisible = false,
                }, day), left, top, side, side);
                continue;
            }

            var quiet = day.Year < today.Year || day < today;
            panel.Stand(EchoDay(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(Number(day.Day), quiet ? ColourRole.TextTertiary : ColourRole.TextPrimary, entry is not null)), day), left, top, side, side);
            if (entry is not null || (day > today && items.Any(b => b.IsBirthday)))
            {
                var fill = entry is not null ? MarkOf(new DayItem(entry, null), ShowColors) : Family.Brush(ColourRole.TextSecondary);
                panel.Stand(EchoDay(Bar(fill, quiet ? PastShade : 1, 0), day), left, top + side - stripe, side, stripe);
            }
        }
    }
}
