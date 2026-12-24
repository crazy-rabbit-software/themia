using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-21180] A run of an answer's text: its words, and where it differs from its line the colour, the weight and the step it is drawn in
/// (a unit at the figure's size in 400 and secondary, "Rain from 11 AM" in primary before a secondary rest).
/// </summary>
public readonly record struct AnswerRun(string Text, ColourRole? Role = null, bool? Strong = null, TypeStep? Step = null)
{
    /// <summary>The step this run is drawn on in a line on <paramref name="line"/>.</summary>
    public TypeStep On(TypeStep line)
    {
        var step = Step ?? line;
        return Strong is { } strong ? step with { SemiBold = strong } : step;
    }
}

/// <summary>[S-21180] One wording of an answer: its runs, drawn on one line and measured as they are drawn. Never cut, never scaled.</summary>
public sealed class AnswerText : IEquatable<AnswerText>
{
    public AnswerText(params IReadOnlyList<AnswerRun> runs) => Runs = [.. runs.Where(r => !string.IsNullOrEmpty(r.Text))];

    public IReadOnlyList<AnswerRun> Runs { get; }

    /// <summary>
    /// [S-21182] What else could stand in this wording's place: the seven weekdays, every band's word, the coldest reading. Whether the wording
    /// fits is asked of the widest of them, so a card's form never follows today's value; what is drawn is the wording as it is.
    /// </summary>
    public IReadOnlyList<AnswerText> Held { get; private init; } = [];

    /// <summary>This text, its room held for <paramref name="others"/> too (<see cref="Held"/>).</summary>
    public AnswerText Holding(params IReadOnlyList<AnswerText> others) => new(Runs) { Held = [.. Held, .. others.Where(o => !Equals(o))] };

    /// <summary>
    /// This text, its room held for each of <paramref name="others"/> in the place of <paramref name="part"/> ("Fair until Friday" for
    /// "Wednesday"), with whatever it holds its room for already; a part it does not say changes nothing.
    /// </summary>
    public AnswerText HoldingFor(string part, params IReadOnlyList<string> others)
    {
        ArgumentNullException.ThrowIfNull(others);
        if (string.IsNullOrEmpty(part) || !Runs.Any(r => r.Text.Contains(part, StringComparison.Ordinal)))
        {
            return this;
        }

        AnswerText With(AnswerText text, string other) => new([.. text.Runs.Select(r => r with { Text = r.Text.Replace(part, other, StringComparison.Ordinal) })]);
        return Holding([.. Held.Prepend(this).SelectMany(_ => others, With)]);
    }

    /// <summary>The words alone (a tooltip, a test).</summary>
    public string Words => string.Concat(Runs.Select(r => r.Text));

    public static implicit operator AnswerText(string words) => new(new AnswerRun(words));

    /// <summary>A figure and its unit: the figure as its line, the unit at its size in 400 and secondary ("2.6 mm", "9 °C").</summary>
    public static AnswerText Figure(string figure, string unit) => new(new AnswerRun(figure, ColourRole.TextPrimary, true), new AnswerRun(unit, ColourRole.TextSecondary, false));

    /// <summary>The words in one colour and weight of their own.</summary>
    public static AnswerText In(string words, ColourRole role, bool? strong = null) => new(new AnswerRun(words, role, strong));

    /// <summary>[S-21186] The same words of an old reading: what is primary in them is secondary.</summary>
    public AnswerText Quiet() => new([.. Runs.Select(r => r.Role == ColourRole.TextPrimary ? r with { Role = ColourRole.TextSecondary } : r)]) { Held = Held };

    /// <summary>
    /// <paramref name="whole"/> with the first <paramref name="part"/> of it in <paramref name="role"/> (and <paramref name="strong"/>), the rest as
    /// its line: a translated pattern stays whole and its part is marked where the language put it. A part it does not hold marks nothing.
    /// </summary>
    public static AnswerText Marked(string whole, string part, ColourRole role = ColourRole.TextPrimary, bool? strong = null)
    {
        ArgumentNullException.ThrowIfNull(whole);
        var at = string.IsNullOrEmpty(part) ? -1 : whole.IndexOf(part, StringComparison.Ordinal);
        return at < 0 ? whole : new AnswerText(new AnswerRun(whole[..at]), new AnswerRun(part, role, strong), new AnswerRun(whole[(at + part.Length)..]));
    }

    /// <summary>This text, then <paramref name="next"/> on the same line; each holds its room beside the other.</summary>
    public AnswerText Then(AnswerText next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return new([.. Runs, .. next.Runs])
        {
            Held = Held.Count + next.Held.Count == 0 ? [] : [.. new[] { this }.Concat(Held).SelectMany(_ => new[] { next }.Concat(next.Held), (a, b) => new AnswerText([.. a.Runs, .. b.Runs])).Skip(1)],
        };
    }

    public bool Equals(AnswerText? other) => other is not null && Runs.SequenceEqual(other.Runs);

    public override bool Equals(object? obj) => Equals(obj as AnswerText);

    public override int GetHashCode() => Runs.Aggregate(0, (hash, run) => HashCode.Combine(hash, run));

    public override string ToString() => Words;
}

/// <summary>[S-21180] How wide <paramref name="text"/> is in one line on <paramref name="step"/>, each run as it is drawn.</summary>
public delegate double AnswerMeasure(AnswerText text, TypeStep step);

/// <summary>[S-21180] The steps an answer is written on: the family's, nothing over Title.</summary>
public static class AnswerType
{
    public static TypeStep Caption => FamilyType.Caption;

    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>[S-21181] The least a reading is written, in a box narrower than it is at Caption ("118" in 20): the legible floor.</summary>
    public static TypeStep Least => new(ScaleFloor.Text, FamilyType.CaptionLine / FamilyType.CaptionSize * ScaleFloor.Text, true);

    public static TypeStep Strong => FamilyType.BodyStrong;

    public static TypeStep Title => FamilyType.Title;

    /// <summary>The steps a wording is tried on, the largest first: a line that fits at none keeps its shortest wording on the last.</summary>
    public static IReadOnlyList<TypeStep> Down(TypeStep step)
        => step.FontSize > Strong.FontSize ? [step, Strong with { SemiBold = step.SemiBold }, Caption with { SemiBold = step.SemiBold }]
            : step.FontSize > Caption.FontSize ? [step, Caption with { SemiBold = step.SemiBold }]
            : [step];

    /// <summary>[S-21182] The room <paramref name="text"/> asks for on <paramref name="step"/>: its own width or the widest it holds (<see cref="AnswerText.Held"/>), whole DIPs.</summary>
    public static double Room(AnswerText text, TypeStep step, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        return Math.Ceiling(text.Held.Aggregate(measure(text, step), (widest, other) => Math.Max(widest, measure(other, step))));
    }

    /// <summary>
    /// [S-21182] The one way a wording is chosen: every wording, longest first, on the first step; then every one on the next, each by the room it
    /// holds (<see cref="Room"/>); the width is its own. Null: none fits.
    /// </summary>
    public static (AnswerText Text, TypeStep Step, double Width)? Fit(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(wordings);
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(measure);
        foreach (var step in steps)
        {
            foreach (var text in wordings)
            {
                if (Room(text, step, measure) <= room + LayoutMath.Tolerance)
                {
                    return (text, step, Math.Ceiling(measure(text, step)));
                }
            }
        }

        return null;
    }

    /// <summary>
    /// [S-21182] A wording and its step where the words outrank it: the wording is the one the last of <paramref name="steps"/> has room for, and it
    /// stands on the largest step that holds it whole. So no larger step costs a word or a unit, and a wider box never says less. Null: none fits.
    /// </summary>
    public static (AnswerText Text, TypeStep Step, double Width)? Worded(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(steps);
        return Fit(wordings, room, [steps[^1]], measure) is { } said ? Fit([said.Text], room, steps, measure) : null;
    }

    /// <summary>How far under a taller line's top a lower line stands so that both share a baseline (it is at four fifths of a line).</summary>
    public static double Drop(TypeStep tall, TypeStep low) => Math.Round((tall.LineHeight - low.LineHeight) * 0.8);
}

/// <summary>[S-21183] [S-21186] The frame's own words.</summary>
public static class AnswerSay
{
    /// <summary>"From 8:12 AM": since when an old reading holds.</summary>
    public static string From(Locale locale, TimeOnly at) => Strings.Format(locale, Str.Answer_From, ("time", LocaleFormat.Time(locale, at)));

    /// <summary>"Now" on a graph's axis.</summary>
    public static string Now(Locale locale) => Strings.Get(locale, Str.Answer_Now);
}
