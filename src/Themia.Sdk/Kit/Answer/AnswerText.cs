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

    /// <summary>The words alone (a tooltip, a test).</summary>
    public string Words => string.Concat(Runs.Select(r => r.Text));

    public static implicit operator AnswerText(string words) => new(new AnswerRun(words));

    /// <summary>The words in one colour and weight of their own.</summary>
    public static AnswerText In(string words, ColourRole role, bool? strong = null) => new(new AnswerRun(words, role, strong));

    /// <summary>[S-21186] The same words of an old reading: what is primary in them is secondary.</summary>
    public AnswerText Quiet() => new([.. Runs.Select(r => r.Role == ColourRole.TextPrimary ? r with { Role = ColourRole.TextSecondary } : r)]);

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

    /// <summary>[S-21211] The least a reading is written, in a box narrower than it is at Caption ("118" in 20): the legible floor.</summary>
    public static TypeStep Least => new(ScaleFloor.Text, FamilyType.CaptionLine / FamilyType.CaptionSize * ScaleFloor.Text, true);

    public static TypeStep Strong => FamilyType.BodyStrong;

    /// <summary>
    /// [S-21182] The one way a wording is chosen: every wording, longest first, on the first step; then every one on the next; the width in whole DIPs.
    /// Null: none fits.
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
                if (Math.Ceiling(measure(text, step)) is var width && width <= room + LayoutMath.Tolerance)
                {
                    return (text, step, width);
                }
            }
        }

        return null;
    }
}

/// <summary>[S-21183] [S-21186] The frame's own words.</summary>
public static class AnswerSay
{
    /// <summary>"From 8:12 AM": since when an old reading holds.</summary>
    public static string From(Locale locale, TimeOnly at) => Strings.Format(locale, Str.Answer_From, ("time", LocaleFormat.Time(locale, at)));

    /// <summary>"Now" on a graph's axis.</summary>
    public static string Now(Locale locale) => Strings.Get(locale, Str.Answer_Now);
}
