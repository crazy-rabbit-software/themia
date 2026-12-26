using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Kit;

/// <summary>[S-21181] The forms of a card that says one thing, the smallest first.</summary>
public enum AnswerForm
{
    /// <summary>The picture alone, or the shortest reading.</summary>
    Dot,

    /// <summary>One line in a card too narrow for the sentence: the name and the reading.</summary>
    Line,

    /// <summary>One line from 160 wide: the sentence, its line, the reading.</summary>
    Strip,

    /// <summary>Lines under each other: a narrow card.</summary>
    Stack,

    /// <summary>The sentence over its line, the reading at the end.</summary>
    Row,
}

/// <summary>What a piece of a plan is.</summary>
public enum AnswerPart
{
    /// <summary>A wording on its step.</summary>
    Text,

    /// <summary>The kind's picture, its box the size.</summary>
    Picture,

    /// <summary>The warning glyph of an old reading.</summary>
    Stale,
}

/// <summary>A piece of a plan in the body's own DIPs, whole ones.</summary>
public sealed record AnswerPiece(AnswerPart Part, double X, double Y, double Width, double Height)
{
    public AnswerText? Text { get; init; }

    public TypeStep Step { get; init; }

    public ColourRole Role { get; init; }

    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// The box a card is planned in: the card's own size, the title bar's band standing in it (0: none), and whether it stands on no card
/// (<paramref name="Bare"/>: its content reaches the edges, with no inset of its own).
/// </summary>
public readonly record struct AnswerBox(double Width, double Height, double Bar = 0, bool Bare = false)
{
    public double Body => Math.Max(0, Height - Bar);
}

/// <summary>
/// [S-21181] Which parts of an <see cref="AnswerSheet"/> a box shows, where and on which step. Pure; every length a whole DIP that grows with the
/// user's text size, and no text is ever cut: a wording that has no room gives way to a shorter one, then goes.
/// </summary>
public sealed record AnswerPlan(AnswerForm Form, IReadOnlyList<AnswerPiece> Pieces)
{
    /// <summary>[S-21188] From this size a card has its title bar.</summary>
    public const double PanelWidth = 160, PanelHeight = 130;

    private const double DotWidth = 40, NamedWidth = 80, LineHeight = 56, TileWidth = 100, TileHeight = 90, TopHeight = 80, WideWidth = 160;
    private const double LargePicture = 200, FigureWidth = 260;

    private static double Scale => CardForms.Grown;

    /// <summary>The least body of a card with its title bar, <paramref name="bar"/> high.</summary>
    public static (double Width, double Height) Least(double bar) => (PanelWidth * Scale, (PanelHeight * Scale) - bar);

    /// <summary>[S-21181] The box alone chooses the form, never today's words.</summary>
    public static AnswerForm FormOf(double width, double height)
    {
        var (w, h) = (Natural(width), Natural(height));
        return w < DotWidth ? AnswerForm.Dot : h < LineHeight ? w < WideWidth ? AnswerForm.Line : AnswerForm.Strip : w < WideWidth ? AnswerForm.Stack : AnswerForm.Row;
    }

    public static AnswerPlan Lay(AnswerSheet sheet, AnswerBox box, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(measure);
        var form = FormOf(box.Width, box.Height);
        var lay = new Layer(sheet, box, measure);
        switch (form)
        {
            case AnswerForm.Dot: lay.Dot(); break;
            case AnswerForm.Line: lay.Line(); break;
            case AnswerForm.Strip: lay.Strip(); break;
            case AnswerForm.Stack: lay.Stack(); break;
            default: lay.Row(); break;
        }

        return new AnswerPlan(form, lay.Pieces);
    }

    /// <summary>A length as it is at the natural text size.</summary>
    private static double Natural(double length) => (length / Scale) + LayoutMath.Tolerance;

    private sealed class Layer(AnswerSheet sheet, AnswerBox box, AnswerMeasure measure)
    {
        private const double Icon = FamilyShape.Icon;

        private readonly double _inset = CardForms.Side(box.Bare);

        /// <summary>[S-21186] With no title bar to say it, the face says that the reading is old: by its glyph, and by a quiet reading.</summary>
        private readonly bool _old = sheet.Stale is not null && box.Bar <= 0;

        public List<AnswerPiece> Pieces { get; } = [];

        /// <summary>The reading's wordings; an old one's are quiet.</summary>
        private readonly IReadOnlyList<AnswerText> _reading = sheet.Stale is null ? sheet.Reading : [.. sheet.Reading.Select(r => r.Quiet())];

        private ColourRole ReadingRole => sheet.Empty || sheet.Stale is not null ? ColourRole.TextSecondary : ColourRole.TextPrimary;

        // ---- the forms ---------------------------------------------------------------------------------

        public void Dot()
        {
            if (!sheet.Picture)
            {
                Alone([_reading[^1]], FamilySpace.LeastInset / 2);
                return;
            }

            // The picture never reaches the card's outline: in the least box it is what the inset leaves.
            var size = Math.Clamp(Math.Floor(Math.Min(box.Width, box.Body)) - (2 * FamilySpace.S1), 1, Icon);
            Picture((box.Width - size) / 2, (box.Body - size) / 2, size);
        }

        public void Line()
        {
            if (Natural(box.Width) < NamedWidth)
            {
                Alone(_reading, FamilySpace.LeastInset);
            }
            else
            {
                Pair();
            }
        }

        /// <summary>The name and the reading at the two ends; with no room for the name the picture stands for it, before the reading is said shorter; else the reading alone.</summary>
        private void Pair()
        {
            var (strong, caption) = (Low(AnswerType.CaptionStrong), Low(AnswerType.Caption));
            var side = box.Bare ? 0 : Natural(box.Width) < TileWidth ? FamilySpace.S1 : FamilySpace.S2;
            var right = box.Width - side - Warned(box.Width - side, 0, box.Body, FamilySpace.S1);
            var (room, top) = (right - side, (box.Body - caption.LineHeight) / 2);
            foreach (var same in _reading.GroupBy(r => r.Words))
            {
                foreach (var reading in same)
                {
                    if (Fit(sheet.Name, room - Room(reading, strong) - FamilySpace.S1, caption) is { } name)
                    {
                        Put(name, side, top, ColourRole.TextSecondary);
                        PutEnd(new Said(reading, strong, Width(reading, strong)), right, top);
                        return;
                    }
                }

                if (sheet.Picture && Fit([.. same], room - Icon - FamilySpace.S1, strong) is { } beside)
                {
                    Picture(side, (box.Body - Icon) / 2, Icon);
                    PutEnd(beside, right, top);
                    return;
                }
            }

            Alone(_reading, side, right + side);
        }

        /// <summary>
        /// The picture, the sentence, its line, the reading at the end: each stands where the one before it is said whole, so a wider strip never
        /// trades one of them for longer words of another.
        /// </summary>
        public void Strip()
        {
            var (strong, caption) = (Low(AnswerType.Strong), Low(AnswerType.Caption));
            var left = _inset + Pictured(_inset, Icon);
            var right = box.Width - _inset - Warned(box.Width - _inset, 0, box.Body, FamilySpace.S2);
            var top = Math.Round((box.Body - strong.LineHeight) / 2);
            var said = Best(sheet.Answer, right - left, strong);
            Put(said, left, top, ColourRole.TextPrimary);
            left += Room(said.Text, said.Step) + FamilySpace.S2;
            if (!said.Text.Equals(sheet.Answer[0]) || Fit(sheet.Line, right - left, caption) is not { } under)
            {
                return;
            }

            Put(under, left, top + AnswerType.Drop(strong, caption), ColourRole.TextSecondary);
            left += Room(under.Text, under.Step) + FamilySpace.S3;
            if (under.Text.Equals(sheet.Line[0]) && Figured(strong) is { } figure && left + figure.Width <= right)
            {
                PutEnd(figure, right, top);
            }
        }

        /// <summary>The picture (an old reading's glyph in its place), the name and the reading under each other; from 100 wide the picture beside the name, and from 90 high the sentence and its line under the reading.</summary>
        public void Stack()
        {
            var wide = Natural(box.Width) >= TileWidth;
            var tile = wide && Natural(box.Height) >= TileHeight;
            var side = wide ? _inset : box.Bare ? 0 : Fit(sheet.Name, box.Width - (2 * FamilySpace.S2), AnswerType.Caption) is null ? FamilySpace.S1 : FamilySpace.S2;
            var room = box.Width - (2 * side);
            var lines = new List<(Said? Words, double Height, ColourRole Role)>();
            if (sheet.Picture && !wide)
            {
                lines.Add((null, Icon, default));
            }

            // The first line's end is the old reading's glyph's, else the picture's.
            var end = _old || (sheet.Picture && wide) ? Icon + FamilySpace.S1 : 0;
            if (Fit(sheet.Name, room - (lines.Count == 0 ? end : 0), AnswerType.Caption) is { } name)
            {
                lines.Add((name, AnswerType.Caption.LineHeight, ColourRole.TextSecondary));
            }

            var large = tile && !sheet.Empty ? AnswerType.Title : AnswerType.CaptionStrong;
            lines.Add((Best(_reading, room - (lines.Count == 0 ? end : 0), [.. AnswerType.Down(large), AnswerType.Least]), large.LineHeight, ReadingRole));
            if (tile && !sheet.Empty)
            {
                foreach (var (words, role) in new[] { (sheet.Answer, ColourRole.TextPrimary), (sheet.Line, ColourRole.TextSecondary) })
                {
                    if (Fit(words, room, AnswerType.Caption, AnswerType.Least with { SemiBold = false }) is { } fits)
                    {
                        lines.Add((fits, AnswerType.Caption.LineHeight, role));
                    }
                }
            }

            var foot = box.Body + LayoutMath.Tolerance;
            while (lines.Count > 1 && lines.Sum(l => Math.Ceiling(l.Height)) > foot)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            var y = Natural(box.Height) >= (wide ? TileHeight : TopHeight) ? side : Math.Max(0, Math.Round((box.Body - lines.Sum(l => Math.Ceiling(l.Height))) / 2));
            Warned(box.Width - side, y, lines[0].Height, 0);
            if (sheet.Picture && !_old)
            {
                Picture(wide ? box.Width - side - Icon : side, y + ((lines[0].Height - Icon) / 2), Icon);
            }

            foreach (var (words, height, role) in lines)
            {
                if (y + Math.Ceiling(height) > foot)
                {
                    return;
                }

                if (words is { } said)
                {
                    Put(said, side, y, role);
                }

                y += Math.Ceiling(height);
            }
        }

        /// <summary>The sentence over its line, the picture before them; from 260 wide the reading over its name (an old one's: its time) at the end, where the sentence keeps its room.</summary>
        public void Row()
        {
            var (strong, caption) = (AnswerType.Strong, AnswerType.Caption);
            var top = Natural(box.Height) >= PanelHeight ? FamilySpace.S2 : Math.Round((box.Body - strong.LineHeight - caption.LineHeight) / 2);
            var under = top + strong.LineHeight;
            var left = _inset + Pictured(_inset, Natural(box.Width) >= LargePicture ? FamilyShape.IconLarge : Icon);
            var right = box.Width - _inset;
            IReadOnlyList<AnswerText> says = sheet.Empty && box.Bar > 0 ? [AnswerSheet.None] : sheet.Answer;
            var below = right;
            if (Figured(strong) is { } figure)
            {
                IReadOnlyList<AnswerText> beneath = _old ? [sheet.Stale!] : sheet.Name;
                var name = Fit(beneath, double.PositiveInfinity, caption)!.Value;
                var end = Math.Max(figure.Width + (_old ? Icon + FamilySpace.S2 : 0), Room(name.Text, caption)) + FamilySpace.S3;
                if (Fit(says, right - left - end, strong) is not null && (sheet.Line.Count == 0 || Fit(sheet.Line, right - left - end, caption) is not null))
                {
                    PutEnd(figure, right, top);
                    Warned(right - Width(figure.Text, strong) - FamilySpace.S2, top, strong.LineHeight, 0);
                    PutEnd(name, right, under, ColourRole.TextSecondary);
                    right -= end;
                    below = right;
                }
            }

            if (_old && below == box.Width - _inset)
            {
                right -= Warned(right, top, strong.LineHeight, FamilySpace.S2);
            }

            Put(Best(says, right - left, strong), left, top, sheet.Empty && box.Bar > 0 ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            if (Fit(sheet.Line, below - left, caption) is { } line)
            {
                Put(line, left, under, ColourRole.TextSecondary);
            }
        }

        // ---- the parts ---------------------------------------------------------------------------------

        /// <summary>The whole reading for a card's end, from the width that has one.</summary>
        private Said? Figured(TypeStep step)
            => sheet.Empty || Natural(box.Width) < FigureWidth ? null : new Said(_reading[0], step, Room(_reading[0], step));

        /// <summary>The reading alone in the middle, written down to the legible floor.</summary>
        private void Alone(IReadOnlyList<AnswerText> wordings, double inset, double? wide = null)
        {
            var across = wide ?? box.Width;
            var said = Best(wordings, across - (2 * inset), [Low(AnswerType.CaptionStrong), AnswerType.Least]);
            Put(said, (across - Width(said.Text, said.Step)) / 2, (box.Body - said.Step.LineHeight) / 2, ReadingRole);
        }

        /// <summary>The picture before a line, in the middle of the body; how much of the line it takes.</summary>
        private double Pictured(double left, double size)
        {
            if (!sheet.Picture)
            {
                return 0;
            }

            var top = Natural(box.Height) >= PanelHeight ? FamilySpace.S2 : (box.Body - size) / 2;
            Picture(left, top, size);
            return size + FamilySpace.S2;
        }

        private void Picture(double x, double y, double size) => Pieces.Add(new(AnswerPart.Picture, Math.Round(x), Math.Round(y), size, size));

        /// <summary>An old reading's glyph ending at <paramref name="right"/> in a line; what it takes with <paramref name="gap"/>, 0 for a fresh one.</summary>
        private double Warned(double right, double top, double height, double gap)
        {
            if (!_old)
            {
                return 0;
            }

            Pieces.Add(new(AnswerPart.Stale, Math.Round(right - Icon), Math.Round(top + ((height - Icon) / 2)), Icon, Icon));
            return Icon + gap;
        }

        private void PutEnd(Said said, double right, double y, ColourRole? role = null) => Put(said, right - Width(said.Text, said.Step), y, role ?? ReadingRole);

        private void Put(Said said, double x, double y, ColourRole role)
            => Pieces.Add(new(AnswerPart.Text, Math.Floor(x), Math.Round(y), Width(said.Text, said.Step), Math.Ceiling(said.Step.LineHeight)) { Text = said.Text, Step = said.Step, Role = role });

        private double Room(AnswerText text, TypeStep step) => AnswerType.Room(text, step, measure);

        private double Width(AnswerText text, TypeStep step) => Math.Ceiling(measure(text, step));

        private Said? Fit(IReadOnlyList<AnswerText> wordings, double room, params IReadOnlyList<TypeStep> steps)
            => AnswerType.Fit(wordings, room, steps, measure) is { } fits ? new Said(fits.Text, fits.Step, fits.Width) : null;

        /// <summary>The wording that fits, else the last on the last step.</summary>
        private Said Best(IReadOnlyList<AnswerText> wordings, double room, params IReadOnlyList<TypeStep> steps)
            => Fit(wordings, room, steps) ?? new Said(wordings[^1], steps[^1], Room(wordings[^1], steps[^1]));

        /// <summary>A step in a card of one line lower than it: smaller, never under the legible floor unless the card is.</summary>
        private TypeStep Low(TypeStep step)
        {
            var share = Math.Min(1, box.Body / step.LineHeight);
            return share >= 1 ? step : step with { FontSize = step.FontSize * share, LineHeight = step.LineHeight * share };
        }
    }

    private readonly record struct Said(AnswerText Text, TypeStep Step, double Width);
}
