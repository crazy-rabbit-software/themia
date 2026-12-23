using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Message;

/// <summary>The shape the message takes in a card.</summary>
public enum MessageForm
{
    /// <summary>One line, for a card of one line's height: glyph, sentence, the detail after it (cut first), a small action.</summary>
    Line,

    /// <summary>A row, centred: the glyph, the sentence over its detail line, the action at its end.</summary>
    Row,

    /// <summary>A stack, centred: the glyph over the sentence over the detail over the action.</summary>
    Stack,
}

/// <summary>
/// What the view measured of a message's parts, each on one line at its type (0: the part is not there): the sentence (Body), the
/// detail (Caption in a row and a stack, Body in a line), the action's button and its small form (a line's).
/// </summary>
public readonly record struct MessageMeasure(double Sentence, double Detail = 0, double LineDetail = 0, double Action = 0, double SmallAction = 0)
{
    public bool HasDetail => Detail > 0 || LineDetail > 0;

    public bool HasAction => Action > 0;
}

/// <summary>Where each part of a message stands in its card (an empty box: the part is not drawn), and the glyph's size.</summary>
public sealed record MessageLay(MessageForm Form, double GlyphSize, DipRect Glyph, DipRect Sentence, int SentenceLines, DipRect Detail, DipRect Action)
{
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
/// [S-18671] The message base's one layout, pure (owner, 2026-12-10, WR-52: "V3 Stacked centred", the choice read: "icon over
/// sentence over button, centred; the classic empty-state look on big cards, but it switches to the row form whenever the card is
/// under about 100 tall"). In the card's whole box, one inset inside every edge: the stack, centred on both axes, where it fits;
/// else the same parts as one centred row (the glyph, the sentence over its detail, the action at its end) where the row leaves its
/// words at least <see cref="MinText"/>; else the tight stack (the small glyph and gaps, one line of words: a tile, a grid's day);
/// in a card less tall than a row, one line centred down it with the small action. Nothing else is drawn in the card.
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

    /// <summary>The least room the message leaves its words (about four characters): a row with less stacks.</summary>
    public const double MinText = 3 * FamilyShape.Icon;

    /// <summary>The sentence's lines at most in a stack.</summary>
    public const int StackLines = 2;

    private static double SentenceLine => FamilyType.Body.LineHeight;

    private static double DetailLine => FamilyType.Caption.LineHeight;

    /// <summary>The height a row of these parts takes: the glyph, the sentence over its detail, the action, the tallest.</summary>
    public static double RowHeight(MessageMeasure m)
        => Math.Max(Glyph, Math.Max(SentenceLine + (m.HasDetail ? DetailLine : 0), m.HasAction ? ActionHeight : 0));

    /// <summary>[S-18671] Lay <paramref name="m"/> in a card <paramref name="width"/> × <paramref name="height"/>.</summary>
    public static MessageLay Lay(double width, double height, MessageMeasure m)
    {
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var tall = Math.Max(0, height - (2 * FamilySpace.Inset));
        if (tall + LayoutMath.Tolerance < RowHeight(m))
        {
            return LineOf(width, height, m);
        }

        var stack = StackOf(width, height, m);
        if (stack is { Tight: false })
        {
            return stack.Lay;
        }

        return TextRoom(inner, m) + LayoutMath.Tolerance >= MinText || stack is null ? RowOf(width, height, m) : stack.Lay;
    }

    /// <summary>The room a row leaves its words: the inside less the glyph and its gap, and the action and its gap.</summary>
    private static double TextRoom(double inner, MessageMeasure m)
        => inner - Glyph - FamilySpace.GlyphGap - (m.HasAction ? FamilySpace.ColumnGap + m.Action : 0);

    private static MessageLay RowOf(double width, double height, MessageMeasure m)
    {
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var rowHeight = RowHeight(m);
        var room = Math.Max(0, TextRoom(inner, m));
        var text = Math.Min(room, Math.Max(m.Sentence, m.Detail));
        var action = m.HasAction ? Math.Min(m.Action, Math.Max(0, inner - Glyph - FamilySpace.GlyphGap)) : 0;

        // One block as wide as its parts, centred on both axes.
        var top = (height - rowHeight) / 2;
        var blockWidth = Glyph + FamilySpace.GlyphGap + text + (m.HasAction ? FamilySpace.ColumnGap + action : 0);
        var left = (width - Math.Min(blockWidth, inner)) / 2;

        var textHeight = SentenceLine + (m.HasDetail ? DetailLine : 0);
        var textTop = top + ((rowHeight - textHeight) / 2);
        var textLeft = left + Glyph + FamilySpace.GlyphGap;
        return new MessageLay(
            MessageForm.Row,
            Glyph,
            new DipRect(left, top + ((rowHeight - Glyph) / 2), Glyph, Glyph),
            new DipRect(textLeft, textTop, Math.Min(text, m.Sentence), SentenceLine),
            1,
            m.HasDetail ? new DipRect(textLeft, textTop + SentenceLine, Math.Min(text, m.Detail), DetailLine) : default,
            m.HasAction ? new DipRect(left + blockWidth - action, top + ((rowHeight - ActionHeight) / 2), action, ActionHeight) : default);
    }

    private static MessageLay LineOf(double width, double height, MessageMeasure m)
    {
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var action = m.HasAction ? Math.Min(m.SmallAction, Math.Max(0, inner - LineGlyph - FamilySpace.GlyphGap)) : 0;
        var room = Math.Max(0, inner - LineGlyph - FamilySpace.GlyphGap - (m.HasAction ? FamilySpace.S2 + action : 0));
        var sentence = Math.Min(m.Sentence, room);

        // The detail stands after the sentence and is cut first: it has what the sentence leaves.
        var detailRoom = room - sentence - FamilySpace.S2;
        var detail = m.LineDetail > 0 && detailRoom > LayoutMath.Tolerance ? Math.Min(m.LineDetail, detailRoom) : 0;
        var text = sentence + (detail > 0 ? FamilySpace.S2 + detail : 0);
        var blockWidth = LineGlyph + FamilySpace.GlyphGap + text + (m.HasAction ? FamilySpace.S2 + action : 0);
        var left = (width - Math.Min(blockWidth, inner)) / 2;
        var middle = height / 2;
        var textLeft = left + LineGlyph + FamilySpace.GlyphGap;
        return new MessageLay(
            MessageForm.Line,
            LineGlyph,
            new DipRect(left, middle - (LineGlyph / 2), LineGlyph, LineGlyph),
            new DipRect(textLeft, middle - (SentenceLine / 2), sentence, SentenceLine),
            1,
            detail > 0 ? new DipRect(textLeft + sentence + FamilySpace.S2, middle - (SentenceLine / 2), detail, SentenceLine) : default,
            m.HasAction ? new DipRect(left + blockWidth - action, middle - (SmallActionHeight / 2), action, SmallActionHeight) : default);
    }

    /// <summary>A stack laid, and whether it had to be the tight one (the small glyph, the small gaps, one line).</summary>
    private sealed record Stacked(MessageLay Lay, bool Tight);

    /// <summary>
    /// The stack in the card, the first of its forms that fits the inside: the large glyph and two lines of words, then the small
    /// glyph and the small gaps, then one line, then no detail; null where none fits.
    /// </summary>
    private static Stacked? StackOf(double width, double height, MessageMeasure m)
    {
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var tall = Math.Max(0, height - (2 * FamilySpace.Inset));
        var wraps = inner > 0 ? (int)Math.Ceiling((m.Sentence - LayoutMath.Tolerance) / inner) : 1;
        var lines = Math.Clamp(wraps, 1, StackLines);
        (double Glyph, double Gap, double ActionGap, int Lines, bool Detail, bool Tight)[] tries =
        [
            (Glyph, FamilySpace.S2, FamilySpace.S3, lines, m.HasDetail, false),
            (LineGlyph, FamilySpace.S1, FamilySpace.S2, lines, m.HasDetail, true),
            (LineGlyph, FamilySpace.S1, FamilySpace.S2, 1, m.HasDetail, true),
            (LineGlyph, FamilySpace.S1, FamilySpace.S2, 1, false, true),
        ];

        foreach (var (glyph, gap, actionGap, count, detail, tight) in tries)
        {
            var stackHeight = glyph + gap + (count * SentenceLine) + (detail ? DetailLine : 0) + (m.HasAction ? actionGap + ActionHeight : 0);
            if (stackHeight > tall + LayoutMath.Tolerance)
            {
                continue;
            }

            var top = (height - stackHeight) / 2;
            double Centred(double w) => (width - w) / 2;
            var sentence = Math.Min(inner, m.Sentence);
            var detailWidth = Math.Min(inner, m.Detail);
            var action = Math.Min(inner, m.Action);
            var y = top;
            var glyphBox = new DipRect(Centred(glyph), y, glyph, glyph);
            y += glyph + gap;
            var sentenceBox = new DipRect(Centred(count > 1 ? inner : sentence), y, count > 1 ? inner : sentence, count * SentenceLine);
            y += count * SentenceLine;
            var detailBox = detail ? new DipRect(Centred(detailWidth), y, detailWidth, DetailLine) : default;
            y += detail ? DetailLine : 0;
            var actionBox = m.HasAction ? new DipRect(Centred(action), y + actionGap, action, ActionHeight) : default;
            return new Stacked(new MessageLay(MessageForm.Stack, glyph, glyphBox, sentenceBox, count, detailBox, actionBox), tight);
        }

        return null;
    }
}
