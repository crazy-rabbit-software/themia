using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Notes;

/// <summary>[S-21721] How a note stands in its card.</summary>
public enum NoteForm
{
    /// <summary>The title bar with the note under it, or, where the user has hidden the bar, the note alone: read, ticked and written in.</summary>
    Page,

    /// <summary>What is left, alone: a number, or "3 left".</summary>
    Count,

    /// <summary>One line: the name, the open tasks after it, how many are left.</summary>
    Line,

    /// <summary>Two lines: the name over the open tasks, how many are left beside them.</summary>
    Row,

    /// <summary>What is left, with the name where both stand, over the open tasks, in a narrow card.</summary>
    Pile,

    /// <summary>The name, what is left, and the open tasks a line each.</summary>
    Tile,

    /// <summary>The text to write in alone: a small card whose words were clicked.</summary>
    Writing,
}

/// <summary>
/// What a small card has to say: the note's name, how many tasks are left, and the open tasks, or its first lines where none is open (never a
/// done task, which without its ring would read as one to do).
/// </summary>
/// <param name="Unsaved">The note's last write failed: the warning stands in the count's place.</param>
/// <param name="Quiet">The lines are the hint of a note with nothing in it.</param>
public sealed record NoteSaid(string Name, int Left, string LeftWords, IReadOnlyList<ReadLine> Lines, bool Unsaved = false, string? Quiet = null)
{
    /// <summary>The lines' words.</summary>
    public IReadOnlyList<string> Words { get; } = Quiet is { } hint ? [hint] : [.. Lines.Select(l => l.Words).Where(w => w.Length > 0)];

    /// <summary>What <paramref name="lines"/> of a note called <paramref name="name"/> say in a small card.</summary>
    public static NoteSaid Of(string name, IReadOnlyList<ReadLine> lines, bool unsaved, string hint)
    {
        var open = NoteReading.Open(lines);
        return new NoteSaid(name, open.Count, NotePhrase.Left(open.Count), open.Count > 0 ? open : [.. lines.Where(l => l.Kind != ReadKind.Done)], unsaved, lines.Any(l => l.Words.Length > 0) ? null : hint);
    }
}

/// <summary>One text of a small card: where, on which step, in which role, on how many lines at most.</summary>
public readonly record struct SmallText(string Words, GraphBox Box, TypeStep Step, ColourRole Role, int Rows = 1, bool Centred = false);

/// <summary>[S-21721] A small card laid: its texts, and the box of the warning (empty: none).</summary>
public sealed record NotePlan(NoteForm Form, IReadOnlyList<SmallText> Texts, GraphBox Warning);

/// <summary>
/// [S-21721] The forms of a note by its card, over the one table of lengths (<see cref="CardForms"/>). A small card says the note's name, what is
/// left and the first open tasks; a larger one is the note under its title bar, and a larger one still only more of it. Pure.
/// </summary>
public static class NoteForms
{
    /// <summary>The smallest card with a title bar, and the room under it from which all of the note stands there, not its open tasks alone.</summary>
    public const double BarWide = 160, BarHigh = 90, WholeFrom = 100;

    /// <summary>The widest a line of the note runs.</summary>
    public const double Widest = 600;

    /// <summary>What stands under the title bar, over the first line's own half gap.</summary>
    public const double UnderBar = 4;

    /// <summary>The smallest card a click opens the text of.</summary>
    public static readonly SizeDip WriteLeast = new(OneSize.BarLeast, 52);

    /// <summary>The narrowest the title bar keeps its picker and "…" in however long the name is; in a narrower one they go before the name is cut.</summary>
    public const double ButtonsLeast = 200;

    /// <summary>
    /// Whether the name is cut before the buttons go in a title bar <paramref name="width"/> wide: from <see cref="ButtonsLeast"/> on, for a name
    /// that does not stand whole there beside the picker and the search. A shorter one is whole in every bar, and what stands beside it only grows.
    /// </summary>
    public static bool NameCut(double width, bool bare, double name)
        => width >= ButtonsLeast && name + FamilySpace.S2 + (2 * FamilyShape.LineButton) + (2 * HeadLayout.SideInset(bare)) + (bare ? 2 * HeadLayout.ButtonOverhang : 0) > ButtonsLeast;

    private const double Gap = FamilySpace.S3;

    /// <summary>The form of a card <paramref name="width"/> by <paramref name="height"/>; rolled up it is its title bar.</summary>
    public static NoteForm Fit(HeadConfig head, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(head);
        return RollUps.IsUp(head) ? NoteForm.Page
            : width < CardForms.Head ? NoteForm.Count
            : height < CardForms.Row || height < CardForms.Head && width < CardForms.Of(BarWide) ? NoteForm.Line
            : width < CardForms.Narrow ? NoteForm.Pile
            : height < CardForms.Head ? NoteForm.Line
            : height < CardForms.Of(BarHigh) ? NoteForm.Row
            : width < CardForms.Of(BarWide) ? NoteForm.Tile
            : NoteForm.Page;
    }

    /// <summary>Whether a page with <paramref name="room"/> under its bar shows the open tasks alone.</summary>
    public static bool Low(double room) => room < CardForms.Of(WholeFrom);

    /// <summary>The page's first line from the top of its room, and what stands beside its lines: the inset, less under a title bar, none on a Transparent card.</summary>
    public static (double Side, double Top) PageInset(HeadConfig head, bool bar, bool bare)
    {
        ArgumentNullException.ThrowIfNull(head);
        return (CardForms.Side(bare), bar && head.Place == HeadPlace.Top ? UnderBar : bare ? 0 : FamilySpace.Inset - NoteReading.Half);
    }

    /// <summary>Whether <paramref name="phrase"/> stands whole in a title bar <paramref name="width"/> wide beside the whole name and <paramref name="buttons"/> buttons.</summary>
    public static bool Holds(double width, bool bare, double name, double phrase, int buttons)
        => CardForms.Side(bare) + name + Gap + phrase + FamilySpace.S2 + (buttons * FamilyShape.LineButton) + HeadLayout.ButtonOverhang - HeadLayout.Overhang(bare) + HeadLayout.SideInset(bare) <= width;

    /// <summary>Lay a small card. <paramref name="wide"/> says how wide a text is on a step.</summary>
    public static NotePlan Lay(NoteForm form, NoteSaid said, double width, double height, bool bare, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var pen = new Pen(said, width, height, bare, wide);
        switch (form)
        {
            case NoteForm.Count:
                pen.Count();
                break;
            case NoteForm.Line:
                pen.Line();
                break;
            case NoteForm.Row:
                pen.Row();
                break;
            case NoteForm.Pile:
                pen.Pile();
                break;
            case NoteForm.Tile:
                pen.Tile();
                break;
        }

        return new NotePlan(form, pen.Texts, pen.Warning);
    }

    /// <summary>One small card being laid.</summary>
    private sealed class Pen(NoteSaid said, double width, double height, bool bare, Func<string, TypeStep, double> wide)
    {
        private static TypeStep Small => FamilyType.Caption;

        private static TypeStep SmallStrong => FamilyType.Caption with { SemiBold = true };

        private readonly ColourRole _quiet = ColourRole.TextSecondary;

        /// <summary>The lines' ink where they are the card's text: primary, a hint as quiet as in the note.</summary>
        private ColourRole Ink => said.Quiet is null ? ColourRole.TextPrimary : ColourRole.TextTertiary;

        public List<SmallText> Texts { get; } = [];

        public GraphBox Warning { get; private set; }

        /// <summary>What is left as a number, or the name where it stands whole, else its first letter.</summary>
        private string Mark => said.Left > 0 ? Figure(said.Left)
            : said.Name.Trim() is { Length: > 0 } whole && wide(whole, SmallStrong) + (2 * FamilySpace.LeastInset) <= width ? whole
            : StringInfo.GetNextTextElement(said.Name.Trim() is { Length: > 0 } name ? name : "·");

        public void Count()
        {
            var box = new GraphBox(0, 0, width, height);
            if (said.Unsaved)
            {
                Warning = Middle(box);
                return;
            }

            var words = said.Left > 0 && wide(said.LeftWords, SmallStrong) + (2 * FamilySpace.LeastInset) <= width ? said.LeftWords : Mark;
            Put(words, box, SmallStrong, ColourRole.TextPrimary, centred: true);
        }

        /// <summary>Whether enough of the name stands in <paramref name="room"/> to know the note by: all of it, or its first letters.</summary>
        private bool Known(double room)
            => wide(said.Name, SmallStrong) <= room || said.Name.Length > NameLeast && wide(said.Name[..NameLeast] + "…", SmallStrong) <= room;

        private const int NameLeast = 5;

        /// <summary>The name's room beside what is left as a number in a card too narrow for lines: the same whether a line or lines stand there.</summary>
        private double Beside => width - (2 * FamilySpace.S2) - FamilySpace.S1 - (said.Unsaved ? FamilyShape.Icon : Math.Ceiling(wide(Figure(said.Left), Small)));

        public void Line()
        {
            var full = width >= CardForms.Of(BarWide);
            var left = said.Unsaved || said.Left == 0 ? string.Empty : full ? said.LeftWords : Figure(said.Left);
            var end = said.Unsaved ? FamilyShape.Icon : left.Length > 0 ? wide(left, Small) : 0;
            var gap = full ? Gap : FamilySpace.S2;
            double Room(double inset) => width - (2 * inset) - (end > 0 ? end + gap : 0);
            var side = bare ? 0 : FamilySpace.InsetAt(CardForms.Row);
            if (!Known(end > 0 && width < CardForms.Narrow ? Math.Min(Beside, Room(side)) : Room(side)))
            {
                Count();
                return;
            }

            // The name takes its larger step where it stands whole on it and the first open task still does beside it: both are worth more than its size.
            var strong = SmallStrong;
            var large = Room(CardForms.Side(bare)) - Math.Ceiling(wide(said.Name, FamilyType.BodyStrong));
            if (full && height >= CardForms.Row && large >= (said.Words.Count > 0 ? Gap + Math.Max(CardForms.Of(LineLeast), wide(said.Words[0], Small)) : 0))
            {
                (strong, side) = (FamilyType.BodyStrong, CardForms.Side(bare));
            }

            var room = Room(side);
            var name = Math.Ceiling(wide(said.Name, strong));
            var rest = room - name - Gap;
            Put(said.Name, new GraphBox(side, 0, Math.Min(name, room), height), strong, ColourRole.TextPrimary);
            if (full && rest >= CardForms.Of(LineLeast) && (said.Quiet is null || wide(said.Quiet, Small) <= rest) && Begun(rest) is { Length: > 0 } words)
            {
                Put(words, new GraphBox(side + name + Gap, 0, rest, height), Small, said.Quiet is null ? _quiet : Ink);
            }

            End(left, new GraphBox(width - side - end, 0, end, height), Small, full ? ColourRole.TextPrimary : _quiet);
        }

        public void Row()
        {
            var side = CardForms.Side(bare);
            var room = width - (2 * side);
            var body = FamilyType.Body;
            var left = said.Unsaved || said.Left == 0 ? string.Empty : said.LeftWords;
            var end = said.Unsaved ? FamilyShape.Icon : left.Length > 0 ? wide(left, body) : 0;
            var name = Math.Ceiling(wide(said.Name, FamilyType.BodyStrong));
            var beside = end > 0 && (said.Unsaved ? width >= CardForms.Of(BarWide)
                : Math.Max(name, said.Words.Count > 0 ? wide(said.Words[0], Small) : 0) + Gap + end <= room);

            // Too narrow for "3 left" beside the name and the whole first task: the number alone there, as in a narrower card, so the tasks keep the line under it.
            var number = beside || end <= 0 ? 0 : said.Unsaved ? FamilyShape.Icon : Math.Ceiling(wide(Figure(said.Left), Small));
            if (number > 0)
            {
                name = Math.Min(name, room - FamilySpace.S1 - number);
            }

            if (beside)
            {
                End(left, new GraphBox(width - side - end, 0, end, height), body, ColourRole.TextPrimary);
                room -= end + Gap;
            }

            var under = Begun(room);

            // A hint is whole on as many lines as the card has, or not there.
            var strong = FamilyType.BodyStrong.LineHeight;
            var rows = said.Quiet is null ? 1 : HintLines(room);
            if (strong + (rows * Small.LineHeight) > height)
            {
                under = string.Empty;
            }

            var small = under.Length > 0 ? rows * Small.LineHeight : 0;
            var top = CardForms.Middle(height, strong + small);
            Put(said.Name, new GraphBox(side, top, number > 0 ? name : room, strong), FamilyType.BodyStrong, ColourRole.TextPrimary);
            if (number > 0)
            {
                End(Figure(said.Left), new GraphBox(width - side - number, top, number, strong), Small, _quiet);
            }

            Put(under, new GraphBox(side, top + strong, room, small), Small, said.Quiet is null ? _quiet : Ink, rows);
        }

        /// <summary>The words on one line of <paramref name="room"/>, cut where it ends; the first alone where it stands whole and the next would only cut it.</summary>
        private string Begun(double room)
        {
            if (said.Words.Count == 0)
            {
                return string.Empty;
            }

            var all = string.Join(Comma, said.Words);
            var first = said.Words[0];
            return wide(all, Small) > room && wide(first, Small) <= room && wide(first + Comma + "…", Small) > room ? first : all;
        }

        public void Pile()
        {
            // In the narrowest a name or a word needs the room more than the air beside it, as in a line this wide.
            var side = bare ? 0 : width < CardForms.Of(PileAir) ? FamilySpace.S1 : FamilySpace.S2;
            var room = width - (2 * side);
            var strong = FamilyType.BodyStrong;
            var head = new GraphBox(side, FamilySpace.S1, room, strong.LineHeight);
            var name = Math.Ceiling(wide(said.Name, SmallStrong));
            if ((said.Unsaved || said.Left > 0) && Known(Beside))
            {
                // As in a line this wide: the name, and what is left as a number.
                var end = said.Unsaved ? FamilyShape.Icon : Math.Ceiling(wide(Figure(said.Left), Small));
                Put(said.Name, head with { Width = Math.Min(name, room - FamilySpace.S1 - end) }, SmallStrong, ColourRole.TextPrimary);
                End(Figure(said.Left), new GraphBox(width - side - end, head.Y, end, head.Height), Small, _quiet);
            }
            else if (said.Unsaved)
            {
                Warning = new GraphBox(side, CardForms.Middle(head.Height, FamilyShape.Icon) + head.Y, FamilyShape.Icon, FamilyShape.Icon);
            }
            else if (said.Left > 0)
            {
                Put(wide(said.LeftWords, strong) <= room ? said.LeftWords : Figure(said.Left), head, strong, ColourRole.TextPrimary);
            }
            else if (Known(room) || said.Words.Count == 0)
            {
                Put(said.Name, head, wide(said.Name, strong) <= room ? strong : SmallStrong, ColourRole.TextPrimary);
            }
            else
            {
                head = head with { Height = 0 };
            }

            Stack(side, head.Y + head.Height, room, FamilySpace.S1, said.Quiet is null ? _quiet : Ink);
        }

        /// <summary>
        /// The words under each other from <paramref name="top"/>, each whole on as many lines as it needs, as far as the card reaches; the last on
        /// the lines that are left. A gap stands beside a one of several lines, so two are never read as one.
        /// </summary>
        private void Stack(double side, double top, double room, double gap, ColourRole role)
        {
            var before = 0;
            foreach (var words in said.Words)
            {
                var needs = said.Quiet is null ? Lines(words, room) : HintLines(room);
                top += before == 0 ? 0 : before > 1 || needs > 1 ? FamilySpace.S1 : gap;
                var rows = Math.Min(needs, (int)Math.Floor((height - FamilySpace.S1 - top + LayoutMath.Tolerance) / Small.LineHeight));

                // The hint is a fixed sentence: whole, or the name says enough.
                if (rows < (said.Quiet is null ? 1 : needs))
                {
                    return;
                }

                Put(words, new GraphBox(side, top, room, rows * Small.LineHeight), Small, role, rows);
                top += rows * Small.LineHeight;
                before = needs;
            }
        }

        /// <summary>How many lines the hint takes in <paramref name="room"/>; more than any card has where one of its words does not stand whole.</summary>
        private int HintLines(double room) => said.Quiet!.Split(' ').Any(word => wide(word, Small) > room && !word.Any(BreaksInside)) ? short.MaxValue : Lines(said.Quiet, room);

        /// <summary>A letter of a script written without spaces, which breaks between any two.</summary>
        private static bool BreaksInside(char letter) => letter is >= '\u2E80' or (>= '\u0E00' and <= '\u0EFF');

        /// <summary>How many lines <paramref name="words"/> wrap to in <paramref name="room"/>.</summary>
        private int Lines(string words, double room)
        {
            if (wide(words, Small) <= room)
            {
                return 1;
            }

            var (lines, line) = (1, string.Empty);
            foreach (var word in words.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var longer = line.Length == 0 ? word : line + ' ' + word;
                if (line.Length > 0 && wide(longer, Small) > room)
                {
                    lines++;
                    longer = word;
                }

                // A word wider than the room is broken where it reaches the edge.
                lines += Math.Max(0, (int)Math.Ceiling(wide(longer, Small) / room) - 1);
                line = longer;
            }

            return lines;
        }

        public void Tile()
        {
            var side = CardForms.Side(bare);
            var room = width - (2 * side);

            // The name's line has air of its own over it: with it the ink stands about as far from the top as from the side.
            var top = bare ? 0 : FamilySpace.S2;
            Put(said.Name, new GraphBox(side, top, room, FamilyType.BodyStrong.LineHeight), FamilyType.BodyStrong, ColourRole.TextPrimary);
            top += FamilyType.BodyStrong.LineHeight;
            if (said.Unsaved || said.Left > 0)
            {
                var line = new GraphBox(side, top, room, Small.LineHeight);
                if (said.Unsaved)
                {
                    Warning = line with { Width = FamilyShape.Icon, Height = FamilyShape.Icon };
                }
                else
                {
                    Put(said.LeftWords, line, Small, _quiet);
                }

                top += Small.LineHeight;
            }

            Stack(side, top, room, 0, Ink);
        }

        private void End(string left, GraphBox box, TypeStep step, ColourRole role)
        {
            if (said.Unsaved)
            {
                Warning = Middle(box);
            }
            else
            {
                Put(left, box, step, role);
            }
        }

        private static GraphBox Middle(GraphBox box)
            => new(box.X + CardForms.Middle(box.Width, FamilyShape.Icon), box.Y + CardForms.Middle(box.Height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);

        /// <summary>A text in <paramref name="box"/>, its lines in the middle of a box that is taller.</summary>
        private void Put(string words, GraphBox box, TypeStep step, ColourRole role, int rows = 1, bool centred = false)
        {
            var high = Math.Min(rows * step.LineHeight, box.Height);
            if (words.Length > 0 && box.Width > 0 && high > 0)
            {
                Texts.Add(new SmallText(words, box with { Y = box.Y + CardForms.Middle(box.Height, high), Height = high }, step, role, rows, centred));
            }
        }

        private static string Figure(int number) => LocaleFormat.Integer(number);
    }

    /// <summary>The least room the open tasks are begun in beside the name, and what stands between two of them on one line.</summary>
    private const double LineLeast = 40;

    /// <summary>The narrowest card whose lines stand 8 from its edge, not 4.</summary>
    private const double PileAir = 70;

    private const string Comma = ", ";
}
