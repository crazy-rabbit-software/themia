using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-14931] What one read of a text widget puts on its face: the text (empty: the kind's own words for none, drawn
/// unavailable), whether it can be read now (unavailable: drawn in the disabled role, as "Nothing playing"), why there is
/// none (the tooltip), the problems its status glyph says (a sentence kept through a failed refresh) and the app it came
/// from (the player a click opens, [S-14935]).
/// </summary>
public sealed record TextShown(string Text, bool Available = true)
{
    /// <summary>[S-14932] Why there is no text: the face's tooltip while it is unavailable.</summary>
    public string? Why { get; init; }

    /// <summary>[S-14932] The status glyph's problems (a text kept through a failed refresh).</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];

    /// <summary>[S-14935] The app the text came from (a media session's player); null for none.</summary>
    public string? Owner { get; init; }

    /// <summary>[S-14937] The second, quieter line under the text where the face has one (<see cref="TextFace.Under"/>): who said it.</summary>
    public string? Under { get; init; }

    /// <summary>[S-14932] No text to show: the kind's own words, unavailable, <paramref name="why"/> its tooltip.</summary>
    public static TextShown None(string? why = null) => new(string.Empty, false) { Why = why };
}

/// <summary>
/// [S-14937]..[S-14939] A text face's parts: its lines and its lead (a kind's, <see cref="Of(TextKind)"/>) and the optional
/// parts a kind or its config adds, each additive (none: the face a kind's line draws, [S-14930]): a second, quieter line
/// under the text (<see cref="Under"/>), a mark over it (<see cref="Mark"/>) and the width its lines are set at
/// (<see cref="Set"/>), all one block, placed and scaled as one.
/// </summary>
/// <param name="Lines">The lines its text may take, one..<see cref="TextRules.MostLines"/>.</param>
/// <param name="Lead">Whether the kind's glyph leads its first line.</param>
public sealed record TextFace(int Lines = 1, bool Lead = true)
{
    /// <summary>[S-14937] A second line under the text, on the step's line under, secondary: its line kept while its text is empty.</summary>
    public bool Under { get; init; }

    /// <summary>[S-14939] A glyph over the text (the quote's opening mark), at the step's size, secondary; null for none.</summary>
    public string? Mark { get; init; }

    /// <summary>
    /// [S-14938] The width the text's lines are set at, at the face's own size (<see cref="TextRules.Set"/>): the card's
    /// width follows it and every card size draws the same lines, scaled as one. 0: the lines take the room the card gives
    /// them (<see cref="TextRules.Room"/>).
    /// </summary>
    public double Set { get; init; }

    /// <summary>
    /// [S-14946] The face's own type where it is not its kind's tone's (the Header's: BodyStrong, secondary, a 16 lead, a
    /// Caption line under in tertiary); null: the kind's (<see cref="TextRules.StepOf(TextTone)"/>).
    /// </summary>
    public TextType? Type { get; init; }

    /// <summary>
    /// [S-14947] The lead's own glyph where the face's config picks it (the Header's icon): drawn while <see cref="TextFace.Lead"/>
    /// holds; null: the kind's glyph (<see cref="TextKind.Glyph"/>).
    /// </summary>
    public string? Glyph { get; init; }

    /// <summary>
    /// [S-14948] The room over and under the block from the card's edges, where it is not the family's inset (the Header's
    /// strip: what it leaves round its line's size, 11 at 36); 0: the inset.
    /// </summary>
    public double Band { get; init; }

    /// <summary>
    /// [S-14949] Its line keeps its own size where it is longer than the card: cut with its ellipsis at its own size, never
    /// shrunk towards the legibility floor first ([S-15720]); it still grows until one axis stops it.
    /// </summary>
    public bool Keeps { get; init; }

    /// <summary>[S-14934] The face of <paramref name="kind"/>: its lines and its lead, no other part.</summary>
    public static TextFace Of(TextKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return new TextFace(kind.Lines, kind.Lead);
    }

    /// <summary>Whether it adds a part to its kind's line (a line under, a mark, a set width).</summary>
    public bool HasParts => Under || Mark is not null || Set > 0;
}

/// <summary>
/// [S-14946] A text face's own type: its line's step and level, its lead glyph's size, its line under's step and level.
/// </summary>
/// <param name="Step">The line's step.</param>
/// <param name="Level">The line's colour level at rest.</param>
/// <param name="LeadSize">The lead glyph's size (its box the line's height, the glyph gap after it).</param>
/// <param name="UnderStep">The line under's step.</param>
/// <param name="UnderLevel">The line under's colour level.</param>
public sealed record TextType(TypeStep Step, ColourRole Level, double LeadSize, TypeStep UnderStep, ColourRole UnderLevel);

/// <summary>[S-14945] What a press or a key does on a text face: nothing, open its kind's source, or step to its next or last text.</summary>
public enum TextPress
{
    None,
    Open,
    Next,
    Previous,
}

/// <summary>[S-14933] Which text role a text kind's line is drawn in at rest: the reading's own (primary) or a detail's (secondary).</summary>
public enum TextTone
{
    Primary,
    Secondary,
}

/// <summary>
/// [S-14935] What a click on a text widget opens, declared on its kind (<see cref="TextKind.Opens"/>): the target for the
/// card's config and what it shows now (null: nothing now, a place not set, no player) and the card menu's line that
/// opens it.
/// </summary>
public sealed record TextOpen(LocalText Label, Func<WidgetConfig, TextShown, CardOpen?> Target);

/// <summary>[S-14935] The targets the text families open: each the one their family's own widgets open.</summary>
public static class TextOpens
{
    /// <summary>[S-2006] MSN Weather's forecast for the card's place, as the single metrics of the weather open it (<see cref="MetricOpens.Weather"/>).</summary>
    public static TextOpen Weather { get; } = new(MetricOpens.Weather.Label, (config, _) => MetricOpens.Weather.Target(config));

    /// <summary>[S-2030] The app that owns the media session the text came from; nothing with no player.</summary>
    public static TextOpen Player { get; } = new(Str.Text_Open_Player.Local(), (_, shown) => shown.Owner is { Length: > 0 } app ? CardOpen.App(app) : null);
}

/// <summary>
/// [S-14930]..[S-14934] The text widget's rules, pure, one base for every widget whose face is a line of text (owner,
/// 2026-11-21: "for text like the rain in x minutes or the song name or album name make a shared class in the background
/// that all of those widgets use. similar to how the metric one works"): its size (the line or lines on the face's step in
/// the card's inset, scaling down as one to the legibility floor), what it draws without a text, and the width its line
/// takes in a box so that it grows until one axis stops it and a text longer than that is cut with its ellipsis.
/// </summary>
public static class TextRules
{
    /// <summary>[S-14930] The step a text face is planned on: the Title step (20 on a 28 line).</summary>
    public static TypeStep Step => FamilyType.Title;

    /// <summary>[S-14933] The step of a kind's line in <paramref name="tone"/>: the Title step, a detail's regular.</summary>
    public static TypeStep StepOf(TextTone tone) => tone == TextTone.Secondary ? FamilyType.Regular(Step) : Step;

    /// <summary>[S-14930] The narrowest card the content asks for before it scales down: a short line.</summary>
    public const double MinWidth = 160;

    /// <summary>[S-14930] A new card's width.</summary>
    public const double NaturalWidth = 240;

    /// <summary>[S-14930] The widest the content asks for (relaxed past it, [S-12411]).</summary>
    public const double MaxWidth = 420;

    /// <summary>[S-14930] [S-14938] The most lines a kind may wrap to: a short passage (a quote's six), never a page.</summary>
    public const int MostLines = 6;

    /// <summary>[S-14930] A kind's lines, held to one..<see cref="MostLines"/>.</summary>
    public static int Lines(int lines) => Math.Clamp(lines, 1, MostLines);

    /// <summary>[S-14934] The lead glyph's room before the text: the glyph at the step's size and the gap after it.</summary>
    public static double LeadRoom(bool lead) => lead ? Step.FontSize + FamilySpace.GlyphGap : 0;

    /// <summary>[S-14946] The lead's room before <paramref name="face"/>'s text: its own lead size where it has a type, else the step's.</summary>
    public static double LeadRoom(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Type is { } type ? (face.Lead ? type.LeadSize + FamilySpace.GlyphGap : 0) : LeadRoom(face.Lead);
    }

    /// <summary>[S-14946] The step <paramref name="face"/>'s line is drawn on: its own type's, else the kind's in <paramref name="tone"/>.</summary>
    public static TypeStep StepOf(TextFace face, TextTone tone)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Type?.Step ?? StepOf(tone);
    }

    /// <summary>[S-14946] The step <paramref name="face"/>'s line under is drawn on: its own type's, else <see cref="UnderStep"/>.</summary>
    public static TypeStep UnderStepOf(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Type?.UnderStep ?? UnderStep;
    }

    /// <summary>[S-14948] The room over and under <paramref name="face"/>'s block from the card's edges: its band, else the inset.</summary>
    public static double Over(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Band > 0 ? face.Band : FamilySpace.Inset;
    }

    /// <summary>
    /// [S-14930] The face's ink at its own step, <paramref name="lines"/> lines tall: the lines less the leading over the
    /// first's capitals and under the last's baseline.
    /// </summary>
    public static double Ink(int lines) => Ink(Step, lines);

    /// <summary>[S-14946] <see cref="Ink(int)"/> on <paramref name="step"/> (a face's own type's).</summary>
    public static double Ink(TypeStep step, int lines)
    {
        var ink = LineInk.Of(step);
        return Math.Max(1, (Lines(lines) * step.LineHeight) - ink.Over - ink.Under);
    }

    /// <summary>
    /// [S-12833] The face's parts (<see cref="FaceParts"/>): its line or lines on the step, the first led by the glyph where the
    /// kind has one (it gives way as the text it reads like), each as wide as a new card's room holds.
    /// </summary>
    public static FaceParts Face(int lines, bool lead) => Face(new TextFace(lines, lead));

    /// <summary>
    /// [S-12833] [S-14937]..[S-14939] The parts of <paramref name="face"/>: its mark over the text where it has one, the
    /// <see cref="MarkGap"/> under it, its line or lines on the step (the first led by the glyph where the kind has one), its
    /// line under where it has one, each as wide as its set width (else a new card's room).
    /// </summary>
    public static FaceParts Face(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        var step = Step;
        var lead = face.Lead;
        var room = face.Set > 0 ? face.Set + LeadRoom(lead) : NaturalWidth - (2 * FamilySpace.Inset);
        var rows = new List<FaceRow>(Lines(face.Lines) + 2);
        if (face.Mark is not null)
        {
            rows.Add(new FaceRow([FacePiece.Box(MarkSize, MarkSize, ScaleFloor.AsText(MarkSize))]));
        }

        for (var i = 0; i < Lines(face.Lines); i++)
        {
            var text = FacePiece.Text(step, room - LeadRoom(lead));
            var gap = i == 0 && face.Mark is not null ? MarkGap : 0;
            if (i == 0 && lead)
            {
                var leading = (step.LineHeight - step.FontSize) / 2;
                rows.Add(new FaceRow([new FacePiece(LeadRoom(lead), step.LineHeight, ScaleFloor.AsText(step.FontSize), leading, leading), text], gap));
            }
            else
            {
                rows.Add(new FaceRow([text], gap));
            }
        }

        if (face.Under)
        {
            rows.Add(new FaceRow([FacePiece.Text(UnderStep, room, UnderStep.FontSize)]));
        }

        return new FaceParts(step.FontSize, rows);
    }

    /// <summary>[S-14937] The second line's step: the step's own line under (Caption under Title), drawn secondary.</summary>
    public static TypeStep UnderStep => FamilyType.Under(Step);

    /// <summary>[S-14939] The mark's size over the text: a glyph on the step's own size, as the lead glyph beside it.</summary>
    public static double MarkSize => Step.FontSize;

    /// <summary>
    /// [S-14939] The room under the mark's box before the text's first line: the family's step gap (8) between the mark's ink
    /// and the text's capitals, less the room under a quotation mark's ink in its box (it inks the top half of its em, as a
    /// mark stands at the capitals' height) and the line's own leading over its capitals (<see cref="LineInk.Of(TypeStep)"/>):
    /// negative, the box tucked into the line's leading. Laid on the boxes alone a 20 mark stood 20 over the capitals.
    /// </summary>
    public static double MarkGap => FamilySpace.S2 - (MarkSize / 2) - LineInk.Of(Step).Over;

    /// <summary>
    /// [S-14937]..[S-14939] The height of <paramref name="face"/>'s parts at its own size, no inset: its mark and the gap
    /// under it, its lines on the step, its line under.
    /// </summary>
    public static double Tall(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return (face.Mark is not null ? MarkSize + MarkGap : 0) + (Lines(face.Lines) * Step.LineHeight) + (face.Under ? UnderStep.LineHeight : 0);
    }

    /// <summary>
    /// [S-14938] <paramref name="face"/> set for its family's <paramref name="texts"/> (each a text and its line under), so the
    /// card is the same whatever text it shows (WR-15: it does not change size from text to text) and as large as its widest
    /// text uses (WR-17): its lines set at the least width at which every text wraps by words into its lines (the face's
    /// <see cref="TextFace.Lines"/>, the most it may take), never narrower than a text that fits on one line in a new card's
    /// room asks, its line under whole on its own step; held to the base's card less its inset (160..420); its lines then the
    /// most any text takes at that width. Measured on the family's widest advances (<see cref="HeroFit.Ems"/>), so the drawn
    /// lines never need more. A text that needs more even at the most width is cut at the face's last line, never widening the
    /// card. No texts: the least width, one line.
    /// </summary>
    public static TextFace Set(TextFace face, IEnumerable<(string Text, string? Under)> texts)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(texts);
        const double least = MinWidth - (2 * FamilySpace.Inset), most = MaxWidth - (2 * FamilySpace.Inset);
        var lines = Lines(face.Lines);
        var room = NaturalWidth - (2 * FamilySpace.Inset);
        var all = texts.Select(t => (Text: Line(t.Text), Under: Line(t.Under))).ToList();
        var width = least;
        foreach (var (text, under) in all)
        {
            width = Math.Max(width, Math.Min(most, Wide(under, UnderStep)));
            width = Math.Max(width, Math.Min(room, Wide(text, Step)));
            if (Count(text, width) <= lines)
            {
                continue;
            }

            if (Count(text, most) > lines)
            {
                width = most;
                continue;
            }

            // The least width that holds it, found by halving (a text takes no more lines the wider it is set).
            double low = width, high = most;
            while (high - low > 0.25)
            {
                var mid = (low + high) / 2;
                (low, high) = Count(text, mid) <= lines ? (low, mid) : (mid, high);
            }

            width = high;
        }

        width = Math.Ceiling(width);
        var taken = all.Count == 0 ? 1 : all.Max(t => Math.Min(lines, Count(t.Text, width)));
        return face with { Set = width, Lines = taken };
    }

    /// <summary>[S-14938] How wide <paramref name="text"/> is on <paramref name="step"/> as one line, on the widest advances.</summary>
    public static double Wide(string? text, TypeStep step) => HeroFit.Ems(text) * step.FontSize;

    /// <summary>
    /// [S-14938] The lines <paramref name="text"/> takes wrapped by words <paramref name="width"/> wide on the step (a word
    /// wider than that: more than any face takes, <see cref="int.MaxValue"/>).
    /// </summary>
    public static int Count(string? text, double width)
    {
        var space = Wide(" ", Step);
        var count = 1;
        var line = 0.0;
        foreach (var word in Line(text).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var wide = Wide(word, Step);
            if (wide > width + 1e-9)
            {
                return int.MaxValue;
            }

            if (line > 0 && line + space + wide > width + 1e-9)
            {
                count++;
                line = wide;
            }
            else
            {
                line += (line > 0 ? space : 0) + wide;
            }
        }

        return count;
    }

    /// <summary>
    /// [S-14945] What a key does on a text face (the keyboard lease, [S-800]): a face that steps between its texts (a quote's
    /// list, <paramref name="steps"/>) goes to the next on Right, Space or Enter, to the last on Left; else Enter opens its
    /// kind's source where it has one (<paramref name="opens"/>, [S-14935]); nothing else is the face's.
    /// </summary>
    public static TextPress Press(WidgetKey key, bool steps, bool opens)
        => steps
            ? key switch
            {
                WidgetKey.Right or WidgetKey.Space or WidgetKey.Enter => TextPress.Next,
                WidgetKey.Left => TextPress.Previous,
                _ => TextPress.None,
            }
            : opens && key == WidgetKey.Enter ? TextPress.Open : TextPress.None;

    /// <summary>
    /// [S-14930] A text kind's card ([S-2438]): its lines on the step in the family's inset on every side, 160..420 wide (a
    /// new one 240), one height; the descriptor relaxes it ([S-12411]) and a larger box scales the face up as one
    /// ([S-12804]). [S-12833] A smaller box scales it down as one, to its line at the legibility floor in the inset (WR-14).
    /// </summary>
    public static WidgetSizing Sizing(int lines, bool lead)
    {
        var height = (2 * FamilySpace.Inset) + (Lines(lines) * Step.LineHeight);
        return WidgetSizing.Range(new(MinWidth, height), new(NaturalWidth, height), new(MaxWidth, height)).ScalesDownTo(Face(lines, lead));
    }

    /// <summary>
    /// [S-14930] [S-14937]..[S-14939] The card of <paramref name="face"/>: a kind's line alone as <see cref="Sizing(int, bool)"/>;
    /// with a part of its own, its parts (<see cref="Tall"/>) in the family's inset, as wide as its set width (else 160..420,
    /// a new one 240), scaling down as one with every part drawn (WR-18: no part gives way, the line under included) until its
    /// smallest text or its mark reaches the legibility floor (<see cref="FaceParts.WholeLeastBox"/>), its least; it scales up
    /// as one in its shape ([S-17100]: no band grows over or under it).
    /// </summary>
    public static WidgetSizing Sizing(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (!face.HasParts)
        {
            return Sizing(face.Lines, face.Lead);
        }

        var inset = 2 * FamilySpace.Inset;
        var height = inset + Tall(face);
        var set = face.Set > 0 ? face.Set + LeadRoom(face.Lead) + inset : 0;
        var range = set > 0
            ? WidgetSizing.Range(new(set, height), new(set, height), new(set, height))
            : WidgetSizing.Range(new(MinWidth, height), new(NaturalWidth, height), new(MaxWidth, height));
        var least = Face(face).WholeLeastBox();
        return range.ScalesDownTo(new SizeDip(least.Width + inset, least.Height + inset));
    }

    /// <summary>[S-14930] <see cref="Sizing(int, bool)"/> of <paramref name="kind"/>.</summary>
    public static WidgetSizing Sizing(TextKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return Sizing(kind.Lines, kind.Lead);
    }

    /// <summary>
    /// [S-14932] What the face draws for <paramref name="shown"/>: its text where it has one, else the kind's words for none
    /// (<paramref name="none"/>), unavailable (WR-10: the face stays, never a blank card). [S-15713] A kind without words for
    /// none draws its reading as <see cref="NoText"/> (WR-10: "its reading as "--""), never its why in the face's place.
    /// </summary>
    public static (string Text, bool Available) Drawn(TextShown shown, string none)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var text = Line(shown.Text);
        if (text.Length > 0)
        {
            return (text, shown.Available);
        }

        var words = Line(none);
        return (words.Length > 0 ? words : NoText, false);
    }

    /// <summary>
    /// [S-15716] The why's width beside the face in a card too short for it under the face (<see cref="SaysWhy"/>): what a
    /// content room <paramref name="width"/> wide (the card's less its inset and the status mark's room) leaves after the
    /// face (<paramref name="face"/> wide as drawn) and a column's gap, at most the sentence's own; none in a card under a
    /// Caption line's height or where that is under <see cref="WhyLine.MinBeside"/>.
    /// </summary>
    public static double? WhyBeside(double width, double cardHeight, double face, double sentence)
    {
        if (!double.IsFinite(width) || !double.IsFinite(cardHeight) || cardHeight < WhyLine.BesideHeight)
        {
            return null;
        }

        var room = width - Math.Max(0, face) - FamilySpace.ColumnGap;
        return room >= WhyLine.MinBeside ? Math.Min(room, double.IsFinite(sentence) ? Math.Max(0, sentence) : room) : null;
    }

    /// <summary>[S-15713] The face's reading where there is none and the kind has no words for it: "--".</summary>
    public const string NoText = "--";

    /// <summary>
    /// [S-15713] The most "--" is drawn at in a content room <paramref name="height"/> tall: the scale a line of the kind's
    /// (<paramref name="lines"/>, its capitals' ink) has there, so the dashes stand as large as the reading they stand for,
    /// never blown up until their thin ink fills the room; never under the legibility floor's scale.
    /// </summary>
    public static double DashScale(double height, int lines)
        => double.IsFinite(height) && height > 0 ? Math.Max(ScaleFloor.Least(Step.FontSize), height / Ink(lines)) : double.PositiveInfinity;

    /// <summary>
    /// [S-15710] Whether a <paramref name="width"/> by <paramref name="height"/> card says why under its face while it has no
    /// text (<see cref="WhyLine"/>): its inset box holds the kind's <paramref name="lines"/> on the step over the why's band
    /// and a sentence's room across. A new card (one line, 52 tall) does not (the why its tooltip).
    /// </summary>
    public static bool SaysWhy(double width, double height, int lines)
        => width > 0 && height > 0 && WhyLine.Fits(width - (2 * FamilySpace.Inset), height - (2 * FamilySpace.Inset), Lines(lines) * Step.LineHeight);

    /// <summary>
    /// [S-14931] [S-14934] The width the text takes at its own step in a content room <paramref name="width"/> by
    /// <paramref name="height"/> (the card's less its inset), led by the glyph or not: the face is scaled as one until its ink
    /// fills the height or the width stops it, so the line takes the room's width at the scale the height gives it (a room
    /// shorter than the face's own ink widens it, never past the legibility floor's scale), never more at a scale over one: a
    /// line that stands whole at its own size or larger is drawn whole, grown until one axis stops it. [S-15720] A one-line
    /// text (<paramref name="natural"/>: its width at the step) is drawn whole at the scale the width gives it, shrunk as far
    /// as the legibility floor (its 9 DIP) and cut only past that, at the floor: the reading stays read at every size (a long
    /// condition cut at the height's scale had read "O." at 240 × 170, [S-15715] retired). A room not laid out yet is unbounded.
    /// </summary>
    public static double Room(double width, double height, int lines, bool lead, double natural = double.NaN)
        => Room(width, height, new TextFace(lines, lead), natural);

    /// <summary>
    /// [S-14931] [S-14946] [S-14949] <see cref="Room(double, double, int, bool, double)"/> for <paramref name="face"/>: on its own
    /// type's step and lead where it has one; a face that keeps its size (<see cref="TextFace.Keeps"/>) is never drawn under its
    /// own size to stand whole, so a text longer than the room is cut at its own size.
    /// </summary>
    public static double Room(double width, double height, TextFace face, double natural = double.NaN)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (!(width > 0) || !(height > 0) || !double.IsFinite(width) || !double.IsFinite(height))
        {
            return double.PositiveInfinity;
        }

        var step = face.Type?.Step ?? Step;
        var lead = LeadRoom(face);
        var floor = face.Keeps ? 1 : ScaleFloor.Least(step.FontSize);
        var byHeight = Math.Max(height / Ink(step, face.Lines), floor);
        var scale = Lines(face.Lines) == 1 && double.IsFinite(natural) && natural > 0
            ? Math.Max(Math.Min(byHeight, width / (natural + lead)), floor)
            : Math.Min(byHeight, 1);
        return Math.Max(0, (width / scale) - lead);
    }

    /// <summary>[S-14931] Somebody else's string as one line: breaks and runs of white space one space, trimmed.</summary>
    public static string Line(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
