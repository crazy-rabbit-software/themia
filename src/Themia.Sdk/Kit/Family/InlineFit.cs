using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-13950] What an inline box (the one <c>InlineBox</c>) is, in the box of the words it stands in for: as tall as their
/// lines, no padding and no frame round its text (so the text stands where theirs stood), one line never wrapping
/// taller. The platform's text box would add a 32 minimum, padding of 10 and 5, a frame of 1 and a clear button, and
/// wrap long words onto more lines: each of those, in an add row of 28, grew the row and shortened the list over it
/// (owner, 2026-11-19: "layout shifts for these kind of inputs should never happen").
/// </summary>
/// <param name="Height">The box's height: the words' lines exactly.</param>
/// <param name="TextInset">Between the box's edge and its text: none, so the text edge is the words' edge.</param>
/// <param name="Wraps">Whether its text wraps: only a box of more than one line does, inside its lines.</param>
public readonly record struct InlineFit(double Height, double TextInset, bool Wraps)
{
    /// <summary>How far a box may stand from where the measure expects it: a device pixel's rounding at 150 %.</summary>
    public const double Tolerance = 0.75;

    /// <summary>
    /// [S-20455] The face the platform's box is set to for words XAML draws in <paramref name="face"/> (<see cref="InkMeter.FaceOf"/>) at <paramref name="fontSize"/>, and
    /// what is added to their tracking. The box knows the variable font by its family alone: an optical size's own name ("Segoe UI
    /// Variable Text") draws as plain Segoe UI. That is the words' look at 14, but thinner and narrower than a Caption's words
    /// (a folder tile's name went from 45 to 44 wide and lost weight as its rename opened). A Caption's box takes the family itself, whose
    /// default stands a little wider than the words, and draws it closer by as much: measured on the renders at 150 %, its ink begins and
    /// ends on the same pixels across. [S-23702] The same from 20 up (a heading's title): plain Segoe UI's letters are other letters there ("C", "s"),
    /// seen at once at 40, while the family's are the words' own, drawn closer by 16: over many titles the width nearest theirs, within a hundredth and a half of it.
    /// </summary>
    public static (string Face, int Tracking) BoxFace(string face, double fontSize)
        => !(face ?? string.Empty).StartsWith(VariableFamily, StringComparison.OrdinalIgnoreCase) ? (face ?? string.Empty, 0)
            : fontSize <= FamilyType.Caption.FontSize ? (VariableFamily, -12)
            : fontSize >= FamilyType.Title.FontSize ? (VariableFamily, -16)
            : (face!, 0);

    /// <summary>
    /// [S-24473] The same for the box several lines are typed in, a rich one: it knows an optical size by its name, so from 20 up it is set in the words' own; a Caption's,
    /// which it draws thinner too, is the family's.
    /// </summary>
    public static (string Face, int Tracking) WritingFace(string face, double fontSize)
        => fontSize >= FamilyType.Title.FontSize ? (face ?? string.Empty, 0) : BoxFace(face!, fontSize);

    private const string VariableFamily = "Segoe UI Variable";

    /// <summary>
    /// [S-15793] [S-20457] How far the box's text moves to stand on its words' baseline (WR-12: "An inline input stands in exactly the box
    /// of what it replaces"; WR-111: "the add task button input field changes the font type when clicked"), in DIPs that are whole device pixels
    /// at <paramref name="scale"/>, down (up is negative). The words draw their baseline (<paramref name="words"/> under their top) on the
    /// nearest device pixel; the platform's box draws its own at its face's <paramref name="ascent"/> cut to whole DIPs, and that on the
    /// nearest device pixel. Measured on the window's own composed pixels at 150 % and the render's at 100 %, in Segoe UI Variable and Georgia,
    /// every step: a Caption 1 px at both, a Body 1, a serif's Title 7 and 5. One fixed length of DIPs cannot be right at both.
    /// </summary>
    public static double BaselineShift(double words, double ascent, double scale)
        => double.IsFinite(words) && double.IsFinite(ascent) && words > 0 && ascent > 0
            ? ItemSize.OnPixels(words, scale) - ItemSize.OnPixels(Math.Floor(ascent + 0.001), scale)
            : 0;

    /// <summary>
    /// [S-15793] The box's text is set in its words' type (WR-111): the face DirectWrite draws, the size and the weight. A
    /// finding for each that differs.
    /// </summary>
    public static IEnumerable<string> Typed(InlineType words, InlineType box)
    {
        if (!string.Equals(words.Face, box.Face, StringComparison.OrdinalIgnoreCase))
        {
            yield return $"the box's face {box.Face} is not its words' {words.Face}";
        }

        if (!Near(words.Size, box.Size))
        {
            yield return $"the box's size {box.Size:0.#} is not its words' {words.Size:0.#}";
        }

        if (words.Weight != box.Weight)
        {
            yield return $"the box's weight {box.Weight} is not its words' {words.Weight}";
        }
    }

    /// <summary>
    /// [S-15793] The box's text inks where and as wide as its words did (WR-111): the same words drawn at rest and in the open
    /// box, their ink's edges within <paramref name="pixel"/> (a device pixel in DIPs) of each other. A different face, size,
    /// weight, width or baseline moves an edge; null is the rule kept.
    /// </summary>
    /// <param name="wide">[S-23702] How much wider or narrower besides: a hundredth and a half of a large text's width, its letters being another cut of the face.</param>
    /// <param name="across">[S-23702] Its width alone: a large text drawn off-screen at a scale that is no whole number, where a box's text stands up to two pixels off
    /// its place on the screen ([S-20457]); <c>--raster 100</c> judges its height.</param>
    public static string? Inked(InkEdges words, InkEdges box, double pixel, double wide = 0, bool across = false)
    {
        var near = pixel + 0.01;
        return Math.Abs(words.Left - box.Left) <= near + wide && Math.Abs(words.Right - box.Right) <= near + wide
            && (across || (Math.Abs(words.Top - box.Top) <= near && Math.Abs(words.Bottom - box.Bottom) <= near))
            ? null
            : $"the box's text inks {box} where its words inked {words}";
    }

    /// <summary>
    /// [S-15793] An add row's empty box says the row's own words (WR-111: "the add task button input field changes the font type
    /// when clicked"): a click on "Add a task" leaves "Add a task" standing where it stood, the caret before it; other words
    /// there read as another type. Null is the rule kept.
    /// </summary>
    public static string? Hinted(string words, string? hint)
        => string.Equals(words, hint, StringComparison.Ordinal) ? null : $"the empty box says \"{hint}\" where its words said \"{words}\"";

    /// <summary>The box for words whose line is <paramref name="lineHeight"/>, taking <paramref name="lines"/> of them (at least one).</summary>
    public static InlineFit Of(double lineHeight, int lines = 1)
    {
        var taken = Math.Max(1, lines);
        return new(Math.Max(0, lineHeight) * taken, 0, taken > 1);
    }

    /// <summary>
    /// [S-13950] The inline check's judgement of a widget drawn at rest (<paramref name="rest"/>) and with its box open
    /// (<paramref name="open"/>), each part by its key: the card keeps its size; the words the box stands in for (the part
    /// drawn at rest and not open that the box covers most) are the box's box (the edge or middle its text is held at, top and height; the box
    /// may take the rest of their line's room, [S-23701]); every other part is drawn where it was and as large, none gone. A box
    /// that replaces no words (a search box that is always there, taking the keys) only has to move nothing. Each
    /// finding is one line; none is the rule kept.
    /// <para>
    /// A search that <paramref name="filters"/> what a list shows ([S-13950]: its words typed, or its line over the list's
    /// first line) changes what the list's rows say, never where they stand: the parts in a list (<see cref="InlinePart.Listed"/>)
    /// are judged by their rows alone, each row drawn open standing on a row drawn at rest; the list's foot (its add row,
    /// <see cref="FootKey"/>) stays drawn while rows are shown, where it stood; everything round the list is held to the rule
    /// above.
    /// </para>
    /// <para>
    /// [S-3850] A list's foot stands on the card's foot, at rest and open (WR-110: "add task should be sticked to the bottom"):
    /// its bottom edge is the card's, never right under the last row with room left under it.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> Judge(
        (double Width, double Height) restCard,
        (double Width, double Height) openCard,
        InlinePart? box,
        IReadOnlyList<InlinePart> rest,
        IReadOnlyList<InlinePart> open,
        bool filters = false)
    {
        ArgumentNullException.ThrowIfNull(rest);
        ArgumentNullException.ThrowIfNull(open);

        var findings = new List<string>();
        if (!Near(restCard.Width, openCard.Width) || !Near(restCard.Height, openCard.Height))
        {
            findings.Add($"the card went from {restCard.Width:0.#}x{restCard.Height:0.#} to {openCard.Width:0.#}x{openCard.Height:0.#}");
        }

        findings.AddRange(Footed(restCard.Height, rest, "at rest"));
        findings.AddRange(Footed(openCard.Height, open, "open"));

        if (filters)
        {
            var slots = rest.Where(p => p.Listed && p.Key.StartsWith(RowKey, StringComparison.Ordinal)).ToList();
            foreach (var row in open.Where(p => p.Listed && p.Key.StartsWith(RowKey, StringComparison.Ordinal)))
            {
                if (!slots.Any(slot => Near(slot.X, row.X) && Near(slot.Y, row.Y) && Near(slot.Width, row.Width) && Near(slot.Height, row.Height)))
                {
                    findings.Add($"a row {row.Box} stands on no row's place");
                }
            }

            // A list's foot (its add row) is no row a search may drop or move: while rows are shown it is drawn where it
            // stood, on the card's foot (WR-110).
            foreach (var foot in rest.Where(p => p.Listed && p.Key.StartsWith(FootKey, StringComparison.Ordinal)))
            {
                var now = open.Where(p => p.Listed && p.Key == foot.Key).ToList();
                var shown = open.Where(p => p.Listed && p.Key.StartsWith(RowKey, StringComparison.Ordinal) && (now.Count == 0 || p.Overlap(now[0]) <= 0)).ToList();
                if (shown.Count == 0)
                {
                    continue;
                }

                if (now.Count == 0)
                {
                    findings.Add($"the list's foot {foot.Box} is gone");
                }
                else if (!(Near(now[0].X, foot.X) && Near(now[0].Y, foot.Y) && Near(now[0].Width, foot.Width) && Near(now[0].Height, foot.Height)))
                {
                    findings.Add($"the list's foot moved from {foot.Box} to {now[0].Box}");
                }
            }

            rest = [.. rest.Where(Held)];
            open = [.. open.Where(Held)];
        }

        var drawn = open.GroupBy(p => p.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var gone = rest.Where(p => !drawn.ContainsKey(p.Key)).ToList();
        InlinePart? words = box is { } over && gone.Where(p => p.Overlap(over) > 0).ToList() is { Count: > 0 } covered ? covered.MaxBy(p => p.Overlap(over)) : null;

        // [S-15793] The box's text in the type of the words it stands in for (WR-111).
        if (box is { Type: { } boxType } && words is { Type: { } wordsType })
        {
            findings.AddRange(Typed(wordsType, boxType));
        }

        if (box is { } stands && words is { } replaced
            && (!Near(Held(stands, stands.Align), Held(replaced, stands.Align)) || !Near(stands.Y, replaced.Y) || !Near(stands.Height, replaced.Height) || stands.Width < replaced.Width - Tolerance))
        {
            findings.Add($"the box {stands.Box} is not the box of \"{replaced.Key}\" {replaced.Box}");
        }

        foreach (var part in rest)
        {
            // [S-20456] Under the card's foot nothing is seen: a long list builds rows ahead there, more or fewer by how it was scrolled.
            if ((words is { } w && part == w) || part.Y >= restCard.Height)
            {
                continue;
            }

            if (!drawn.TryGetValue(part.Key, out var now))
            {
                findings.Add($"\"{part.Key}\" {part.Box} is gone");
            }
            else if (!Near(now.X, part.X) || !Near(now.Y, part.Y) || !Near(now.Width, part.Width) || !Near(now.Height, part.Height))
            {
                findings.Add($"\"{part.Key}\" moved from {part.Box} to {now.Box}");
            }
        }

        return findings;
    }

    /// <summary>
    /// [S-3850] Every list's foot (its add row, <see cref="FootKey"/>) of <paramref name="parts"/> drawn in a card
    /// <paramref name="cardHeight"/> tall stands on the card's foot (WR-110): a finding for each whose bottom edge is not the card's.
    /// </summary>
    public static IEnumerable<string> Footed(double cardHeight, IReadOnlyList<InlinePart> parts, string when)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return parts
            .Where(p => p.Key.StartsWith(FootKey, StringComparison.Ordinal) && !Near(p.Y + p.Height, cardHeight))
            .Select(p => $"the list's foot {p.Box} stands off the card's foot at {cardHeight:0.#} ({when})");
    }

    /// <summary>The key a row of a list is drawn under (numbered where rows repeat).</summary>
    public const string RowKey = "row";

    /// <summary>The key of a list's viewport.</summary>
    public const string ScrollKey = "scroll";

    /// <summary>
    /// [S-13950] [S-3850] The key of a list's foot, its add row: it stands on the card's foot, and a search never moves or drops it.
    /// </summary>
    public const string FootKey = "foot";

    /// <summary>[S-13950] The name the add row's element carries, by which the inline check knows a list's foot.</summary>
    public const string FootName = "inline-foot";

    /// <summary>
    /// [S-13950] The name a view gives the area its items stand in when it is no list control (a fence's icon cells): the
    /// inline check judges what stands in it as a list's, filtered by a search.
    /// </summary>
    public const string ListName = "inline-list";

    /// <summary>[S-20110] The key of the head's search button's glyph: one part, the magnifier or the cross, so the swap is no part gone.</summary>
    public const string SearchKey = "search glyph";

    /// <summary>[S-20110] The name that glyph carries, by which the inline check knows it.</summary>
    public const string SearchName = "inline-search";

    /// <summary>[S-23701] Where across a part its text is held: its left edge, its middle or its right edge.</summary>
    private static double Held(InlinePart part, ContentAlign align) => align switch
    {
        ContentAlign.Center => part.X + (part.Width / 2),
        ContentAlign.Right => part.X + part.Width,
        _ => part.X,
    };

    /// <summary>Whether a filtering search holds a part to its place: everything round the list but the list's own viewport.</summary>
    private static bool Held(InlinePart part) => !part.Listed && !part.Key.StartsWith(ScrollKey, StringComparison.Ordinal);

    private static bool Near(double a, double b) => Math.Abs(a - b) <= Tolerance;
}

/// <summary>
/// [S-13950] One drawn part as the inline check sees it: what it is (its kind and words, numbered when they repeat), its box
/// in the card, and whether it is one of a list's (inside the list's viewport).
/// </summary>
/// <param name="Type">A text's type (the words', or the box's text): what <see cref="InlineFit.Typed"/> compares.</param>
/// <param name="Align">Where the open box's text stands across it.</param>
public readonly record struct InlinePart(string Key, double X, double Y, double Width, double Height, bool Listed = false, InlineType? Type = null, ContentAlign Align = ContentAlign.Left)
{
    /// <summary>The box, as a finding prints it.</summary>
    public string Box => $"({X:0.#},{Y:0.#} {Width:0.#}x{Height:0.#})";

    /// <summary>The area this part and <paramref name="other"/> share.</summary>
    public double Overlap(InlinePart other)
        => Math.Max(0, Math.Min(X + Width, other.X + other.Width) - Math.Max(X, other.X))
            * Math.Max(0, Math.Min(Y + Height, other.Y + other.Height) - Math.Max(Y, other.Y));
}

/// <summary>[S-15793] A text's type as the inline check compares it: the face DirectWrite draws (<c>InkMeter.FaceOf</c>), size, weight.</summary>
public readonly record struct InlineType(string Face, double Size, int Weight)
{
    public override string ToString() => $"{Face} {Size:0.#} {Weight}";
}

/// <summary>[S-15793] The edges of a text's ink in its card, in DIPs, as the inline check measures them on its pixels.</summary>
public readonly record struct InkEdges(double Left, double Top, double Right, double Bottom)
{
    public override string ToString() => $"({Left:0.#},{Top:0.#} to {Right:0.#},{Bottom:0.#})";
}
