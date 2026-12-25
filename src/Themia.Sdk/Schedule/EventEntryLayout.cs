using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Schedule;

/// <summary>[S-22900] An event of a list as it is laid: its colour, its name, and when and where under it (null: no room for a second line).</summary>
public sealed record EventEntry(GraphBox Bar, EventText Name, EventText? When);

/// <summary>
/// [S-22900] An event in a list, the same at every size of the card (owner, 2026-12-25): its calendar's colour as a bar at the left, its name, and
/// under it when it starts and where it is. A larger card has more of them, never more in one. Pure.
/// </summary>
public static class EventEntryLayout
{
    /// <summary>How high an event is: two of them fill a system widget's body.</summary>
    public const double Tall = 50;

    private const double BarHeight = 34;

    /// <summary>What an event keeps to its card's sides: the title's own from 100 wide on.</summary>
    public static double Side(double width) => width < CardForms.Of(100) ? FamilySpace.S2 : FamilySpace.Inset;

    /// <summary>Where its texts start.</summary>
    public static double TextStart(double width) => Side(width) + FamilySpace.S1 + FamilySpace.S2;

    /// <summary>The event in a box of <paramref name="width"/> by <paramref name="height"/>; <paramref name="wide"/> measures a text on its step.</summary>
    public static EventEntry Of(EventRow row, double width, double height, Locale locale, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(wide);
        var (side, start) = (Side(width), TextStart(width));
        var room = Math.Max(0, width - start - side);
        var (name, when) = (Math.Ceiling(FamilyType.Body.LineHeight), Math.Ceiling(FamilyType.Caption.LineHeight));
        var two = height >= name + when;
        var tall = two ? name + when : name;
        var top = Math.Max(0, Math.Floor((height - tall) / 2));
        var bar = Math.Min(two ? CardForms.Of(BarHeight) : name - FamilySpace.S1, height);
        var (first, second) = row.Quiet ? (ColourRole.TextTertiary, ColourRole.TextTertiary) : (ColourRole.TextPrimary, ColourRole.TextSecondary);
        return new EventEntry(
            new GraphBox(side, top + Math.Floor((tall - bar) / 2), FamilySpace.S1, bar),
            new EventText(EventPart.Name, new GraphBox(start, top, room, name), FamilyType.Body, [new EventPiece(EventRowLayout.Cut(row.Name, FamilyType.Body, room, wide), first)], Struck: row.Declined),
            two ? new EventText(EventPart.Facts, new GraphBox(start, top + name, room, when), FamilyType.Caption, [new EventPiece(When(row, room, locale, wide), second)]) : null);
    }

    /// <summary>"11:00 AM · Room 4.12", the longest of its wordings that stands whole; the time alone, and in the least room without the half of the day.</summary>
    private static string When(EventRow row, double room, Locale locale, Func<string, TypeStep, double> wide)
    {
        var time = !row.AllDay ? row.Start : row.Until.Length > 0 ? row.Until : Strings.Get(locale, Str.Schedule_AllDay);
        string[] ways = [.. row.Places.Select(p => time + ScheduleWords.Dot + p), time, .. row.AllDay ? [] : new[] { row.Brief }];
        return ways.FirstOrDefault(w => wide(w, FamilyType.Caption) <= room) ?? ways[^1];
    }
}
