using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Schedule;

/// <summary>[S-21872] Which fact of an event a text of its row is.</summary>
public enum EventPart
{
    Start,
    End,
    Length,
    Name,

    /// <summary>Behind the name in a row of one line: "in 18m".</summary>
    Also,

    /// <summary>The second line: when, what it runs into, where.</summary>
    Facts,

    /// <summary>The third line: who.</summary>
    Who,

    /// <summary>The place in a column of its own.</summary>
    Place,
}

/// <summary>[S-21872] A stretch of a row's text in one colour and weight.</summary>
public readonly record struct EventPiece(string Text, ColourRole Role, bool Strong = false);

/// <summary>[S-21872] One text of a row and where it stands.</summary>
/// <param name="Box">Its box, from the row's top left, in whole DIPs.</param>
/// <param name="AtEnd">It stands at its box's right end.</param>
/// <param name="Lines">How many lines it may take; the last ends in an ellipsis.</param>
/// <param name="Struck">Struck through: a declined event's name.</param>
public sealed record EventText(EventPart Part, GraphBox Box, TypeStep Step, IReadOnlyList<EventPiece> Pieces, bool AtEnd = false, int Lines = 1, bool Struck = false)
{
    /// <summary>The whole text.</summary>
    public string Text => string.Concat(Pieces.Select(p => p.Text));
}

/// <summary>[S-21872] A row's parts in its box; an empty box is not drawn.</summary>
public sealed record EventRowFit(IReadOnlyList<EventText> Texts, GraphBox Bar, GraphBox Join)
{
    /// <summary>The text of <paramref name="part"/>, or null where the row does not say it.</summary>
    public EventText? Of(EventPart part) => Texts.FirstOrDefault(t => t.Part == part);
}

/// <summary>
/// [S-21872] Where an event's facts stand in a row: the time column, the calendar's colour 2 wide, the name and its facts, the length and Join at
/// the right, 12 clear at both sides. The height says how many lines it has (30 one, 40 two, 60 three); the width what stands beside them:
/// under 180 the time goes over the name, from 360 the length stands at the right, from 600 the place has a column of its own. Pure:
/// <c>wide</c> measures a text on a step.
/// </summary>
public static class EventRowLayout
{
    /// <summary>The heights of a row of one, two and three lines, and of the quiet line (an entry of whole days under a picture, free time).</summary>
    public static double Compact => CardForms.Of(30);

    public static double Dense => CardForms.Of(40);

    public static double Regular => CardForms.Of(60);

    public static double QuietLine => CardForms.Of(20);

    /// <summary>The widths at which a row says more: a time column, a length under the end and Join in a row of three lines, the length at the right and Join in every row, the place in a column.</summary>
    public static double TimesFrom => CardForms.Of(180);

    public static double JoinFrom => CardForms.Of(260);

    public static double EndFrom => CardForms.Of(360);

    public static double PlaceFrom => CardForms.Of(600);

    /// <summary>Join's least width and its height; a longer word makes it wider.</summary>
    public const double JoinWidth = 40, JoinHeight = FamilyShape.LineButton;

    /// <summary>The time column's least width, and what stands round the colour bar: 4 before it, 8 after.</summary>
    private const double LeastTimes = 40, BarBefore = FamilySpace.S1, BarWide = FamilyShape.Stroke, BarAfter = FamilySpace.S2;

    /// <summary>How much of the text's width the name has where the place stands in a column after it.</summary>
    private const double PlaceShare = 0.55;

    /// <summary>The Caption step in the strong weight: "in 18m".</summary>
    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>[S-21873] The time column's width in this language and on this clock, the same in every row: "11:00" takes 40, "11:00 AM" 60.</summary>
    public static double TimeColumn(Locale locale, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var widest = Math.Max(
            wide(LocaleFormat.Time(locale, new TimeOnly(10, 0)), FamilyType.Body),
            wide(LocaleFormat.Time(locale, new TimeOnly(20, 0)), FamilyType.Body));
        return Math.Max(CardForms.Of(LeastTimes), Math.Ceiling(widest / 10) * 10);
    }

    /// <summary>Where a row's text starts after a time column <paramref name="times"/> wide: a list's free time and its other quiet lines stand there too.</summary>
    public static double TextStart(double times, bool bare = false) => CardForms.Side(bare) + times + BarBefore + BarWide + BarAfter;

    /// <summary>[S-21872] The parts of <paramref name="row"/> in <paramref name="width"/> by <paramref name="height"/>, its time column <paramref name="times"/> wide.</summary>
    /// <param name="join">Whether the list has Join at all.</param>
    /// <param name="bare">On a transparent card: no inset at the sides.</param>
    public static EventRowFit Of(EventRow row, double width, double height, double times, Func<string, TypeStep, double> wide, bool join = true, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(wide);
        var side = CardForms.Side(bare);
        if (width < TimesFrom)
        {
            return Narrow(row, width, height, side, wide);
        }

        return row.AllDay ? Whole(row, width, height, times, side, bare, wide) : Timed(row, width, height, times, side, bare, join, wide);
    }

    private static double Body => Math.Ceiling(FamilyType.Body.LineHeight);

    private static double Caption => Math.Ceiling(FamilyType.Caption.LineHeight);

    private static ColourRole Main(EventRow row) => row.Quiet ? ColourRole.TextTertiary : ColourRole.TextPrimary;

    private static ColourRole Second(EventRow row) => row.Quiet ? ColourRole.TextTertiary : ColourRole.TextSecondary;

    private static TypeStep NameStep(EventRow row) => row.Next ? FamilyType.BodyStrong : FamilyType.Body;

    private static EventText Plain(EventPart part, GraphBox box, TypeStep step, string text, ColourRole role, bool atEnd = false, int lines = 1, bool struck = false)
        => new(part, box, step, [new EventPiece(text, role, step.SemiBold)], atEnd, lines, struck);

    private static EventRowFit Timed(EventRow row, double width, double height, double times, double side, bool bare, bool join, Func<string, TypeStep, double> wide)
    {
        var texts = new List<EventText>();
        var x = TextStart(times, bare);
        var end = width - side;
        var three = height >= Regular;
        var two = !three && height >= Dense;
        var ends = width >= EndFrom;

        // Under 360 a row of three lines keeps the name's whole line: Join stands beside the two lines of facts.
        var joins = join && row.Joins && (ends || (three && width >= JoinFrom));
        var button = joins ? Math.Max(CardForms.Of(JoinWidth), Math.Ceiling(wide(Strings.Get(Strings.Current, Str.Schedule_Join), FamilyType.Caption)) + (2 * FamilySpace.S2)) : 0;
        var tall = CardForms.Of(JoinHeight);
        var clear = joins ? button + FamilySpace.ColumnGap : 0;
        var name = three ? CardForms.Of(4) : two ? CardForms.Of(2) : CardForms.Middle(height, Body);
        var second = three ? CardForms.Of(24) : CardForms.Of(22);
        var third = CardForms.Of(40);

        texts.Add(Plain(EventPart.Start, new GraphBox(side, name, times, Body), FamilyType.Body, row.Start, Main(row)));
        if (two || three)
        {
            Add(texts, Plain(EventPart.End, new GraphBox(side, second, times, Caption), FamilyType.Caption, row.End, Second(row)));
        }

        if (three && width >= JoinFrom)
        {
            // It may reach to the bar: "1h 30m" is wider than the clock over it in some languages.
            Add(texts, Plain(EventPart.Length, new GraphBox(side, third, times + BarBefore, Caption), FamilyType.Caption, row.Length, ColourRole.TextTertiary));
        }

        // What stands at the right end of the name's line.
        var last = end - (ends || !three ? clear : 0);
        if (ends && !three)
        {
            // One line has the one place: what runs into another, how long until, how long.
            var clash = height < Dense && row.Clash.Length > 0;
            var soon = height < Dense && !clash && row.Soon.Length > 0;
            var said = clash ? Str.Schedule_OverlapsShort.Text() : soon ? row.Soon : row.Length;
            if (said.Length > 0)
            {
                var needs = Math.Ceiling(wide(said, soon ? CaptionStrong : FamilyType.Caption));
                var top = name + CardForms.Middle(Body, Caption);
                var role = clash ? ColourRole.Caution : soon ? ColourRole.TextPrimary : Second(row);
                texts.Add(new EventText(EventPart.Length, new GraphBox(last - needs, top, needs, Caption), FamilyType.Caption, [new EventPiece(said, role, soon)], AtEnd: true));
                last -= needs + FamilySpace.ColumnGap;
            }
        }

        var step = NameStep(row);
        var needed = Math.Ceiling(wide(row.Name, step));
        var stop = last;
        var apart = width >= PlaceFrom && row.Places.Count > 0;
        if (apart)
        {
            stop = PlaceApart(texts, row, x, end, last, name, wide);
        }

        if (!two && !three && !ends)
        {
            stop = Also(texts, row, x, stop, name, needed, wide);
        }

        var folds = three && width < JoinFrom && needed > last - x;
        texts.Add(Plain(EventPart.Name, new GraphBox(x, folds ? CardForms.Of(2) : name, Math.Max(0, stop - x), folds ? 2 * Body : Body), step, row.Name, Main(row), lines: folds ? 2 : 1, struck: row.Declined));

        if (two || three)
        {
            var room = (apart ? stop : end - clear) - x;
            var facts = new GraphBox(x, second, room, Caption);
            if (folds)
            {
                Add(texts, Facts(row, new GraphBox(x, CardForms.Of(42), room, Caption), room, wide, who: false));
            }
            else if (apart)
            {
                // The place has its own column: the lines under the name say who, then which calendar.
                Add(texts, Facts(row with { Places = [] }, facts, room, wide, who: true));
                if (three && (row.Organizer.Length > 0 || row.Soon.Length > 0 || row.Clash.Length > 0))
                {
                    Add(texts, Plain(EventPart.Who, new GraphBox(x, third, room, Caption), FamilyType.Caption, row.Calendar, Second(row)));
                }
            }
            else
            {
                Add(texts, Facts(row, facts, room, wide, who: two));
                if (three)
                {
                    Add(texts, Who(row, new GraphBox(x, third, room, Caption), room, wide));
                }
            }
        }

        var bar = three ? new GraphBox(side + times + BarBefore, CardForms.Of(6), BarWide, height - CardForms.Of(12))
            : two ? new GraphBox(side + times + BarBefore, CardForms.Of(5), BarWide, height - CardForms.Of(10))
            : new GraphBox(side + times + BarBefore, CardForms.Middle(height, CardForms.Of(16)), BarWide, CardForms.Of(16));
        var joinTop = three && !ends ? CardForms.Of(28) : CardForms.Middle(height, tall);
        return new EventRowFit(texts, bar, joins ? new GraphBox(end - button, joinTop, button, tall) : default);
    }

    /// <summary>From 600 the place in a column on the name's line, as a mail's text has one. Answers where what stands before it stops.</summary>
    private static double PlaceApart(List<EventText> texts, EventRow row, double x, double end, double last, double top, Func<string, TypeStep, double> wide)
    {
        // From the row's own end: every row of a list has its place at the same x, with a button or without.
        var column = x + Math.Round((end - x) * PlaceShare);
        var room = last - column;
        var where = First(row.Places, room, wide) is { Length: > 0 } fits ? fits : row.Places[^1];
        texts.Add(Plain(EventPart.Place, new GraphBox(column, top + CardForms.Middle(Body, Caption), room, Caption), FamilyType.Caption, where, Second(row)));
        return column - FamilySpace.ColumnGap;
    }

    /// <summary>A row of one line: behind the name "in 18m", where it stands whole. Answers where the name stops.</summary>
    private static double Also(List<EventText> texts, EventRow row, double x, double stop, double top, double needed, Func<string, TypeStep, double> wide)
    {
        if (row.Soon.Length == 0)
        {
            return stop;
        }

        var needs = Math.Ceiling(wide(row.Soon, CaptionStrong));
        var at = x + needed + FamilySpace.S2;
        if (at + needs > stop)
        {
            return stop;
        }

        texts.Add(new EventText(EventPart.Also, new GraphBox(at, top + CardForms.Middle(Body, Caption), needs, Caption), FamilyType.Caption, [new EventPiece(row.Soon, ColourRole.TextPrimary, Strong: true)]));
        return at - FamilySpace.S2;
    }

    /// <summary>The second line: how long until or how long left, what it runs into, else where; with <paramref name="who"/> (no third line) also who.</summary>
    private static EventText? Facts(EventRow row, GraphBox box, double room, Func<string, TypeStep, double> wide, bool who)
    {
        var pieces = new List<EventPiece>();
        if (row.Soon.Length > 0)
        {
            pieces.Add(new EventPiece(row.Soon, ColourRole.TextPrimary, Strong: true));
            var left = room - wide(row.Soon, CaptionStrong) - wide(ScheduleWords.Dot, FamilyType.Caption);
            if (First(Wheres(row, who), left, wide) is { Length: > 0 } where)
            {
                pieces.Add(new EventPiece(ScheduleWords.Dot + where, Second(row)));
            }
        }
        else if (row.Clash.Length > 0)
        {
            pieces.AddRange(ClashOf(row, room, wide));
        }
        else
        {
            var places = Wheres(row, who);
            var said = First(places, room, wide);
            said = said.Length > 0 ? said : places.Count > 0 ? places[^1] : row.Calendar;
            if (said.Length > 0)
            {
                pieces.Add(new EventPiece(said, Second(row)));
            }
        }

        return pieces.Count == 0 ? null : new EventText(EventPart.Facts, box, FamilyType.Caption, pieces);
    }

    /// <summary>The third line: who, and what the second line had no room or place for; a calendar's name where nobody is named, never twice.</summary>
    private static EventText? Who(EventRow row, GraphBox box, double room, Func<string, TypeStep, double> wide)
    {
        if (row.Clash.Length > 0 && row.Soon.Length > 0)
        {
            return new EventText(EventPart.Who, box, FamilyType.Caption, ClashOf(row, room, wide));
        }

        string said;
        if (row.Clash.Length > 0)
        {
            var places = Wheres(row, who: true);
            said = First(places, room, wide) is { Length: > 0 } fits ? fits : places.Count > 0 ? places[^1] : row.Calendar;
        }
        else
        {
            said = row.Organizer.Length > 0 ? row.Organizer : row.Places.Count > 0 || row.Soon.Length > 0 ? row.Calendar : string.Empty;
        }

        return said.Length == 0 ? null : Plain(EventPart.Who, box, FamilyType.Caption, said, Second(row));
    }

    /// <summary>"Overlaps Northwind status call", or where that does not fit "Overlaps 14:00".</summary>
    private static IReadOnlyList<EventPiece> ClashOf(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        var word = Str.Schedule_Overlaps.Text();
        var named = wide($"{word} {row.Clash}", FamilyType.Caption) <= room;
        return [new EventPiece(word, ColourRole.Caution), new EventPiece($" {(named ? row.Clash : row.ClashStart)}", ColourRole.TextSecondary)];
    }

    /// <summary>The place's wordings, the longest first; with <paramref name="who"/> the whole place and the organiser before them, and the organiser alone where there is no place.</summary>
    private static IReadOnlyList<string> Wheres(EventRow row, bool who)
        => !who || row.Organizer.Length == 0 ? row.Places
            : row.Places.Count == 0 ? [row.Organizer]
            : [row.Places[0] + ScheduleWords.Dot + row.Organizer, .. row.Places];

    private static string First(IReadOnlyList<string> wordings, double room, Func<string, TypeStep, double> wide)
        => wordings.FirstOrDefault(w => wide(w, FamilyType.Caption) <= room) ?? string.Empty;

    /// <summary>An entry of whole days, or a birthday: one line in the middle of its row, "all day" in the time column where it fits, else the bar at the inset.</summary>
    private static EventRowFit Whole(EventRow row, double width, double height, double times, double side, bool bare, Func<string, TypeStep, double> wide)
    {
        var step = height < Compact ? FamilyType.Caption : FamilyType.Body;
        var line = Math.Ceiling(step.LineHeight);
        var texts = new List<EventText>();
        var timed = width >= JoinFrom || height >= Compact;
        var word = Str.Schedule_AllDay.Text();
        if (timed && wide(word, FamilyType.Caption) <= times + BarBefore)
        {
            texts.Add(Plain(EventPart.Start, new GraphBox(side, CardForms.Middle(height, Caption), times + BarBefore, Caption), FamilyType.Caption, word, Second(row)));
        }

        // In a list its text starts where every item's does; the small quiet line under a picture stands at the inset on a narrow card.
        var bar = timed ? side + times + BarBefore : side;
        var x = timed ? TextStart(times, bare) : side + BarWide + BarAfter;

        // It has no place to say: the second line is its last day's, whole, or a long name's.
        var room = Math.Max(0, width - side - x);
        var both = row.Until.Length > 0 ? row.Name + ScheduleWords.Dot + row.Until : row.Name;
        var one = wide(both, step) <= room;
        var folds = !one && height >= 2 * line && wide(row.Name, step) > room;
        var under = !one && !folds && height >= line + Caption && row.Until.Length > 0 && wide(row.Until, FamilyType.Caption) <= room;
        var tops = CardForms.Middle(height, folds ? 2 * line : under ? line + Caption : line);
        if (under)
        {
            texts.Add(Plain(EventPart.Facts, new GraphBox(x, tops + line, room, Caption), FamilyType.Caption, row.Until, Second(row)));
        }

        texts.Add(Plain(EventPart.Name, new GraphBox(x, tops, room, (folds ? 2 : 1) * line), step, one ? both : row.Name, Second(row), lines: folds ? 2 : 1, struck: row.Declined));
        var tall = height < Compact ? height - CardForms.Of(6) : CardForms.Of(16);
        return new EventRowFit(texts, new GraphBox(bar, CardForms.Middle(height, tall), BarWide, tall), default);
    }

    /// <summary>A column under 180 wide: the colour bar at the inset, the time over the name; a row of one line the name alone.</summary>
    private static EventRowFit Narrow(EventRow row, double width, double height, double side, Func<string, TypeStep, double> wide)
    {
        var x = side + BarWide + BarAfter;
        var room = Math.Max(0, width - side - x);

        // A time is never cut: how long until, else the range, else the start, else the name alone.
        var soon = row.Soon.Length > 0 && wide(row.Soon, CaptionStrong) <= room;
        var when = row.AllDay || height < Dense ? string.Empty
            : soon ? row.Soon
            : First([row.Range, row.Start], room, wide);
        var texts = new List<EventText>();
        if (when.Length == 0)
        {
            var step = height < Compact ? FamilyType.Caption : NameStep(row);
            var line = Math.Ceiling(step.LineHeight);
            texts.Add(Plain(EventPart.Name, new GraphBox(x, CardForms.Middle(height, line), room, line), step, row.Name, row.AllDay ? Second(row) : Main(row), struck: row.Declined));
        }
        else
        {
            var lines = Math.Clamp((int)Math.Floor((height - Caption - CardForms.Of(4)) / Caption), 1, 3);
            var top = CardForms.Middle(height, (1 + lines) * Caption);
            texts.Add(soon
                ? new EventText(EventPart.Facts, new GraphBox(x, top, room, Caption), FamilyType.Caption, [new EventPiece(when, ColourRole.TextPrimary, Strong: true)])
                : Plain(EventPart.Start, new GraphBox(x, top, room, Caption), FamilyType.Caption, when, Second(row)));
            texts.Add(Plain(EventPart.Name, new GraphBox(x, top + Caption, room, lines * Caption), row.Next ? CaptionStrong : FamilyType.Caption, row.Name, Main(row), lines: lines, struck: row.Declined));
        }

        var tall = Math.Max(CardForms.Of(14), height - CardForms.Of(12));
        return new EventRowFit(texts, new GraphBox(side, CardForms.Middle(height, tall), BarWide, tall), default);
    }

    private static void Add(List<EventText> texts, EventText? text)
    {
        if (text is { Text.Length: > 0 })
        {
            texts.Add(text);
        }
    }
}
