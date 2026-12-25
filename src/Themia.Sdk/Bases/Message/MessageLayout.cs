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

    /// <summary>A trouble's mark alone (<see cref="MessageRules.Mark"/>): a card in which no wording is legible.</summary>
    Icon,

    /// <summary>[S-22521] <see cref="MessageLayout.Unsaid"/> alone: the same for a message that is no trouble, which has no mark.</summary>
    Dash,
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
    /// <summary>[S-22530] The widget's name in Caption, over the sentence; null: the sentence or a title bar says it.</summary>
    public MessageText? Name { get; init; }

    /// <summary>[S-22529] It has a picture beside its words, or alone; without one <see cref="Dash"/> stands where no word does.</summary>
    public bool Pictured { get; init; } = true;

    /// <summary>The width of <see cref="MessageLayout.Unsaid"/> in Caption.</summary>
    public double Dash { get; init; } = FamilyType.CaptionSize;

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

    /// <summary>[S-22530] The widget's name, over the sentence, and its lines.</summary>
    public DipRect Name { get; init; }

    /// <summary>The lines of <see cref="Name"/>.</summary>
    public int NameLines { get; init; }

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
            var boxes = new[] { Glyph, Name, Sentence, Detail, Action }.Where(b => b.Width > 0 && b.Height > 0).ToList();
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
/// wording, the action, the widget's name, the longer wordings up to the whole sentence, all of it on the Body step, the picture, the detail line. Every
/// level holds all of the one before, so a larger card never says less nor sets its words smaller; for its button alone it says the sentence shorter. A level has a few arrangements in one order (the
/// stack, a tighter stack, a line), all at the family's own sizes, chosen by the box and never by the kind; the richest level with one that fits is drawn (<see cref="FormFit"/>), centred, with bare room round it
/// in a large card. Only under the least of them are the shortest words set at 9, and under that a trouble's mark, or the dash.
/// </summary>
public static class MessageLayout
{
    /// <summary>[S-22521] What stands for a message that is no trouble where not even its shortest words do, as for a value nobody knows.</summary>
    public const string Unsaid = "--";

    /// <summary>The picture over a sentence, and the one beside it (and the mark alone).</summary>
    public const double Glyph = FamilyShape.IconLarge, SmallGlyph = FamilyShape.Icon;

    /// <summary>The action's button.</summary>
    public const double ActionHeight = FamilyShape.Button;

    /// <summary>The small action, the thin row item's button ([S-18648], owner, 2026-12-10, WR-45): 22 tall, Caption type; the glyph button is as wide.</summary>
    public const double SmallActionHeight = FamilyShape.SmallButton;

    /// <summary>The sentence's lines at most beside a picture, under the large one or beside a button alone, and anywhere.</summary>
    public const int BesideLines = 2, PictureLines = 3, MostLines = 8;

    private const double Noise = 1e-6;

    /// <summary>
    /// What a level says. The name over it (<see cref="Name"/>; in a strip its width alone is kept), the action (<see cref="Acts"/>) by its label <see cref="Label"/>, or under 0 by its
    /// glyph; <see cref="Body"/>: its words on the Body step, else Caption.
    /// </summary>
    private readonly record struct Level(int Wording, bool Name = false, bool Acts = false, int Label = -1, bool Body = false, bool Picture = false, bool Detail = false);

    /// <summary>One arrangement of a level: its shape, the sentence's lines and the name's, its glyph (0: none), the size of its button.</summary>
    private readonly record struct Parts(Level Level, MessageForm Form, int Lines, double Glyph = 0, bool Small = true, int NameLines = 0)
    {
        public double Gap => Glyph >= MessageLayout.Glyph ? FamilySpace.S2 : FamilySpace.S1;

        public double ActionGap => Glyph >= MessageLayout.Glyph ? FamilySpace.S3 : !Level.Body ? FamilySpace.S1 : FamilySpace.S2;

        public TypeStep Step => Level.Body ? FamilyType.Body : FamilyType.Caption;

        public double NameTall => NameLines * FamilyType.Caption.LineHeight;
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

        var strip = Strip(m, height);
        var levels = Levels(m);
        for (var n = levels.Count - 1; n >= 0; n--)
        {
            foreach (var parts in Arrangements(levels[n], strip))
            {
                if (FormFit.ScaleOf(Need(parts, m), width, height) >= 1 - Noise && Stands(parts, m, height))
                {
                    return Place(parts, m, width, height, 1) with { Says = n + 1 };
                }
            }
        }

        // [S-22521] Too small for the family's sizes: the shortest wording at 9, else a trouble's mark, or the dash.
        // Judged without a tolerance: at 40 wide "Nothing" was drawn at 8.5.
        var least = Leasts(m).Where(p => p.Form is MessageForm.Icon or MessageForm.Dash || p.Step.FontSize * FormFit.ScaleOf(Need(p, m), width, height) >= ScaleFloor.Text - Noise).ToList();
        var chosen = FormFit.Fit([.. least.Select(p => Need(p, m))], width, height);

        // One least size for words, never one between it and Caption.
        var scale = chosen.Scale >= 1 ? 1 : least[chosen.Index].Form == MessageForm.Icon ? chosen.Scale : ScaleFloor.Text / least[chosen.Index].Step.FontSize;
        if (scale <= 0)
        {
            // No room for anything within the insets: nothing drawn, at a scale a part can be laid at.
            return new MessageLay(MessageForm.Icon, 0, default, default, 0, default, default);
        }

        return Place(least[chosen.Index], m, width, height, scale) with { Says = least[chosen.Index].Form == MessageForm.Text ? 1 : 0 };
    }

    /// <summary>
    /// [S-22530] The card has a name to say and no height for it over a line of the sentence: the sentence stands alone. By the height only, and what
    /// comes after the name still asks its width, so a higher card, which says the name too, never loses it.
    /// </summary>
    private static bool Strip(MessageMeasure m, double height)
        => m.Name is not null && height - (2 * FamilySpace.CentredInsetAt(height)) < FamilyType.Caption.LineHeight + FamilyType.Body.LineHeight - Noise;

    /// <summary>[S-22525] A stack keeps the card's own inset over and under it, 12 from 54 high on, not a centred form's smaller one.</summary>
    private static bool Stands(Parts p, MessageMeasure m, double height)
        => p.Form != MessageForm.Stack || Need(p, m).Height + (2 * FamilySpace.InsetAt(height)) <= height + Noise;

    /// <summary>
    /// [S-22522] The ladder, from the shortest wording up; a wording or a label that is no shorter than the one before it is left out. With an
    /// action every level that has it comes after all that do not ([S-22526]): from the box where the shortest wording and the button fit the
    /// button stands. The Body step comes after everything the words share the card with, so nothing that joins them later sets them smaller.
    /// </summary>
    private static List<Level> Levels(MessageMeasure m)
    {
        var wordings = Shorter([.. m.Wordings.Select(w => w.Caption.Width)]).ToList();
        if (wordings.Count == 0)
        {
            return [];
        }

        var shortest = new Level(wordings[0]);
        var levels = new List<Level> { shortest };
        var labels = m.Labels is { Count: > 0 } all ? Shorter([.. all.Select(l => l.Small)]).ToList() : [];
        if (labels.Count > 0)
        {
            Say();
            if (m.ActionGlyph)
            {
                levels.Add(shortest with { Acts = true });
                Name();
                levels.Add(levels[^1] with { Label = labels[0] });
            }
            else
            {
                levels.Add(shortest with { Acts = true, Label = labels[0] });
                Name();
            }

            Longer();
            levels.AddRange(labels.Skip(1).Select(l => levels[^1] with { Label = l }).ToList());
        }
        else
        {
            Say();
        }

        levels.Add(levels[^1] with { Body = true });
        if (m.Pictured)
        {
            levels.Add(levels[^1] with { Picture = true });
        }

        if (m.Detail > 0)
        {
            levels.Add(levels[^1] with { Detail = true });
        }

        return levels;

        void Say()
        {
            Name();
            Longer();
        }

        void Name()
        {
            if (m.Name is not null)
            {
                levels.Add(levels[^1] with { Name = true });
            }
        }

        void Longer() => levels.AddRange(wordings.Skip(1).Select(w => levels[^1] with { Wording = w }).ToList());
    }

    /// <summary>The places of the widths that are each less than every one before, the least first.</summary>
    private static IEnumerable<int> Shorter(IReadOnlyList<double> widths)
        => Enumerable.Range(0, widths.Count).Where(i => widths.Take(i).All(w => widths[i] < w)).Reverse();

    /// <summary>[S-22525] The arrangements of a level at the family's own sizes, the preferred first: a stack wherever one stands, else a line.</summary>
    private static IEnumerable<Parts> Arrangements(Level level, bool strip)
    {
        // [S-22530] What a strip says beside the sentence stands on one line.
        var most = strip && level.Name ? 1 : MostLines;

        // The glyph button has the one size, and words on Caption the small button.
        bool[] buttons = level is { Acts: true, Label: >= 0, Body: true } ? [false, true] : [true];
        foreach (var name in level.Name && !strip ? new[] { 1, 2 } : [0])
        {
            if (!level.Acts && !level.Picture)
            {
                for (var lines = 1; lines <= most; lines++)
                {
                    yield return new Parts(level, MessageForm.Text, lines, NameLines: name);
                }

                continue;
            }

            if (level.Picture)
            {
                for (var lines = 1; lines <= PictureLines; lines++)
                {
                    yield return new Parts(level, MessageForm.Stack, lines, Glyph, buttons[0], name);
                }
            }

            var glyph = level.Picture ? SmallGlyph : 0;
            for (var lines = 1; lines <= most; lines++)
            {
                foreach (var small in buttons)
                {
                    yield return new Parts(level, MessageForm.Stack, lines, glyph, small, name);
                }
            }

            // Beside a picture three lines are a column of words out of the card's middle.
            for (var lines = 1; lines <= Math.Min(most, level.Picture ? BesideLines : PictureLines); lines++)
            {
                yield return new Parts(level, MessageForm.Line, lines, glyph, NameLines: name);
            }
        }
    }

    private static IEnumerable<Parts> Leasts(MessageMeasure m)
    {
        if (Levels(m) is { Count: > 0 } levels)
        {
            for (var lines = 1; lines <= MostLines; lines++)
            {
                yield return new Parts(levels[0], MessageForm.Text, lines);
            }
        }

        yield return m.Pictured ? new Parts(new Level(-1), MessageForm.Icon, 0, SmallGlyph) : new Parts(new Level(-1), MessageForm.Dash, 1);
    }

    /// <summary>The room an arrangement needs at its own size.</summary>
    private static FormNeed Need(Parts p, MessageMeasure m)
    {
        if (p.Form == MessageForm.Icon)
        {
            return new FormNeed(0, p.Glyph, p.Glyph, 0, p.Glyph) { Centred = true };
        }

        if (p.Form == MessageForm.Dash)
        {
            return new FormNeed(0, m.Dash, p.Step.LineHeight, p.Step.FontSize, 0) { Centred = true };
        }

        var (actionWidth, actionHeight) = Action(p, m);
        var text = Column(p, m);
        var tall = p.NameTall + (p.Lines * p.Step.LineHeight) + (p.Level.Detail ? FamilyType.Caption.LineHeight : 0);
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
        => Wrapped(p.Level.Body ? m.Wordings[p.Level.Wording].Body : m.Wordings[p.Level.Wording].Caption, p.Lines);

    /// <summary>The words' column: the sentence, the name over it and the detail under it. In a strip the name's width is kept though it is not said.</summary>
    private static double Column(Parts p, MessageMeasure m)
        => Math.Max(Words(p, m), Math.Max(p.Level.Detail ? m.Detail : 0,
            m.Name is { } name && p.Level.Name ? Wrapped(name, Math.Max(1, p.NameLines)) : 0));

    private static MessageLay Place(Parts p, MessageMeasure m, double width, double height, double scale)
    {
        var need = Need(p, m);
        var left = (width - (need.Width * scale)) / 2;
        var top = (height - (need.Height * scale)) / 2;
        DipRect At(double x, double y, double w, double h) => new(left + (x * scale), top + (y * scale), w * scale, h * scale);

        var lay = new MessageLay(p.Form, p.Glyph * scale, default, default, p.Lines, default, default)
        {
            Scale = scale, Wording = p.Level.Wording, Caption = !p.Level.Body && p.Form != MessageForm.Icon, NameLines = p.NameLines, Label = p.Level.Label, Small = p.Level.Acts && p.Small,
        };
        if (p.Form == MessageForm.Icon)
        {
            return lay with { Glyph = At(0, 0, p.Glyph, p.Glyph) };
        }

        if (p.Form == MessageForm.Dash)
        {
            return lay with { Sentence = At(0, 0, m.Dash, p.Step.LineHeight) };
        }

        var (actionWidth, actionHeight) = Action(p, m);
        var words = Words(p, m);
        var tall = p.Lines * p.Step.LineHeight;
        var name = p.NameLines > 0 ? Wrapped(m.Name!, p.NameLines) : 0;
        var detail = p.Level.Detail ? FamilyType.Caption.LineHeight : 0;
        if (p.Form == MessageForm.Line)
        {
            var x = p.Glyph > 0 ? p.Glyph + FamilySpace.GlyphGap : 0;
            var y = p.NameTall + ((need.Height - p.NameTall - tall - detail) / 2);
            return lay with
            {
                Glyph = p.Glyph > 0 ? At(0, (need.Height - p.Glyph) / 2, p.Glyph, p.Glyph) : default,
                Name = name > 0 ? At(x, y - p.NameTall, name, p.NameTall) : default,
                Sentence = At(x, y, words, tall),
                Detail = detail > 0 ? At(x, y + tall, m.Detail, detail) : default,
                Action = p.Level.Acts ? At(need.Width - actionWidth, (need.Height - actionHeight) / 2, actionWidth, actionHeight) : default,
            };
        }

        double Middle(double w) => (need.Width - w) / 2;
        var under = (p.Glyph > 0 ? p.Glyph + p.Gap : 0) + p.NameTall;
        return lay with
        {
            Glyph = p.Glyph > 0 ? At(Middle(p.Glyph), 0, p.Glyph, p.Glyph) : default,
            Name = name > 0 ? At(Middle(name), under - p.NameTall, name, p.NameTall) : default,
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
