using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>[S-20705] One way the button can stand: whether its why line and its name show, and whether they stand beside its glyph or under it.</summary>
public readonly record struct ButtonForm(bool Why, bool Named, bool Beside);

/// <summary>[S-20705] What a button measures of its words at scale 1, the same for every button of the family but for its why line.</summary>
/// <param name="Name">The widest name of the family on one Body line ([S-17153]); 0: a short name's.</param>
/// <param name="Why">Its why line on one Caption line; 0: it has none.</param>
/// <param name="WhyLines">The lines that sentence takes under the glyph.</param>
public readonly record struct ButtonWords(double Name, double Why = 0, int WhyLines = 1);

/// <summary>[S-20705] A button's face for its card: its form, the scale it is drawn at and its parts' sizes at scale 1.</summary>
public readonly record struct ButtonFace(ButtonForm Form, double Scale)
{
    /// <summary>The glyph's box, a round button's circle.</summary>
    public double Mark { get; init; }

    /// <summary>The glyph drawn in it.</summary>
    public double Glyph { get; init; }

    /// <summary>The one box its words stand in, whatever they say ([S-17153]); 0: it draws none.</summary>
    public double Words { get; init; }

    public int WhyLines { get; init; }

    /// <summary>The card's edge to the block, at the sides.</summary>
    public double InsetX { get; init; }

    /// <summary>The card's edge to the block, over and under.</summary>
    public double InsetY { get; init; }
}

/// <summary>
/// [S-20705] The forms of the button (a quick toggle's and a power button's Tile and Round, WR-156, WR-157), over <see cref="FormFit"/>:
/// the glyph over its name, or beside it in a card wider than tall; the why line of a button that has something to say goes first,
/// then the name, and the glyph stands alone. Its state is the fill or the circle, so it is said at every size. Every button of one
/// size has one plan whatever it says ([S-17153]). Pure.
/// </summary>
public static class ButtonForms
{
    /// <summary>The glyph's box over a name.</summary>
    public static double Mark => FamilyType.Big28.FontSize;

    /// <summary>The glyph's box beside a name: at a strip's least scale a round button's glyph still stands inside its circle.</summary>
    public const double BesideMark = 24;

    /// <summary>[S-20706] The most the glyph's box grows over a name into a card taller than its words need.</summary>
    public const double MarkMost = 72;

    /// <summary>The height a card has over the block before its glyph grows into it: the natural card's own, so the natural face is unchanged.</summary>
    private const double Free = 20;

    /// <summary>A name is cut before the block gets smaller, down to about seven letters: what a strip of 80 by 20 holds.</summary>
    public const double NameLeast = 52;

    /// <summary>A longer why line beside the glyph takes two lines.</summary>
    public const double WhyMost = 200;

    /// <summary>How much larger the name must be drawn beside the glyph before the block leaves its natural arrangement.</summary>
    public const double Keeps = 1.3;

    /// <summary>A round button's glyph is at most this share of its circle.</summary>
    public const double CircleShare = 0.75;

    private static readonly ButtonForm[] All =
    [
        new(true, true, false), new(true, true, true), new(false, true, false), new(false, true, true), new(false, false, false),
    ];

    /// <summary>The face of a button of <paramref name="look"/> in a card of that size.</summary>
    public static ButtonFace Face(TileLook look, double width, double height, ButtonWords words)
    {
        var forms = All.Where(form => !form.Why || words.Why > 0).ToList();
        var needs = forms.ConvertAll(form => Need(look, form, words));
        var (index, scale) = FormFit.Fit(needs, width, height);
        var (chosen, need) = (forms[index], needs[index]);
        scale = scale > 0 ? scale : 1;
        var (insetX, insetY) = (need.InsetAt(width), need.InsetAt(height));
        var mark = chosen.Beside ? BesideMark : Mark;
        if (chosen.Named && !chosen.Beside)
        {
            // [S-20706] The words' width sets the scale in a tall card: the glyph takes the height they leave.
            mark = Math.Clamp(((height - (2 * insetY)) / scale) - (need.Height - Mark) - Free, Mark, Math.Clamp((width - (2 * insetX)) / scale, Mark, MarkMost));
        }

        var room = ((width - (2 * insetX)) / scale) - (chosen.Beside ? BesideMark + FamilySpace.GlyphGap : 0);
        return new ButtonFace(chosen, scale)
        {
            Mark = mark,
            Glyph = GlyphIn(look, mark, scale),
            Words = chosen.Named ? Math.Min(WordsWidth(chosen, words), Math.Max(room, 0)) : 0,
            WhyLines = WhyLines(chosen, words),
            InsetX = insetX,
            InsetY = insetY,
        };
    }

    /// <summary>What <paramref name="form"/> needs at scale 1.</summary>
    public static FormNeed Need(TileLook look, ButtonForm form, ButtonWords words)
    {
        if (!form.Named)
        {
            return new FormNeed(1, Mark, Mark, 0, look == TileLook.Round ? CircleShare * Mark : Mark) { Centred = true };
        }

        var width = WordsWidth(form, words);
        var lines = FamilyType.Body.LineHeight + (WhyLines(form, words) * FamilyType.Caption.LineHeight);
        var (across, height) = form.Beside
            ? (BesideMark + FamilySpace.GlyphGap, Math.Max(BesideMark, lines))
            : (0, Mark + FamilySpace.S2 + lines);
        return new FormNeed(form.Why ? 3 : 2, across + width, height, form.Why ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize, CircleShare * (form.Beside ? BesideMark : Mark))
        {
            // A why line under the glyph wraps rather than narrows further than its natural card; beside it, it is whole.
            Cut = form is { Why: true, Beside: true } ? 0 : across + Math.Min(width, form.Why ? TileRules.NameRoom(FamilyType.Body) : NameLeast),
            Reads = FamilyType.Body.FontSize * (form.Beside ? 1 : Keeps),
        };
    }

    /// <summary>
    /// The glyph in a box of <paramref name="mark"/> drawn at <paramref name="scale"/>: the box whole for a tile; half a round
    /// button's circle, never drawn under the glyph's floor while the circle holds it.
    /// </summary>
    public static double GlyphIn(TileLook look, double mark, double scale)
        => look != TileLook.Round ? mark
            : Math.Min(mark * CircleShare, Math.Max(mark / 2, Math.Max(FamilyShape.Icon, scale > 0 ? ScaleFloor.Glyph / scale : 0)));

    private static double WordsWidth(ButtonForm form, ButtonWords words)
    {
        var name = words.Name > 0 && double.IsFinite(words.Name) ? words.Name : TileRules.NameRoom(FamilyType.Body);
        return form is { Why: true, Beside: true } ? Math.Max(name, Math.Min(words.Why, WhyMost)) : name;
    }

    private static int WhyLines(ButtonForm form, ButtonWords words)
        => !form.Why ? 0 : form.Beside ? words.Why > WhyMost ? 2 : 1 : Math.Clamp(words.WhyLines, 1, TileRules.NameLines);
}
