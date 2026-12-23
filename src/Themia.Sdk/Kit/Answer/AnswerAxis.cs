using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>Where a label stands to its place on the axis.</summary>
public enum AnswerAnchor
{
    Middle,
    Start,
    End,
}

/// <summary>[S-21183] A word on a graph's axis: its place, how it stands to it, whether it is "now" (secondary) and whether it always stands (the two ends).</summary>
public sealed record AnswerLabel(double At, string Text, AnswerAnchor Anchor = AnswerAnchor.Middle, bool Now = false, bool Held = false);

/// <summary>A label as it is laid: its left edge and its width.</summary>
public readonly record struct AnswerLabelBox(AnswerLabel Label, double Left, double Width)
{
    public double Right => Left + Width;
}

/// <summary>
/// [S-21183] The foot of every graph of the weather group: a hairline and one line of Caption words under it. A word keeps 12 from the card's
/// edges (0 on no card) and one that would come nearer than 8 to one already standing is left out, never two run together.
/// </summary>
public static class AnswerAxis
{
    /// <summary>The axis' height, in the graph's: its hairline, then the words.</summary>
    public static double Band => AnswerType.Caption.LineHeight + FamilySpace.S1 + FamilyShape.Hairline;

    /// <summary>The least room between two words.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>A graph this high draws its line and what is written in it; a lower one its words and bars alone.</summary>
    public const double Tall = 70;

    /// <summary>The top of the words, under a graph <paramref name="height"/> high.</summary>
    public static double WordsTop(double height) => height - AnswerType.Caption.LineHeight - FamilySpace.S1;

    /// <summary>Which of <paramref name="labels"/> stand in <paramref name="width"/>, and where: the first and the held ones, then the others from the left.</summary>
    public static IReadOnlyList<AnswerLabelBox> Lay(IReadOnlyList<AnswerLabel> labels, double width, AnswerMeasure measure, double inset = FamilySpace.Inset)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(measure);
        var kept = new List<AnswerLabelBox>();
        foreach (var label in labels.Take(1).Concat(labels.Skip(1).Where(l => l.Held)).Concat(labels.Skip(1).Where(l => !l.Held)))
        {
            var wide = Math.Ceiling(measure(label.Text, AnswerType.Caption));
            if (wide <= 0 || wide > width - (2 * inset))
            {
                continue;
            }

            var left = Within(label.At, wide, label.Anchor, width, inset);
            if (kept.All(k => left >= k.Right + Gap || left + wide + Gap <= k.Left))
            {
                kept.Add(new AnswerLabelBox(label, left, wide));
            }
        }

        return [.. kept.OrderBy(k => k.Left)];
    }

    /// <summary>The left edge of words <paramref name="wide"/> at <paramref name="at"/>, pushed in to keep the inset.</summary>
    public static double Within(double at, double wide, AnswerAnchor anchor, double width, double inset = FamilySpace.Inset)
    {
        var left = anchor switch
        {
            AnswerAnchor.Start => at,
            AnswerAnchor.End => at - wide,
            _ => at - (wide / 2),
        };
        return Math.Round(Math.Max(inset, Math.Min(width - inset - wide, left)));
    }
}
