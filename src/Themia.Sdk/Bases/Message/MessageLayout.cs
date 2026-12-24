using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Message;

/// <summary>[S-22520] The shape the message takes in a card.</summary>
public enum MessageForm
{
    /// <summary>One line, centred: the small glyph, the words, the action at their end.</summary>
    Line,

    /// <summary>A stack, centred: the glyph over the sentence over the detail over the action.</summary>
    Stack,

    /// <summary>The words alone.</summary>
    Text,

    /// <summary>The mark alone (<see cref="MessageRules.Mark"/>): a card in which no wording is legible.</summary>
    Icon,
}

/// <summary>
/// A text on one line at a type step: its width, and the widths of what it may break between (its words; a script without
/// spaces its letters; null: not known, breaks about every word's width) with the space between two of them.
/// </summary>
public sealed record MessageText(double Width, IReadOnlyList<double>? Words = null, double Space = 0);

/// <summary>One wording of the reason at the two steps a message is written in.</summary>
public sealed record MessageWords(MessageText Body, MessageText Caption);

/// <summary>One label of the action: the width of its button, and of its small one.</summary>
public readonly record struct MessageLabel(double Wide, double Small);

/// <summary>
/// What the view measured of a message's parts: every wording of the reason, the sentence first; the detail on one line
/// (Caption; 0: none); the action's labels, the whole one first (none: no action) and whether it has a glyph to stand for them.
/// </summary>
public sealed record MessageMeasure(IReadOnlyList<MessageWords> Wordings, double Detail = 0, IReadOnlyList<MessageLabel>? Labels = null, bool ActionGlyph = false)
{
    /// <summary>[S-22530] The first wording is the sentence with the widget's name before it, the sentence the second.</summary>
    public bool Named { get; init; }

    /// <summary>[S-22529] It has a picture beside its words; the mark alone stands without one too.</summary>
    public bool Pictured { get; init; } = true;

    /// <summary>The place of the sentence among the wordings.</summary>
    public int Whole => Named ? 1 : 0;

    /// <summary>The width of the button that says <paramref name="label"/> (under 0: the glyph button).</summary>
    public double Action(int label, bool small)
        => label < 0 ? MessageLayout.SmallActionHeight : small ? Labels![label].Small : Labels![label].Wide;
}

/// <summary>
/// Where each part of a message stands in its card, in the card's DIPs (an empty box: the part is not drawn), the glyph's size as
/// drawn and the scale the parts are drawn at (their boxes hold it already; 1 but for the least forms).
/// </summary>
public sealed record MessageLay(MessageForm Form, double GlyphSize, DipRect Glyph, DipRect Sentence, int SentenceLines, DipRect Detail, DipRect Action)
{
    public double Scale { get; init; } = 1;

    /// <summary>How much it says: its level's place, the mark alone 0.</summary>
    public int Says { get; init; }

    /// <summary>The wording drawn, its place among <see cref="MessageMeasure.Wordings"/>; under 0: none.</summary>
    public int Wording { get; init; } = -1;

    /// <summary>The words are on the Caption step (else Body).</summary>
    public bool Caption { get; init; }

    /// <summary>The action's label drawn, the whole one 0; under 0: its glyph.</summary>
    public int Label { get; init; } = -1;

    /// <summary>The action is the small button.</summary>
    public bool Small { get; init; }

    /// <summary>The block the parts stand in.</summary>
    public DipRect Block
    {
        get
        {
            var boxes = new[] { Glyph, Sentence, Detail, Action }.Where(b => b.Width > 0 && b.Height > 0).ToList();
            if (boxes.Count == 0)
            {
                return default;
            }

            var left = boxes.Min(b => b.X);
            var top = boxes.Min(b => b.Y);
            return new DipRect(left, top, boxes.Max(b => b.Right) - left, boxes.Max(b => b.Bottom) - top);
        }
    }
}

/// <summary>
/// [S-22520]..[S-22527] The message base's one layout, pure. What it says grows by one ladder: the mark, the reason in its shortest
/// wording up to the whole sentence, the action's glyph, its words, the widget's name, the picture, the detail line. Every level holds all of the one
/// before, so a larger card never says less. A level has a few arrangements in one order (the stack, a line, a tighter stack), all
/// at the family's own sizes; the richest level with one that fits is drawn (<see cref="FormFit"/>), centred, with bare room round it
/// in a large card. Only under the least of them are the shortest words set at 9, and under that the mark stands.
/// </summary>
public static class MessageLayout
{
    /// <summary>The picture over a sentence, and the one beside it (and the mark alone).</summary>
    public const double Glyph = FamilyShape.IconLarge, SmallGlyph = FamilyShape.Icon;

    /// <summary>The action's button.</summary>
    public const double ActionHeight = FamilyShape.Button;

    /// <summary>The small action, the thin row item's button ([S-18648], owner, 2026-12-10, WR-45): 22 tall, Caption type; the glyph button is as wide.</summary>
    public const double SmallActionHeight = FamilyShape.SmallButton;

    /// <summary>The sentence's lines at most beside a picture, under the large one or beside a button alone, and anywhere.</summary>
    public const int BesideLines = 2, PictureLines = 3, MostLines = 8;

    private const double Noise = 1e-6;

    /// <summary>What a level says. The action (<see cref="Acts"/>) by its label <see cref="Label"/>, or under 0 by its glyph.</summary>
    private readonly record struct Level(int Wording, bool Acts = false, int Label = -1, bool Picture = false, bool Detail = false);

    /// <summary>One arrangement of a level: its shape, the words' step and lines, its glyph (0: none), the size of its button.</summary>
    private readonly record struct Parts(Level Level, MessageForm Form, bool Caption, int Lines, double Glyph = 0, bool Small = false)
    {
        public double Gap => Glyph >= MessageLayout.Glyph ? FamilySpace.S2 : FamilySpace.S1;

        public double ActionGap => Glyph >= MessageLayout.Glyph ? FamilySpace.S3 : Caption && Small ? FamilySpace.S1 : FamilySpace.S2;

        public TypeStep Step => Caption ? FamilyType.Caption : FamilyType.Body;
    }

    /// <summary>Lay <paramref name="m"/> in a card <paramref name="width"/> × <paramref name="height"/>.</summary>
    public static MessageLay Lay(double width, double height, MessageMeasure m)
    {
        ArgumentNullException.ThrowIfNull(m);

        // A card gliding open, or a body its head left no room, has nothing to lay it in.
        if (!(width > 0) || !(height > 0))
        {
            return new MessageLay(MessageForm.Icon, 0, default, default, 0, default, default);
        }

        var levels = Levels(m);
        for (var n = levels.Count - 1; n >= 0; n--)
        {
            foreach (var parts in Arrangements(levels[n], m.Named && levels[n].Wording == 0))
            {
                if (FormFit.ScaleOf(Need(parts, m), width, height) >= 1 - Noise && Stands(parts, m, height))
                {
                    return Place(parts, m, width, height, 1) with { Says = n + 1 };
                }
            }
        }

        // [S-22521] Too small for the family's sizes: the shortest wording at 9, else the mark.
        // Judged without a tolerance: at 40 wide "Nothing" was drawn at 8.5.
        var least = Leasts(m).Where(p => p.Form == MessageForm.Icon || p.Step.FontSize * FormFit.ScaleOf(Need(p, m), width, height) >= ScaleFloor.Text - Noise).ToList();
        var chosen = FormFit.Fit([.. least.Select(p => Need(p, m))], width, height);

        // One least size for words, never one between it and Caption.
        var scale = chosen.Scale >= 1 ? 1 : least[chosen.Index].Form == MessageForm.Icon ? chosen.Scale : ScaleFloor.Text / least[chosen.Index].Step.FontSize;
        return Place(least[chosen.Index], m, width, height, scale) with { Says = least[chosen.Index].Form == MessageForm.Icon ? 0 : 1 };
    }

    /// <summary>[S-22525] A stack keeps the card's own inset over and under it, 12 from 54 high on, not a centred form's smaller one.</summary>
    private static bool Stands(Parts p, MessageMeasure m, double height)
        => p.Form != MessageForm.Stack || Need(p, m).Height + (2 * FamilySpace.InsetAt(height)) <= height + Noise;

    /// <summary>[S-22522] The ladder, from the shortest wording up; a wording or a label that is no shorter than the one before it is left out.</summary>
    private static List<Level> Levels(MessageMeasure m)
    {
        var levels = new List<Level>();
        levels.AddRange(Shorter([.. m.Wordings.Skip(m.Whole).Select(w => w.Caption.Width)]).Select(w => new Level(w + m.Whole)));
        if (levels.Count == 0)
        {
            return levels;
        }

        if (m.Labels is { Count: > 0 } labels)
        {
            if (m.ActionGlyph)
            {
                levels.Add(new Level(m.Whole, Acts: true));
            }

            levels.AddRange(Shorter([.. labels.Select(l => l.Small)]).Select(l => new Level(m.Whole, Acts: true, l)));
        }

        if (m.Named)
        {
            levels.Add(levels[^1] with { Wording = 0 });
        }

        if (m.Pictured)
        {
            levels.Add(levels[^1] with { Picture = true });
        }

        if (m.Detail > 0)
        {
            levels.Add(levels[^1] with { Detail = true });
        }

        return levels;
    }

    /// <summary>The places of the widths that are each less than every one before, the least first.</summary>
    private static IEnumerable<int> Shorter(IReadOnlyList<double> widths)
        => Enumerable.Range(0, widths.Count).Where(i => widths.Take(i).All(w => widths[i] < w)).Reverse();

    /// <summary>[S-22525] The arrangements of a level at the family's own sizes, the preferred first.</summary>
    private static IEnumerable<Parts> Arrangements(Level level, bool named)
    {
        // [S-22530] The name never costs the sentence its step, nor makes a column of it.
        var most = named ? PictureLines : MostLines;

        // The glyph button has the one size; a level without an action no button.
        bool[] buttons = level is { Acts: true, Label: >= 0 } ? [false, true] : [true];
        if (level.Picture)
        {
            // The picture never costs the sentence its step.
            for (var lines = 1; lines <= PictureLines; lines++)
            {
                yield return new Parts(level, MessageForm.Stack, false, lines, Glyph, buttons[0]);
            }

            for (var lines = 1; lines <= most; lines++)
            {
                // Beside a picture three lines are a column of words out of the card's middle.
                foreach (var form in lines <= BesideLines ? new[] { MessageForm.Line, MessageForm.Stack } : [MessageForm.Stack])
                {
                    foreach (var small in buttons)
                    {
                        yield return new Parts(level, form, false, lines, SmallGlyph, small);
                    }
                }
            }

            yield break;
        }

        foreach (var caption in named ? new[] { false } : [false, true])
        {
            for (var lines = 1; lines <= most; lines++)
            {
                if (!level.Acts)
                {
                    yield return new Parts(level, MessageForm.Text, caption, lines);
                    continue;
                }

                foreach (var form in lines <= PictureLines ? new[] { MessageForm.Stack, MessageForm.Line } : [MessageForm.Stack])
                {
                    foreach (var small in buttons)
                    {
                        yield return new Parts(level, form, caption, lines, Small: small);
                    }
                }
            }
        }
    }

    private static IEnumerable<Parts> Leasts(MessageMeasure m)
    {
        if (Levels(m) is { Count: > 0 } levels)
        {
            for (var lines = 1; lines <= MostLines; lines++)
            {
                yield return new Parts(levels[0], MessageForm.Text, true, lines);
            }
        }

        yield return new Parts(new Level(-1), MessageForm.Icon, false, 0, SmallGlyph);
    }

    /// <summary>The room an arrangement needs at its own size.</summary>
    private static FormNeed Need(Parts p, MessageMeasure m)
    {
        if (p.Form == MessageForm.Icon)
        {
            return new FormNeed(0, p.Glyph, p.Glyph, 0, p.Glyph) { Centred = true };
        }

        var (actionWidth, actionHeight) = Action(p, m);
        var text = Math.Max(Words(p, m), p.Level.Detail ? m.Detail : 0);
        var tall = (p.Lines * p.Step.LineHeight) + (p.Level.Detail ? FamilyType.Caption.LineHeight : 0);
        var need = p.Form == MessageForm.Line
            ? new FormNeed(
                1,
                (p.Glyph > 0 ? p.Glyph + FamilySpace.GlyphGap : 0) + text + (p.Level.Acts ? FamilySpace.ColumnGap + actionWidth : 0),
                Math.Max(p.Glyph, Math.Max(tall, actionHeight)),
                p.Step.FontSize,
                p.Glyph)
            : new FormNeed(
                1,
                Math.Max(p.Glyph, Math.Max(text, actionWidth)),
                (p.Glyph > 0 ? p.Glyph + p.Gap : 0) + tall + (p.Level.Acts ? p.ActionGap + actionHeight : 0),
                p.Step.FontSize,
                p.Glyph);
        return need with { Centred = true };
    }

    private static (double Width, double Height) Action(Parts p, MessageMeasure m)
        => p.Level.Acts ? (m.Action(p.Level.Label, p.Small), p.Small ? SmallActionHeight : ActionHeight) : (0, 0);

    private static double Words(Parts p, MessageMeasure m)
        => Wrapped(p.Caption ? m.Wordings[p.Level.Wording].Caption : m.Wordings[p.Level.Wording].Body, p.Lines);

    private static MessageLay Place(Parts p, MessageMeasure m, double width, double height, double scale)
    {
        var need = Need(p, m);
        var left = (width - (need.Width * scale)) / 2;
        var top = (height - (need.Height * scale)) / 2;
        DipRect At(double x, double y, double w, double h) => new(left + (x * scale), top + (y * scale), w * scale, h * scale);

        var lay = new MessageLay(p.Form, p.Glyph * scale, default, default, p.Lines, default, default)
        {
            Scale = scale, Wording = p.Level.Wording, Caption = p.Caption, Label = p.Level.Label, Small = p.Level.Acts && p.Small,
        };
        if (p.Form == MessageForm.Icon)
        {
            return lay with { Glyph = At(0, 0, p.Glyph, p.Glyph) };
        }

        var (actionWidth, actionHeight) = Action(p, m);
        var words = Words(p, m);
        var tall = p.Lines * p.Step.LineHeight;
        var detail = p.Level.Detail ? FamilyType.Caption.LineHeight : 0;
        if (p.Form == MessageForm.Line)
        {
            var x = p.Glyph > 0 ? p.Glyph + FamilySpace.GlyphGap : 0;
            var y = (need.Height - tall - detail) / 2;
            return lay with
            {
                Glyph = p.Glyph > 0 ? At(0, (need.Height - p.Glyph) / 2, p.Glyph, p.Glyph) : default,
                Sentence = At(x, y, words, tall),
                Detail = detail > 0 ? At(x, y + tall, m.Detail, detail) : default,
                Action = p.Level.Acts ? At(need.Width - actionWidth, (need.Height - actionHeight) / 2, actionWidth, actionHeight) : default,
            };
        }

        double Middle(double w) => (need.Width - w) / 2;
        var under = p.Glyph > 0 ? p.Glyph + p.Gap : 0;
        return lay with
        {
            Glyph = p.Glyph > 0 ? At(Middle(p.Glyph), 0, p.Glyph, p.Glyph) : default,
            Sentence = At(Middle(words), under, words, tall),
            Detail = detail > 0 ? At(Middle(m.Detail), under + tall, m.Detail, detail) : default,
            Action = p.Level.Acts ? At(Middle(actionWidth), need.Height - actionHeight, actionWidth, actionHeight) : default,
        };
    }

    /// <summary>The least width the sentence stands in on <paramref name="lines"/> lines, broken between words only.</summary>
    internal static double Wrapped(MessageText text, int lines)
    {
        if (lines <= 1)
        {
            return text.Width;
        }

        var words = text.Words is { Count: > 0 } known ? known : Guessed(text.Width);
        var space = text.Words is { Count: > 0 } ? text.Space : 0;
        var least = words.Max();
        var most = text.Width;
        if (LinesIn(words, space, least) <= lines)
        {
            return Math.Min(most, Math.Ceiling(least) + 1);
        }

        while (most - least > 0.5)
        {
            var middle = (least + most) / 2;
            (least, most) = LinesIn(words, space, middle) <= lines ? (least, middle) : (middle, most);
        }

        // One more than it asks: a text laid a hair narrower than its words breaks once more.
        return Math.Min(text.Width, Math.Ceiling(most) + 1);
    }

    private static int LinesIn(IReadOnlyList<double> words, double space, double width)
    {
        var lines = 1;
        var at = 0.0;
        foreach (var word in words)
        {
            var next = at > 0 ? at + space + word : word;
            if (at > 0 && next > width + Noise)
            {
                lines++;
                next = word;
            }

            at = next;
        }

        return lines;
    }

    private static List<double> Guessed(double sentence)
    {
        var count = Math.Max(1, (int)Math.Ceiling(sentence / (3 * FamilyShape.Icon)));
        return [.. Enumerable.Repeat(sentence / count, count)];
    }
}
