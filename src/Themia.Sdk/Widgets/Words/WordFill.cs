using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21282] The words a face fills its box with, a typed line each (a blank one is a gap).</summary>
public sealed record FilledWords(IReadOnlyList<string> Lines)
{
    /// <summary>Every line semibold.</summary>
    public bool Strong { get; init; }

    /// <summary>The first line semibold: it stands in for the title bar the box has no room for.</summary>
    public bool Headed { get; init; }

    /// <summary>[S-16431] Nothing typed yet: what stands is a request, quiet, at most a title.</summary>
    public bool Unset { get; init; }

    /// <summary>[S-21290] What a box too small for the opening words says in their place (a quote's opening mark); empty: the first word.</summary>
    public string Mark { get; init; } = string.Empty;

    /// <summary>On no card: no inset to its edges.</summary>
    public bool Bare { get; init; }

    public ContentAlign Align { get; init; } = ContentAlign.Left;
}

/// <summary>[S-21282] Where the title bar stands beside the body the words fill.</summary>
public enum WordBar
{
    None,
    Over,
    Under,
}

/// <summary>
/// [S-21282] [S-21290] Words that fill their box (own text, a quote): all of them in one size, the largest of the family's steps on which every
/// line stands whole; at the smallest what does not fit is cut after a word and the tooltip says all of it. Pure.
/// </summary>
public static class WordFill
{
    /// <summary>The steps words fill a box with, largest first; one line alone may be as large as a readout.</summary>
    public static IReadOnlyList<double> Steps { get; } = [40, 28, 20, 14, 12];

    private static readonly IReadOnlyList<double> LineSteps = [96, 68, .. Steps];

    /// <summary>[S-24281] The role of the first line where it stands in for the title bar (<see cref="FilledWords.Headed"/>), and of the others.</summary>
    public const string Title = "title", Body = "words";

    /// <summary>The lowest card with a title bar over its words, and what a body under this height keeps to its edges: the smaller inset.</summary>
    public const double Barred = 90, Low = 70;

    public static WordPlan Arrange(FilledWords words, double width, double height, WordMeasure measure, WordBar bar = WordBar.None)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(measure);
        if (words.Lines.Count == 0 || !(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        var (w, h) = (WordRules.Cells(width), WordRules.Cells(height));
        return WordRules.Fitted(w, words.Bare, measure, side => In(words, w, h, side, measure, bar));
    }

    private static WordPlan In(FilledWords words, double w, double h, double side, WordMeasure measure, WordBar bar)
    {
        var edge = words.Bare ? 0 : h < 24 ? FamilySpace.LeastInset : h < 40 ? FamilySpace.S1 : h < Low && bar == WordBar.None ? FamilySpace.S2 : FamilySpace.Inset;
        var top = bar == WordBar.Over ? FamilySpace.S2 : edge;
        var foot = bar == WordBar.Under ? FamilySpace.S2 : edge;
        var (inner, tall) = (Math.Max(1, w - (2 * side)), Math.Max(1, h - top - foot));

        // A low card's least words may come nearer its edges: three lines stand in one 60 high, and in the next one up.
        var most = edge < FamilySpace.S2 || bar != WordBar.None ? tall : Math.Max(tall, Math.Min(h, Low - 10) - (2 * FamilySpace.S1));
        var lone = words.Lines.Count == 1;
        foreach (var size in lone && words.Mark.Length == 0 ? LineSteps : Steps)
        {
            if (words.Unset && size > 20)
            {
                continue;
            }

            var step = WordRules.Step(size, false);
            var boxes = words.Lines.Select((l, i) => l.Length == 0 ? new WordBox(0, 1, 0, false) : measure(l, Of(step, words, i), inner)).ToList();
            if (boxes.All(b => !b.Broken) && boxes.Sum(b => b.Lines) * step.LineHeight <= (size > 12 ? tall : most) && (size <= Steps[0] || boxes[0].Lines == 1))
            {
                return Put([.. words.Lines.Zip(boxes, (l, b) => (l, b.Lines))], step, leftOut: false);
            }
        }

        // The smallest step holds not all of it: as many whole lines as stand, the last ended after a word.
        var least = WordRules.Step(12, false);
        var room = Math.Max(1, (int)Math.Floor(most / least.LineHeight));
        List<(string Text, int Lines)> said = [];
        for (var i = 0; i < words.Lines.Count && room > 0; i++)
        {
            var (line, step) = (words.Lines[i], Of(least, words, i));
            if (line.Length == 0)
            {
                said.Add((line, 1));
                room--;
                continue;
            }

            var box = measure(line, step, inner);
            var more = words.Lines.Skip(i + 1).Any(l => l.Length > 0);
            var (text, lines) = words.Mark.Length > 0 && (box.Broken || box.Lines > room) ? (WordRules.Opening(line, step, inner, room, measure) ?? string.Empty, room)
                : box.Broken ? (WordRules.OneLine(line, step, inner, measure), 1)
                : (WordRules.Cut(line, step, inner, room, measure), Math.Min(room, box.Lines));
            if (text.Length == 0)
            {
                // Not two words of it: its opening mark, on the largest step whose line stands.
                var size = Steps.FirstOrDefault(s => s <= 28 && WordRules.Line(s) <= h && measure.Wide(words.Mark, WordRules.Step(s, true)) <= w - (2 * FamilySpace.LeastInset), 12);
                var mark = WordRules.Step(size, true);
                var high = Math.Min(h, mark.LineHeight);
                return new WordPlan([new WordPart("mark", words.Mark, mark, WordTone.Primary, 0, Math.Floor((h - high) / 2), w, high) { Align = ContentAlign.Center, ByInk = true }]) { LeftOut = true };
            }

            lines = Math.Min(lines, Math.Max(1, measure(text, step, inner).Lines));
            if (more && lines == room && text == line && line.TrimEnd('.', ',', ';', ':') + "\u2026" is var going && measure(going, step, inner) is { Broken: false } ended && ended.Lines <= room)
            {
                text = going;
            }

            said.Add((text, lines));
            room -= lines;
        }

        return Put(said, least, leftOut: true);

        WordPlan Put(IReadOnlyList<(string Text, int Lines)> shown, TypeStep step, bool leftOut)
        {
            var high = shown.Sum(s => s.Lines) * step.LineHeight;

            // Words begin at the top as every list does; one line, and the words of a low card, stand in the middle.
            var y = bar == WordBar.None && ((lone && shown[0].Lines == 1) || h < Low) ? Math.Max(0, Math.Round((h - high) / 2)) : top;
            var parts = new List<WordPart>(shown.Count);
            for (var i = 0; i < shown.Count; i++)
            {
                var (text, lines) = shown[i];
                if (text.Length > 0)
                {
                    parts.Add(new WordPart(words.Headed && i == 0 ? Title : Body, text, Of(step, words, i), words.Unset && !(words.Headed && i == 0) ? WordTone.Disabled : WordTone.Primary, side, y, inner, lines * step.LineHeight) { Lines = lines, Align = words.Align });
                }

                y += lines * step.LineHeight;
            }

            return new WordPlan(parts) { LeftOut = leftOut };
        }
    }

    private static TypeStep Of(TypeStep step, FilledWords words, int line) => step with { SemiBold = words.Strong || (words.Headed && line == 0) };
}
