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

    /// <summary>How long; at the right of a row of one line the one fact it has room for: how long until, what it runs into, how long.</summary>
    Length,
    Name,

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

/// <summary>[S-21872] The widths, of the card a row stands in, at which a part comes to the right of the name.</summary>
/// <param name="Times">The time column, in a row of two or three lines: before it the time stands over the name. One line has it from 180.</param>
/// <param name="Join">Join, in a row of three lines, beside the name, the facts under both.</param>
/// <param name="JoinLow">Join in a row of two lines, where the held facts stand whole beside it too: a button never takes the room of a fact. One line has it from there as well, so a higher row has all a lower one has.</param>
/// <param name="Soon">How long until, in a row of one line (the others say it under the name).</param>
/// <param name="Said">What it runs into or how long it is, in a row of one line.</param>
/// <param name="Length">How long it is, in a row of two lines.</param>
/// <param name="Place">The place in a column of its own, where the held one stands whole.</param>
public readonly record struct EventRowArrivals(double Times, double Join, double JoinLow, double Soon, double Said, double Length, double Place);

/// <summary>
/// [S-21872] Where an event's facts stand in a row: the time column, the calendar's colour 2 wide, the name and its facts, the length and Join at
/// the right, 12 clear at both sides. The height says how many lines it has (30 one, 40 two, 60 three); the width what stands beside them:
/// the time goes over the name until both stand beside each other, and Join, how long until, the length and the place come one after the other as the row widens
/// (<see cref="Arrivals"/>). What a row shows is decided by its width and height alone, never by how long a text of it is. Only the name may end in an
/// ellipsis (<see cref="Cut"/>), on one line; a line of facts leaves its last part out until the rest fits, and is gone where none does.
/// Pure: <c>wide</c> measures a text on a step.
/// </summary>
public static class EventRowLayout
{
    /// <summary>The heights of a row of one, two and three lines, and of the quiet line (an entry of whole days under a picture, free time).</summary>
    public static double Compact => CardForms.Of(30);

    public static double Dense => CardForms.Of(40);

    public static double Regular => CardForms.Of(60);

    public static double QuietLine => CardForms.Of(20);

    /// <summary>The widths at which a row says more: a time, in one line its column; no more a folding name under its time; the place in a column at the least.</summary>
    public static double TimesFrom => CardForms.Of(180);

    public static double JoinFrom => CardForms.Of(260);

    public static double PlaceFrom => CardForms.Of(600);

    /// <summary>
    /// [S-21872] The held measure: a name as wide as this one (26 characters, the next event's step) stands whole beside every part of its row, so no
    /// part arrives before there is room for both. A longer name ends in an ellipsis. It is the longest with which Join stands in a row of three
    /// lines 300 wide on the 24 hour clock: 167 there, 169 at the most.
    /// </summary>
    public const string HeldName = "Design review of the draft";

    /// <summary>
    /// [S-21872] The held measure where the name stands with its time alone, no part at its right: a name as wide as this one (29 characters) is whole
    /// there, so the time takes its column, and with it the half of the day, only from the width that holds both.
    /// </summary>
    public const string HeldAlone = "Design review: new onboarding";

    /// <summary>[S-21872] The held measure of a place: one as wide as this stands whole in the column of its own. A longer one stays under the name.</summary>
    public const string HeldPlace = "Room 4.12 · Microsoft Teams";

    /// <summary>What the line under a held name says of an event under way: "Now, 45m left · Microsoft Teams".</summary>
    private static string HeldFacts => Strings.Format(Strings.Current, Str.Schedule_NowLeft, ("time", ScheduleWords.Length(Strings.Current, new TimeSpan(0, 45, 0))));

    /// <summary>The longest line of facts that stands whole beside Join in a row of two lines: "Now, 1h 45m left · Room 4.12 · Microsoft Teams · Ana Silva".</summary>
    private static string HeldLine => HeldPlace + ScheduleWords.Dot + "Ana Silva";

    /// <summary>The widths at which the parts arrive beside a time column <paramref name="times"/> wide, in this language.</summary>
    public static EventRowArrivals Arrivals(double times, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var most = ScheduleWords.Length(Strings.Current, new TimeSpan(23, 45, 0));
        var held = Math.Ceiling(wide(HeldName, FamilyType.BodyStrong)) + Slack;
        double Room(string text, TypeStep step) => Math.Ceiling(wide(text, step)) + Slack + FamilySpace.ColumnGap;
        var start = TextStart(Loose(times));
        var join = start + held + FamilySpace.ColumnGap + JoinLeast(wide) + CardForms.Side(false);
        var soon = join + Room(Strings.Format(Strings.Current, Str.Schedule_NowLeft, ("time", most)), CaptionStrong);
        var length = join + Room(most, FamilyType.Caption);
        var said = Math.Max(soon, join + Room(Str.Schedule_OverlapsShort.Text(), FamilyType.Caption));
        var beside = JoinLeast(wide) + FamilySpace.ColumnGap + Room(most, FamilyType.Caption) + Math.Ceiling(wide(HeldPlace, FamilyType.Caption)) + Slack + 1;
        var place = start + Math.Ceiling(Math.Max((held + FamilySpace.ColumnGap + 1) / PlaceShare, beside / (1 - PlaceShare))) + CardForms.Side(false);
        var line = Math.Ceiling(wide(Strings.Format(Strings.Current, Str.Schedule_NowLeft, ("time", ScheduleWords.Length(Strings.Current, new TimeSpan(1, 45, 0)))), CaptionStrong))
            + Math.Ceiling(wide(ScheduleWords.Dot + HeldLine, FamilyType.Caption)) + (2 * Slack);
        var low = start + Math.Max(held, line) + FamilySpace.ColumnGap + JoinLeast(wide) + CardForms.Side(false);
        var under = Math.Ceiling(wide(HeldFacts, CaptionStrong)) + Math.Ceiling(wide(ScheduleWords.Dot + HeldPlace.Split(ScheduleWords.Dot)[^1], FamilyType.Caption)) + (2 * Slack);
        return new EventRowArrivals(Math.Max(Alone(times, wide), start + under + CardForms.Side(false)), join, Math.Max(low, soon), soon, Math.Max(said, length), length, Math.Max(PlaceFrom, Math.Max(Math.Max(place, low), Math.Max(said, length))));
    }

    /// <summary>The width from which a name of the held measure stands whole beside its time alone.</summary>
    private static double Alone(double times, Func<string, TypeStep, double> wide)
        => TextStart(times) + Math.Ceiling(wide(HeldAlone, FamilyType.BodyStrong)) + Slack + CardForms.Side(false);

    /// <summary>Join's width: the same in every row.</summary>
    public static double JoinLeast(Func<string, TypeStep, double> wide)
        => Math.Max(CardForms.Of(JoinWidth), Math.Ceiling(wide(Strings.Get(Strings.Current, Str.Schedule_Join), FamilyType.Caption)) + (2 * FamilySpace.S2));

    /// <summary>Join's least width and its height; a longer word makes it wider.</summary>
    public const double JoinWidth = 40, JoinHeight = FamilyShape.LineButton;

    /// <summary>The time column's least width, and what stands round the colour bar: 4 before it, 8 after. A time that fills its column has 3 more before the bar where the name has the room, so the bar has 8 on both sides.</summary>
    private const double LeastTimes = 40, BarBefore = FamilySpace.S1, BarWide = FamilyShape.Stroke, BarAfter = FamilySpace.S2, More = 3;

    /// <summary>How much of the text's width the name has where the place stands in a column after it.</summary>
    private const double PlaceShare = 0.55;

    /// <summary>What a measured width may be short of the drawn one.</summary>
    private const double Slack = 1;

    private const string Ellipsis = "…", Hyphens = "-\u2010\u2011\u2012\u2013\u2014";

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

    /// <summary>The column of a row with room to spare: a time that fills it, on the 12-hour clock, stands as far from the colour bar as the name does.</summary>
    private static double Loose(double times) => times > CardForms.Of(LeastTimes) ? times + More : times;

    /// <summary>The column of a row of one line too narrow for a held name beside the whole time: "11:00" of "11:00 AM", and "all day".</summary>
    private static double Brief(double times, Func<string, TypeStep, double> wide)
        => Math.Min(times, Math.Max(Math.Max(CardForms.Of(LeastTimes), Math.Ceiling(wide("00:00", FamilyType.Body))), Math.Ceiling(wide(Str.Schedule_AllDay.Text(), FamilyType.Caption))));

    /// <summary>The time column of a row in a card <paramref name="card"/> wide, by its width and height alone: the rows of a list have their names at one x.</summary>
    private static double Column(double card, double height, double times, Func<string, TypeStep, double> wide)
        => height < Dense && card < Alone(times, wide) ? Brief(times, wide) : card >= Alone(Loose(times), wide) ? Loose(times) : times;

    /// <summary>Where a row's text starts after a time column <paramref name="times"/> wide: a list's free time and its other quiet lines stand there too.</summary>
    public static double TextStart(double times, bool bare = false) => CardForms.Side(bare) + times + BarBefore + BarWide + BarAfter;

    /// <summary>Where the text of a row <paramref name="width"/> by <paramref name="height"/> starts: after its time column, or after the bar where the time stands over the name.</summary>
    public static double TextStart(double width, double height, double times, Func<string, TypeStep, double> wide)
        => Columned(width, height, times, wide) ? TextStart(Column(width, height, times, wide)) : CardForms.Side(false) + BarWide + BarAfter;

    /// <summary>Whether a row in a card <paramref name="card"/> wide has a time column: one line from 180, more where a held name stands beside it.</summary>
    private static bool Columned(double card, double height, double times, Func<string, TypeStep, double> wide)
        => card >= (height >= Dense ? Arrivals(times, wide).Times : TimesFrom);

    /// <summary>[S-21872] The parts of <paramref name="row"/> in <paramref name="width"/> by <paramref name="height"/>, its time column <paramref name="times"/> wide.</summary>
    /// <param name="join">Whether the list has Join at all.</param>
    /// <param name="folds">
    /// The one event a card is about, or the rows of a narrow card that has room under them, and no list's: in a box of three lines a long name
    /// takes a second line where no line holds it, and Join comes where it stands beside a name of the held measure; under 260 wide the time stands over the name, which then has the whole
    /// width. In a box of one line, from 260 wide, it says how long until whatever its name: that is what the card has the line for. Of an entry of whole
    /// days: the rows beside it have their time over the name.
    /// </param>
    /// <param name="bare">In a box without the insets (an item of a list keeps its own; a transparent card has none): what it says is a card's as wide as the box and both insets.</param>
    public static EventRowFit Of(EventRow row, double width, double height, double times, Func<string, TypeStep, double> wide, bool join = true, bool bare = false, bool folds = false)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(wide);
        var side = CardForms.Side(bare);
        var card = width + (2 * (CardForms.Side(false) - side));
        var columned = Columned(card, height, times, wide);
        var over = folds && !row.AllDay && height >= Regular && !columned;
        if (card < TimesFrom || (over && (card < JoinFrom || !Fits(row.Name, NameStep(row), width - (2 * side) - BarWide - BarAfter, wide))))
        {
            return Narrow(row, width, height, side, card >= TimesFrom, wide);
        }

        if (!columned)
        {
            return Stacked(row, width, height, side, wide);
        }

        var from = Arrivals(times, wide);

        // The one line about a card's next event says how long until whatever its name, so the whole time waits for the room of all three.
        var beside = folds && height < Dense && card >= JoinFrom && row.Soon.Length > 0 ? Math.Ceiling(wide(row.Soon, CaptionStrong)) + Slack + FamilySpace.ColumnGap : 0;
        times = Column(card - beside, height, times, wide);
        return row.AllDay ? Whole(row, width, card, height, times, side, bare, folds, wide) : Timed(row, width, card, height, times, from, side, bare, join, folds, wide);
    }

    private static double Body => Math.Ceiling(FamilyType.Body.LineHeight);

    private static double Caption => Math.Ceiling(FamilyType.Caption.LineHeight);

    private static ColourRole Main(EventRow row) => row.Quiet ? ColourRole.TextTertiary : ColourRole.TextPrimary;

    private static ColourRole Second(EventRow row) => row.Quiet ? ColourRole.TextTertiary : ColourRole.TextSecondary;

    private static TypeStep NameStep(EventRow row) => row.Next ? FamilyType.BodyStrong : FamilyType.Body;

    private static EventText Plain(EventPart part, GraphBox box, TypeStep step, string text, ColourRole role, bool atEnd = false, int lines = 1, bool struck = false)
        => new(part, box, step, [new EventPiece(text, role, step.SemiBold)], atEnd, lines, struck);

    private static EventRowFit Timed(EventRow row, double width, double card, double height, double times, EventRowArrivals from, double side, bool bare, bool join, bool folds, Func<string, TypeStep, double> wide)
    {
        var texts = new List<EventText>();
        var x = TextStart(times, bare);
        var end = width - side;
        var three = height >= Regular;
        var two = !three && height >= Dense;
        var one = !three && !two;

        // [S-21872] By the row's width alone: rows of one list have the same parts, however long their names are.
        var over = join && row.Joins && card >= (three ? from.Join : from.JoinLow);
        var step = NameStep(row);
        var low = false;
        if (over)
        {
            var (shows, under) = Stands(row, end - JoinLeast(wide) - FamilySpace.ColumnGap - x, three, wide);

            // A card's one event has two lines for a name that not even the whole line holds, and Join beside those.
            (over, low) = folds ? (true, under && Fits(row.Name, step, end - x, wide)) : (shows, under);
        }

        var button = over ? JoinLeast(wide) : 0;
        var facing = end - (low ? button + FamilySpace.ColumnGap : 0) - x;
        if (over && three && !Full(row, facing, wide) && Full(row.WithoutService, facing, wide))
        {
            // The button says what the service's name says.
            row = row.WithoutService;
        }

        var tall = CardForms.Of(JoinHeight);
        var clear = over && !low ? button + FamilySpace.ColumnGap : 0;
        var name = three ? CardForms.Of(4) : two ? CardForms.Of(2) : CardForms.Middle(height, Body);
        var second = three ? CardForms.Of(26) : CardForms.Of(22);
        var third = CardForms.Of(42);

        texts.Add(Plain(EventPart.Start, new GraphBox(side, name, times, Body), FamilyType.Body, Fits(row.Start, FamilyType.Body, times + Slack, wide) ? row.Start : row.Brief, Main(row)));
        if (two || three)
        {
            Add(texts, Plain(EventPart.End, new GraphBox(side, second, times, Caption), FamilyType.Caption, row.End, Second(row)));
        }

        if (three && card >= JoinFrom)
        {
            // It may reach to the bar: "1h 30m" is wider than the clock over it in some languages.
            var length = Fits(row.Length, FamilyType.Caption, times + BarBefore, wide) ? row.Length : string.Empty;
            Add(texts, Plain(EventPart.Length, new GraphBox(side, third, times + BarBefore, Caption), FamilyType.Caption, length, ColourRole.TextTertiary));
        }

        // What stands at the right end of the name's line.
        var last = end - clear;
        var stop = last;
        var middle = name + CardForms.Middle(Body, Caption);
        var soon = one && row.Soon.Length > 0;
        var clash = one && !soon && row.Clash.Length > 0;
        if (card >= (soon ? folds ? JoinFrom : from.Soon : one ? from.Said : two ? from.Length : double.PositiveInfinity))
        {
            // One line has the one place: how long until, what it runs into, how long. A length and how long until leave before the name is cut; that it
            // overlaps stays, and how long until on the one line about a card's own event.
            var said = soon ? row.Soon : clash ? Str.Schedule_OverlapsShort.Text() : row.Length;
            var needs = Math.Ceiling(wide(said, soon ? CaptionStrong : FamilyType.Caption)) + Slack;
            if (said.Length > 0 && (clash || (soon && folds) || Fits(row.Name, step, last - needs - FamilySpace.ColumnGap - x, wide)))
            {
                var role = soon ? ColourRole.TextPrimary : clash ? ColourRole.Caution : Second(row);
                texts.Add(new EventText(EventPart.Length, new GraphBox(last - needs, middle, needs, Caption), FamilyType.Caption, [new EventPiece(said, role, soon)], AtEnd: true));
                stop = last - needs - FamilySpace.ColumnGap;
            }
        }

        var column = x + Math.Round((end - x) * PlaceShare);
        // The place leaves its column before the name is cut: the line under the name says it, where there is one.
        var where = card >= from.Place && Fits(row.Name, step, column - FamilySpace.ColumnGap - x, wide) ? First(row.Places, stop - column, wide) : string.Empty;
        if (!one && row.Places.Count > 0 && where != row.Places[0])
        {
            // Longer than the held place: the line under the name says it whole.
            where = string.Empty;
        }

        var apart = where.Length > 0;
        if (apart)
        {
            // From the row's own end: every row of a list has its place at the same x, with a button or without.
            texts.Add(Plain(EventPart.Place, new GraphBox(column, middle, stop - column, Caption), FamilyType.Caption, where, Second(row)));
            stop = column - FamilySpace.ColumnGap;
        }

        var line = Math.Max(0, stop - x);
        var both = folds && three && !Fits(row.Name, step, line, wide);
        texts.Add(Plain(EventPart.Name, new GraphBox(x, both ? CardForms.Of(2) : name, line, both ? 2 * Body : Body), step, both ? row.Name : Cut(row.Name, step, line, wide), Main(row), lines: both ? 2 : 1, struck: row.Declined));

        if (two || three)
        {
            // In three lines Join stands beside the name alone, or beside the lines under it.
            var room = (apart ? stop : two ? last : low ? end - button - FamilySpace.ColumnGap : end) - x;
            var facts = new GraphBox(x, second, room, Caption);
            if (both)
            {
                Add(texts, Facts(apart ? row with { Places = [] } : row, new GraphBox(x, third, room, Caption), room, wide, who: true, shorter: true));
            }
            else if (apart)
            {
                // The place has its own column: the lines under the name say who, then which calendar.
                Add(texts, Facts(row with { Places = [] }, facts, room, wide, who: true));
                if (three && row.Soon.Length > 0 && row.Clash.Length > 0)
                {
                    Add(texts, new EventText(EventPart.Who, new GraphBox(x, third, room, Caption), FamilyType.Caption, ClashOf(row, room, wide)));
                }
                else if (three && (row.Organizer.Length > 0 || row.Soon.Length > 0 || row.Clash.Length > 0))
                {
                    Add(texts, Plain(EventPart.Who, new GraphBox(x, third, room, Caption), FamilyType.Caption, First(row.Clash.Length > 0 && row.Organizer.Length > 0 ? [row.Organizer, row.Calendar] : [row.Calendar], room, wide), Second(row)));
                }
            }
            else
            {
                var under = Facts(row, facts, room, wide, who: two || (row.Soon.Length > 0 && row.Clash.Length > 0));
                Add(texts, under);
                if (three)
                {
                    Add(texts, Who(row, new GraphBox(x, third, room, Caption), room, wide, placed: under?.Pieces.Count > 1));
                }
            }
        }

        var bar = three ? new GraphBox(side + times + BarBefore, CardForms.Of(6), BarWide, height - CardForms.Of(12))
            : two ? new GraphBox(side + times + BarBefore, CardForms.Of(5), BarWide, height - CardForms.Of(10))
            : new GraphBox(side + times + BarBefore, CardForms.Middle(height, CardForms.Of(16)), BarWide, CardForms.Of(16));
        var joinTop = low ? CardForms.Of(30) : three ? CardForms.Of(2) : CardForms.Middle(height, tall);
        return new EventRowFit(texts, bar, over ? new GraphBox(end - button, joinTop, button, tall) : default);
    }

    /// <summary>
    /// Whether a row has Join, and under its name, with <paramref name="room"/> beside the button. Only where it would cut the name it goes under it, at the
    /// end of the facts where those stand whole beside it, without the service's name if need be, or leaves. A list decides by its first row with a
    /// link: where that one has none no row has, and where that one has it under the name so has every other, or none.
    /// </summary>
    private static (bool Shows, bool Low) Stands(EventRow row, double room, bool three, Func<string, TypeStep, double> wide)
    {
        var beside = Fits(row.Name, NameStep(row), room, wide);
        var under = three && (Full(row, room, wide) || Full(row.WithoutService, room, wide));
        var lead = row.Lead is { } first ? Stands(first, room, three, wide) : (Shows: true, Low: false);
        return !lead.Shows ? (false, false)
            : lead.Low ? (under, under)
            : beside ? (true, false)
            : (under, under);
    }

    /// <summary>Whether both lines of facts of a row of three lines say in <paramref name="room"/> all they ever say.</summary>
    private static bool Full(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        string Said(double within)
        {
            var under = Facts(row, default, within, wide, who: row.Soon.Length > 0 && row.Clash.Length > 0);
            return under?.Text + "|" + Who(row, default, within, wide, placed: under?.Pieces.Count > 1)?.Text;
        }

        return Said(room) == Said(double.PositiveInfinity);
    }

    /// <summary>The second line: how long until or how long left, what it runs into, else where; with <paramref name="who"/> (no third line) also who.</summary>
    /// <param name="shorter">There is no other line: who stands behind the place's shorter wording before the whole place stands.</param>
    private static EventText? Facts(EventRow row, GraphBox box, double room, Func<string, TypeStep, double> wide, bool who, bool shorter = false)
    {
        var places = Wheres(row, who).ToList();
        if (shorter && row.Places.Count > 1 && row.Organizer.Length > 0)
        {
            places.Insert(1, row.Places[^1] + ScheduleWords.Dot + row.Organizer);
        }

        var pieces = new List<EventPiece>();
        if (row.Soon.Length > 0 && Fits(row.Soon, CaptionStrong, room, wide))
        {
            pieces.Add(new EventPiece(row.Soon, ColourRole.TextPrimary, Strong: true));
            var left = room - wide(row.Soon, CaptionStrong) - Slack;
            if (First([.. places.Select(w => ScheduleWords.Dot + w)], left, wide) is { Length: > 0 } where)
            {
                pieces.Add(new EventPiece(where, Second(row)));
            }
        }
        else if (row.Clash.Length > 0)
        {
            pieces.AddRange(ClashOf(row, room, wide));
        }
        else if (First([.. places, row.Calendar], room, wide) is { Length: > 0 } said)
        {
            pieces.Add(new EventPiece(said, Second(row)));
        }

        return pieces.Count == 0 ? null : new EventText(EventPart.Facts, box, FamilyType.Caption, pieces);
    }

    /// <summary>The third line: who, and what the second line had no room or place for; a calendar's name where nobody is named, never twice.</summary>
    private static EventText? Who(EventRow row, GraphBox box, double room, Func<string, TypeStep, double> wide, bool placed)
    {
        if (row.Clash.Length > 0 && row.Soon.Length > 0)
        {
            return new EventText(EventPart.Who, box, FamilyType.Caption, ClashOf(row, room, wide));
        }

        IReadOnlyList<string> wordings = row.Clash.Length > 0 || (row.Soon.Length > 0 && !placed && row.Places.Count > 0) ? [.. Wheres(row, who: true), row.Calendar]
            : row.Organizer.Length > 0 ? [row.Organizer]
            : row.Places.Count > 0 || row.Soon.Length > 0 ? [row.Calendar]
            : [];
        return First(wordings, room, wide) is { Length: > 0 } said ? Plain(EventPart.Who, box, FamilyType.Caption, said, Second(row)) : null;
    }

    /// <summary>"Overlaps Northwind status call", where that does not fit "Overlaps 14:00", and "overlaps" at the least.</summary>
    private static IReadOnlyList<EventPiece> ClashOf(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        var word = Str.Schedule_Overlaps.Text();
        foreach (var other in new[] { row.Clash, row.ClashStart })
        {
            if (Fits($"{word} {other}", FamilyType.Caption, room - Slack, wide))
            {
                return [new EventPiece(word, ColourRole.Caution), new EventPiece($" {other}", ColourRole.TextSecondary)];
            }
        }

        return Str.Schedule_OverlapsShort.Text() is var alone && Fits(alone, FamilyType.Caption, room, wide) ? [new EventPiece(alone, ColourRole.Caution)] : [];
    }

    /// <summary>The place's wordings, the longest first; with <paramref name="who"/> the whole place and the organiser before them, and the organiser alone where there is no place.</summary>
    private static IReadOnlyList<string> Wheres(EventRow row, bool who)
        => !who || row.Organizer.Length == 0 ? row.Places
            : row.Places.Count == 0 ? [row.Organizer]
            : [row.Places[0] + ScheduleWords.Dot + row.Organizer, .. row.Places];

    private static string First(IReadOnlyList<string> wordings, double room, Func<string, TypeStep, double> wide)
        => wordings.FirstOrDefault(w => Fits(w, FamilyType.Caption, room, wide)) ?? string.Empty;

    /// <summary>Whether a text stands whole in <paramref name="room"/>. A measured width is a whole number and may be a hair under the drawn one.</summary>
    private static bool Fits(string text, TypeStep step, double room, Func<string, TypeStep, double> wide) => wide(text, step) + Slack <= room;

    /// <summary>
    /// [S-21872] A name on one line of <paramref name="room"/>: whole, or as many of its letters as fit and an ellipsis; never cut right after a
    /// space or a hyphen, which goes then ("Budget check…", not "Budget check-…"), so more room never says less.
    /// </summary>
    public static string Cut(string name, TypeStep step, double room, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(wide);
        if (Fits(name, step, room, wide))
        {
            return name;
        }

        var (least, most) = (0, name.Length - 1);
        while (least < most)
        {
            var middle = (least + most + 1) / 2;
            (least, most) = Fits(name[..middle] + Ellipsis, step, room, wide) ? (middle, most) : (least, middle - 1);
        }

        var kept = name[..least];
        while (kept.Length > 0 && (char.IsWhiteSpace(kept[^1]) || char.IsHighSurrogate(kept[^1]) || Hyphens.Contains(kept[^1])))
        {
            kept = kept[..^1];
        }

        return kept + Ellipsis;
    }

    /// <summary>An entry of whole days, or a birthday: one line in the middle of its row, "all day" in the time column where it fits, else the bar at the inset.</summary>
    private static EventRowFit Whole(EventRow row, double width, double card, double height, double times, double side, bool bare, bool over, Func<string, TypeStep, double> wide)
    {
        var step = height < Compact ? FamilyType.Caption : FamilyType.Body;
        var line = Math.Ceiling(step.LineHeight);
        var texts = new List<EventText>();
        var timed = (card >= JoinFrom && !over) || height >= Compact;
        var word = Str.Schedule_AllDay.Text();
        if (timed && wide(word, FamilyType.Caption) <= times + BarBefore)
        {
            texts.Add(Plain(EventPart.Start, new GraphBox(side, CardForms.Middle(height, Caption), times + BarBefore, Caption), FamilyType.Caption, word, Second(row)));
        }

        // In a list its text starts where every item's does; the small quiet line under a picture stands at the inset on a narrow card, and among rows
        // with their time over the name, where it says "all day" behind its own.
        var bar = timed ? side + times + BarBefore : side;
        var x = timed ? TextStart(times, bare) : side + BarWide + BarAfter;

        // It has no place to say: the second line is its last day's, whole. A name is one line, as a timed event's beside it.
        var room = Math.Max(0, width - side - x);
        var more = row.Until.Length > 0 ? row.Until : !timed && card >= JoinFrom ? word : string.Empty;
        var both = more.Length > 0 ? row.Name + ScheduleWords.Dot + more : row.Name;
        var one = Fits(both, step, room, wide);
        var under = !one && height >= line + Caption && row.Until.Length > 0 && Fits(row.Until, FamilyType.Caption, room, wide);
        var tops = CardForms.Middle(height, under ? line + Caption : line);
        if (under)
        {
            texts.Add(Plain(EventPart.Facts, new GraphBox(x, tops + line, room, Caption), FamilyType.Caption, row.Until, Second(row)));
        }

        texts.Add(Plain(EventPart.Name, new GraphBox(x, tops, room, line), step, one ? both : Cut(row.Name, step, room, wide), Second(row), struck: row.Declined));
        var tall = height < Compact ? height - CardForms.Of(6) : CardForms.Of(16);
        return new EventRowFit(texts, new GraphBox(bar, CardForms.Middle(height, tall), BarWide, tall), default);
    }

    /// <summary>
    /// [S-21872] A list's row of two or three lines whose name has no room beside a time column: when over the name, in three lines where and who under it.
    /// </summary>
    private static EventRowFit Stacked(EventRow row, double width, double height, double side, Func<string, TypeStep, double> wide)
    {
        var three = height >= Regular;
        var x = side + BarWide + BarAfter;
        var room = Math.Max(0, width - side - x);
        var place = row.Places.Count > 0 ? row.Places[^1] : string.Empty;
        var top = CardForms.Middle(height, (three ? 2 * Caption : Caption) + Body);
        var texts = new List<EventText>();
        IReadOnlyList<EventPiece> when;
        if (row.AllDay)
        {
            var word = Str.Schedule_AllDay.Text();
            when = [new EventPiece(First(row.Until.Length > 0 ? [word + ScheduleWords.Dot + row.Until, row.Until, word] : [word], room, wide), Second(row))];
        }
        else if (row.Soon.Length > 0 && Fits(row.Soon, CaptionStrong, room, wide))
        {
            when = Until(three && row.Clash.Length == 0 ? row with { Places = [] } : row, room, wide);
        }
        else
        {
            when = row.Clash.Length > 0 ? Clashing(row, First([row.Range, row.Start, row.Brief], room, wide), room, wide)
                : [new EventPiece(When(three ? row with { Places = [] } : row, room, wide), Second(row))];
        }

        Add(texts, new EventText(row.Soon.Length > 0 ? EventPart.Facts : EventPart.Start, new GraphBox(x, top, room, Caption), FamilyType.Caption, when));
        var step = NameStep(row);
        texts.Add(Plain(EventPart.Name, new GraphBox(x, top + Caption, room, Body), step, Cut(row.Name, step, room, wide), row.AllDay ? Second(row) : Main(row), struck: row.Declined));
        if (three && !row.AllDay)
        {
            var under = new GraphBox(x, top + Caption + Body, room, Caption);
            if (row.Clash.Length > 0 && row.Soon.Length > 0)
            {
                Add(texts, new EventText(EventPart.Who, under, FamilyType.Caption, ClashOf(row, room, wide)));
            }
            else
            {
                Add(texts, Plain(EventPart.Who, under, FamilyType.Caption, First([.. Wheres(row with { Places = place.Length > 0 ? [place] : [] }, who: true), row.Organizer, row.Calendar], room, wide), Second(row)));
            }
        }

        var tall = height - CardForms.Of(three ? 12 : 10);
        return new EventRowFit(texts, new GraphBox(side, CardForms.Middle(height, tall), BarWide, tall), default);
    }

    /// <summary>A column under 180 wide, and a folding row under 260 (<paramref name="broad"/>: its name on the Body step): the colour bar at the inset, the time over the name; a row of one line the name alone.</summary>
    private static EventRowFit Narrow(EventRow row, double width, double height, double side, bool broad, Func<string, TypeStep, double> wide)
    {
        var x = side + BarWide + BarAfter;
        var room = Math.Max(0, width - side - x);

        // A time is never cut: how long until, else the range, else the start, on the 12-hour clock without its half of the day at the least, else the name alone.
        var soon = row.Soon.Length > 0 && Fits(row.Soon, CaptionStrong, room, wide);
        var when = row.AllDay || height < Dense ? string.Empty
            : soon ? row.Soon
            : broad && row.Clash.Length == 0 ? When(row, room, wide)
            : First([row.Range, row.Start, row.Brief], room, wide);
        var texts = new List<EventText>();
        double block;
        if (when.Length == 0)
        {
            var step = height < Compact ? FamilyType.Caption : NameStep(row);
            var line = Math.Ceiling(step.LineHeight);
            block = line;
            texts.Add(Plain(EventPart.Name, new GraphBox(x, CardForms.Middle(height, line), room, line), step, Cut(row.Name, step, room, wide), row.AllDay ? Second(row) : Main(row), struck: row.Declined));
        }
        else
        {
            var step = broad ? NameStep(row) : row.Next ? CaptionStrong : FamilyType.Caption;
            var line = Math.Ceiling(step.LineHeight);
            var lines = Lines(row.Name, step, room, Math.Clamp((int)Math.Floor((height - Caption - CardForms.Of(4)) / line), 1, 3), wide);
            block = Caption + (lines * line);
            var top = CardForms.Middle(height, block);
            texts.Add(soon
                ? new EventText(EventPart.Facts, new GraphBox(x, top, room, Caption), FamilyType.Caption, Until(row, room, wide))
                : new EventText(EventPart.Start, new GraphBox(x, top, room, Caption), FamilyType.Caption, Clashing(row, when, room, wide)));
            texts.Add(Plain(EventPart.Name, new GraphBox(x, top + Caption, room, lines * line), step, lines > 1 ? row.Name : Cut(row.Name, step, room, wide), Main(row), lines: lines, struck: row.Declined));
        }

        // As long as what it stands beside.
        var tall = Math.Max(CardForms.Of(14), Math.Min(height - CardForms.Of(12), block - CardForms.Of(4)));
        return new EventRowFit(texts, new GraphBox(side, CardForms.Middle(height, tall), BarWide, tall), default);
    }

    /// <summary>How many lines of <paramref name="room"/> a name takes, folded between its words, at the most <paramref name="most"/>.</summary>
    private static int Lines(string name, TypeStep step, double room, int most, Func<string, TypeStep, double> wide)
    {
        var (lines, line) = (1, string.Empty);
        foreach (var word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (Fits(longer, step, room, wide))
            {
                line = longer;
                continue;
            }

            // A word wider than the line is broken inside, over as many as it needs.
            lines += (line.Length == 0 ? 0 : 1) + Math.Max(0, (int)Math.Ceiling(wide(word, step) / Math.Max(1, room)) - 1);
            line = word;
        }

        return Math.Min(lines, most);
    }

    /// <summary>"11:00–11:45 · Room 4.12"; the place goes before the end does.</summary>
    private static string When(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        var place = row.Places.Count > 0 ? ScheduleWords.Dot + row.Places[^1] : string.Empty;
        return First([row.Range + place, row.Range, row.Start, row.Brief], room, wide);
    }

    /// <summary>"in 18m · 11:00–11:45 · Room 4.12", the place goes before the end does; a column has no other line for it.</summary>
    private static IReadOnlyList<EventPiece> Until(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        var soon = new EventPiece(row.Soon, ColourRole.TextPrimary, Strong: true);
        var place = row.Places.Count > 0 ? ScheduleWords.Dot + row.Places[^1] : string.Empty;
        return First([ScheduleWords.Dot + row.Range + place, ScheduleWords.Dot + row.Range, ScheduleWords.Dot + row.Start, ScheduleWords.Dot + row.Brief], room - wide(row.Soon, CaptionStrong) - Slack, wide) is { Length: > 0 } when
            ? [soon, new EventPiece(when, Second(row))]
            : [soon];
    }

    /// <summary>"11:00–11:45", and where it fits that it overlaps: a column has no line of facts for what it runs into.</summary>
    private static IReadOnlyList<EventPiece> Clashing(EventRow row, string when, double room, Func<string, TypeStep, double> wide)
    {
        var word = Str.Schedule_OverlapsShort.Text();
        var said = new[] { when, row.Start }.FirstOrDefault(w => row.Clash.Length > 0 && Fits(w + ScheduleWords.Dot + word, FamilyType.Caption, room - Slack, wide));
        return said is null
            ? [new EventPiece(when, Second(row))]
            : [new EventPiece(said + ScheduleWords.Dot, Second(row)), new EventPiece(word, ColourRole.Caution)];
    }

    private static void Add(List<EventText> texts, EventText? text)
    {
        if (text is { Text.Length: > 0 })
        {
            texts.Add(text);
        }
    }
}
