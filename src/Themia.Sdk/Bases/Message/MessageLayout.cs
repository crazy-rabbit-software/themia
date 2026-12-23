using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Message;

/// <summary>The shape the message takes in a card.</summary>
public enum MessageForm
{
    /// <summary>A strip: the small glyph, the sentence and the small action in one line.</summary>
    Line,

    /// <summary>A row, centred: the glyph, the sentence over its detail line, the action at its end.</summary>
    Row,

    /// <summary>A stack, centred: the glyph over the sentence over the detail over the action.</summary>
    Stack,

    /// <summary>[S-20790] The sentence alone.</summary>
    Text,

    /// <summary>[S-20790] The glyph alone: a card in which no word is legible.</summary>
    Icon,
}

/// <summary>
/// What the view measured of a message's parts, each on one line at its type (0: the part is not there): the sentence (Body), the
/// detail (Caption), the action's button and its small form (a line's).
/// </summary>
public readonly record struct MessageMeasure(double Sentence, double Detail = 0, double Action = 0, double SmallAction = 0)
{
    /// <summary>The widths of what the sentence may break between (its words; a script without spaces its letters); null: not known, breaks about every word's width.</summary>
    public IReadOnlyList<double>? Words { get; init; }

    /// <summary>The width of the space between two of <see cref="Words"/>.</summary>
    public double Space { get; init; }

    public bool HasDetail => Detail > 0;

    public bool HasAction => Action > 0;
}

/// <summary>
/// Where each part of a message stands in its card, in the card's DIPs (an empty box: the part is not drawn), the glyph's size as
/// drawn and the scale the parts are drawn at (their boxes hold it already).
/// </summary>
public sealed record MessageLay(MessageForm Form, double GlyphSize, DipRect Glyph, DipRect Sentence, int SentenceLines, DipRect Detail, DipRect Action)
{
    public double Scale { get; init; } = 1;

    /// <summary>[S-20790] How much it says: the <see cref="FormNeed.Detail"/> of its form.</summary>
    public int Says { get; init; }

    /// <summary>The action is the small button (a line's).</summary>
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
/// [S-18671] [S-20790] The message base's one layout, pure. Where the card holds all of it at its natural size it stands as the
/// owner chose it (2026-12-10, WR-52: "V3 Stacked centred ... but it switches to the row form whenever the card is under about 100
/// tall"): the stack, else the row, every word whole. A smaller card takes a form (<see cref="FormFit"/>), the parts leaving in one
/// order: the detail, the glyph, the action, last the words; then the glyph stands alone. In every form the sentence wraps to as
/// many lines as it needs and is never cut. A message is a note, not a reading: it grows only in a card more than three times its
/// size, to at most twice its type.
/// </summary>
public static class MessageLayout
{
    /// <summary>The glyph of a row and a stack (the row item's lead).</summary>
    public const double Glyph = FamilyShape.IconLarge;

    /// <summary>The glyph of a line and of the tight stack (the thin row item's lead).</summary>
    public const double LineGlyph = FamilyShape.Icon;

    /// <summary>The action's button in a row and a stack.</summary>
    public const double ActionHeight = FamilyShape.Button;

    /// <summary>
    /// The small action of a line: the thin row item's button ([S-18648], owner, 2026-12-10, WR-45: "in the thin row the button
    /// should have a different size"), 22 tall, Caption type.
    /// </summary>
    public const double SmallActionHeight = FamilyShape.SmallButton;

    /// <summary>The sentence's lines at most at the natural size, and in a small card.</summary>
    public const int StackLines = 2, MostLines = 8;

    /// <summary>[S-20790] A message grows with a card larger than this both ways (every natural card is smaller), to at most twice, and never past half of it.</summary>
    public const double LargeCard = 400, LargeShare = 0.5, MostScale = 2;

    private const double Noise = 1e-6;

    private static double SentenceLine => FamilyType.Body.LineHeight;

    private static double DetailLine => FamilyType.Caption.LineHeight;

    /// <summary>The parts one arrangement draws: how much it says, its shape, its glyph (0: none), its sentence's lines, its detail and its action.</summary>
    private readonly record struct Parts(int Detail, MessageForm Form, double Glyph, int Lines, bool Second, bool Action, bool Small = false)
    {
        public double Gap => Glyph >= MessageLayout.Glyph ? FamilySpace.S2 : FamilySpace.S1;

        public double ActionGap => Glyph >= MessageLayout.Glyph ? FamilySpace.S3 : FamilySpace.S2;
    }

    /// <summary>[S-18671] Lay <paramref name="m"/> in a card <paramref name="width"/> × <paramref name="height"/>.</summary>
    public static MessageLay Lay(double width, double height, MessageMeasure m)
    {
        // A card gliding open, or a body its head left no room, has nothing to lay it in.
        if (!(width > 0) || !(height > 0))
        {
            return new MessageLay(MessageForm.Icon, 0, default, default, 0, default, default) { Scale = 1 };
        }

        // The whole message at its natural size, the stack before the row.
        foreach (var whole in Whole(m))
        {
            var need = Need(whole, m);
            var scale = FormFit.ScaleOf(need, width, height);
            if (scale >= 1 - Noise)
            {
                var share = Math.Min(width * LargeShare / Math.Max(1, need.Width), height * LargeShare / Math.Max(1, need.Height));
                var grown = Math.Min(share, Math.Min(width, height) / LargeCard);
                return Place(whole, m, width, height, Math.Clamp(Math.Min(grown, scale), 1, MostScale));
            }
        }

        var forms = Forms(m).ToList();
        var chosen = FormFit.Fit([.. forms.Select(f => Need(f, m))], width, height);

        // Of the arrangements that say the same, the first that stands at its natural size: not the one with the most lines.
        var says = forms[chosen.Index].Detail;
        if (forms.Where(f => f.Detail == says && f.Form != MessageForm.Icon).Select(f => (Parts?)f).FirstOrDefault(f => FormFit.ScaleOf(Need(f!.Value, m), width, height) >= 1 - Noise) is { } calm)
        {
            return Place(calm, m, width, height, 1);
        }

        return Place(forms[chosen.Index], m, width, height, forms[chosen.Index].Form == MessageForm.Icon ? Math.Min(MostScale, chosen.Scale) : Math.Min(1, chosen.Scale));
    }

    private static IEnumerable<Parts> Whole(MessageMeasure m)
    {
        for (var lines = 1; lines <= StackLines; lines++)
        {
            yield return new Parts(5, MessageForm.Stack, Glyph, lines, m.HasDetail, m.HasAction);
        }

        yield return new Parts(5, MessageForm.Row, Glyph, 1, m.HasDetail, m.HasAction);
    }

    /// <summary>[S-20790] The forms of a card that does not hold the whole message at its natural size, the richest first.</summary>
    private static IEnumerable<Parts> Forms(MessageMeasure m)
    {
        for (var lines = 1; m.HasDetail && lines <= MostLines; lines++)
        {
            yield return new Parts(5, MessageForm.Stack, Glyph, lines, true, m.HasAction);
            yield return new Parts(5, MessageForm.Row, Glyph, lines, true, m.HasAction);
        }

        for (var lines = 1; lines <= MostLines; lines++)
        {
            yield return new Parts(4, MessageForm.Stack, Glyph, lines, false, m.HasAction);
            yield return new Parts(4, MessageForm.Row, Glyph, lines, false, m.HasAction);
            yield return new Parts(4, MessageForm.Stack, LineGlyph, lines, false, m.HasAction);
            yield return new Parts(4, MessageForm.Line, LineGlyph, lines, false, m.HasAction, Small: true);
        }

        for (var lines = 1; m.HasAction && lines <= MostLines; lines++)
        {
            yield return new Parts(3, MessageForm.Stack, 0, lines, false, true);
            yield return new Parts(3, MessageForm.Line, 0, lines, false, true, Small: true);
        }

        for (var lines = 1; lines <= MostLines; lines++)
        {
            yield return new Parts(2, MessageForm.Text, 0, lines, false, false);
        }

        yield return new Parts(0, MessageForm.Icon, Glyph, 0, false, false);
    }

    private static bool Across(MessageForm form) => form is MessageForm.Row or MessageForm.Line;

    /// <summary>The room an arrangement needs at its natural size.</summary>
    private static FormNeed Need(Parts p, MessageMeasure m)
    {
        if (p.Form == MessageForm.Icon)
        {
            return new FormNeed(p.Detail, p.Glyph, p.Glyph, 0, p.Glyph) { Centred = true };
        }

        var (actionWidth, actionHeight) = p.Action ? p.Small ? (m.SmallAction, SmallActionHeight) : (m.Action, ActionHeight) : (0, 0);
        var text = Math.Max(Wrapped(m, p.Lines), p.Second ? m.Detail : 0);
        var tall = (p.Lines * SentenceLine) + (p.Second ? DetailLine : 0);
        var least = p.Second || (p.Action && p.Small) ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize;
        var need = Across(p.Form)
            ? new FormNeed(
                p.Detail,
                (p.Glyph > 0 ? p.Glyph + FamilySpace.GlyphGap : 0) + text + (p.Action ? (p.Small ? FamilySpace.S2 : FamilySpace.ColumnGap) + actionWidth : 0),
                Math.Max(p.Glyph, Math.Max(tall, actionHeight)),
                least,
                p.Glyph)
            : new FormNeed(
                p.Detail,
                Math.Max(p.Glyph, Math.Max(text, actionWidth)),
                (p.Glyph > 0 ? p.Glyph + p.Gap : 0) + tall + (p.Action ? p.ActionGap + actionHeight : 0),
                least,
                p.Glyph);
        return need with { Centred = true, Reads = FamilyType.Body.FontSize };
    }

    private static MessageLay Place(Parts p, MessageMeasure m, double width, double height, double scale)
    {
        var need = Need(p, m);
        var left = (width - (need.Width * scale)) / 2;
        var top = (height - (need.Height * scale)) / 2;
        DipRect At(double x, double y, double w, double h) => new(left + (x * scale), top + (y * scale), w * scale, h * scale);

        var (actionWidth, actionHeight) = p.Action ? p.Small ? (m.SmallAction, SmallActionHeight) : (m.Action, ActionHeight) : (0, 0);
        var words = p.Lines > 0 ? Wrapped(m, p.Lines) : 0;
        var tall = p.Lines * SentenceLine;
        var lay = new MessageLay(p.Form, p.Glyph * scale, default, default, p.Lines, default, default) { Scale = scale, Says = p.Detail, Small = p.Small };
        if (Across(p.Form))
        {
            var x = p.Glyph > 0 ? p.Glyph + FamilySpace.GlyphGap : 0;
            var y = (need.Height - tall - (p.Second ? DetailLine : 0)) / 2;
            return lay with
            {
                Glyph = p.Glyph > 0 ? At(0, (need.Height - p.Glyph) / 2, p.Glyph, p.Glyph) : default,
                Sentence = At(x, y, words, tall),
                Detail = p.Second ? At(x, y + tall, m.Detail, DetailLine) : default,
                Action = p.Action ? At(need.Width - actionWidth, (need.Height - actionHeight) / 2, actionWidth, actionHeight) : default,
            };
        }

        double Middle(double w) => (need.Width - w) / 2;
        var under = p.Glyph > 0 && p.Lines > 0 ? p.Glyph + p.Gap : 0;
        return lay with
        {
            Glyph = p.Glyph > 0 ? At(Middle(p.Glyph), 0, p.Glyph, p.Glyph) : default,
            Sentence = p.Lines > 0 ? At(Middle(words), under, words, tall) : default,
            Detail = p.Second ? At(Middle(m.Detail), under + tall, m.Detail, DetailLine) : default,
            Action = p.Action ? At(Middle(actionWidth), need.Height - actionHeight, actionWidth, actionHeight) : default,
        };
    }

    /// <summary>The least width the sentence stands in on <paramref name="lines"/> lines, broken between words only.</summary>
    internal static double Wrapped(MessageMeasure m, int lines)
    {
        if (lines <= 1)
        {
            return m.Sentence;
        }

        var words = m.Words is { Count: > 0 } known ? known : Guessed(m.Sentence);
        var space = m.Words is { Count: > 0 } ? m.Space : 0;
        var least = words.Max();
        var most = m.Sentence;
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
        return Math.Min(m.Sentence, Math.Ceiling(most) + 1);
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
