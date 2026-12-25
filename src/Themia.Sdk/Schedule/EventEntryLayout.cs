using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Schedule;

/// <summary>[S-22900] A colour bar of an entry, cut straight where its event goes on into the row over or under it ([S-23342]).</summary>
public readonly record struct EventBar(GraphBox Box, string? Colour, bool Quiet, bool RoundTop = true, bool RoundFoot = true);

/// <summary>[S-22900] An event of a list as it is laid: its colour, its name, and when and where under it (null: no room for a second line, or nothing to say there).</summary>
public sealed record EventEntry(EventBar Bar, EventText Name, EventText? When)
{
    /// <summary>[S-23342] In a day's list its start and its end in the times' column; empty in every other.</summary>
    public IReadOnlyList<EventText> Times { get; init; } = [];

    /// <summary>[S-23342] The bars of what still runs beside it.</summary>
    public IReadOnlyList<EventBar> Beside { get; init; } = [];

    /// <summary>[S-23341] The mark of now on its bar; null where now is not in it.</summary>
    public GraphBox? Now { get; init; }

    /// <summary>[S-21874] Its Join; null for none.</summary>
    public GraphBox? Join { get; init; }
}

/// <summary>
/// [S-22900] An event in a list, the same at every size of the card (owner, 2026-12-25): its calendar's colour as a bar at the left, its name, and
/// under it when it starts and where it is. A larger card has more of them, never more in one. [S-23342] In a day's list the same row has its start
/// and its end in a column before its colour. Pure.
/// </summary>
public static class EventEntryLayout
{
    /// <summary>How high an event is: two of them fill a system widget's body.</summary>
    public const double Tall = 50;

    private const double BarHeight = 34;

    /// <summary>[S-23342] The least room a name keeps beside the column of times, with whole times and with brief ones, and beside Join.</summary>
    private const double BesideWhole = 100, BesideBrief = 60, BesideJoin = 90;

    /// <summary>[S-23342] A lane's step: a bar and as much beside it.</summary>
    private const double LaneStep = 2 * FamilySpace.S1;

    /// <summary>What an event keeps to its card's sides: the title's own from 100 wide on.</summary>
    public static double Side(double width) => width < CardForms.Of(100) ? FamilySpace.S2 : FamilySpace.Inset;

    /// <summary>[S-23342] Where the colour bars start: the side, or after a day's times.</summary>
    public static double BarStart(double width, EventTimes? times = null) => Side(width) + (Column(width, times) is var c && c > 0 ? c + FamilySpace.S2 : 0);

    /// <summary>Where its texts start.</summary>
    public static double TextStart(double width, EventTimes? times = null) => BarStart(width, times) + FamilySpace.S1 + FamilySpace.S2;

    /// <summary>[S-23342] The column of times in a list <paramref name="width"/> wide: whole, else without the half of the day, else none (the times then stand under the names).</summary>
    public static double Column(double width, EventTimes? times)
    {
        if (times is not { } wide)
        {
            return 0;
        }

        var room = width - (2 * Side(width)) - FamilySpace.S1 - (2 * FamilySpace.S2);
        return room - wide.Whole >= CardForms.Of(BesideWhole) ? wide.Whole : room - wide.Brief >= CardForms.Of(BesideBrief) ? wide.Brief : 0;
    }

    /// <summary>The event in a box of <paramref name="width"/> by <paramref name="height"/>; <paramref name="wide"/> measures a text on its step.</summary>
    public static EventEntry Of(EventRow row, double width, double height, Locale locale, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(wide);
        var track = row.Track;
        var beside = track?.Beside ?? [];
        var (side, rail, column) = (Side(width), BarStart(width, track?.Times), Column(width, track?.Times));
        var start = TextStart(width, track?.Times) + (LaneStep * Math.Max(track?.Lane ?? 0, beside.Select(b => b.Lane).DefaultIfEmpty(0).Max()));
        var (name, small) = (Math.Ceiling(FamilyType.Body.LineHeight), Math.Ceiling(FamilyType.Caption.LineHeight));
        var room = Math.Max(0, width - start - side);
        GraphBox? join = null;
        var (least, high) = (EventRowLayout.JoinLeast(wide), CardForms.Of(EventRowLayout.JoinHeight));
        if (track is not null && row.Joins && height >= high && room - least - FamilySpace.S2 >= CardForms.Of(BesideJoin))
        {
            join = new GraphBox(width - side - least, Math.Floor((height - high) / 2), least, high);
            room -= least + FamilySpace.S2;
        }

        
        // A whole day's word that the column has no room for stands under the name, as in a list without one.
        var whole = !row.AllDay || wide(Strings.Get(locale, Str.Schedule_AllDay), FamilyType.Caption) <= column;
        var said = column > 0 && whole ? About(join is null ? row : row.WithoutService, room, wide) : When(row, room, locale, wide);
        var two = height >= name + small;
        var under = two && said.Length > 0;
        var tall = under ? name + small : name;
        var top = Math.Max(0, Math.Floor((height - tall) / 2));
        var bar = Math.Min(two ? CardForms.Of(BarHeight) : name - FamilySpace.S1, height);
        var from = Math.Max(0, Math.Floor((height - bar) / 2));
        var (first, second) = row.Quiet ? (ColourRole.TextTertiary, ColourRole.TextTertiary) : (ColourRole.TextPrimary, ColourRole.TextSecondary);
        var goes = track is { GoesOn: true };
        return new EventEntry(
            new EventBar(Lane(track?.Lane ?? 0, from, goes ? height : from + bar), row.Colour, row.Quiet, RoundFoot: !goes),
            new EventText(EventPart.Name, new GraphBox(start, top, room, name), FamilyType.Body, [new EventPiece(EventRowLayout.Cut(row.Name, FamilyType.Body, room, wide), first)], Struck: row.Declined),
            under ? new EventText(EventPart.Facts, new GraphBox(start, top + name, room, small), FamilyType.Caption, [new EventPiece(said, second)]) : null)
        {
            Times = column > 0 && whole ? Clock(track!) : [],
            Beside = [.. beside.Select(b => new EventBar(Lane(b.Lane, 0, b.GoesOn ? height : from + Math.Max(FamilySpace.S1, Math.Round(b.Ends * bar))), b.Colour, b.Quiet, RoundTop: false, RoundFoot: !b.GoesOn))],
            Now = track is { Now: { } passed } ? new GraphBox(rail + (LaneStep * track.Lane) - FamilySpace.S1, from + Math.Round(Math.Clamp(passed, 0, 1) * (bar - 2)), FamilySpace.S1 * 3, 2) : null,
            Join = join,
        };

        GraphBox Lane(int lane, double head, double foot) => new(rail + (LaneStep * lane), head, FamilySpace.S1, foot - head);

        // Its start on the name's line and its end on the second, right-aligned so that the hours stand over each other; of a whole day its word.
        IReadOnlyList<EventText> Clock(EventTrack of)
        {
            var (begins, ends) = row.AllDay ? (Strings.Get(locale, Str.Schedule_AllDay), string.Empty) : column >= of.Times.Whole ? (row.Start, row.End) : (row.Brief, of.EndBrief);
            var pair = two && ends.Length > 0;
            var y = Math.Max(0, Math.Floor((height - (pair ? name + small : name)) / 2));

            // On the name's own base line.
            var drop = Math.Round((name - small) / 2) + 1;
            var times = new List<EventText> { new(EventPart.Start, new GraphBox(side, y + drop, column, small), FamilyType.Caption, [new EventPiece(begins, row.AllDay ? second : first)], AtEnd: true) };
            if (pair)
            {
                times.Add(new EventText(EventPart.End, new GraphBox(side, y + name, column, small), FamilyType.Caption, [new EventPiece(ends, second)], AtEnd: true));
            }

            return times;
        }
    }

    /// <summary>"11:00 AM · Room 4.12", the longest of its wordings that stands whole; the time alone, and in the least room without the half of the day.</summary>
    private static string When(EventRow row, double room, Locale locale, Func<string, TypeStep, double> wide)
    {
        var time = !row.AllDay ? row.Start : row.Until.Length > 0 ? row.Until : Strings.Get(locale, Str.Schedule_AllDay);
        string[] ways = [.. row.Places.Select(p => time + ScheduleWords.Dot + p), time, .. row.AllDay ? [] : new[] { row.Brief }];
        return ways.FirstOrDefault(w => wide(w, FamilyType.Caption) <= room) ?? ways[^1];
    }

    /// <summary>[S-23342] Beside its times: how long it is ("45m · Room 4.12"), or how long it still runs; of whole days until when.</summary>
    private static string About(EventRow row, double room, Func<string, TypeStep, double> wide)
    {
        var length = row.AllDay ? row.Until : row.Running && row.Soon.Length > 0 ? row.Soon : row.Length;
        string[] ways = [.. row.Places.Select(p => length.Length > 0 ? length + ScheduleWords.Dot + p : p), length];
        return ways.FirstOrDefault(w => wide(w, FamilyType.Caption) <= room) ?? ways[^1];
    }
}
