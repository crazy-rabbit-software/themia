using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21300] What a header says: its title, the glyph before it (empty: none), the place it names and its caption (empty: none).</summary>
public sealed record HeaderWords(string Title, string Glyph = "", string Place = "", string Caption = "")
{
    /// <summary>On no card: no inset to its edges, no hairline.</summary>
    public bool Bare { get; init; }

    /// <summary>[S-21304] Where the title, with its glyph, and the lines under it stand across the box; the lists' bar begins at its start always.</summary>
    public ContentAlign Align { get; init; } = ContentAlign.Left;

    /// <summary>No title of the person's yet: the word for one, quiet.</summary>
    public bool Untitled { get; init; }
}

/// <summary>
/// [S-21300]..[S-21303] The header in a box. Three cells high it is the lists' title bar (<see cref="WordPlan.Bar"/>: the head base
/// draws it); lower and higher it is a heading on a step the height states (<see cref="Caps"/>), one step down until the title stands whole. Pure.
/// </summary>
public static class HeaderArrangement
{
    /// <summary>[S-21300] The title's largest step in a box under a height; from the last on it wraps to two lines.</summary>
    public static IReadOnlyList<(double Under, double Size)> Caps { get; } = [(30, 12), (Heading, 14), (Block, 20), (double.PositiveInfinity, 28)];

    /// <summary>[S-21300] Where the lists' bar starts and ends, and where what goes with the title moves under it and the title may wrap.</summary>
    public const double Bar = 30, Heading = 40, Stacked = 60, Block = 100;

    /// <summary>[S-21302] The narrowest box that draws the glyph beside the title.</summary>
    public const double Glyphed = 100;

    public static WordPlan Arrange(HeaderWords words, double width, double height, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(measure);
        if (words.Title.Length == 0 || !(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        var (w, h) = (WordRules.Cells(width), WordRules.Cells(height));
        var room = new Room(words, w, h, words.Bare ? 0 : WordRules.Side(w, h), measure);
        return w <= 40 || (h < Bar && w < 60) ? room.Least()
            : h < Stacked ? room.Line()
            : h < Block || w < Block ? room.Middled()
            : room.Topped();
    }

    private sealed record Room(HeaderWords Words, double W, double H, double X, WordMeasure Measure)
    {
        private double Inner => Math.Max(1, W - (2 * X));

        private WordTone Tone => Words.Untitled ? WordTone.Tertiary : WordTone.Primary;

        private double Lead => Words.Glyph.Length > 0 && W >= Glyphed ? FamilyShape.Icon + FamilySpace.GlyphGap : 0;

        /// <summary>[S-21302] The room a picked glyph takes of the title's when its step is chosen: at every width, so the glyph's coming never sets the title smaller.</summary>
        private double Kept => Words.Glyph.Length > 0 ? FamilyShape.Icon + FamilySpace.GlyphGap : 0;

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        private static TypeStep Strong(double size) => WordRules.Step(size, true);

        private static TypeStep Quiet(double size) => WordRules.Step(size, false);

        /// <summary>The title in <paramref name="lines"/> lines of the room after its glyph, the two at the alignment as one.</summary>
        private WordPart Title(string text, TypeStep step, double y, double room, int lines = 1)
        {
            var wide = Words.Align == ContentAlign.Left ? room : Math.Min(room, lines == 1 ? Measure.Wide(text, step) : Measure(text, step, room).Width);
            var shift = Words.Align switch { ContentAlign.Center => Math.Floor((room - wide) / 2), ContentAlign.Right => room - wide, _ => 0 };
            return new WordPart("title", text, step, Tone, X + Lead + shift, y, Math.Max(1, wide), lines * step.LineHeight) { Lines = lines, Align = Words.Align };
        }

        private WordGlyph? Glyph(WordPart title, double tall) => Lead > 0 ? new WordGlyph(Words.Glyph, FamilyShape.Icon, title.X - Lead, Math.Round(title.Y + ((tall - FamilyShape.Icon) / 2))) : null;

        /// <summary>[S-21303] The least box: the title whole, else its glyph, else its first letter.</summary>
        public WordPlan Least()
        {
            var step = Strong(12);
            var whole = Measure.Wide(Words.Title, step) <= W - (2 * FamilySpace.LeastInset);
            if (!whole && Words.Glyph.Length > 0)
            {
                return new WordPlan([]) { Glyph = new WordGlyph(Words.Glyph, FamilyShape.Icon, Math.Round((W - FamilyShape.Icon) / 2), Middle(FamilyShape.Icon)), LeftOut = true };
            }

            var text = whole ? Words.Title : WordRules.FirstWords(Words.Title, step, 0, Measure);
            return new WordPlan([new WordPart("title", text, step, Tone, 0, Middle(step.LineHeight), W, step.LineHeight) { Align = ContentAlign.Center }])
            {
                LeftOut = !whole || Words.Place.Length > 0 || Words.Caption.Length > 0,
            };
        }

        /// <summary>[S-21300] [S-21301] One line: the title, and one fact at the right end where it stands whole.</summary>
        public WordPlan Line()
        {
            var side = Quiet(12);
            var fact = Words.Place.Length > 0 ? Words.Place : Words.Caption;
            var wide = fact.Length > 0 ? Measure.Wide(fact, side) : 0;
            bool Ends(double size) => fact.Length > 0 && wide <= Inner - Lead - Measure.Wide(Words.Title, Strong(size)) - FamilySpace.ColumnGap;

            // The large step only with the title and its fact whole beside each other; the small one leaves the fact out where the next would.
            var cap = Caps.First(c => H < c.Under).Size;
            var size = cap >= 20 && (Measure.Wide(Words.Title, Strong(20)) + Kept > Inner || (fact.Length > 0 && !Ends(20))) ? 14 : cap;
            var step = Strong(size);
            var title = Measure.Wide(Words.Title, step);
            var ends = Ends(Math.Max(14, size));
            var y = Middle(step.LineHeight);
            var room = Inner - Lead - (ends ? wide + FamilySpace.ColumnGap : 0);
            List<WordPart> parts = [Title(Words.Title, step, y, Math.Max(1, room))];
            if (ends)
            {
                parts.Add(new WordPart("fact", fact, side, WordTone.Secondary, W - X - wide, y + WordRules.OnBaseline(size, 12), wide, side.LineHeight));
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                Bar = H >= Bar && H < Heading,
                LeftOut = title > Inner - Lead || (fact.Length > 0 && !ends) || (Words.Place.Length > 0 && Words.Caption.Length > 0),
            };
        }

        /// <summary>[S-21301] A middling or narrow box: the title and one line under it, in the middle.</summary>
        public WordPlan Middled()
        {
            var size = Array.Find([20.0, 14, 12], s => Measure.Wide(Words.Title, Strong(s)) + (s >= 20 ? Kept : Lead) <= Inner);
            size = size == 0 ? 12 : size;
            var (step, side) = (Strong(size), Quiet(12));
            var both = Words.Place.Length > 0 && Words.Caption.Length > 0 ? $"{Words.Place} · {Words.Caption}" : Words.Place + Words.Caption;
            var under = new[] { both, Words.Place.Length > 0 ? Words.Place : Words.Caption }.FirstOrDefault(s => s.Length > 0 && Measure.Wide(s, side) <= Inner);
            var y = Middle(step.LineHeight + (under is null ? 0 : side.LineHeight));
            List<WordPart> parts = [Title(Words.Title, step, y, Inner - Lead)];
            if (under is not null)
            {
                parts.Add(new WordPart("fact", under, side, WordTone.Secondary, X, y + step.LineHeight, Inner, side.LineHeight) { Align = Words.Align });
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                LeftOut = (under ?? string.Empty) != both || Measure.Wide(Words.Title, step) + Lead > Inner,
            };
        }

        /// <summary>[S-21300] A large box: the title at the top, in up to two lines, its place and its caption each on a line under it.</summary>
        public WordPlan Topped()
        {
            var top = Words.Bare ? 0 : FamilySpace.Inset;
            var tall = H - (2 * top);
            var wide = Inner - Lead;
            var facts = new[] { Words.Place, Words.Caption }.Where(f => f.Length > 0).ToList();
            static double Side(double size) => size >= 28 ? 14 : 12;
            var cap = Math.Min(Caps[^1].Size, W < 200 ? 20 : 28);
            var size = WordRules.Sizes.Where(s => s <= cap).FirstOrDefault(s =>
                Measure(Words.Title, Strong(s), wide) is { Broken: false, Lines: <= 2 } box && (box.Lines * WordRules.Line(s)) + (facts.Count * WordRules.Line(Side(s))) <= tall);
            size = size == 0 ? 12 : size;
            var (step, side) = (Strong(size), Quiet(Side(size)));
            var lines = Math.Min(Measure(Words.Title, step, wide).Lines, Math.Max(1, (int)Math.Floor((tall - (facts.Count * side.LineHeight)) / step.LineHeight)));
            var shown = Math.Min(facts.Count, (int)Math.Floor(Math.Max(0, tall - (lines * step.LineHeight)) / side.LineHeight));
            var text = WordRules.Cut(Words.Title, step, wide, lines, Measure);
            List<WordPart> parts = [Title(text, step, top, wide, lines)];
            var y = top + (lines * step.LineHeight);
            for (var i = 0; i < shown; i++)
            {
                parts.Add(new WordPart("fact", facts[i], side, i == 0 ? WordTone.Secondary : WordTone.Tertiary, X, y, Inner, side.LineHeight) { Align = Words.Align });
                y += side.LineHeight;
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                LeftOut = text != Words.Title || shown < facts.Count || facts.Any(f => Measure.Wide(f, side) > Inner),
            };
        }
    }
}
