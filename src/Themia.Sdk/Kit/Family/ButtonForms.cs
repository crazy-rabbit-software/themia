using System.Collections.Concurrent;
using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>[S-20705] One way the button can stand: whether its why line and its name show, and whether they stand beside its glyph or under it.</summary>
public readonly record struct ButtonForm(bool Why, bool Named, bool Beside);

/// <summary>[S-20705] What a button measures of its words, the same for every button of the family but for its why line.</summary>
/// <param name="Name">The widest name of the family on one Body line ([S-17153]); 0: a short name's.</param>
/// <param name="Why">Its why line on one Caption line; 0: it has none.</param>
/// <param name="WhyLines">The lines that sentence takes under the glyph in the natural card.</param>
public readonly record struct ButtonWords(double Name, double Why = 0, int WhyLines = 1)
{
    /// <summary>The widest name of the family on two Body lines (its longer line); 0: none has two words.</summary>
    public double NameLines { get; init; }

    /// <summary>The longest word of the why line on a Caption line.</summary>
    public double WhyWord { get; init; }
}

/// <summary>[S-20705] A button's face for its card: its form, the scale its words are drawn at and its parts' sizes at that scale.</summary>
public readonly record struct ButtonFace(ButtonForm Form, double Scale)
{
    /// <summary>The glyph's box, a round button's circle.</summary>
    public double Mark { get; init; }

    /// <summary>The glyph drawn in it.</summary>
    public double Glyph { get; init; }

    /// <summary>The one box its words stand in, whatever they say ([S-17153]); 0: it draws none.</summary>
    public double Words { get; init; }

    public int NameLines { get; init; } = 1;

    /// <summary>Whether the why line follows the name on its line: a strip.</summary>
    public bool Strip { get; init; }

    public int WhyLines { get; init; }

    /// <summary>The card's edge to the block, at the sides.</summary>
    public double InsetX { get; init; }

    /// <summary>The card's edge to the block, over and under.</summary>
    public double InsetY { get; init; }

    /// <summary>The glyph's drawn box, in the card's DIPs.</summary>
    public double MarkSize => Mark * Scale;

    /// <summary>The name's drawn type size.</summary>
    public double NameSize => Form.Named ? FamilyType.Body.FontSize * Scale : 0;
}

/// <summary>
/// [S-20705] The forms of the button (a quick toggle's and a power button's Tile and Round, WR-156, WR-157), over <see cref="GrowingFit"/>:
/// the glyph alone; with its name, under it or beside it; and with the why line of a button that has something to say. A larger
/// card never has fewer of them nor a smaller glyph or circle ([S-20707]), and a word is whole wherever it is shown but for the natural card. Its
/// state is the fill or the circle, so it is said at every size. Every button of one size has one plan whatever it says ([S-17153]). Pure.
/// </summary>
public static class ButtonForms
{
    /// <summary>The glyph's box over a name in the natural card.</summary>
    public static double Mark => FamilyType.Big28.FontSize;

    /// <summary>A round button's glyph is at most this share of its circle.</summary>
    public const double CircleShare = 0.75;

    /// <summary>The least glyph's box: a round button's glyph still stands inside its circle.</summary>
    public const double LeastMark = 15.9;

    /// <summary>The name's type over the glyph's box, under it and beside it, and the least share of it a name is drawn at.</summary>
    private const double UnderShare = 0.4;
    private const double BesideShare = 0.5;
    private const double NameLeast = 0.2;

    /// <summary>What a name on two lines must gain in glyph over one line.</summary>
    private const double Broken = 0.85;

    /// <summary>Wider than this many times its height, a card stands the name beside the glyph where both ways hold it.</summary>
    private const double Wide = 1.7;

    /// <summary>The words' height over what a sentence's words fill of its lines.</summary>
    private const double Ragged = 1.2;

    private const int WhyMost = 4;

    private static double NaturalSide => TileRules.Sizing(TileLook.Tile, stateLine: false).Natural.Height;

    private static readonly ConcurrentDictionary<ButtonWords, GrowingFit> Known = [];

    private readonly record struct Stand(bool Beside, int Name, int Why, bool Strip = false);

    /// <summary>Whether a card is a natural one: the button's own, or a tile's width.</summary>
    public static bool Natural(double width, double height)
        => width > NaturalSide - 5 && width < NaturalSide + 15 && Math.Abs(height - NaturalSide) < 5;

    /// <summary>The face of a button of <paramref name="look"/> in a card of that size.</summary>
    public static ButtonFace Face(TileLook look, double width, double height, ButtonWords words)
    {
        if (Natural(width, height))
        {
            return NaturalFace(look, width, height, words);
        }

        if (!(words.Name > 0) || !double.IsFinite(words.Name))
        {
            words = words with { Name = TileRules.NameRoom(FamilyType.Body) };
        }

        if (Known.Count > 128)
        {
            Known.Clear();
        }

        var fit = Known.GetOrAdd(words, Build);
        var (level, size) = fit.Fit(width, height);
        size *= 0.9999;
        if (level == 0)
        {
            return new ButtonFace(default, 1)
            {
                Mark = size,
                Glyph = GlyphIn(look, size, 1),
                InsetX = (width - size) / 2,
                InsetY = (height - size) / 2,
            };
        }

        foreach (var stand in Stands(words, level > 1, width >= height * Wide))
        {
            if (Lay(words, stand, size, width, height) is { } type)
            {
                var scale = type / FamilyType.Body.FontSize;
                var mark = size / scale;
                var wide = Need(words, stand, type) / scale;
                var block = stand.Beside ? mark + FamilySpace.GlyphGap + wide : Math.Max(mark, wide);
                return new ButtonFace(new ButtonForm(level > 1, true, stand.Beside), scale)
                {
                    Mark = mark,
                    Glyph = GlyphIn(look, mark, scale),
                    Words = wide,
                    NameLines = stand.Name,
                    WhyLines = stand.Why,
                    Strip = stand.Strip,
                    InsetX = (width - (block * scale)) / 2,
                    InsetY = 0,
                };
            }
        }

        throw new InvalidOperationException($"No button face for {width} x {height}.");
    }

    /// <summary>[S-17153] The natural card, as it has always been: the glyph on its step over one line, cut where a name is longer.</summary>
    private static ButtonFace NaturalFace(TileLook look, double width, double height, ButtonWords words)
    {
        var why = words.Why > 0;
        var lines = why ? Math.Clamp(words.WhyLines, 1, TileRules.NameLines) : 0;
        var inset = FamilySpace.Inset;
        var tall = Mark + FamilySpace.S2 + FamilyType.Body.LineHeight + (lines * FamilyType.Caption.LineHeight);
        var scale = Math.Min(1, (height - (2 * inset)) / tall);
        var name = words.Name > 0 && double.IsFinite(words.Name) ? words.Name : TileRules.NameRoom(FamilyType.Body);
        return new ButtonFace(new ButtonForm(why, true, false), scale)
        {
            Mark = Mark,
            Glyph = GlyphIn(look, Mark, scale),
            Words = Math.Min(name, (width - (2 * inset)) / scale),
            WhyLines = lines,
            InsetX = inset,
            InsetY = inset,
        };
    }

    private static GrowingFit Build(ButtonWords words)
    {
        double Size(bool why, double width, double height)
            => Stands(words, why, wide: false).Max(stand => GrowingFit.Largest(size => Lay(words, stand, size, width, height) is not null, Math.Min(width, height)) * (stand.Name > 1 ? Broken : 1));

        var levels = new List<GrowingLevel>
        {
            new((width, height) => Math.Min(width - (2 * FamilySpace.CentredInsetAt(width)), height - (2 * FamilySpace.CentredInsetAt(height))), LeastMark, 0),
            new((width, height) => Size(false, width, height), LeastMark, 0.7),
        };
        if (words.Why > 0)
        {
            levels.Add(new GrowingLevel((width, height) => Size(true, width, height), LeastMark, 0.8));
        }

        return new GrowingFit(levels, [(NaturalSide + 20, NaturalSide), (NaturalSide, NaturalSide + 10), (NaturalSide - 20, NaturalSide + 20), (200, 160)]);
    }

    private static IEnumerable<Stand> Stands(ButtonWords words, bool why, bool wide)
    {
        var names = words.NameLines > 0 ? 2 : 1;
        foreach (var beside in new[] { wide, !wide })
        {
            if (why && beside)
            {
                yield return new Stand(true, 1, 1, Strip: true);
            }

            for (var name = 1; name <= names; name++)
            {
                for (var lines = why ? 1 : 0; lines <= (why ? WhyMost : 0); lines++)
                {
                    yield return new Stand(beside, name, lines);
                }
            }
        }
    }

    /// <summary>The words' width for a name of <paramref name="type"/>, its why line on its lines.</summary>
    private static double Need(ButtonWords words, Stand stand, double type)
    {
        var scale = type / FamilyType.Body.FontSize;
        var why = stand.Why == 0 ? 0 : stand.Why == 1 ? words.Why : Math.Max(words.WhyWord, words.Why / stand.Why * Ragged) + 1;
        return (stand.Strip ? words.Name + FamilySpace.S3 + why : Math.Max(stand.Name > 1 ? words.NameLines : words.Name, why)) * scale;
    }

    /// <summary>
    /// The name's type size with a glyph's box of <paramref name="size"/>, or null where they have no room: its share of the glyph,
    /// smaller where its words are wide, never under the text floor (its why line's, two steps smaller).
    /// </summary>
    private static double? Lay(ButtonWords words, Stand stand, double size, double width, double height)
    {
        if (size <= 0)
        {
            return ScaleFloor.Text;
        }

        var least = stand.Why > 0 ? ScaleFloor.Text * FamilyType.Body.FontSize / FamilyType.Caption.FontSize : ScaleFloor.Text;
        var type = Math.Max(least, (stand.Beside ? BesideShare : UnderShare) * size);
        least = Math.Max(least, NameLeast * size);
        var (roomX, roomY) = (width - (2 * FamilySpace.CentredInsetAt(width)), height - (2 * FamilySpace.CentredInsetAt(height)));
        double Tall(double of) => ((stand.Name * FamilyType.Body.LineHeight) + (stand.Strip ? 0 : stand.Why * FamilyType.Caption.LineHeight)) * of / FamilyType.Body.FontSize;
        double Gap(double of) => FamilySpace.GlyphGap * of / FamilyType.Body.FontSize;
        double Across(double of) => stand.Beside ? size + Gap(of) + Need(words, stand, of) : Math.Max(size, Need(words, stand, of));

        if (size > roomX || size > roomY || Across(least) > roomX
            || (stand.Beside ? Tall(least) > roomY : size + Gap(type) + Tall(type) > roomY))
        {
            return null;
        }

        var drawn = GrowingFit.Largest(of => of <= least || (Across(of) <= roomX && (!stand.Beside || Tall(of) <= roomY)), type);
        return Math.Max(least, drawn);
    }

    /// <summary>
    /// The glyph in a box of <paramref name="mark"/> drawn at <paramref name="scale"/>: the box whole for a tile; half a round
    /// button's circle, never drawn under the glyph's floor while the circle holds it.
    /// </summary>
    public static double GlyphIn(TileLook look, double mark, double scale)
        => look != TileLook.Round ? mark
            : Math.Min(mark * CircleShare, Math.Max(mark / 2, scale > 0 ? Math.Min(FamilyShape.Icon, mark * CircleShare * scale) / scale : 0));
}
