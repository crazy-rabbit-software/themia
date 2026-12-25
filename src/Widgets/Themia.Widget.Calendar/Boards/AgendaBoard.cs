using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-21895] The agenda where no list has room: how long until the next event, then its time, then its name. From 100 by 50 on it is its list. Pure.
/// </summary>
public static class AgendaBoard
{
    /// <summary>[S-21895] Whether a body of this size is the list's.</summary>
    public static bool Lists(double width, double height) => width >= BoardSheet.Of(100) && height >= EventEntryLayout.Tall;

    /// <summary>[S-21895] The board in a body <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        if (facts.Next is not { } next)
        {
            Nothing(sheet, facts, width, height);
            return sheet.Parts;
        }

        var row = EventRows.Of(next, facts.Scope, next);
        var when = ScheduleWords.When(facts.Locale, next, facts.Scope.Now, facts.Scope.Zone);
        var side = FamilySpace.Inset;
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
        else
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

        return sheet.Parts;
    }

    /// <summary>Nothing with a time to come: in fewer words that nothing comes. With no entry at all the view says it as every widget does (the message).</summary>
    private static void Nothing(BoardSheet sheet, BoardFacts facts, double width, double height)
    {
        var none = CalendarStr.Calendar_NoUpcoming.Text(facts.Locale);
        var brief = Strings.Get(facts.Locale, Str.Message_Nothing);
        var nought = LocaleFormat.Integer(facts.Locale, 0);
        var inside = width - (2 * FamilySpace.Inset);
        if (width >= BoardSheet.Of(100) && height >= BoardSheet.Of(40) && facts.Wide(none, BoardWords.Strong) > inside)
        {
            // On two lines between the insets before it comes nearer to the sides than every other word does.
            sheet.Text(FamilySpace.Inset, (height / 2) - BoardSheet.Caption, inside, FamilyType.Caption, [new EventPiece(none, ColourRole.TextSecondary)], BoardAlign.Centre, lines: 2);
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

    /// <summary>[S-22901] What the title bar says beside the day the list starts with: how long until the next event, or how long the running one still takes.</summary>
    public static string Phrase(BoardFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Next is not { } next)
        {
            return string.Empty;
        }

        return next.Start <= facts.Scope.Now
            ? Strings.Format(facts.Locale, Str.Schedule_Left, ("count", ScheduleWords.Length(facts.Locale, ScheduleWords.Until(next.End, facts.Scope.Now))))
            : ScheduleWords.When(facts.Locale, next, facts.Scope.Now, facts.Scope.Zone);
    }
}
