using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
/// [S-21834] [S-21835] The year: how far off the next trip, holiday or birthday is, over small months whose days are coloured where something
/// lasts them whole; beside them in a wide card what comes after it and what is over. Where each part stands is <see cref="YearCard"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    private YearCard YearOf(double width, double height, double band)
    {
        var card = YearCard.Of(width, height, band, _config is CalendarYearConfig { DrawsNumbers: true });
        return _corner is { } mark && CalendarBar.Beside(card.Parts, mark) is { } beside ? card with { Parts = beside } : card;
    }

    private void DrawYear(CardPanel panel, double width, double height, double band)
    {
        var (locale, today) = (Strings.Current, Today);
        var card = YearOf(width, height, band);
        var coming = YearsDays();

        // A year gone by leads with what it ended on.
        var gone = coming.Next is null && _anchor.Year < today.Year && coming.Earlier.Count > 0;
        ComingItem? lead = gone ? coming.Earlier[0] : coming.Next;
        var earlier = gone ? [.. coming.Earlier.Skip(1)] : coming.Earlier;
        var parts = card.Parts.Select(p => p.Part).ToHashSet();
        foreach (var part in card.Parts)
        {
            var room = part.Box.Width;
            switch (part.Part)
            {
                case YearPart.When:
                    Say(panel, part, WhenWords(lead, gone, part));
                    break;

                case YearPart.Name when lead is null && LeftOnBar:
                    break;

                case YearPart.Name:
                    // One line says the days before the name: a smaller card says them too.
                    var oneLine = height < 48 * Unit;
                    var dated = !parts.Contains(YearPart.Dates) && !oneLine;
                    var name = lead is not { } item ? LeftInYear()
                        : dated ? DatedName(item, room, part.Lines)
                        : parts.Contains(YearPart.Dates) ? NameOf(item)
                        : Fitting(part.Step!.Value, room, NamedWith(item, ComingRules.Dates(locale, item)), NamedWith(item, FirstDay(item)), FirstDay(item));
                    // Without a colour before it the name starts at the edge.
                    var bare = lead is null && parts.Contains(YearPart.Bar);
                    var named = !bare ? part : part with { Box = part.Box with { X = FamilySpace.Inset, Width = room + part.Box.X - FamilySpace.Inset } };
                    name = part.Lines > 1 ? name : Named(name, part.Step!.Value, named.Box.Width);
                    Say(panel, named, new Said(name, part.Step == FamilyType.Body ? ColourRole.TextPrimary : ColourRole.TextSecondary));
                    break;

                case YearPart.Dates:
                    // A date that does not stand whole is not said.
                    if (lead is { } days && _ruler.Wide(FirstDay(days), FamilyType.Caption) <= room)
                    {
                        // Under a name that takes fewer lines than it may the days come right after it.
                        var over = card.Parts.FirstOrDefault(p => p.Part == YearPart.Name);
                        var said = CardWords.Lines(NameOf(days), over.Box.Width, t => _ruler.Wide(t, FamilyType.Caption));
                        var under = over.Lines > 1 && said < over.Lines
                            ? part with { Box = part.Box with { Y = over.Box.Y + (said * FamilyType.Caption.LineHeight) } } : part;
                        Say(panel, under, new Said(Fitting(FamilyType.Caption, room, ComingRules.Dates(locale, days), FirstDay(days)), parts.Contains(YearPart.Name) ? ColourRole.TextPrimary : ColourRole.TextSecondary));
                    }

                    break;

                case YearPart.Bar:
                    if (lead is { } marked)
                    {
                        panel.Stand(Bar(MarkOf(marked.Item, ShowColors), 1), part.Box);
                    }

                    break;

                case YearPart.Line:
                    var when = Headline(lead, gone);
                    var rest = lead is { } l ? NameOf(l) : LeftOnBar ? string.Empty : LeftInYear();
                    var left = room - _ruler.Wide(when, FamilyType.BodyStrong) - 8;
                    if (lead is { } spoken)
                    {
                        rest = DatedName(spoken, left, 1);
                    }

                    rest = Named(rest, FamilyType.Caption, left);
                    var line = Line(FamilyType.Body, PartSide.Start, 1, new Said(when, Strong: true));
                    line.Inlines.Add(Family.Run(FamilyType.Caption, ColourRole.TextSecondary, "  " + rest));
                    panel.Stand(line, part.Box);
                    break;

                case YearPart.Months:
                    DrawMonths(panel, part.Box, card);
                    break;

                case YearPart.List:
                    var all = ComingLines(room, (CalendarStr.Calendar_AfterThat.Text(), coming.After), (CalendarStr.Calendar_Earlier.Text(), earlier));
                    if (all.Count > 0)
                    {
                        List(panel, part.Box, all);
                    }

                    break;

                case YearPart.Rows:
                    var rows = coming.After.Count > 0 ? coming.After : gone ? earlier : [];
                    if (rows.Count > 0)
                    {
                        List(panel, part.Box, ComingLines(room, (null, rows)));
                    }

                    break;
            }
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

    /// <summary>[S-21831] A name with its days in <paramref name="lines"/> lines: the days whole, else the first of them, else the name alone; never a cut date.</summary>
    private string DatedName(ComingItem item, double room, int lines)
    {
        var name = NameOf(item);
        foreach (var days in new[] { ComingRules.Dates(Strings.Current, item), FirstDay(item) })
        {
            var said = NamedWith(item, days);
            if (_ruler.Wide(name, FamilyType.Caption) <= room * lines && CardWords.Lines(said, room, t => _ruler.Wide(t, FamilyType.Caption)) <= lines && (lines > 1 || _ruler.Wide(said, FamilyType.Caption) <= room))
            {
                return said;
            }
        }

        return name;
    }

    private static string NamedWith(ComingItem item, string days) => $"{NameOf(item)}, {days.Replace(' ', '\u00A0')}";

    private static string FirstDay(ComingItem item) => LocaleFormat.Date(Strings.Current, item.First, DateStyle.MonthDayShort);

    /// <summary>[S-21827] The title bar says the days left in the year.</summary>
    private bool LeftOnBar => _shape.Form == CalendarForm.Headed && Head.Phrase is not null;

    private string LeftInYear()
        => _anchor.Year == Today.Year
            ? CalendarStr.Calendar_LeftIn.Format(("left", CalendarStr.Calendar_DaysLeft.Plural(WeekOfYear.DaysLeft(Today))), ("year", Number(Today.Year)))
            : string.Empty;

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
    private void DrawMonths(CardPanel panel, GraphBox box, YearCard card)
    {
        var today = Today;
        var year = _anchor.Year;
        var byDay = CalendarFit.ByDay(Events, Birthdays, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31), TimeZoneInfo.Local);
        var block = card.Block;
        var from = YearCard.From(card.Shown, year == today.Year ? today.Month : null);
        var (side, gap) = (Math.Round(block.Day * Unit), Math.Round(block.Gap * Unit));
        for (var i = 0; i < card.Shown; i++)
        {
            var month = from + i;
            var x = Math.Round(box.X + (i % card.Columns * block.PitchX * Unit));
            var y = Math.Round(box.Y + (i / card.Columns * block.PitchY * Unit));
            var current = year == today.Year && month == today.Month;
            panel.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(LocaleFormat.MonthName(Strings.Current, month, NameWidth.Short), current ? ColourRole.TextPrimary : ColourRole.TextSecondary, current)),
                x, y, block.Width * Unit, FamilyType.Caption.LineHeight);
            if (block.Written)
            {
                Numbers(panel, year, month, x, y + Math.Round(18 * Unit), side, byDay);
            }
            else
            {
                Squares(panel, year, month, x, y + Math.Round(block.Under * Unit), side, gap, byDay);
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
                panel.Stand(new Border
                {
                    Child = Line(FamilyType.Caption, PartSide.Middle, 1, new Said(Number(day.Day), ColourRole.TextOnAccent, true)),
                    Background = Accent(),
                    CornerRadius = Family.Round(side, side),
                    IsHitTestVisible = false,
                }, left, top, side, side);
                continue;
            }

            var quiet = day.Year < today.Year || day < today;
            panel.Stand(Line(FamilyType.Caption, PartSide.Middle, 1, new Said(Number(day.Day), quiet ? ColourRole.TextTertiary : ColourRole.TextPrimary, entry is not null)), left, top, side, side);
            if (entry is not null || (day > today && items.Any(b => b.IsBirthday)))
            {
                var fill = entry is not null ? MarkOf(new DayItem(entry, null), ShowColors) : Family.Brush(ColourRole.TextSecondary);
                panel.Stand(Bar(fill, quiet ? PastShade : 1, 0), left, top + side - stripe, side, stripe);
            }
        }
    }
}
