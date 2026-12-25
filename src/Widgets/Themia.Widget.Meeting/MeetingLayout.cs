using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meeting;

/// <summary>[S-22941] What stands at a place of the Next meeting's body.</summary>
public enum MeetingSlot
{
    /// <summary>What it is called, where no title bar says it.</summary>
    Name,

    /// <summary>How long until it, or how long it still runs, where no title bar says it.</summary>
    Until,

    /// <summary>When it is.</summary>
    Time,

    /// <summary>Where it is; on a low card its start before that.</summary>
    Place,
    Join,

    /// <summary>What stands while the first answer is out.</summary>
    Say,
}

/// <summary>[S-22941] One part of the body: its box in whole DIPs and, for a text, what it says and how.</summary>
public sealed record MeetingSpot(MeetingSlot Slot, GraphBox Box)
{
    public string Text { get; init; } = string.Empty;

    public TypeStep Step { get; init; } = FamilyType.Body;

    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>At its box's end; in its middle.</summary>
    public bool AtEnd { get; init; }

    public bool Middle { get; init; }
}

/// <summary>[S-22941] The width of a text on a type step.</summary>
public delegate double MeetingMeasure(string text, TypeStep step);

/// <summary>
/// [S-22941] The Next meeting by the system widgets' rules: the title bar says its name and how long until it, the body when and where it is, with
/// Join at the right; without a title bar the name and the time until it are the body's first line. A larger card says no more, nothing in it moves
/// with the minutes, and no bar runs (owner, 2026-12-25: "next meeting should not show the thick progress bar on the bottom"). Pure.
/// </summary>
public static class MeetingLayout
{
    /// <summary>A new card under its title bar: the two lines inside the margins.</summary>
    public static readonly WidgetSizing Natural = WidgetSizing.Of(300, 60);

    private const double Gap = FamilySpace.S2;

    /// <summary>[S-20827] What the mark of a failed sync takes of the card's end without a title bar; nothing on the least card, which has no mark.</summary>
    public static double MarkRoom(double width) => width >= 56 ? FamilyShape.Icon + 2 : 0;

    /// <summary>What the title bar asks before it stands: under it when and where have their lines.</summary>
    public static HeadItem Least(double width, double height)
        => new(width >= CardForms.Of(100) && height >= CardForms.Of(80) ? 0 : double.PositiveInfinity, 0, Own: true);

    /// <summary>The body's parts in <paramref name="room"/>, from the body's own top left; <paramref name="join"/>: how wide the button is.</summary>
    public static IReadOnlyList<MeetingSpot> Fit(MeetingSays says, MeterRoom room, double join, MeetingMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(measure);
        var spots = new List<MeetingSpot>();
        var (side, end) = MeterLayout.Edge(room);
        side = room.Edgeless ? 0 : side;
        var (w, h) = (Math.Floor(room.Width - (2 * side)), Math.Floor(room.Height - room.Bar - (2 * end)));
        var (body, small) = (Math.Ceiling(FamilyType.Body.LineHeight), Math.Ceiling(FamilyType.Caption.LineHeight));
        if (w <= 0 || h <= 0)
        {
            return spots;
        }

        if (says.Times.Count == 0)
        {
            // No meeting: what the card waits for, if it says that.
            if (says.Waiting.Length > 0)
            {
                Text(MeetingSlot.Say, 0, (h - small) / 2, w, FamilyType.Caption, says.Waiting, ColourRole.TextSecondary, middle: true);
            }

            return spots;
        }

        var headed = room.Bar > 0;
        var high = CardForms.Of(EventRowLayout.JoinHeight);
        var joins = says.Joins && h >= high && w >= join + Gap + CardForms.Of(80);
        var strong = FamilyType.BodyStrong;
        if (headed || h >= (2 * body) + small)
        {
            // Name and time until it, then when and where beside Join, the lines together in the middle.
            var first = headed ? 0 : body + 4;
            var places = says.Places.Count > 0 && h >= first + body + small;
            var top = Math.Max(0, Math.Floor((h - first - body - (places ? small : 0)) / 2));
            if (!headed)
            {
                Named(top, w, strong);
            }

            var beside = joins ? w - join - Gap : w;
            Text(MeetingSlot.Time, 0, top + first, beside, FamilyType.Body, First(says.Times, beside, FamilyType.Body), headed ? ColourRole.TextPrimary : ColourRole.TextSecondary);
            if (places)
            {
                Text(MeetingSlot.Place, 0, top + first + body, beside, FamilyType.Caption, First(says.Places, beside, FamilyType.Caption), ColourRole.TextSecondary);
            }

            if (joins)
            {
                spots.Add(new MeetingSpot(MeetingSlot.Join, Box(w - join, top + first + ((body + (places ? small : 0) - high) / 2), join, high)));
            }

            return spots;
        }

        // Too narrow for both: how long until it over its name, or it alone.
        if (w < CardForms.Of(120))
        {
            var two = h >= body + small && w >= CardForms.Of(40);
            var y = (h - (two ? body + small : body)) / 2;
            var until = measure(says.Held, strong) <= w ? says.Until : says.Brief;
            var step = strong;
            if (measure(until, strong) > w)
            {
                // The least card: a small step, then the shortest wording, never a cut one.
                var low = FamilyType.Caption with { SemiBold = true };
                (until, step) = measure(until, low) <= w ? (until, low) : (says.Least, measure(says.Least, low) <= w ? low : MeterSteps.Of(MeterStep.Least));
            }

            // What the margins would cut stands across them.
            var over = !two && measure(until, step) > w - 1 ? Math.Max(0, side - 1) : 0;
            Text(MeetingSlot.Until, -over, y, w + (2 * over), step, until, ColourRole.TextPrimary, middle: !two);
            if (two)
            {
                Text(MeetingSlot.Name, 0, y + body, w, FamilyType.Caption, says.Name, ColourRole.TextSecondary);
            }

            return spots;
        }

        // A low card: the name over its start and place, the time until it and Join at the right.
        var held = Math.Ceiling(measure(says.Held, strong));
        joins = joins && w - join - (3 * Gap) - held >= CardForms.Of(80);
        var last = w - (joins ? join + (2 * Gap) : 0);
        var kept = last - held - Gap;
        if (kept < CardForms.Of(60))
        {
            held = Math.Ceiling(measure(says.Until, strong));
            kept = last - held - Gap;
        }

        var lines = h >= body + small;
        var at = (h - (lines ? body + small : body)) / 2;
        Text(MeetingSlot.Name, 0, at, kept, FamilyType.Body, says.Name, ColourRole.TextPrimary);
        Text(MeetingSlot.Until, last - held, (h - body) / 2, held, strong, says.Until, ColourRole.TextPrimary, end: true);
        if (lines)
        {
            string[] ways = [.. says.Places.Select(p => says.Start + ScheduleWords.Dot + p), says.Start];
            Text(MeetingSlot.Place, 0, at + body, kept, FamilyType.Caption, First(ways, kept, FamilyType.Caption), ColourRole.TextSecondary);
        }

        if (joins)
        {
            spots.Add(new MeetingSpot(MeetingSlot.Join, Box(w - join, (h - high) / 2, join, high)));
        }

        return spots;

        void Named(double y, double width, TypeStep step)
        {
            var most = Math.Ceiling(measure(says.Held, step));
            var whole = width - most - Gap >= CardForms.Of(60);
            Text(MeetingSlot.Name, 0, y, whole ? width - most - Gap : width, step, says.Name, ColourRole.TextPrimary);
            if (whole)
            {
                Text(MeetingSlot.Until, width - most, y, most, step, says.Until, ColourRole.TextPrimary, end: true);
            }
        }

        // The longest wording that is whole.
        string First(IReadOnlyList<string> ways, double width, TypeStep step) => ways.FirstOrDefault(t => measure(t, step) <= width) ?? ways[^1];

        void Text(MeetingSlot slot, double x, double y, double width, TypeStep step, string text, ColourRole role, bool end = false, bool middle = false)
            => spots.Add(new MeetingSpot(slot, Box(x, y, width, Math.Ceiling(step.LineHeight))) { Text = text, Step = step, Role = role, AtEnd = end, Middle = middle });

        GraphBox Box(double x, double y, double width, double height) => new(side + Math.Floor(x), end + Math.Max(0, Math.Floor(y)), Math.Max(1, Math.Floor(width)), height);
    }
}
