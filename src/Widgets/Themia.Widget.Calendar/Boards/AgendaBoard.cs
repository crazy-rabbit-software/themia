using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-21895] The agenda where no list has room: how long until the next event, then its time, then its name. From 180 by 90 it is its list. Pure.
/// </summary>
public static class AgendaBoard
{
    /// <summary>[S-21895] Whether a body of this size is the list's.</summary>
    public static bool Lists(double width, double height) => width >= BoardSheet.Of(180) && height >= BoardSheet.Of(90);

    /// <summary>[S-21895] The board in a body <paramref name="width"/> by <paramref name="height"/>; <paramref name="lines"/>: the agenda's own.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, IReadOnlyList<EventLine> lines, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(lines);
        var sheet = new BoardSheet();
        if (facts.Next is not { } next)
        {
            Nothing(sheet, facts, lines, width, height);
            return sheet.Parts;
        }

        var row = EventRows.Of(next, facts.Scope, next);
        var when = ScheduleWords.When(facts.Locale, next, facts.Scope.Now, facts.Scope.Zone);
        var side = BoardSheet.Side;
        var room = width - (2 * side);
        var body = BoardSheet.LineOf(FamilyType.Body);
        var caption = BoardSheet.Caption;
        if (height < BoardSheet.Of(30) || (width < BoardSheet.Of(100) && height < BoardSheet.Of(48)) || width < BoardSheet.Of(40))
        {
            var number = Short(facts, next);
            if (facts.Wide(Bare(facts, next, width), BoardWords.Least) > width)
            {
                // No countdown stands whole there, and without its unit it would be another one: the event's colour says that something comes.
                sheet.Add(new BoardFill(new GraphBox((width / 2) - 1, (height - BoardSheet.Of(16)) / 2, 2, BoardSheet.Of(16)), BoardPaint.Calendar, Colour: row.Colour, Radius: 1));
                return sheet.Parts;
            }

            BoardWords.Centre(sheet, width, height, facts, (when, number), (number, number), (Bare(facts, next, width), Bare(facts, next, width)));
        }
        else if (width < BoardSheet.Of(100))
        {
            var top = Math.Round((height - body - caption) / 2);
            var inner = width - FamilySpace.S1;
            if (facts.Wide(row.Start, FamilyType.BodyStrong) > inner)
            {
                // "11:00 AM" where only "11:00" would stand: how long until says it all.
                BoardWords.Centre(sheet, width, height, facts, (when, Short(facts, next)), (Short(facts, next), Short(facts, next)));
                return sheet.Parts;
            }

            var second = BoardWords.Pick([when, Short(facts, next)], FamilyType.Caption, inner, facts.Wide) ?? Bare(facts, next, inner);
            sheet.Text(FamilySpace.S1 / 2, top, inner, FamilyType.BodyStrong, row.Start, align: BoardAlign.Centre);
            sheet.Text(FamilySpace.S1 / 2, top + body, inner, FamilyType.Caption, second, ColourRole.TextSecondary, BoardAlign.Centre);
        }
        else if (height < BoardSheet.Of(48))
        {
            var wide = facts.Wide(when, BoardWords.Strong);
            var shows = wide + BoardSheet.Of(60) <= room;
            if (!shows)
            {
                // No room for both on one line: how long until, which every smaller card says, and the name on a line under it.
                if (height < BoardSheet.Of(40))
                {
                    BoardWords.Centre(sheet, width, height, facts, (when, when), (Short(facts, next), Short(facts, next)));
                    return sheet.Parts;
                }

                var over = Math.Round((height / 2) - caption);
                sheet.Text(side, over, room, BoardWords.Strong, [new EventPiece(BoardWords.Pick([when], BoardWords.Strong, room, facts.Wide) ?? Short(facts, next), ColourRole.TextPrimary, true)]);
                sheet.Text(side, over + caption, room, FamilyType.Caption, [new EventPiece(row.Name, ColourRole.TextSecondary)], opens: next);
                return sheet.Parts;
            }

            sheet.Add(new BoardFill(new GraphBox(side, (height - BoardSheet.Of(16)) / 2, 2, BoardSheet.Of(16)), BoardPaint.Calendar, Colour: row.Colour, Radius: 1));
            sheet.Text(side + FamilySpace.S2, (height - body) / 2, room - wide - (2 * FamilySpace.S2), FamilyType.Body, [new EventPiece(row.Name, ColourRole.TextPrimary)], opens: next);
            sheet.Text(width - side - wide, (height - caption) / 2, wide, BoardWords.Strong, [new EventPiece(when, ColourRole.TextPrimary, true)], BoardAlign.End);
        }
        else if (width >= BoardSheet.Of(180))
        {
            var high = EventRowLayout.Regular <= height ? EventRowLayout.Regular : EventRowLayout.Dense;
            sheet.Add(new BoardRow(new GraphBox(0, (height - high) / 2, width, high), row, Joins: true, Folds: true));
        }
        else if (height < BoardSheet.Of(90))
        {
            var start = facts.Wide(row.Start, FamilyType.BodyStrong);
            var both = facts.Wide(when, BoardWords.Strong) + start + FamilySpace.S2 <= room;

            // Where how long until has no room beside the time it stands under it, as in the tile; in the lowest card all three are small.
            var first = both || height >= body + (2 * caption) ? body : caption;
            var heads = both ? first : first + caption;
            var named = Math.Clamp((int)Math.Floor((height - heads) / caption), 1, 2);
            var top = Math.Round((height - heads - (named * caption)) / 2);
            sheet.Text(side, top, both ? start : room, first < body ? BoardWords.Strong : FamilyType.BodyStrong, row.Start);
            if (both)
            {
                sheet.Text(side + start + FamilySpace.S2, top + ((body - caption) / 2), room - start - FamilySpace.S2, BoardWords.Strong, [new EventPiece(when, ColourRole.TextPrimary, true)]);
            }
            else
            {
                sheet.Text(side, top + first, room, BoardWords.Strong, [new EventPiece(BoardWords.Pick([when], BoardWords.Strong, room, facts.Wide) ?? Short(facts, next), ColourRole.TextPrimary, true)]);
            }

            sheet.Text(side, top + heads, room, FamilyType.Caption, [new EventPiece(row.Name, ColourRole.TextSecondary)], lines: named, opens: next);
        }
        else
        {
            Tile(sheet, facts, lines, row, when, width, height);
        }

        return sheet.Parts;
    }

    /// <summary>A column of 100 to 179: the next event as a tile, from 200 high what follows it as rows.</summary>
    private static void Tile(BoardSheet sheet, BoardFacts facts, IReadOnlyList<EventLine> lines, EventRow row, string when, double width, double height)
    {
        var (side, caption) = (BoardSheet.Side, BoardSheet.Caption);
        var room = width - (2 * side);

        // Beside the mark of a failed sync "11:00 AM" is small where it would touch it, and "11:00" at the least.
        var clear = facts.Marked ? BoardSheet.Mark(width).X - side - FamilySpace.S1 : room;
        var (start, step) = facts.Wide(row.Start, FamilyType.BodyStrong) <= clear ? (row.Start, FamilyType.BodyStrong)
            : facts.Wide(row.Start, BoardWords.Strong) <= clear ? (row.Start, BoardWords.Strong)
            : (row.Brief, FamilyType.BodyStrong);
        sheet.Text(side, BoardSheet.Of(8) + ((BoardSheet.LineOf(FamilyType.Body) - BoardSheet.LineOf(step)) / 2), room, step, start);
        sheet.Text(side, BoardSheet.Of(28), room, BoardWords.Strong, [new EventPiece(when, ColourRole.TextPrimary, true)]);
        var named = Math.Clamp((int)Math.Floor((height - BoardSheet.Of(44) - FamilySpace.S1) / caption), 1, 3);
        named = Math.Min(named, (int)Math.Max(1, Math.Ceiling(facts.Wide(row.Name, FamilyType.Caption) * 1.2 / Math.Max(1, room))));
        sheet.Text(side, BoardSheet.Of(44), room, FamilyType.Caption, [new EventPiece(row.Name, ColourRole.TextSecondary)], lines: named, opens: row.Event);
        if (height < BoardSheet.Of(200))
        {
            return;
        }

        var after = lines.SkipWhile(l => l.Row is not { Next: true }).Skip(1).ToList();
        var top = BoardSheet.Of(44) + (named * caption) + FamilySpace.S1;
        BoardRows.Lay(sheet, facts, after, 0, new GraphBox(0, top, width, height - top - FamilySpace.S1), l => BoardRows.HeightOf(l, width, EventRowLayout.Dense, EventRowLayout.Regular));
    }

    /// <summary>Nothing with a time to come: the first entry of whole days, else in fewer words that nothing comes. With no entry at all the view says it as every widget does (the message).</summary>
    private static void Nothing(BoardSheet sheet, BoardFacts facts, IReadOnlyList<EventLine> lines, double width, double height)
    {
        var none = CalendarStr.Calendar_NoUpcoming.Text(facts.Locale);
        var brief = Strings.Get(facts.Locale, Str.Message_Nothing);
        var nought = LocaleFormat.Integer(facts.Locale, 0);
        if (width >= BoardSheet.Of(180) && height >= BoardSheet.Of(48) && lines.FirstOrDefault(l => l.IsItem) is { } first)
        {
            var step = FamilyType.Body;
            var y = Math.Round((height - BoardSheet.LineOf(step) - EventRowLayout.QuietLine) / 2);
            sheet.Text(BoardSheet.Side, y, width - (2 * BoardSheet.Side), step, LocaleFormat.Date(facts.Locale, first.Day, DateStyle.WeekdayMonthDayShort), ColourRole.TextSecondary);
            sheet.Add(new BoardRow(new GraphBox(0, y + BoardSheet.LineOf(step), width, EventRowLayout.QuietLine), first.Row!, Joins: false));
            return;
        }

        var inside = width - (2 * BoardSheet.Side);
        if (width >= BoardSheet.Of(100) && height >= BoardSheet.Of(40) && facts.Wide(none, BoardWords.Strong) > inside)
        {
            // On two lines between the insets before it comes nearer to the sides than every other word does.
            sheet.Text(BoardSheet.Side, (height / 2) - BoardSheet.Caption, inside, FamilyType.Caption, [new EventPiece(none, ColourRole.TextSecondary)], BoardAlign.Centre, lines: 2);
            return;
        }

        BoardWords.Centre(sheet, width, height, facts, (none, string.Empty), (brief, string.Empty), (nought, nought));
    }

    /// <summary>How long until it starts in one unit: "18m", "2h", "3d"; "now".</summary>
    private static string Short(BoardFacts facts, CalendarEvent next)
    {
        var until = ScheduleWords.Until(next.Start, facts.Scope.Now);
        return until <= TimeSpan.Zero ? Strings.Get(facts.Locale, Str.Schedule_Now) : BoardWords.Hours(facts.Locale, until);
    }

    /// <summary>The countdown in 20: "18′", "2h", "3d"; "now", or "0′" where the word has no room.</summary>
    private static string Bare(BoardFacts facts, CalendarEvent next, double room)
    {
        var until = ScheduleWords.Until(next.Start, facts.Scope.Now);
        if (until <= TimeSpan.Zero)
        {
            var now = Strings.Get(facts.Locale, Str.Schedule_Now);
            return facts.Wide(now, BoardWords.Strong) <= room ? now : Strings.Format(facts.Locale, Str.Timers_Short_Minutes, ("minutes", LocaleFormat.Integer(facts.Locale, 0)));
        }

        return until < TimeSpan.FromDays(1) ? ShortSpan.One(facts.Locale, until) : BoardWords.Hours(facts.Locale, until);
    }

    /// <summary>[S-21896] What the title bar says beside the agenda's day: "4 left · 2h 45m" of today.</summary>
    public static IReadOnlyList<EventPiece> Figure(BoardFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var left = BusyTime.Left(facts.Events, facts.Today, facts.Today, facts.Scope.Now, facts.Scope.Zone);
        if (left.Count == 0)
        {
            return [];
        }

        return
        [
            new EventPiece(ScheduleWords.Left(facts.Locale, left.Count), ColourRole.TextPrimary, Strong: true),
            new EventPiece(ScheduleWords.Dot + ScheduleWords.Length(facts.Locale, left.Time), ColourRole.TextSecondary),
        ];
    }
}
