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

    /// <summary>[S-21184] The least and the most of a graph, its axis in it.</summary>
    public const double GraphLeast = 74, GraphMost = 170;

    /// <summary>From here a figure stands at the end of a strip, a row and a block; two and three columns of facts.</summary>
    private const double FigureWidth = 260, TwoColumns = 560, ThreeColumns = 760;

    /// <summary>From here the picture is large and a row has the kind's mark at its end.</summary>
    private const double PictureWidth = 200;

    private const double DotWidth = 40, TagWidth = 80, RoomyPair = 100, StackWidth = 100, WideFrom = 160;
    private const double LineHeight = 56, TileHeight = 90, BlockHeight = 100, GraphTile = 170, TopStack = 80, DotBand = 24;
    private const double TileGraph = 110, PairGap = 3, StaleTop = 8, StaleEnd = 10, TileFootOver = 10, MarkGap = 6;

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

        private void Picture(double x, double y, double size) => Pieces.Add(new AnswerPiece(AnswerPart.Picture, Math.Round(x), Math.Round(y), size, size));

        /// <summary>The sentence alone in its room: its wordings on <paramref name="steps"/>, then its last resort on them, then the smallest step.</summary>
        private (AnswerText Text, TypeStep Step, double Width) Sentence(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps)
            => AnswerType.Fit(wordings, room, steps, measure)
                ?? AnswerType.Fit(sheet.AnswerElse, room, steps, measure)
                ?? Best([.. wordings, .. sheet.AnswerElse], room, [AnswerType.CaptionStrong]);

        /// <summary>The sentence's short form beside a figure: with no bar the narrow one on every step, which names its subject, then the last resort.</summary>
        private (AnswerText Text, TypeStep Step, double Width)? Short(double room, IReadOnlyList<TypeStep> steps)
            => (box.Bar <= 0 && sheet.NarrowAnswer is { } narrow ? AnswerType.Fit(narrow, room, steps, measure) : null) ?? AnswerType.Fit(sheet.AnswerElse, room, steps, measure);

        /// <summary>
        /// The sentence beside what stands at its end. A figure that <paramref name="keeps"/> its place stands before the longer words: the sentence
        /// then gives way to its short form, and the line under it says what that leaves out (<see cref="Under"/>).
        /// </summary>
        private (AnswerText Text, TypeStep Step, double Width, bool Shortened)? Beside(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps, bool keeps)
            => AnswerType.Fit(wordings, room, steps, measure) is { } whole ? (whole.Text, whole.Step, whole.Width, false)
                : keeps && Short(room, steps) is { } brief ? (brief.Text, brief.Step, brief.Width, true)
                : null;

        /// <summary>[S-21182] The lines under a sentence: the end of a shortened one never goes while the figure stays.</summary>
        private IReadOnlyList<AnswerText> Under(bool shortened, IReadOnlyList<AnswerText> lines) => shortened && sheet.NarrowLine is { } narrow ? [.. narrow, .. lines] : lines;

        private (AnswerText Text, TypeStep Step, double Width) Best(IReadOnlyList<AnswerText> wordings, double room, IReadOnlyList<TypeStep> steps)
            => AnswerType.Fit(wordings, room, steps, measure) ?? (wordings[^1], steps[^1], Math.Ceiling(measure(wordings[^1], steps[^1])));

        public void Dot()
        {
            var band = Tall < DotWidth ? box.Body : Math.Min(box.Body, DotBand * Scale);
            if (sheet.Dot.Count == 0)
            {
                Picture((box.Width - FamilyShape.Icon) / 2, (band - FamilyShape.Icon) / 2, FamilyShape.Icon);
                return;
            }

            Alone(sheet.Dot, FamilySpace.LeastInset / 2, band);
        }

        /// <summary>One reading in the middle of a band.</summary>
        public void Alone(IReadOnlyList<AnswerText> wordings, double inset, double band)
        {
            if (wordings.Count > 0)
            {
                var (text, step, width) = Best(wordings, box.Width - (2 * inset), [AnswerType.CaptionStrong, AnswerType.Least]);
                Put(text, step, (box.Width - width) / 2, (band - step.LineHeight) / 2, width, ColourRole.TextPrimary);
            }
        }

        public void Pair()
        {
            var side = box.Bare ? 0 : Reach < RoomyPair ? MarkGap : FamilySpace.S2;
            var inner = box.Width - (2 * side);
            var top = (box.Body - AnswerType.Caption.LineHeight) / 2;
            if (sheet.PairPicture)
            {
                var room = inner - FamilyShape.Icon - FamilySpace.S1;
                Picture(side, (box.Body - FamilyShape.Icon) / 2, FamilyShape.Icon);
                if (AnswerType.Fit(sheet.PairValue, room, [AnswerType.CaptionStrong], measure) is { } read)
                {
                    PutEnd(read.Text, read.Step, box.Width - side, top, ColourRole.TextPrimary);
                }

                return;
            }

            foreach (var name in sheet.PairName)
            {
                var left = Math.Ceiling(measure(name, AnswerType.Caption));
                if (AnswerType.Fit(sheet.PairValue, inner - left - PairGap, [AnswerType.CaptionStrong], measure) is { } value)
                {
                    Put(name, AnswerType.Caption, side, top, left, ColourRole.TextSecondary);
                    PutEnd(value.Text, value.Step, box.Width - side, top, ColourRole.TextPrimary);
                    return;
                }
            }

            Alone(sheet.PairKeepsName ? sheet.PairName : sheet.PairValue, side, box.Body);
        }

        public void Strip()
        {
            var left = _inset;
            var right = box.Width - _inset;
            left += Pictured(left, 0, box.Body, FamilyShape.Icon);

            // What stands is decided by the shortest wordings, so a wider strip never trades one part for a longer word of another: the sentence,
            // its line, then the figure; one the card keeps before the line. A line the sentence leaves no room for has it said as short as it goes.
            var room = right - left;
            var lines = sheet.StripLine ?? sheet.Line;
            var least = lines.Count == 0 ? 0 : lines.Min(l => Math.Ceiling(measure(l, AnswerType.Caption))) + FamilySpace.S2;
            bool Holds(double taken) => AnswerType.Fit(sheet.Answer, room - taken, [AnswerType.Strong], measure) is not null;

            var figure = sheet.NoStripFigure || !Figured ? null : sheet.StripFigure ?? sheet.Figure;
            var taken = figure is null ? 0 : Math.Ceiling(measure(figure, AnswerType.Strong)) + FamilySpace.S3;
            if (!sheet.KeepsFigure && !Holds(taken + least))
            {
                (figure, taken) = (null, 0);
            }

            var beside = Beside(sheet.Answer, room - taken - (Holds(taken + least) ? least : 0), [AnswerType.Strong], taken > 0 && sheet.KeepsFigure);
            if (beside is null)
            {
                (figure, taken) = (null, 0);
            }
            else if (!sheet.KeepsFigure && !Holds(least) && AnswerType.Fit(sheet.AnswerElse, room - least, [AnswerType.Strong], measure) is { } brief)
            {
                beside = (brief.Text, brief.Step, brief.Width, false);
            }

            var (text, step, width) = beside is { } said ? (said.Text, said.Step, said.Width) : Sentence(sheet.Answer, room, [AnswerType.Strong]);
            var top = Math.Round((box.Body - step.LineHeight) / 2);
            Put(text, step, left, top, width, ColourRole.TextPrimary);
            var reach = left + width;
            var whole = lines.Count == 0;
            if (AnswerType.Fit(Under(beside is { Shortened: true }, lines), right - taken - reach - FamilySpace.S2, [AnswerType.Caption], measure) is { } line)
            {
                Put(line.Text, line.Step, reach + FamilySpace.S2, top + AnswerType.Drop(step, line.Step), line.Width, ColourRole.TextSecondary);
                (reach, whole) = (reach + FamilySpace.S2 + line.Width, true);
            }

            if (figure is not null)
            {
                // Everything stands and room is left: the figure as a row writes it, with what it is.
                figure = whole && sheet.RowFigure is { } named && reach + FamilySpace.S3 + Math.Ceiling(measure(named, AnswerType.Strong)) <= right ? named : figure;
                PutEnd(figure, AnswerType.Strong, right, top, ColourRole.TextPrimary);
            }
        }

        /// <summary>[S-21182] Whether the box is wide enough for a figure at its end: one limit for every form, none for a figure the card keeps.</summary>
        private bool Figured => sheet.KeepsFigure || Reach >= FigureWidth;

        /// <summary>The line where the figure does not stand: what the kind says in its place (<see cref="AnswerSheet.NarrowLine"/>), then the usual.</summary>
        private IReadOnlyList<AnswerText> Unfigured(IReadOnlyList<AnswerText> lines) => Under(!sheet.KeepsFigure, lines);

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
            IReadOnlyList<AnswerLine> lines = Tall >= PanelHeight ? [.. sheet.Stack, .. sheet.StackMore] : sheet.Stack;
            var side = box.Bare ? 0 : FamilySpace.S2;
            Lines(lines, side, Tall >= TopStack ? side : null, box.Body);
        }

        public void TwoLines() => Lines(sheet.TwoLines ?? [.. sheet.Stack.Take(2)], _inset, null, box.Body);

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
            var foot = Lines(Tall >= PanelHeight ? [.. sheet.Tile, .. sheet.TileMore] : sheet.Tile, _inset, _inset, keeps ? top : box.Body);
            var under = keeps ? foot + FamilySpace.S1 + sheet.TileFoot + FamilySpace.S2 : foot;
            var graph = sheet.Graph && Tall >= GraphTile
                ? Math.Floor(Math.Min(Math.Min(TileGraph, sheet.GraphMost) * Scale, box.Body - Math.Max(TileHeight * Scale, under)))
                : 0;
            if (graph > 0)
            {
                Graph(graph);
                if (keeps)
                {
                    Foot(foot + FamilySpace.S1);
                }
            }
            else if (sheet.TileFoot > 0 && top >= foot)
            {
                Foot(top);
            }

            void Foot(double at)
            {
                var side = sheet.TileFootEdge ? 0 : _inset;
                Pieces.Add(new AnswerPiece(AnswerPart.TileFoot, side, at, box.Width - (2 * side), sheet.TileFoot));
            }
        }

        /// <summary>Lines under one another from <paramref name="top"/> (null: in the middle), those that fit over <paramref name="foot"/>; where they end.</summary>
        private double Lines(IReadOnlyList<AnswerLine> lines, double side, double? top, double foot)
        {
            var room = box.Width - (2 * side);
            var placed = new List<(AnswerLine Line, (AnswerText Text, TypeStep Step, double Width)? Words, double Height)>();
            var height = 0.0;
            foreach (var line in lines)
            {
                var pictured = line.Picture && !(Marks && AtCorner);
                var beside = line.Wordings.Count > 0 && (line.Picture || (placed.Count == 0 && Marks && AtCorner)) ? FamilyShape.Icon + FamilySpace.S2 : 0;
                var steps = AnswerType.Down(line.Step);
                var words = AnswerType.Fit(line.Wordings, room - beside, steps, measure) ?? AnswerType.Fit(line.Else, room - beside, steps, measure);
                if (words is null && pictured && beside > 0)
                {
                    // Too narrow for both: the words are the reading.
                    (pictured, beside) = (false, 0);
                    words = AnswerType.Fit(line.Wordings, room, steps, measure) ?? AnswerType.Fit(line.Else, room, steps, measure);
                }

                if (words is null && line.Wordings.Count > 0 && (placed.Count == 0 || line.Step.SemiBold))
                {
                    words = Best([.. line.Wordings, .. line.Else], room - beside, steps);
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

            var y = top ?? Math.Max(0, Math.Round((foot - height) / 2));
            for (var i = 0; i < placed.Count; i++)
            {
                var (line, words, tall) = placed[i];
                y += i == 0 ? 0 : line.Over;
                if (words is { } said)
                {
                    Put(said.Text, said.Step, side, y + AnswerType.Drop(line.Step, said.Step), said.Width, line.Role);
                }

                if (line.Picture)
                {
                    Picture(words is null ? side : box.Width - side - FamilyShape.Icon, y + ((tall - FamilyShape.Icon) / 2), FamilyShape.Icon);
                }

                y += tall;
            }

            return y;
        }

        /// <summary>A tile's corner holds the old reading's glyph; a smaller card says it in its tooltip alone.</summary>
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

            // The end: the figure over its line, or the kind's mark (under a figure where it has one). An old reading's is the glyph, then the
            // figure a fresh one shows there, over its time.
            var old = sheet.Stale is not null;
            var figured = sheet.QuietFigure ? AnswerType.Caption : AnswerType.Value;
            var figure = sheet.RowFigure ?? (sheet.RowMark.Width > 0 ? null : sheet.Figure);
            if (old && figure is not null)
            {
                figure = !Figured ? null : sheet.QuietFigure ? sheet.StripFigure : figure;
            }

            var mark = old ? default : sheet.RowMark;
            var wide = old ? WideFrom : sheet.KeepsFigure || figure is null ? PictureWidth : FigureWidth;

            var room = right - left;
            var lines = sheet.RowLine ?? sheet.Line;
            AnswerText? line = old ? sheet.Stale!
                : sheet.RowMark.Width > 0 ? null
                : Named(room, Math.Max(measure(sheet.Answer[0], AnswerType.Strong), Longest(figure is null ? Unfigured(lines) : lines)));
            var end = End();
            var (answer, sub) = Both();
            var glyph = 0.0;
            if (answer is null)
            {
                // Too narrow for the whole end: the figure stands alone beside the sentence, the line under both.
                end = 0;
                var single = old && sheet.QuietFigure ? figure : sheet.Figure;
                var before = old ? FamilyShape.Icon + FamilySpace.S2 : 0;
                if (Figured && single is not null && (sheet.KeepsFigure || (figure is not null && (old || !sheet.QuietFigure)))
                    && Beside(sheet.Answer, room - before - Math.Ceiling(measure(single, figured)) - FamilySpace.S3, [AnswerType.Strong], sheet.KeepsFigure) is { } beside)
                {
                    answer = (beside.Text, beside.Step, beside.Width);
                    sub = AnswerType.Fit(Under(beside.Shortened, lines), room, [AnswerType.Caption], measure);
                    PutEnd(single, figured, right, top + AnswerType.Drop(AnswerType.Strong, figured), old || sheet.QuietFigure ? ColourRole.TextSecondary : ColourRole.TextPrimary);
                    if (old)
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

                sub ??= AnswerType.Fit(Unfigured(lines), room, [AnswerType.Caption], measure);
            }

            var said = answer ?? Sentence(sheet.Answer, room - glyph, [AnswerType.Strong]);
            Put(said.Text, said.Step, left, top + AnswerType.Drop(AnswerType.Strong, said.Step), said.Width, ColourRole.TextPrimary);
            if (sub is { } second)
            {
                Put(second.Text, second.Step, left, top + over, second.Width, ColourRole.TextSecondary);
            }

            if (end <= 0)
            {
                return;
            }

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
                PutEnd(figure, figured, right, top + AnswerType.Drop(AnswerType.Strong, figured), old || sheet.QuietFigure ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            }

            if (line is not null)
            {
                PutEnd(line, AnswerType.Caption, right, top + over, ColourRole.TextSecondary);
            }

            void Warn(double at) => Pieces.Add(new AnswerPiece(AnswerPart.Stale, at - FamilyShape.Icon, top + ((over - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));

            // The end's width with the gap before it; 0: the card is too narrow for one, or has none.
            double End()
            {
                var first = (figure is null ? 0 : Math.Ceiling(measure(figure, figured))) + (old ? FamilyShape.Icon + (figure is null ? 0 : FamilySpace.S2) : 0);
                var most = Math.Max(Math.Max(first, line is null ? 0 : Math.Ceiling(measure(line, AnswerType.Caption))), mark.Width);
                return Reach >= wide && most > 0 ? most + FamilySpace.S3 : 0;
            }

            // The sentence and its line beside the end, both or neither.
            ((AnswerText Text, TypeStep Step, double Width)? Answer, (AnswerText Text, TypeStep Step, double Width)? Line) Both()
            {
                var ways = figure is null ? Unfigured(lines) : lines;
                var says = AnswerType.Fit(ways, room - end, [AnswerType.Caption], measure);
                return end > 0 && (says is not null || ways.Count == 0) && AnswerType.Fit(sheet.Answer, room - end, [AnswerType.Strong], measure) is { } answers
                    ? (answers, says)
                    : (null, null);
            }
        }

        public void BlockAndGraph()
        {
            var narrow = Reach < FigureWidth;
            Block((narrow ? sheet.NarrowAnswer : null) ?? sheet.Answer, narrow && sheet.KeepsFigure ? Under(true, sheet.Line) : sheet.Line, sheet.KeepsFigure ? true : null, Unfigured(sheet.Line));
            if (sheet.Graph)
            {
                Graph(Math.Floor(Math.Min(sheet.GraphMost * Scale, box.Body - BlockBand)));
            }
        }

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
            return AnswerType.Fit(answers, room - Math.Ceiling(measure(figure, sheet.QuietFigure ? AnswerType.Caption : AnswerType.Title)), BlockSteps, measure) is not null
                && (!sheet.QuietFigure || lines.Count == 0 || sheet.FigureLines is not [.., var named]
                    || AnswerType.Fit(lines, room - Math.Ceiling(measure(named, AnswerType.Caption)), [AnswerType.Caption], measure) is not null);
        }

        /// <summary>
        /// [S-21182] The figure's line in <paramref name="room"/>: its longest wording that leaves what stands beside it its longest (<paramref name="beside"/>
        /// wide), else its shortest. Judged by the longest, so a wider card never says it shorter.
        /// </summary>
        private AnswerText? Named(double room, double beside)
            => sheet.FigureLines.FirstOrDefault(l => Math.Ceiling(measure(l, AnswerType.Caption)) + FamilySpace.S3 + Math.Ceiling(beside) <= room)
                ?? sheet.FigureLines.LastOrDefault();

        /// <summary>How wide the longest wording of a line is.</summary>
        private double Longest(IReadOnlyList<AnswerText> lines) => lines.Count == 0 ? 0 : measure(lines[0], AnswerType.Caption);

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
            var end = figure is null ? 0 : Math.Ceiling(measure(figure, figured));
            var room = right - left;
            var steps = BlockSteps;

            // [S-21186] With no bar to say it the old reading's glyph stands before the figure, in the corner where there is none: it takes
            // its room from the sentence, and the figure stands where a fresh reading's does.
            var mark = Marks ? FamilyShape.Icon + FamilySpace.S2 : 0;
            var taken = end > 0 ? end + FamilySpace.S3 : 0;
            var beside = Beside(answers, room - taken - mark, steps, sheet.KeepsFigure || (mark > 0 && end > 0));
            if (beside is null)
            {
                (figure, end, lines) = (null, 0, without);
            }
            else if (figure is null)
            {
                lines = without;
            }

            var (text, step, width) = beside is { } said ? (said.Text, said.Step, said.Width) : Sentence(answers, room - mark, steps);

            if (mark > 0 && figure is not null)
            {
                Pieces.Add(new AnswerPiece(AnswerPart.Stale, right - end - mark, top + Math.Floor((title.LineHeight - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon));
            }
            else if (mark > 0)
            {
                Stale();
            }

            Put(text, step, left, top + AnswerType.Drop(title, step), width, ColourRole.TextPrimary);
            var named = figure is null ? null : Named(room, Math.Max(Longest(lines), sheet.KeepsFigure ? Longest(sheet.NarrowLine ?? []) : 0));
            var second = named is null ? 0 : Math.Ceiling(measure(named, caption)) + FamilySpace.S3;

            // The end of a shortened sentence stands before the figure's own line, which is the least of the four.
            var ends = beside is { Shortened: true } ? sheet.NarrowLine : null;
            var line = ends is null ? null : AnswerType.Fit(ends, room - second, [caption], measure);
            if (line is null && ends is not null && !sheet.QuietFigure && AnswerType.Fit(ends, room, [caption], measure) is { } alone)
            {
                (named, line) = (null, alone);
            }

            line ??= AnswerType.Fit(lines, room - second, [caption], measure);
            if (line is null && lines.Count > 0 && named is not null && !sheet.QuietFigure)
            {
                (named, line) = (null, AnswerType.Fit(lines, room, [caption], measure));
            }

            if (line is { } follows)
            {
                Put(follows.Text, follows.Step, left, under, follows.Width, ColourRole.TextSecondary);
            }

            if (figure is not null)
            {
                PutEnd(figure, figured, right, top + AnswerType.Drop(title, figured), sheet.QuietFigure ? ColourRole.TextSecondary : ColourRole.TextPrimary);
                if (named is not null)
                {
                    PutEnd(named, caption, right, under, ColourRole.TextSecondary);
                }
            }
        }

        /// <summary>[S-21185] The panel: the block, the rows of facts, the graph at the foot; what is left stays empty between the rows and the graph.</summary>
        public void Panel()
        {
            var columns = Reach >= ThreeColumns ? 3 : Reach >= TwoColumns ? 2 : 1;
            var facts = sheet.Facts(columns);

            // Fewer groups than the width has columns for share all of it.
            columns = Math.Clamp(facts.Count, 1, columns);
            var row = CardForms.Row;
            var room = box.Body - BlockBand;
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
            var gap = FamilySpace.S6;
            var width = Math.Floor((box.Width - (2 * _inset) - (gap * (columns - 1))) / columns);
            for (var c = 0; c < facts.Count && c < columns; c++)
            {
                var shown = Math.Min(rows, facts[c].Count);
                if (shown > 0)
                {
                    var left = _inset + (c * (width + gap));
                    var right = c == columns - 1 ? box.Width - _inset : left + width;
                    Pieces.Add(new AnswerPiece(AnswerPart.Facts, left - _inset, BlockBand, right - left + (2 * _inset), shown * row) { Facts = [.. facts[c].Take(shown)] });
                }
            }

            if (sheet.Graph)
            {
                Graph(Math.Floor(Math.Min(sheet.GraphMost * Scale, room - (rows * row))));
            }
        }

        private void Graph(double height) => Pieces.Add(new AnswerPiece(AnswerPart.Graph, 0, Math.Floor(box.Body - height), box.Width, height));
    }
}
