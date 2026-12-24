using Themia.Sdk.Bases.Head;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Kit;

/// <summary>[S-21181] The forms of a card of the weather group, the smallest first.</summary>
public enum AnswerForm
{
    Dot,
    Tag,
    Pair,
    Strip,
    Stack,
    TwoLines,
    Tile,
    Row,
    Block,
    Panel,
}

/// <summary>What a piece of a plan is.</summary>
public enum AnswerPart
{
    /// <summary>A wording on its step.</summary>
    Text,

    /// <summary>The kind's picture, its box the size.</summary>
    Picture,

    /// <summary>The mark the kind draws at a row's end.</summary>
    RowMark,

    /// <summary>The line of marks the kind draws right under the answer.</summary>
    MarkLine,

    /// <summary>The small graph at a tile's foot.</summary>
    TileFoot,

    /// <summary>The graph at the card's foot, edge to edge.</summary>
    Graph,

    /// <summary>A column's facts: its box is as wide as the shared rows take it, their own sides in it.</summary>
    Facts,

    /// <summary>The warning glyph of an old reading.</summary>
    Stale,
}

/// <summary>A piece of a plan in the body's own DIPs, whole ones; <paramref name="End"/>: its text ends at its box's right.</summary>
public sealed record AnswerPiece(AnswerPart Part, double X, double Y, double Width, double Height)
{
    public AnswerText? Text { get; init; }

    public TypeStep Step { get; init; }

    public ColourRole Role { get; init; }

    public IReadOnlyList<FactRow> Facts { get; init; } = [];

    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// The box a card is planned in: the card's own size, the title bar's band standing in it (0: none), and whether it stands on no card
/// (<paramref name="Bare"/>: its content reaches the edges, with no inset of its own).
/// </summary>
public readonly record struct AnswerBox(double Width, double Height, double Bar = 0, bool Bare = false)
{
    /// <summary>The body's height: the card's less the bar's band.</summary>
    public double Body => Math.Max(0, Height - Bar);
}

/// <summary>
/// [S-21181] The weather group's one arrangement: which parts of an <see cref="AnswerSheet"/> a box shows, where each stands and on which step.
/// Pure: the drawing (<c>AnswerFace</c>) draws what it says. Every length is a whole DIP; a wording is chosen by its measured width
/// (<see cref="AnswerType.Fit"/>), never cut.
/// </summary>
public sealed record AnswerPlan(AnswerForm Form, IReadOnlyList<AnswerPiece> Pieces)
{
    /// <summary>[S-21188] The least card with a title bar (<see cref="AnswerForm.Panel"/>), at the natural text size.</summary>
    public const double PanelWidth = 160, PanelHeight = 130;

    /// <summary>[S-21184] The least of a graph, its axis in it; it has no most.</summary>
    public const double GraphLeast = 74;

    /// <summary>From here a figure stands at the end of a strip, a row and a block; two and three columns of facts.</summary>
    private const double FigureWidth = 260, TwoColumns = 560, ThreeColumns = 760;

    /// <summary>From here the picture is large and a row has the kind's mark at its end.</summary>
    private const double PictureWidth = 200;

    private const double DotWidth = 40, TagWidth = 80, RoomyPair = 100, StackWidth = 100, WideFrom = 160;
    private const double LineHeight = 56, TileHeight = 90, BlockHeight = 100, GraphTile = 170, TopStack = 80;
    private const double PairGap = 3, StaleTop = 8, StaleEnd = 10, TileFootOver = 10, MarkGap = 6;

    /// <summary>[S-21182] The answer block's height: 8, the sentence, its line, 4.</summary>
    public static double BlockBand => FamilySpace.S2 + AnswerType.Title.LineHeight + AnswerType.Caption.LineHeight + FamilySpace.S1;

    /// <summary>The user's text size where it is larger than the natural one: the forms' limits grow with it.</summary>
    private static double Scale => CardForms.Grown;

    /// <summary>[S-21188] The room the body needs to have a title bar over it, for the frame that gives it one.</summary>
    public static (double Width, double Height) Least(double bar) => (PanelWidth * Scale, (PanelHeight * Scale) - bar);

    /// <summary>[S-21181] The form of a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static AnswerForm FormOf(double width, double height)
    {
        var (w, h) = ((width / Scale) + LayoutMath.Tolerance, (height / Scale) + LayoutMath.Tolerance);
        return w < DotWidth ? AnswerForm.Dot
            : h < LineHeight ? w < TagWidth ? AnswerForm.Tag : w < WideFrom ? AnswerForm.Pair : AnswerForm.Strip
            : w < StackWidth ? AnswerForm.Stack
            : w < WideFrom ? h < TileHeight ? AnswerForm.TwoLines : AnswerForm.Tile
            : h < BlockHeight ? AnswerForm.Row
            : h < PanelHeight ? AnswerForm.Block
            : AnswerForm.Panel;
    }

    /// <summary>[S-21181] What stands in <paramref name="box"/> of <paramref name="sheet"/>.</summary>
    public static AnswerPlan Lay(AnswerSheet sheet, AnswerBox box, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(measure);
        var form = FormOf(box.Width, box.Height);
        var lay = new Layer(sheet, box, measure);
        switch (form)
        {
            case AnswerForm.Dot: lay.Dot(); break;
            case AnswerForm.Tag: lay.Alone(sheet.Tag, FamilySpace.LeastInset, box.Body); break;
            case AnswerForm.Pair: lay.Pair(); break;
            case AnswerForm.Strip: lay.Strip(); break;
            case AnswerForm.Stack: lay.Stack(); break;
            case AnswerForm.TwoLines: lay.TwoLines(); break;
            case AnswerForm.Tile: lay.Tile(); break;
            case AnswerForm.Row: lay.Row(); break;
            case AnswerForm.Block: lay.BlockAndGraph(); break;
            default: lay.Panel(); break;
        }

        return new AnswerPlan(form, lay.Pieces);
    }

    /// <summary>[S-21182] The answer block alone at the top of a body <paramref name="box"/> wide (a list with a sentence over its rows).</summary>
    public static AnswerPlan Block(AnswerSheet sheet, AnswerBox box, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(measure);
        var lay = new Layer(sheet, box, measure);
        lay.Block(box.Bar > 0 ? sheet.BarAnswer ?? sheet.Answer : sheet.Answer, box.Bar > 0 ? sheet.BarLine ?? sheet.Line : sheet.Line, stands: null, box.Bar > 0 ? sheet.BarLine ?? sheet.Line : sheet.Line);
        return new AnswerPlan(AnswerForm.Panel, lay.Pieces);
    }

    /// <summary>One plan as it is laid.</summary>
    private sealed class Layer(AnswerSheet sheet, AnswerBox box, AnswerMeasure measure)
    {
        private readonly double _inset = CardForms.Side(box.Bare);

        public List<AnswerPiece> Pieces { get; } = [];

        private double Reach => (box.Width / Scale) + LayoutMath.Tolerance;

        private double Tall => (box.Height / Scale) + LayoutMath.Tolerance;

        /// <summary>The old reading's glyph stands at the card's top right corner: only where no bar and no row's end says it.</summary>
        private bool Marks => sheet.Stale is not null && box.Bar <= 0;

        private void Put(AnswerText text, TypeStep step, double x, double y, double width, ColourRole role)
            => Pieces.Add(new AnswerPiece(AnswerPart.Text, Math.Floor(x), Math.Round(y), width, Math.Ceiling(step.LineHeight)) { Text = text, Step = step, Role = role });

        private void PutEnd(AnswerText text, TypeStep step, double right, double y, ColourRole role)
        {
            var width = Math.Ceiling(measure(text, step));
            Put(text, step, right - width, y, width, role);
        }

        /// <summary>[S-21186] The card's figure at a right end, an old reading's in the quiet colour.</summary>
        private void PutFigure(AnswerText text, TypeStep step, double right, double y) => PutEnd(sheet.Stale is null ? text : text.Quiet(), step, right, y, FigureRole);

        /// <summary>
        /// [S-21182] The step of the figure beside a sentence on <paramref name="sentence"/>: the same, for the two sides of a line are one size. A quiet
        /// figure is the first of two lines on Caption.
        /// </summary>
        private TypeStep Level(TypeStep sentence) => sheet.QuietFigure ? AnswerType.Caption : sentence;

        /// <summary>The room a text asks for, never less than what else could stand there (<see cref="AnswerType.Room"/>).</summary>
        private double Room(AnswerText text, TypeStep step) => AnswerType.Room(text, step, measure);

        private void Picture(double x, double y, double size) => Pieces.Add(new AnswerPiece(AnswerPart.Picture, Math.Round(x), Math.Round(y), size, size));

        /// <summary>
        /// [S-21181] <paramref name="step"/> as a card of one line has it: larger text in a box too low for its line (<paramref name="tallest"/>, the
        /// largest step beside it) is written smaller by as much as that lacks, all steps alike, down to the legible floor, and never cut at the foot.
        /// </summary>
        private TypeStep Low(TypeStep step, TypeStep tallest)
        {
            var share = box.Body / tallest.LineHeight;
            var size = share >= 1 ? step.FontSize : Math.Max(Math.Min(step.FontSize, ScaleFloor.Text), step.FontSize * share);
            return step with { FontSize = size, LineHeight = step.LineHeight * (size / step.FontSize) };
        }

        /// <summary>The sentence alone in its room, a strip's: its wordings on <paramref name="steps"/>, then its last resort on them, then the smallest step.</summary>
        private (AnswerText Text, TypeStep Step, double Width) Sentence(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps)
            => AnswerType.Fit(wordings, room, steps, measure)
                ?? AnswerType.Fit(sheet.AnswerElse, room, steps, measure)
                ?? Best([.. wordings, .. sheet.AnswerElse], room, [Low(AnswerType.CaptionStrong, AnswerType.Strong)]);

        /// <summary>The same where nothing beside it needs the room, as in a row and a block: the whole sentence a step smaller before one that says less.</summary>
        private (AnswerText Text, TypeStep Step, double Width) Phrase(IReadOnlyList<AnswerText> wordings, double room)
            => AnswerType.Fit(wordings, room, [AnswerType.Strong, AnswerType.CaptionStrong], measure) ?? Sentence(wordings, room, [AnswerType.Strong]);

        /// <summary>[S-21182] A line under the sentence: its wordings in order, the one that says it all (<see cref="AnswerSheet.LineWhole"/>) down to the legible floor before one that says less.</summary>
        private (AnswerText Text, TypeStep Step, double Width)? LineIn(IReadOnlyList<AnswerText> wordings, double room)
        {
            var caption = AnswerType.Caption;
            foreach (var text in wordings)
            {
                var size = sheet.LineWhole.Contains(text) ? Math.Clamp(Math.Floor(caption.FontSize * room / Room(text, caption)), ScaleFloor.Text, caption.FontSize) : caption.FontSize;
                if (AnswerType.Fit([text], room, [caption with { FontSize = size, LineHeight = caption.LineHeight * (size / caption.FontSize) }], measure) is { } fits)
                {
                    return fits;
                }
            }

            return null;
        }

        /// <summary>The sentence's short form that names its subject, with no bar to do it: on every step and the smallest.</summary>
        private (AnswerText Text, TypeStep Step, double Width)? Narrow(double room, IReadOnlyList<TypeStep> steps, bool only = false)
            => box.Bar <= 0 && sheet.NarrowAnswer is { } narrow ? AnswerType.Fit(narrow, room, only ? steps : [.. steps, Low(AnswerType.CaptionStrong, AnswerType.Strong)], measure) : null;

        /// <summary>The sentence's short form beside a figure: the one that names its subject, then the last resort.</summary>
        private (AnswerText Text, TypeStep Step, double Width)? Short(double room, IReadOnlyList<TypeStep> steps, bool only = false)
            => Narrow(room, steps, only) ?? (only ? null : AnswerType.Fit(sheet.AnswerElse, room, steps, measure));

        /// <summary>
        /// [S-21182] The sentence of a block: the wording Strong has room for, on Title where that holds it too (<see cref="AnswerType.Worded"/>). Its short
        /// form stands on Title before that where the line under it says what it leaves out (<paramref name="same"/>); one that says less is on
        /// Strong, so that the whole one never follows it smaller.
        /// </summary>
        private (AnswerText Text, TypeStep Step, double Width, bool Shortened)? Blocked(IReadOnlyList<AnswerText> wordings, double room, bool keeps, bool same)
        {
            var whole = AnswerType.Worded(wordings, room, Titled(wordings) ? BlockSteps : [BlockSteps[^1]], measure);
            if (keeps && same && Titled(wordings) && whole?.Step != BlockSteps[0] && Short(room, [BlockSteps[0]], only: true) is { } titled)
            {
                return (titled.Text, titled.Step, titled.Width, true);
            }

            return whole is { } said ? (said.Text, said.Step, said.Width, false)
                : keeps && Short(room, [BlockSteps[^1]]) is { } brief ? (brief.Text, brief.Step, brief.Width, true)
                : null;
        }

        /// <summary>
        /// Whether a block's sentence may stand on Title at all: one of its wordings still does beside the figure in the narrowest card that has
        /// it, so the sentence never steps down where the figure comes.
        /// </summary>
        private bool Titled(IReadOnlyList<AnswerText> wordings)
            => sheet.KeepsFigure || sheet.Figure is not { } figure
                || AnswerType.Fit(wordings, (FigureWidth * Scale) - (2 * _inset) - (sheet.Picture ? FamilyShape.IconLarge + FamilySpace.S2 : 0) - FamilySpace.S3
                    - (Marks ? FamilyShape.Icon + FamilySpace.S2 : 0) - Room(figure, sheet.QuietFigure ? AnswerType.Caption : AnswerType.Title), [AnswerType.Title], measure) is not null;

        /// <summary>The sentence whole or in its short form, with its subject either way; null: neither fits.</summary>
        private (AnswerText Text, TypeStep Step, double Width, bool Shortened)? Subject(double room, IReadOnlyList<TypeStep> steps, IReadOnlyList<AnswerText> wordings)
            => AnswerType.Fit(wordings, room, steps, measure) is { } whole ? (whole.Text, whole.Step, whole.Width, false)
                : Narrow(room, steps) is { } brief ? (brief.Text, brief.Step, brief.Width, true)
                : null;

        /// <summary>
        /// The sentence beside what stands at its end. A figure that <paramref name="keeps"/> its place stands before the longer words: the sentence
        /// then gives way to its short form, and the line under it says what that leaves out (<see cref="Under"/>).
        /// </summary>
        private (AnswerText Text, TypeStep Step, double Width, bool Shortened)? Beside(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps, bool keeps)
            => AnswerType.Fit(wordings, room, steps, measure) is { } whole ? (whole.Text, whole.Step, whole.Width, false)
                : keeps && Short(room, steps) is { } brief ? (brief.Text, brief.Step, brief.Width, true)
                : null;

        /// <summary>[S-21182] The lines under a sentence: under a shortened one only what says what it leaves out, for another would hang on nothing.</summary>
        private IReadOnlyList<AnswerText> Under(bool shortened, IReadOnlyList<AnswerText> lines) => shortened && sheet.NarrowLine is { } narrow ? narrow : lines;

        /// <summary>[S-21186] An old reading's figure is secondary in every form.</summary>
        private ColourRole FigureRole => sheet.QuietFigure || sheet.Stale is not null ? ColourRole.TextSecondary : ColourRole.TextPrimary;

        private (AnswerText Text, TypeStep Step, double Width) Best(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps)
            => AnswerType.Fit(wordings, room, steps, measure) ?? (wordings[^1], steps[^1], Math.Ceiling(measure(wordings[^1], steps[^1])));

        public void Dot()
        {
            if (sheet.Dot.Count == 0)
            {
                // The picture never reaches the card's outline: in the least box it is what the inset leaves.
                var size = Math.Clamp(Math.Floor(Math.Min(box.Width, box.Body)) - (2 * FamilySpace.S1), 1, FamilyShape.Icon);
                Picture((box.Width - size) / 2, (box.Body - size) / 2, size);
                return;
            }

            Alone(sheet.Dot, FamilySpace.LeastInset / 2, box.Body);
        }

        /// <summary>[S-21186] One reading in the middle of a band; an old one, whose glyph may have no room beside it, in the quiet colour.</summary>
        public void Alone(IReadOnlyList<AnswerText> wordings, double inset, double band, double? wide = null)
        {
            if (wordings.Count > 0)
            {
                var across = wide ?? box.Width;
                var (text, step, width) = Best(wordings, across - (2 * inset), [Low(AnswerType.CaptionStrong, AnswerType.CaptionStrong), AnswerType.Least]);
                Put(Marks ? text.Quiet() : text, step, (across - width) / 2, (band - step.LineHeight) / 2, width, Marks ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            }
        }

        /// <summary>Whether a small form's value stands whole in <paramref name="room"/>, on the legible floor at the least.</summary>
        private bool Whole(AnswerText value, double room) => AnswerType.Fit([value], room, [Low(AnswerType.CaptionStrong, AnswerType.CaptionStrong), AnswerType.Least], measure) is not null;

        private double PairSide => box.Bare ? 0 : Reach < RoomyPair ? FamilySpace.S1 : FamilySpace.S2;

        /// <summary>Whether a pair in this box says the card's name and its longest value.</summary>
        private bool PairNamed
            => !sheet.PairPicture && !sheet.PairKeepsName && sheet.PairValue is [var value, ..]
                && AnswerType.Fit(
                    sheet.PairName,
                    box.Width - (2 * PairSide) - (Marks ? FamilyShape.Icon + FamilySpace.S1 : 0) - Room(value, Low(AnswerType.CaptionStrong, AnswerType.CaptionStrong)) - PairGap,
                    [Low(AnswerType.Caption, AnswerType.Caption)],
                    measure) is not null;

        public void Pair()
        {
            var (strong, caption) = (Low(AnswerType.CaptionStrong, AnswerType.CaptionStrong), Low(AnswerType.Caption, AnswerType.Caption));
            var side = PairSide;
            var inner = box.Width - (2 * side);
            var read = Marks ? ColourRole.TextSecondary : ColourRole.TextPrimary;
            var top = (box.Body - caption.LineHeight) / 2;
            if (Marks)
            {
                if (!sheet.PairPicture && sheet.PairValueFirst && sheet.PairValue is [var first, _, ..] && Whole(first, inner) && !Whole(first, inner - FamilyShape.Icon - FamilySpace.S1))
                {
                    // The glyph would cost the value its words: it says by its colour that it is old.
                    Alone([first], side, box.Body);
                    return;
                }

                Pieces.Add(new AnswerPiece(AnswerPart.Stale, box.Width - side - FamilyShape.Icon, Math.Floor((box.Body - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));
                inner -= FamilyShape.Icon + FamilySpace.S1;
            }

            if (sheet.PairPicture)
            {
                var room = inner - FamilyShape.Icon - FamilySpace.S1;
                Picture(side, (box.Body - FamilyShape.Icon) / 2, FamilyShape.Icon);
                if (AnswerType.Fit(sheet.PairValue, room, [strong], measure) is { } said)
                {
                    PutEnd(Read(said.Text), said.Step, side + inner, top, read);
                }

                return;
            }

            // [S-21003] The name is said shorter before the value is.
            foreach (var value in sheet.PairValue)
            {
                var right = Room(value, strong);
                if (AnswerType.Fit(sheet.PairName, inner - right - PairGap, [caption], measure) is { } name)
                {
                    Put(sheet.PairKeepsName ? Read(name.Text) : name.Text, name.Step, side, top, name.Width, ColourRole.TextSecondary);
                    PutEnd(Read(value), strong, side + inner, top, read);
                    return;
                }

                // What a value says outranks what the card is: the whole one goes alone, down to the legible floor, before a shorter one has the name.
                if (sheet.PairValueFirst && value != sheet.PairValue[^1] && Whole(value, inner))
                {
                    Alone([value], side, box.Body, side + inner + side);
                    return;
                }
            }

            // No room for the words beside it: the kind's picture says what a lone reading would leave open.
            var alone = sheet.PairKeepsName ? sheet.PairName : sheet.PairValue;
            if (sheet.Picture && AnswerType.Fit(alone, inner - FamilyShape.Icon - FamilySpace.S1, [strong], measure) is { } beside)
            {
                Picture(side, (box.Body - FamilyShape.Icon) / 2, FamilyShape.Icon);
                PutEnd(Read(beside.Text), beside.Step, side + inner, top, read);
                return;
            }

            Alone(alone, side, box.Body, side + inner + side);

            AnswerText Read(AnswerText text) => Marks ? text.Quiet() : text;
        }

        public void Strip()
        {
            var (strong, caption) = (Low(AnswerType.Strong, AnswerType.Strong), Low(AnswerType.Caption, AnswerType.Strong));
            var left = _inset;
            var right = box.Width - _inset;
            left += Pictured(left, 0, box.Body, FamilyShape.Icon);
            if (Marks)
            {
                right -= FamilyShape.Icon;
                Pieces.Add(new AnswerPiece(AnswerPart.Stale, right, Math.Floor((box.Body - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));
                right -= FamilySpace.S2;
            }

            // What stands is decided by the shortest wordings, so a wider strip never trades one part for a longer word of another: the sentence,
            // its line, then the figure; one the card keeps before the line. A line the sentence leaves no room for has it said as short as it goes.
            var room = right - left;
            var lines = sheet.StripLine ?? sheet.Line;
            var least = lines.Count == 0 ? 0 : lines.Min(l => Room(l, caption)) + FamilySpace.S2;
            bool Holds(double taken) => AnswerType.Fit(sheet.Answer, room - taken, [strong], measure) is not null;

            var figure = sheet.NoStripFigure || !Figured ? null : sheet.StripFigure ?? sheet.Figure;
            var taken = figure is null ? 0 : Room(figure, strong) + FamilySpace.S3;
            // The figure never costs a line that says it all its end.
            var beforeFigure = lines.FirstOrDefault(sheet.LineWhole.Contains) is { } all ? Room(all, caption) + FamilySpace.S2 : least;
            if (!sheet.KeepsFigure && !Holds(taken + beforeFigure))
            {
                (figure, taken) = (null, 0);
            }

            // With room to spare the figure is written as a row writes it, with what it is.
            var named = figure is not null && sheet.RowFigure is { } whole ? whole : null;
            var full = named is null ? taken : Room(named, strong) + FamilySpace.S3;
            var beside = Beside(sheet.Answer, room - taken - (Holds(taken + least) ? least : 0), [strong], taken > 0 && sheet.KeepsFigure);
            if (sheet.KeepsFigure && beside is { Shortened: false } && lines.Count > 0 && sheet.NarrowLine is { Count: > 0 } ends
                && Room(sheet.Answer[0], strong) + FamilySpace.S2 + Longest(lines) + full > room
                && Short(room - taken, [strong]) is { } narrow
                && AnswerType.Fit(ends, room - taken - Room(narrow.Text, strong) - FamilySpace.S2, [caption], measure) is not null)
            {
                // The whole sentence says less than the short one with its own line, which has both: it waits until its longest line and the figure's
                // name stand beside it too.
                beside = (narrow.Text, narrow.Step, narrow.Width, true);
            }

            if (sheet.KeepsFigure && (beside is null || sheet.AnswerElse.Contains(beside.Value.Text)) && PairNamed)
            {
                // The bare word beside its figure would lose the card's name, which the pair under this width says beside both.
                Pieces.Clear();
                Pair();
                return;
            }

            if (beside is null)
            {
                (figure, taken) = (null, 0);
            }
            else if (!sheet.KeepsFigure && !sheet.StripKeepsAnswer && !Holds(least) && AnswerType.Fit(sheet.AnswerElse, room - least, [strong], measure) is { } last)
            {
                beside = (last.Text, last.Step, last.Width, false);
            }

            var (text, step, width) = beside is { } said ? (said.Text, said.Step, said.Width) : sheet.StripKeepsAnswer ? Phrase(sheet.Answer, room) : Sentence(sheet.Answer, room, [strong]);
            var top = Math.Round((box.Body - strong.LineHeight) / 2);
            Put(text, step, left, top + AnswerType.Drop(strong, step), width, ColourRole.TextPrimary);
            var reach = left + Room(text, step);
            var shortened = beside is { Shortened: true };

            // After a shortened sentence only a line that says what that leaves out, or none. A figure that names itself does so beside the line's two
            // longest wordings, the first of them never without that name: neither goes again in a wider strip.
            var ways = Under(shortened, lines);
            var grows = Math.Max(0, Room(shortened ? sheet.NarrowAnswer?[0] ?? text : sheet.Answer[0], strong) - Room(text, strong));
            (AnswerText Text, TypeStep Step, double Width)? Line(IReadOnlyList<AnswerText> says, double end) => AnswerType.Fit(says, right - end - reach - FamilySpace.S2, [caption], measure);
            var line = named is null ? null : Line([.. ways.Take(2)], full + grows);
            var names = named is not null && (line is not null || (lines.Count == 0 && reach + grows + full <= right));
            line ??= Line(named is not null && ways.Count > 1 ? [.. ways.Skip(1)] : ways, taken) ?? LineIn(ways, right - taken - reach - FamilySpace.S2);
            if (line is { } says)
            {
                Put(says.Text, says.Step, left + width + FamilySpace.S2, top + AnswerType.Drop(strong, says.Step), says.Width, ColourRole.TextSecondary);
                reach += FamilySpace.S2 + Room(says.Text, says.Step);
            }

            if (figure is not null)
            {
                PutFigure(names ? named! : figure, step, right, top + AnswerType.Drop(strong, step));
            }
        }

        /// <summary>[S-21182] Whether the box is wide enough for a figure at its end: one limit for every form, none for a figure the card keeps.</summary>
        private bool Figured => sheet.KeepsFigure || Reach >= FigureWidth;

        /// <summary>The line where the figure does not stand: what the kind says in its place (<see cref="AnswerSheet.NarrowLine"/>), then the usual.</summary>
        private IReadOnlyList<AnswerText> Unfigured(IReadOnlyList<AnswerText> lines) => !sheet.KeepsFigure && sheet.NarrowLine is { } narrow ? [.. narrow, .. lines] : lines;

        /// <summary>The kind's picture before the words, in the middle of a band: at most <paramref name="size"/>, small in a narrow card; the room it takes.</summary>
        private double Pictured(double left, double top, double band, double size)
        {
            if (!sheet.Picture)
            {
                return 0;
            }

            size = Reach >= PictureWidth ? size : FamilyShape.Icon;
            Picture(left, top + Math.Floor((band - size) / 2), size);
            return size + FamilySpace.S2;
        }

        public void Stack()
        {
            var lines = InRows([.. sheet.Stack, .. Tall >= PanelHeight ? sheet.StackMore : [], .. Rowed]);

            // A word is worth more than the margin: one that is whole only on the smaller inset has it, on both sides.
            // Down to the floor under the reading; over it a word stands whole or not at all.
            var reading = lines.TakeWhile(l => !l.Step.SemiBold).Count();
            bool Holds(int at, double inset) => AnswerType.Fit([.. lines[at].Wordings, .. lines[at].Else], box.Width - (2 * inset), at <= reading ? AnswerType.Down(lines[at].Step) : Referring(lines[at]), measure) is not null;
            var side = box.Bare ? 0 : Enumerable.Range(0, lines.Count).Any(i => lines[i].Wordings.Count > 0 && !Holds(i, FamilySpace.S2) && Holds(i, FamilySpace.S1)) ? FamilySpace.S1 : FamilySpace.S2;
            Lines(lines, side, Tall >= TopStack ? side : null, box.Body);
        }

        public void TwoLines() => Lines(sheet.TwoLines ?? [.. sheet.Stack.Take(2)], _inset, null, box.Body);

        /// <summary>[S-21181] The lines a narrow card adds once a panel as high, under its title bar, has room for a row over its graph.</summary>
        private IReadOnlyList<AnswerLine> Rowed => PanelRows >= 1 ? sheet.Rowed : [];

        /// <summary>[S-21181] The rows of facts a panel as high as this narrow card has over its graph, under its title bar.</summary>
        private double PanelRows
            => (box.Body + LayoutMath.Tolerance - (HeadLayout.NaturalBand * Scale) - BlockBand - (sheet.MarkLine > 0 ? sheet.MarkLine + FamilySpace.S1 : 0) - (sheet.Graph ? sheet.GraphLeast * Scale : 0)) / CardForms.Row;

        private IReadOnlyList<AnswerLine> InRows(IReadOnlyList<AnswerLine> lines) => [.. lines.Where(l => l.Row <= Math.Max(0, PanelRows))];

        public void Tile()
        {
            if (Marks)
            {
                Stale();
            }

            // The words first: the graph has what they leave of the tile, never one of their lines. A foot that holds the figure the card
            // keeps stands before the last of them, and over the graph where that has the tile's foot.
            var over = sheet.TileFootEdge || box.Bare ? 0 : TileFootOver;
            var top = Math.Floor(box.Body - over - sheet.TileFoot);
            var keeps = sheet.KeepsFigure && sheet.TileFoot > 0;
            var foot = Lines(InRows([.. sheet.Tile, .. Rowed]), _inset, _inset, keeps ? top : box.Body);
            var under = keeps ? foot + FamilySpace.S1 + sheet.TileFoot + FamilySpace.S2 : foot;
            if (sheet.Graph && Tall >= GraphTile && Graph(under + FamilySpace.S2))
            {
                if (keeps)
                {
                    Foot(foot + FamilySpace.S1);
                }
            }
            else if (sheet.TileFoot > 0 && top >= foot)
            {
                // One that has the tile's edge stands on it; any other follows the words, and the bare room is under it.
                Foot(sheet.TileFootEdge ? top : Math.Min(top, foot + FamilySpace.S2));
            }

            void Foot(double at)
            {
                var side = sheet.TileFootEdge ? 0 : _inset;
                Pieces.Add(new AnswerPiece(AnswerPart.TileFoot, side, at, box.Width - (2 * side), sheet.TileFoot));
            }
        }

        /// <summary>The steps of a line that refers to the one over it: down to the legible floor, as that one's, before both go.</summary>
        private static IReadOnlyList<TypeStep> Referring(AnswerLine line) => [.. AnswerType.Down(line.Step), AnswerType.Least with { SemiBold = line.Step.SemiBold }];

        /// <summary>Lines under one another from <paramref name="top"/> (null: in the middle), those that fit over <paramref name="foot"/>; where they end.</summary>
        private double Lines(IReadOnlyList<AnswerLine> lines, double side, double? top, double foot)
        {
            var room = box.Width - (2 * side);
            var placed = new List<(AnswerLine Line, (AnswerText Text, TypeStep Step, double Width)? Words, double Height)>();
            var height = 0.0;
            var (checkedTo, stood, ran) = (0, true, true);
            for (var at = 0; at < lines.Count; at++)
            {
                var line = lines[at];
                if (line.Refers && at >= checkedTo)
                {
                    // Lines that say something of the one over them stand with it and together, or not at all.
                    var run = lines.Skip(at).TakeWhile(l => l.Refers && l.Row == line.Row).ToList();
                    checkedTo = at + run.Count;
                    if (!stood || (line.Continues && !ran) || height + run.Sum(l => l.Over + Math.Ceiling(l.Step.LineHeight)) > foot - (top ?? 0) + LayoutMath.Tolerance
                        || run.Any(l => AnswerType.Fit([.. l.Wordings, .. l.Else], room, Referring(l), measure) is null))
                    {
                        ran = false;
                        at = checkedTo - 1;
                        continue;
                    }

                    ran = true;
                }

                var pictured = line.Picture && !(Marks && AtCorner);
                var beside = line.Wordings.Count > 0 && (line.Picture || (placed.Count == 0 && Marks && AtCorner)) ? FamilyShape.Icon + (side < _inset ? FamilySpace.S1 : FamilySpace.S2) : 0;
                var steps = line.Refers ? Referring(line) : AnswerType.Down(line.Step);
                var words = AnswerType.Fit(line.Wordings, room - beside, steps, measure) ?? AnswerType.Fit(line.Else, room - beside, steps, measure);
                if (words is null && pictured && beside > 0)
                {
                    // Too narrow for both: the words are the reading.
                    (pictured, beside) = (false, 0);
                    words = AnswerType.Fit(line.Wordings, room, steps, measure) ?? AnswerType.Fit(line.Else, room, steps, measure);
                }

                // The reading is said whatever its room; a word over it only where it stands whole.
                if (words is null && line.Wordings.Count > 0 && (line.Step.SemiBold || (placed.Count == 0 && !lines.Any(l => l.Step.SemiBold))))
                {
                    words = Best([.. line.Wordings, .. line.Else], room - beside, steps);
                }

                // What stands under the reading, and what another line hangs on, goes down to the legible floor before it goes.
                if (words is null && !line.Refers && ((at + 1 < lines.Count && lines[at + 1].Refers) || placed.Any(p => p.Line.Step.SemiBold)))
                {
                    words = AnswerType.Fit([.. line.Wordings, .. line.Else], room - beside, [AnswerType.Least with { SemiBold = line.Step.SemiBold }], measure);
                }

                if (!line.Refers)
                {
                    stood = words is not null;
                }

                if (words is null && !pictured)
                {
                    continue;
                }

                var tall = words is null ? FamilyShape.Icon : Math.Ceiling(line.Step.LineHeight);
                var over = placed.Count == 0 ? 0 : line.Over;
                if (height + over + tall > foot - (top ?? 0) + LayoutMath.Tolerance)
                {
                    break;
                }

                placed.Add((pictured ? line : line with { Picture = false }, words, tall));
                height += over + tall;
            }

            // A small form says its age at the end of the first line that leaves the glyph its room, else in a band under them all.
            var aged = -1;
            if (Marks && !AtCorner)
            {
                aged = placed.FindIndex(p => p.Line.Picture || (p.Words is { } said && Room(said.Text, said.Step) + FamilySpace.S1 + FamilyShape.Icon <= room + LayoutMath.Tolerance));
                if (aged < 0)
                {
                    while (placed.Count > 1 && height + FamilyShape.Icon > foot - (top ?? 0) + LayoutMath.Tolerance)
                    {
                        height -= placed[^1].Height + placed[^1].Line.Over;
                        placed.RemoveAt(placed.Count - 1);
                    }

                    height += FamilyShape.Icon;
                }
            }

            var y = top ?? Math.Max(0, Math.Round((foot - height) / 2));
            for (var i = 0; i < placed.Count; i++)
            {
                var (line, words, tall) = placed[i];
                y += i == 0 ? 0 : line.Over;
                if (words is { } said)
                {
                    Put(said.Text, said.Step, side, y + AnswerType.Drop(line.Step, said.Step), said.Width, line.Role);
                }

                if (i == aged)
                {
                    Pieces.Add(new AnswerPiece(AnswerPart.Stale, box.Width - side - FamilyShape.Icon, Math.Round(y + ((tall - FamilyShape.Icon) / 2)), FamilyShape.Icon, FamilyShape.Icon));
                }
                else if (line.Picture)
                {
                    Picture(words is null ? side : box.Width - side - FamilyShape.Icon, y + ((tall - FamilyShape.Icon) / 2), FamilyShape.Icon);
                }

                y += tall;
            }

            if (Marks && !AtCorner && aged < 0)
            {
                Pieces.Add(new AnswerPiece(AnswerPart.Stale, Math.Round(side), Math.Round(y), FamilyShape.Icon, FamilyShape.Icon));
                y += FamilyShape.Icon;
            }

            return y;
        }

        /// <summary>A tile's corner holds the old reading's glyph; a smaller card has it beside or under its words.</summary>
        private bool AtCorner => FormOf(box.Width, box.Height) >= AnswerForm.Tile;

        private void Stale() => Pieces.Add(new AnswerPiece(AnswerPart.Stale, box.Width - (box.Bare ? 0 : StaleEnd) - FamilyShape.Icon, box.Bare ? 0 : StaleTop, FamilyShape.Icon, FamilyShape.Icon));

        public void Row()
        {
            var left = _inset;
            var right = box.Width - _inset;
            var over = AnswerType.Strong.LineHeight;
            var under = AnswerType.Caption.LineHeight;
            var top = Math.Round((box.Body - over - under) / 2);
            left += Pictured(left, 0, box.Body, FamilyShape.IconLarge);
            var first = Pieces.Count;

            // The end: the figure over its line, or the kind's mark (under a figure where it has one). An old reading's is the glyph, then the
            // figure a fresh one shows there, over its time.
            var old = sheet.Stale is not null;
            var figured = sheet.QuietFigure ? AnswerType.Caption : AnswerType.Strong;
            var figure = sheet.RowFigure is { } naming && (!sheet.KeepsFigure || Names(sheet.RowLine ?? sheet.Line, right - left)) ? naming : sheet.RowMark.Width > 0 && !sheet.KeepsFigure ? null : sheet.Figure;
            if (old && figure is not null)
            {
                figure = !Figured ? null : sheet.QuietFigure ? sheet.StripFigure : figure;
            }

            var mark = old ? default : sheet.RowMark;
            var wide = old ? WideFrom : sheet.KeepsFigure || figure is null ? PictureWidth : FigureWidth;

            var room = right - left;
            var lines = sheet.RowLine ?? sheet.Line;
            AnswerText? line = old ? sheet.Stale!
                : sheet.RowMark.Width > 0 || sheet.RowFigure is not null ? null
                : Named(room, Math.Max(Room(sheet.Answer[0], AnswerType.Strong), Longest(figure is null ? Unfigured(lines) : lines)));
            var end = End();
            var (answer, sub) = Both();
            var glyph = 0.0;
            if (answer is null)
            {
                // Too narrow for the whole end: the figure stands alone beside the sentence, the line under both; one the card keeps with its name
                // where the sentence's subject fits beside it.
                end = 0;
                var single = old && sheet.QuietFigure ? figure : sheet.Figure;
                var before = old ? FamilyShape.Icon + FamilySpace.S2 : 0;
                IReadOnlyList<TypeStep> strong = [AnswerType.Strong];
                (AnswerText Text, TypeStep Step, double Width, bool Shortened)? beside = null;
                var low = false;
                if (Figured && single is not null && sheet.KeepsFigure)
                {
                    // A block's figure is a step larger: one width gives both the same sentence.
                    var bare = room - Room(single, AnswerType.Title) - FamilySpace.S3;
                    if (sheet.RowFigure is { } named && Subject(room - before - Room(named, figured) - FamilySpace.S3, strong, sheet.Answer) is { } both && Names(lines, room)
                        && Subject(bare - before, strong, sheet.Answer) is var plain && (plain is null || plain.Value.Text == both.Text))
                    {
                        // What the figure is called never costs the sentence a word either.
                        (single, beside) = (named, both);
                    }

                    beside ??= Subject(bare - before, strong, sheet.Answer);
                    if ((beside is null || beside.Value.Step.FontSize < AnswerType.Strong.FontSize) && old && Subject(bare, strong, sheet.Answer) is { } freed)
                    {
                        // The old reading's glyph gives its room to the subject and stands at the end of the line under it.
                        (beside, low) = (freed, true);
                    }

                    beside ??= Beside(sheet.Answer, bare - before, strong, keeps: true);
                }
                else if (Figured && single is not null && figure is not null && (old || !sheet.QuietFigure))
                {
                    beside = Beside(sheet.Answer, room - before - Room(single, figured) - FamilySpace.S3, strong, keeps: false);
                }

                if (beside is { } stands && single is not null)
                {
                    answer = (stands.Text, stands.Step, stands.Width);
                    sub = AnswerType.Fit(Under(stands.Shortened, lines), room - (low ? before : 0), [AnswerType.Caption], measure);
                    figured = Level(stands.Step);
                    PutFigure(single, figured, right, top + AnswerType.Drop(AnswerType.Strong, figured));
                    if (low)
                    {
                        Pieces.Add(new AnswerPiece(AnswerPart.Stale, right - FamilyShape.Icon, top + over, FamilyShape.Icon, FamilyShape.Icon));
                    }
                    else if (old)
                    {
                        Warn(right - Math.Ceiling(measure(single, figured)) - FamilySpace.S2);
                    }
                }
                else if (old)
                {
                    // No figure either: the glyph over the time, then the glyph alone.
                    figure = null;
                    end = End();
                    (answer, sub) = Both();
                    if (answer is null)
                    {
                        (end, glyph) = (0, before);
                        Warn(right);
                    }
                }

                if (answer is null && sheet.KeepsFigure && Beside(sheet.Answer, room - glyph, [AnswerType.Strong], keeps: true) is { } shortest)
                {
                    answer = (shortest.Text, shortest.Step, shortest.Width);
                    sub = AnswerType.Fit(Under(shortest.Shortened, lines), room, [AnswerType.Caption], measure);
                }

                sub ??= LineIn(Unfigured(lines), room);
            }

            var said = answer ?? Phrase(sheet.Answer, room - glyph);
            Put(said.Text, said.Step, left, top + AnswerType.Drop(AnswerType.Strong, said.Step), said.Width, ColourRole.TextPrimary);
            if (sub is { } second)
            {
                Put(second.Text, second.Step, left, top + over + AnswerType.Drop(AnswerType.Caption, second.Step), second.Width, ColourRole.TextSecondary);
            }

            if (end <= 0)
            {
                MarksUnder();
                return;
            }

            figured = Level(said.Step);
            if (old)
            {
                Warn(right - (figure is null ? 0 : Math.Ceiling(measure(figure, figured)) + FamilySpace.S2));
            }

            if (mark.Width > 0)
            {
                var tall = figure is null ? mark.Height : figured.LineHeight + MarkGap + mark.Height;
                var at = Math.Round((box.Body - tall) / 2);
                if (figure is not null)
                {
                    PutEnd(figure, figured, right, at, ColourRole.TextPrimary);
                    at += figured.LineHeight + MarkGap;
                }

                Pieces.Add(new AnswerPiece(AnswerPart.RowMark, right - mark.Width, Math.Round(at), mark.Width, mark.Height));
            }
            else if (figure is not null)
            {
                PutFigure(figure, figured, right, top + AnswerType.Drop(AnswerType.Strong, figured));
            }

            if (line is not null)
            {
                var beneath = sub?.Step ?? AnswerType.Caption;
                PutEnd(line, beneath, right, top + over + AnswerType.Drop(AnswerType.Caption, beneath), ColourRole.TextSecondary);
            }

            if (mark.Width <= 0)
            {
                MarksUnder();
            }

            // [S-21182] The kind's marks where the row's end does not hold them: a line under both, the words that much higher.
            void MarksUnder()
            {
                var band = over + under + FamilySpace.S1 + sheet.MarkLine;
                if (sheet.MarkLine <= 0 || band > box.Body)
                {
                    return;
                }

                var at = Math.Round((box.Body - band) / 2);
                for (var i = first; i < Pieces.Count; i++)
                {
                    Pieces[i] = Pieces[i] with { Y = Pieces[i].Y - (top - at) };
                }

                MarkLine(at + over + under + FamilySpace.S1);
            }

            void Warn(double at) => Pieces.Add(new AnswerPiece(AnswerPart.Stale, at - FamilyShape.Icon, top + ((over - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));

            // The end's width with the gap before it; 0: the card is too narrow for one, or has none.
            double End()
            {
                var wider = (figure is null ? 0 : Room(figure, figured)) + (old ? FamilyShape.Icon + (figure is null ? 0 : FamilySpace.S2) : 0);
                var most = Math.Max(Math.Max(wider, line is null ? 0 : Room(line, AnswerType.Caption)), mark.Width);
                return Reach >= wide && most > 0 ? most + FamilySpace.S3 : 0;
            }

            // The sentence and its line beside the end, both or neither; beside a figure the card keeps its short form and its end, too.
            ((AnswerText Text, TypeStep Step, double Width)? Answer, (AnswerText Text, TypeStep Step, double Width)? Line) Both()
            {
                // Beside its marks a row says what it is told to say there or has none: they never cost the line a figure.
                var ways = figure is null && mark.Width <= 0 ? Unfigured(lines) : lines;
                // An end of one line leaves the whole width to the line under the sentence.
                var below = line is null && mark.Width <= 0 ? room : room - end;
                var says = LineIn(ways, below);

                // Beside a kept figure the line is never said shorter for the row's end: the figure stands beside the sentence alone until both fit.
                if (sheet.KeepsFigure && says is { } shorter && AnswerType.Fit(ways, room, [AnswerType.Caption], measure)?.Text != shorter.Text)
                {
                    return (null, null);
                }

                if (end > 0 && (says is not null || ways.Count == 0) && AnswerType.Fit(sheet.Answer, room - end, [AnswerType.Strong], measure) is { } answers)
                {
                    return (answers, says);
                }

                return end > 0 && sheet.KeepsFigure && figure is not null && sheet.NarrowLine is { } ends
                    && Subject(room - end, [AnswerType.Strong], sheet.Answer) is { Shortened: true } brief && AnswerType.Fit(ends, below, [AnswerType.Caption], measure) is { } until
                        ? ((brief.Text, brief.Step, brief.Width), until)
                        : (null, null);
            }
        }

        public void BlockAndGraph()
        {
            Block(sheet.Answer, sheet.Line, sheet.KeepsFigure ? true : null, Unfigured(sheet.Line));
            var under = Marked();
            if (Drawn)
            {
                Graph(under);
            }
        }

        /// <summary>[S-21182] The kind's marks under the answer block, where it has them; where what follows begins.</summary>
        private double Marked()
        {
            if (sheet.MarkLine <= 0)
            {
                return BlockBand;
            }

            MarkLine(BlockBand);
            return BlockBand + sheet.MarkLine + FamilySpace.S1;
        }

        private void MarkLine(double at) => Pieces.Add(new AnswerPiece(AnswerPart.MarkLine, _inset, at, box.Width - (2 * _inset), sheet.MarkLine));

        /// <summary>[S-21184] Whether the graph stands: under a line of marks from a body as high as a panel, so that no higher card, its title bar taken off, loses it.</summary>
        private bool Drawn => sheet.Graph && (sheet.MarkLine <= 0 || (box.Body / Scale) + LayoutMath.Tolerance >= PanelHeight);

        /// <summary>
        /// [S-21182] Whether the block has its figure: the box is wide enough, a wording of the sentence stands beside it, and over a quiet figure's
        /// two lines one of the line's.
        /// </summary>
        private bool FigureStands(IReadOnlyList<AnswerText> answers, IReadOnlyList<AnswerText> lines)
        {
            if (sheet.Figure is not { } figure || Reach < FigureWidth)
            {
                return false;
            }

            var room = box.Width - (2 * _inset) - (sheet.Picture ? FamilyShape.IconLarge + FamilySpace.S2 : 0) - FamilySpace.S3;
            return AnswerType.Fit(answers, room - Room(figure, sheet.QuietFigure ? AnswerType.Caption : AnswerType.Title), BlockSteps, measure) is not null
                && (!sheet.QuietFigure || lines.Count == 0 || sheet.FigureLines is not [.., var named]
                    || AnswerType.Fit(lines, room - Room(named, AnswerType.Caption), [AnswerType.Caption], measure) is not null);
        }

        /// <summary>
        /// [S-21182] The figure's line in <paramref name="room"/>: its longest wording that leaves what stands beside it its longest (<paramref name="beside"/>
        /// wide), else its shortest, for a figure
        /// the card keeps none. Judged by the longest, so a wider card never says it shorter.
        /// </summary>
        private AnswerText? Named(double room, double beside)
            => sheet.FigureLines.FirstOrDefault(l => Room(l, AnswerType.Caption) + FamilySpace.S3 + beside <= room)
                ?? (sheet.KeepsFigure ? null : sheet.FigureLines.LastOrDefault());

        /// <summary>
        /// Whether a block this wide has room for the figure's own line beside the sentence's. A row that writes the figure's name into the figure asks it
        /// too: what the figure is called is the least of a card's parts, and a higher card would lose it.
        /// </summary>
        private bool Names(IReadOnlyList<AnswerText> lines, double room)
        {
            if (sheet.QuietFigure || sheet.FigureLines.Count == 0)
            {
                return true;
            }

            return Room(sheet.FigureLines[0], AnswerType.Caption) + FamilySpace.S3 + Beneath(lines) <= room;
        }

        /// <summary>How wide the line under a block's sentence may be: the longest it has, the one of a shortened sentence with it.</summary>
        private double Beneath(IReadOnlyList<AnswerText> lines) => Math.Max(Longest(lines), sheet.KeepsFigure ? Longest(sheet.NarrowLine ?? []) : 0);

        /// <summary>How wide the longest wording of a line is.</summary>
        private double Longest(IReadOnlyList<AnswerText> lines) => lines.Count == 0 ? 0 : Room(lines[0], AnswerType.Caption);

        private static IReadOnlyList<TypeStep> BlockSteps => [AnswerType.Title, AnswerType.Strong];

        /// <summary>
        /// [S-21182] The answer block: the picture, the sentence over its line, the figure over its own at the right end. <paramref name="stands"/>: the
        /// figure stands (null: where it can, <see cref="FigureStands"/>); <paramref name="without"/>: the line where it does not.
        /// </summary>
        public void Block(IReadOnlyList<AnswerText> answers, IReadOnlyList<AnswerText> lines, bool? stands, IReadOnlyList<AnswerText> without)
        {
            var (title, caption) = (AnswerType.Title, AnswerType.Caption);
            var top = FamilySpace.S2;
            var under = top + title.LineHeight;
            var left = _inset;
            var right = box.Width - _inset;
            left += Pictured(left, top, title.LineHeight + caption.LineHeight, FamilyShape.IconLarge);
            var figure = stands ?? FigureStands(answers, lines) ? sheet.Figure : null;
            var figured = sheet.QuietFigure ? caption : title;
            var end = figure is null ? 0 : Room(figure, figured);
            var room = right - left;
            var steps = BlockSteps;

            // [S-21186] With no bar to say it the old reading's glyph stands before the figure, in the corner where there is none: it takes
            // its room from the sentence, and the figure stands where a fresh reading's does.
            var mark = Marks ? FamilyShape.Icon + FamilySpace.S2 : 0;
            var taken = end > 0 ? end + FamilySpace.S3 : 0;

            // The sentence's subject never goes, nor under Strong, for the glyph: that then stands at the end of the line under it.
            var low = mark > 0 && end > 0 && (Subject(room - taken - mark, steps, answers)?.Step.FontSize ?? 0) < AnswerType.Strong.FontSize && Subject(room - taken, steps, answers) is not null;
            var same = box.Bar <= 0 && sheet.NarrowAnswer is not null && sheet.NarrowLine is [var first, ..] && lines is [var usual, ..] && first.Words == usual.Words;
            var beside = Blocked(answers, room - taken - (low ? 0 : mark), sheet.KeepsFigure || (mark > 0 && end > 0) || sheet.NarrowAnswer is not null, same);
            if (beside is { Shortened: false } && sheet.KeepsFigure && figure is not null && !sheet.QuietFigure && lines.Count > 0
                && sheet.NarrowLine is { Count: > 0 } late && sheet.FigureLines.Count > 0)
            {
                // As in a strip: the whole sentence waits until its line fits beside the figure's name, where the short one and its line have it already.
                var next = room - Room(sheet.FigureLines[^1], caption) - FamilySpace.S3;
                if (AnswerType.Fit(lines, next, [caption], measure) is null && AnswerType.Fit(late, next, [caption], measure) is not null
                    && Short(room - taken - mark, same ? steps : [BlockSteps[^1]]) is { } narrow)
                {
                    beside = (narrow.Text, narrow.Step, narrow.Width, true);
                }
            }

            if (beside is null)
            {
                (figure, end, lines) = (null, 0, without);
            }
            else if (figure is null)
            {
                lines = without;
            }

            var (text, step, width) = beside is { } said ? (said.Text, said.Step, said.Width) : AnswerType.Worded(answers, room - mark, Titled(answers) ? steps : [BlockSteps[^1]], measure) ?? Phrase(answers, room - mark);

            // The figure's room was asked on Title; it stands as large as the sentence beside it.
            figured = Level(step);

            if (low)
            {
                Pieces.Add(new AnswerPiece(AnswerPart.Stale, right - FamilyShape.Icon, under, FamilyShape.Icon, FamilyShape.Icon));
            }
            else if (mark > 0 && figure is not null)
            {
                Pieces.Add(new AnswerPiece(AnswerPart.Stale, right - Math.Ceiling(measure(figure, figured)) - mark, top + Math.Floor((title.LineHeight - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));
            }
            else if (mark > 0)
            {
                Stale();
            }

            Put(text, step, left, top + AnswerType.Drop(title, step), width, ColourRole.TextPrimary);
            var named = figure is null || low ? null : Named(room, Beneath(lines));
            var second = low ? FamilyShape.Icon + FamilySpace.S1 : named is null ? 0 : Room(named, caption) + FamilySpace.S3;

            // The end of a shortened sentence stands before the figure's own line, which is the least of the four.
            var ends = beside is { Shortened: true } ? sheet.NarrowLine : null;
            var line = ends is null ? null : AnswerType.Fit(ends, room - second, [caption], measure);
            if (line is null && ends is not null && !sheet.QuietFigure && AnswerType.Fit(ends, room - (low ? second : 0), [caption], measure) is { } alone)
            {
                (named, line) = (null, alone);
            }

            line ??= LineIn(lines, room - second);
            if (line is null && lines.Count > 0 && named is not null && !sheet.QuietFigure)
            {
                (named, line) = (null, AnswerType.Fit(lines, room, [caption], measure));
            }

            if (line is { } follows)
            {
                Put(follows.Text, follows.Step, left, under + AnswerType.Drop(caption, follows.Step), follows.Width, ColourRole.TextSecondary);
            }

            if (figure is not null)
            {
                PutFigure(figure, figured, right, top + AnswerType.Drop(title, figured));
                if (named is not null)
                {
                    var beneath = line?.Step ?? caption;
                    PutEnd(named, beneath, right, under + AnswerType.Drop(caption, beneath), ColourRole.TextSecondary);
                }
            }
        }

        /// <summary>[S-21185] The panel: the block, the rows of facts, the graph right under them in all the room to the foot.</summary>
        public void Panel()
        {
            var columns = Reach >= ThreeColumns ? 3 : Reach >= TwoColumns ? 2 : 1;
            var facts = sheet.Facts(columns);

            // Fewer groups than the width has columns for share all of it.
            columns = Math.Clamp(facts.Count, 1, columns);
            var row = CardForms.Row;
            var body = BlockBand + (sheet.MarkLine > 0 ? sheet.MarkLine + FamilySpace.S1 : 0);
            var room = box.Body - body;
            var least = sheet.Graph ? sheet.GraphLeast * Scale : 0;
            var holds = Math.Max(0, (int)Math.Floor((room - least + LayoutMath.Tolerance) / row));

            var answers = box.Bar > 0 ? sheet.BarAnswer ?? sheet.Answer : sheet.Answer;
            var lines = box.Bar > 0 ? sheet.BarLine ?? sheet.Line : sheet.Line;

            // The rows are counted first: the line over them leaves out what they say.
            int Rows() => facts.Count == 0 ? 0 : Math.Min(holds, facts.Max(f => f.Count));
            IReadOnlyList<AnswerText> Over(int shown) => sheet.LineOver?.Invoke(facts.Count == 0 ? [] : [.. facts[0].Take(shown)]) ?? lines;

            // The figure is the first row where the block does not hold it; with no room for a row a kept one stands in the block.
            var rows = Rows();
            var line = Over(rows);
            var stands = FigureStands(answers, line);
            var rowed = !stands && holds > 0 && sheet.FigureFacts.Count > 0;
            if (rowed)
            {
                facts = [[.. sheet.FigureFacts, .. facts.Count > 0 ? facts[0] : []], .. facts.Skip(1)];
                rows = Rows();
                line = Over(rows);
            }

            Block(answers, line, !rowed && (stands || sheet.KeepsFigure), rows > 0 ? line : Unfigured(line));
            Marked();
            var gap = FamilySpace.S6;
            var width = Math.Floor((box.Width - (2 * _inset) - (gap * (columns - 1))) / columns);
            for (var c = 0; c < facts.Count && c < columns; c++)
            {
                var shown = Math.Min(rows, facts[c].Count);
                if (shown > 0)
                {
                    var left = _inset + (c * (width + gap));
                    var right = c == columns - 1 ? box.Width - _inset : left + width;
                    Pieces.Add(new AnswerPiece(AnswerPart.Facts, left - _inset, body, right - left + (2 * _inset), shown * row) { Facts = [.. facts[c].Take(shown)] });
                }
            }

            if (Drawn)
            {
                Graph(body + (rows * row));
            }
        }

        /// <summary>[S-21184] The graph from <paramref name="top"/> on: all the room to the foot, or what the kind has to show; false: none.</summary>
        private bool Graph(double top)
        {
            top = Math.Ceiling(top);
            var height = Math.Min(Math.Floor(box.Body - top), Math.Ceiling(sheet.GraphMost * Scale));
            if (height <= 0)
            {
                return false;
            }

            Pieces.Add(new AnswerPiece(AnswerPart.Graph, 0, top, box.Width, height));
            return true;
        }
    }
}
