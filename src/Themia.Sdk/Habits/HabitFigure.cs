using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Habits;

/// <summary>[S-21933] What a habit card's one line says of its figure, the least first: each says all the one before it does.</summary>
public enum HabitSays
{
    /// <summary>"3/5".</summary>
    Figure,

    /// <summary>"Habits 3/5".</summary>
    Named,

    /// <summary>"Habits 3/5 today".</summary>
    Phrase,
}

/// <summary>[S-21933] How wide the ways to say the figure can become, each at its widest figure ("5/5", "100%"): never as wide as they are today.</summary>
/// <param name="Named">"Habits 5/5" on Body.</param>
/// <param name="Phrase">"Habits 5/5 today" on Body.</param>
/// <param name="Subject">"Habits" on Caption.</param>
/// <param name="Span">"today", "30 days" on Caption.</param>
public readonly record struct HabitTexts(double Named, double Phrase, double Subject, double Span);

/// <summary>[S-21933] The figure's lines in a card, from its top left corner; an empty box is not drawn.</summary>
/// <param name="Says">What the figure's own line says.</param>
/// <param name="Step">The type it says it on, before it is made to fit.</param>
/// <param name="Subject">"Habits" over a figure alone.</param>
/// <param name="Span">The span under it, where the line does not say it.</param>
/// <param name="Room">The width the figure's line has to stand whole in.</param>
public readonly record struct HabitLines(HabitSays Says, TypeStep Step, GraphBox Subject, GraphBox Figure, GraphBox Span, double Room)
{
    /// <summary>The figure over a card's content: one line, or two where the span has no room beside it.</summary>
    public const double OneLine = 30, TwoLines = 44;

    /// <summary>The lines stand in the middle of the card, one over the other.</summary>
    public bool Centred { get; init; }

    /// <summary>[S-21933] The height the figure takes over a card's content.</summary>
    public static double Over(double width, HabitTexts texts) => CardForms.Of(Fits(width, texts) ? OneLine : TwoLines);

    /// <summary>
    /// [S-21933] The figure in a card <paramref name="width"/> by <paramref name="height"/>. What leaves as it narrows: first the span, then the subject, never
    /// the figure. Under 100 wide the three stand over each other in the middle, or one line in a card too low for that; from 100 wide the line begins at the inset, the
    /// span under it until both fit. <paramref name="bare"/>: a transparent card, which shows less at its sides than it lays.
    /// </summary>
    public static HabitLines Of(double width, double height, HabitTexts texts, bool bare = false)
    {
        double U(double length) => CardForms.Of(length);
        const double Side = FamilySpace.Inset;
        var (body, caption) = (Math.Ceiling(FamilyType.Body.LineHeight), Math.Ceiling(FamilyType.Caption.LineHeight));
        var seen = bare ? FamilySpace.Within(width) : width;
        var fits = Fits(width, texts);
        var narrow = width < U(100);

        // The subject stands in a low card where the next higher one, which has it on a line of its own, has room for it.
        var named = !narrow || (width >= U(80) && texts.Subject <= seen - 4);
        if (height < U(30) || (narrow && height < U(40)))
        {
            return new(fits ? HabitSays.Phrase : named ? HabitSays.Named : HabitSays.Figure, FamilyType.Caption, default,
                new(0, CardForms.Middle(height, caption), width, caption), default, seen - 2) { Centred = true };
        }

        if (narrow)
        {
            named = texts.Subject <= seen - 4;
            var spanned = named && texts.Span <= seen - 4 && height >= body + (2 * caption) + 4;
            var tall = body + (named ? caption : 0) + (spanned ? caption : 0);
            var top = CardForms.Middle(height, tall);
            var at = top + (named ? caption : 0);
            return new(HabitSays.Figure, FamilyType.Body, named ? new(0, top, width, caption) : default, new(0, at, width, body),
                spanned ? new(0, at + body, width, caption) : default, seen - 2) { Centred = true };
        }

        var room = width - (2 * Side);
        var two = !fits && height >= body + caption + 4;
        var y = height < U(60) ? CardForms.Middle(height, body + (two ? caption : 0)) : 5;
        return new(fits ? HabitSays.Phrase : HabitSays.Named, FamilyType.Body, default, new(Side, y, fits ? texts.Phrase : room, body), two ? new(Side, y + body, room, caption) : default, room);
    }

    private static bool Fits(double width, HabitTexts texts) => width >= CardForms.Of(100) && texts.Phrase <= width - (2 * FamilySpace.Inset);
}

/// <summary>[S-21930] The habit widgets' figure in a small card.</summary>
public static class HabitFigure
{
    /// <summary>
    /// [S-21930] The step the figure stands whole on in <paramref name="room"/>: <paramref name="step"/>, with less room Caption, under that as much smaller as it needs to be, never
    /// under the least legible size; null where even that is too wide. <paramref name="widest"/>: the figure at its widest wording ("5/5", "100%")
    /// on <paramref name="step"/>, so its size is the card's and never today's number's.
    /// </summary>
    public static TypeStep? Step(TypeStep step, double widest, double room)
    {
        var size = step.FontSize * Math.Min(1, room / Math.Max(1, widest));
        size = size < step.FontSize ? Math.Min(size, FamilyType.Caption.FontSize) : size;
        return size >= ScaleFloor.Text ? step with { FontSize = size } : null;
    }

    /// <summary>[S-20439] A sentence that holds a figure as a rolled-up title bar takes it: the figure strong, the words quiet.</summary>
    public static IReadOnlyList<MeterRun> Runs(FactValue said)
    {
        ArgumentNullException.ThrowIfNull(said);
        return [.. said.Pieces.Select(p => p.Quiet ? new MeterRun(p.Text, MeterStep.Caption, ColourRole.TextSecondary) : new MeterRun(p.Text, MeterStep.CaptionStrong, ColourRole.TextPrimary))];
    }
}
