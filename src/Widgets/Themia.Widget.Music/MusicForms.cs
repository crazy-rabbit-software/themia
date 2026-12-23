using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Music;

/// <summary>[S-20874] What a Stacked or Full art card shows at a size: the parts beside the cover, and the picture base's spec that places them.</summary>
public sealed record MusicPlace(IReadOnlyCollection<MusicPart> Parts, PictureSpec Spec, int Detail, double Scale);

/// <summary>
/// [S-20874] [S-20879] The forms of Stacked and Full art (WR-157). One order for both, the one of [S-16521]: the times go first (the
/// quiet part), then previous and next, then play, then the progress, then the artist and album, then the title; the cover stays.
/// A set shows in every box that holds it with its text and glyphs at their floor (<see cref="ScaleFloor"/>) and an ordinary title
/// whole, and what holds it in one box holds it in every larger one: growing never takes a part away. It stands on a line (the
/// row, the thin row) or under each other: under the cover (Stacked) or over its foot (Full art), or beside it in a strip. The room
/// is counted on an ordinary track's names and the widest times, never on the one that plays, so a new track or a second moves
/// nothing (WR-15). Pure.
/// </summary>
public static class MusicForms
{
    /// <summary>The most of a card's height the item takes from its cover, under it or over its foot.</summary>
    public const double FootShare = 0.5;

    /// <summary>A cover flatter (or thinner) than this gives way to the other place of the item where that holds as much.</summary>
    public const double CoverShare = 0.5;

    /// <summary>The start of an artist's name that is worth its room after the title.</summary>
    public const double ArtistLeast = 6 * FamilySpace.S3;

    /// <summary>A stack's box is this much more than its need: under scale 1 the lone row prefers a larger title with fewer parts.</summary>
    private const double Asked = 0.9;

    /// <summary>What a scale's own arithmetic may be off by.</summary>
    private const double Close = 1e-6;

    private static readonly MusicPart[] Times = [MusicPart.Elapsed, MusicPart.Length];
    private static readonly MusicPart[] Skips = [MusicPart.Previous, MusicPart.Next];
    private static readonly MusicPart[] Buttons = [.. Skips, MusicPart.PlayPause];
    private static readonly MusicPart[] Names = [MusicPart.Artist, MusicPart.Album];

    /// <summary>What gives way, in order; the title and the cover are never in it.</summary>
    public static IReadOnlyList<MusicPart[]> GiveWay { get; } = [Times, Skips, [MusicPart.PlayPause], [MusicPart.Bar], Names];

    /// <summary>
    /// The sets <paramref name="shown"/> is drawn in beside its cover, the richest first: each without one more step of
    /// <see cref="GiveWay"/>. A set always has a name where the user shows one: a button never stands for the track.
    /// </summary>
    public static IReadOnlyList<IReadOnlyCollection<MusicPart>> Sets(IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var named = Named(shown);
        var at = shown.Where(p => p != MusicPart.Cover).ToList();
        var sets = new List<IReadOnlyCollection<MusicPart>>();
        if (at.Count > 0)
        {
            sets.Add(at);
        }

        foreach (var step in GiveWay)
        {
            var less = at.Except(step).ToList();
            if (less.Count == at.Count || less.Count == 0 || (named && !Named(less)))
            {
                continue;
            }

            sets.Add(at = less);
        }

        return sets;
    }

    /// <summary>What <paramref name="style"/> showing <paramref name="shown"/> draws in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static MusicPlace Fit(MusicStyle style, IReadOnlyCollection<MusicPart> shown, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var covered = shown.Contains(MusicPart.Cover);
        var alone = new MusicPlace(covered ? [MusicPart.Cover] : [], PictureSpec.Bare, 0, 1);
        if (!(width > 0) || !(height > 0) || !double.IsFinite(width) || !double.IsFinite(height))
        {
            return alone;
        }

        var sets = Sets(shown);
        for (var i = 0; i < sets.Count; i++)
        {
            Stand? best = null;
            foreach (var form in Shapes(sets[i], whole: i == 0 && sets[i].Any(p => Times.Contains(p)) && Named(sets[i])))
            {
                foreach (var stand in Stands(form, style, covered, width, height))
                {
                    best = best is { } other && !Better(stand, other, style) ? best : stand;
                }
            }

            if (best is { } taken)
            {
                return new MusicPlace(covered ? [MusicPart.Cover, .. sets[i]] : sets[i], Spec(taken, sets[i], covered, height), sets.Count - i, taken.Scale * taken.Form.Grown);
            }
        }

        return alone;
    }

    /// <summary>One way a set stands, at its own size: the item base, on a line or under each other, the widths its content needs, its card's height.</summary>
    /// <param name="Least">The width it stands in with an ordinary title whole and the start of the artist.</param>
    /// <param name="Whole">The width it stands in with every ordinary name whole.</param>
    /// <param name="Most">The widest box it is given: a stack's, under what the row's line would want; infinite on a line.</param>
    /// <param name="Height">Its card's height, insets with it.</param>
    /// <param name="Floor">The least scale it reads at.</param>
    /// <param name="Named">Whether the artist has the room of its start; false where it is what the title leaves of a narrow line.</param>
    /// <param name="Grown">How much larger than the base its own size is: the thin row's small buttons have no glyph to read under it.</param>
    /// <param name="Shift">How far its parts stand off the middle of a box as wide as they are.</param>
    /// <param name="Ways">The rooms the lone row asks for with the set's texts on more lines, where it lays the parts itself; null: this shape states the box.</param>
    private sealed record Shape(ItemBase On, double Least, double Whole, double Most, double Height, double Floor, bool Named, double Grown, double Shift, IReadOnlyList<FormNeed>? Ways = null);

    /// <summary>A shape in a card: where, how wide the item's room is, at what scale and what it leaves of the cover.</summary>
    private sealed record Stand(Shape Form, PictureItemAt At, double Room, double Scale, bool Shapely, double Tall = 0);

    /// <summary>More of a cover first (Full art's is the card, so its item lies over it wherever it can), then a readable artist, then the larger text.</summary>
    private static bool Better(Stand one, Stand other, MusicStyle style)
    {
        if (style == MusicStyle.FullArt && one.At != other.At)
        {
            return one.At == PictureItemAt.Over;
        }

        return one.Shapely != other.Shapely ? one.Shapely : one.Form.Named != other.Form.Named ? one.Form.Named : one.Scale * one.Form.Grown > (other.Scale * other.Form.Grown) + Close;
    }

    private static IEnumerable<Stand> Stands(Shape form, MusicStyle style, bool covered, double width, double height)
    {
        if (form.Ways is { } ways)
        {
            foreach (var stand in Free(form, ways, style, covered, width, height))
            {
                yield return stand;
            }

            yield break;
        }

        if (!covered)
        {
            if (Scale(form, width, height) is { } scale)
            {
                yield return new Stand(form, PictureItemAt.Under, width, scale, true);
            }

            yield break;
        }

        if (Scale(form, width, height * FootShare) is { } foot)
        {
            yield return new Stand(form, style == MusicStyle.FullArt ? PictureItemAt.Over : PictureItemAt.Under, width, foot, Shapely(width, height - (form.Height * foot)));
        }

        // Beside it the cover is a square of the strip's height, less where the item needs the room, never thinner than the item is flat.
        var least = form.Height * form.Floor;
        var cover = Math.Min(height, width - (form.Least * form.Floor));
        if (cover >= least - Close && Scale(form, width - cover, height) is { } beside)
        {
            yield return new Stand(form, PictureItemAt.Beside, width - cover, beside, Shapely(cover, height));
        }
    }

    /// <summary>A set the lone row lays itself ([S-20609]): the rooms it is whole in at a legible size, with an ordinary track's names.</summary>
    private static IEnumerable<Stand> Free(Shape form, IReadOnlyList<FormNeed> ways, MusicStyle style, bool covered, double width, double height)
    {
        if (!covered)
        {
            if (Held(ways, width, height) is { } card)
            {
                yield return new Stand(form, PictureItemAt.Under, width, card.Scale, true, height);
            }

            yield break;
        }

        if (Held(ways, width, height * FootShare) is { } foot)
        {
            var tall = Math.Min(height * FootShare, Card(foot.Need.Height * foot.Scale));
            yield return new Stand(form, style == MusicStyle.FullArt ? PictureItemAt.Over : PictureItemAt.Under, width, foot.Scale, Shapely(width, height - tall), tall);
        }

        foreach (var way in ways)
        {
            var cover = Math.Min(height, width - Card(way.Width * Least(way)));
            if (cover >= Card(way.Height * Least(way)) - Close && Held(ways, width - cover, height) is { } beside)
            {
                yield return new Stand(form, PictureItemAt.Beside, width - cover, beside.Scale, Shapely(cover, height), height);
            }
        }
    }

    /// <summary>The way that is drawn largest in a room and its scale; null where none reads.</summary>
    private static (FormNeed Need, double Scale)? Held(IReadOnlyList<FormNeed> ways, double width, double height)
    {
        (FormNeed Need, double Scale)? best = null;
        foreach (var way in ways)
        {
            var scale = FormFit.ScaleOf(way, width, height);
            if (scale + Close >= Least(way) && scale > (best?.Scale ?? 0))
            {
                best = (way, scale);
            }
        }

        return best;
    }

    private static double Least(FormNeed way) => Math.Max(ScaleFloor.Text / way.Text, way.Glyph > 0 ? ScaleFloor.Glyph / way.Glyph : 0);

    private static bool Shapely(double width, double height) => Math.Min(width, height) >= CoverShare * Math.Max(width, height);

    /// <summary>
    /// The largest scale <paramref name="form"/> stands at in a room, null under its floor: every ordinary name whole over the
    /// natural size, the artist cut (never the title) up to it.
    /// </summary>
    private static double? Scale(Shape form, double width, double height)
    {
        var across = Math.Max(width / form.Whole, Math.Min(Math.Max(1, form.Floor), width / form.Least));
        var scale = Math.Min(across, height / form.Height);
        return scale + Close >= form.Floor ? scale : null;
    }

    private static PictureSpec Spec(Stand stand, IReadOnlyCollection<MusicPart> parts, bool covered, double height)
    {
        var (form, at, room, scale, _, tall) = stand;
        return new PictureSpec(
            Item: form.On,
            At: at,
            Shape: Shaped(parts, form.On),
            Controls: parts.Count(p => Buttons.Contains(p)))
        {
            ItemRoom = !covered ? height : at == PictureItemAt.Beside ? room : form.Ways is null ? form.Height * scale : tall,

            // A stack is asked for in a box it is whole in at scale 1 and a little over, so the row leaves none of it out to draw the title larger; a title alone is the row's own.
            ItemFit = form.Ways is null ? new PictureItemFit(Math.Min(room / scale, form.Most), form.Height, scale, form.Shift) { Listed = Listed(form, parts) }
                : parts.Any(p => Buttons.Contains(p)) ? new PictureItemFit(room / (scale * Asked), tall / (scale * Asked), scale * Asked, 0) : null,
        };
    }

    /// <summary>[S-20875] The first letters of a title's first two words ("NL" of Northern Lights); empty for none.</summary>
    public static string Letters(string? title)
    {
        var words = (title ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new string([.. w.SkipWhile(c => !char.IsLetterOrDigit(c) && !char.IsSurrogate(c))])).Where(w => w.Length > 0).Take(2);
        return string.Concat(words.Select(w => System.Globalization.StringInfo.GetNextTextElement(w).ToUpperInvariant()));
    }

    /// <summary>[S-20875] The letters' size in a cover of <paramref name="width"/> by <paramref name="height"/>: whole inside its insets, half its height at most.</summary>
    public static double LettersSize(string letters, double width, double height)
    {
        var ems = HeroFit.Ems(letters ?? string.Empty);
        var across = ems > 0 ? (width - (2 * FamilySpace.CentredInsetAt(width))) / (ems * 1.15) : ScaleFloor.Text;
        return Math.Max(ScaleFloor.Text, Math.Min(across, height / 2));
    }

    /// <summary>[S-20875] The music glyph's size in an empty cover: the family's large one at the natural size, whole in a small cover, growing with a larger.</summary>
    public static double GlyphSize(double width, double height)
    {
        var side = Math.Min(width, height);
        var most = Math.Max(FamilyShape.IconLarge, side / 4 - GlyphStart);
        return Math.Max(ScaleFloor.Glyph, Math.Min(most, side * 0.6));
    }

    /// <summary>
    /// [S-20875] How far above the middle of a cover <paramref name="height"/> high its glyph stands, so what lies over the foot
    /// (<paramref name="clear"/> is free above it) never covers it: 0 while the middle is clear.
    /// </summary>
    public static double GlyphLift(double height, double clear, double size) => Math.Max(0, (height / 2) + (size / 2) + (clear * GlyphPad) - clear);

    /// <summary>The share of the clear part kept between the glyph and the foot: with the largest glyph, its middle.</summary>
    private const double GlyphPad = 0.2;

    /// <summary>What keeps the glyph at the family's large size up to a cover of 400.</summary>
    private const double GlyphStart = 68;

    private static bool Named(IReadOnlyCollection<MusicPart> parts) => parts.Contains(MusicPart.Title) || parts.Any(p => Names.Contains(p));

    /// <summary>
    /// Whether a line is drawn as a list draws it: every part of the set, a long name cut. Alone, the row would leave a part out for a larger title.
    /// A title by itself, or no name at all, has none to leave out and is the row's own.
    /// </summary>
    private static bool Listed(Shape form, IReadOnlyCollection<MusicPart> parts)
        => Named(parts) && parts.Count > 1 && form.Grown <= 1 && double.IsPositiveInfinity(form.Most);

    /// <summary>A title and its artist with nothing else.</summary>
    private static bool Paired(IReadOnlyCollection<MusicPart> parts) => parts.Contains(MusicPart.Title) && parts.All(p => p == MusicPart.Title || Names.Contains(p)) && parts.Any(p => Names.Contains(p));

    /// <summary>The ways <paramref name="parts"/> stand: on the row's line, on the thin row's, under each other. <paramref name="whole"/>: only at the natural size or larger.</summary>
    private static IEnumerable<Shape> Shapes(IReadOnlyCollection<MusicPart> parts, bool whole)
    {
        yield return Line(parts, ItemBase.Row, whole);

        // The thin row takes a set without buttons beside a name: its own small ones are read at a scale its base cuts no name at.
        if (!Named(parts) || !parts.Any(p => Buttons.Contains(p)))
        {
            yield return Line(parts, ItemBase.Thin, whole);
        }

        // The times never stand over the title; a progress alone under a name is the line's, and so are two names with nothing else.
        if (Named(parts) && !parts.Any(p => Times.Contains(p)) && (parts.Any(p => Buttons.Contains(p)) || !(parts.Contains(MusicPart.Bar) || Paired(parts))))
        {
            yield return Stack(parts);
        }

        // Buttons alone stand in a box of their own size where a row's height is not there.
        if (parts.Count > 0 && parts.All(p => Buttons.Contains(p)))
        {
            yield return Bare(parts);
        }
    }

    /// <summary>Nothing but buttons, close about them and at their own size at most: a small card's, the line's take over from it.</summary>
    private static Shape Bare(IReadOnlyCollection<MusicPart> parts)
    {
        var item = Measure(parts, ItemBase.Row);
        var wide = Centred(item.Controls);
        return new Shape(ItemBase.Row, wide, double.PositiveInfinity, wide, Centred(item.ControlsHeight), Floor(0, item), false, 1, 0);
    }

    /// <summary>The box a centred content of <paramref name="content"/> stands in, <see cref="FamilySpace.CentredInsetAt"/> turned round.</summary>
    private static double Centred(double content)
    {
        var box = content;
        while (box - (2 * FamilySpace.CentredInsetAt(box)) < content - Close)
        {
            box += 0.5;
        }

        return box;
    }

    private static Shape Line(IReadOnlyCollection<MusicPart> parts, ItemBase on, bool whole)
    {
        var thin = on == ItemBase.Thin;
        var item = Measure(parts, on);
        var second = parts.Count(p => Names.Contains(p));
        var titled = parts.Contains(MusicPart.Title);
        var title = titled || second > 0 ? Name(1) : 0;
        var artist = titled ? Name(second) : 0;

        // The artist follows the title on the thin row's line and over the row's slider, else it stands under it.
        var follows = artist > 0 && (thin || item.Slider > 0);
        double Middle(double name) => item.Slider <= 0 ? name : thin && name > 0 ? name + ItemSliders.Gap + item.Slider : Math.Max(name, item.Slider);
        var least = Middle(follows ? title + (whole ? 0 : FamilySpace.S2 + ArtistLeast) : title);
        var most = Middle(follows ? title + FamilySpace.S2 + artist : Math.Max(title, artist));
        var rest = (item.End > 0 ? FamilySpace.S3 + item.End : 0) + (item.Controls > 0 ? FamilySpace.S3 + item.Controls : 0);

        // Nothing but buttons or times: they stand at the line's end after its gap, so their box is as wide as they are.
        var bare = title <= 0 && item.Slider <= 0;
        var grown = Grown(item);
        var text = artist > 0 && !follows ? FamilyType.Caption.FontSize : title > 0 || item.End > 0 ? FamilyType.Body.FontSize : 0;
        return new Shape(on, Card((least + rest) * grown), Card((most + rest) * grown), bare ? Card((rest + FamilySpace.LeastInset) * grown) : double.PositiveInfinity,
            Card(item.Line * grown), whole ? Math.Max(1, Floor(text, item)) : Floor(text, item), true, grown, bare ? -FamilySpace.S3 / 2 * grown : 0);
    }

    /// <summary>The names on as many lines as they need, the progress and the buttons under them: the lone row's own arrangement, whole.</summary>
    private static Shape Stack(IReadOnlyCollection<MusicPart> parts)
    {
        var item = Measure(parts, ItemBase.Row);
        var second = item.Subtitle > 0 ? Name(parts.Count(p => Names.Contains(p))) * FamilyType.Caption.FontSize / FamilyType.Body.FontSize : 0;
        var pressed = item.Controls > 0;
        FormNeed Way(double most)
        {
            var text = Math.Ceiling(item.Title / most) * FamilyType.Body.LineHeight + (Math.Ceiling(second / most) * FamilyType.Caption.LineHeight);
            var rest = (item.Slider > 0 ? ItemSliders.Band : 0) + (pressed ? FamilySpace.S3 + item.ControlsHeight : 0);
            return new FormNeed(0, Math.Max(Math.Max(Math.Min(item.Title, most), Math.Min(second, most)), Math.Max(item.Slider, item.Controls)),
                pressed ? text + rest : second <= 0 ? text : Math.Max(item.Line, text), second > 0 ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize, pressed ? FamilyShape.Icon : 0)
            {
                // A title alone is the row's name alone, which keeps the smaller inset.
                Centred = !pressed && second <= 0,
            };
        }

        // Its two words under each other is the narrowest an ordinary title goes.
        return new Shape(ItemBase.Row, 0, 0, 0, 0, 0, true, 1, 0, [.. RowForms.Wraps.Prepend(Math.Ceiling(Name(1) / 2)).Select(Way)]);
    }

    /// <summary>The least scale a text of <paramref name="text"/> and the item's buttons read at; a slider's thumb keeps half its size.</summary>
    private static double Floor(double text, RowParts item)
        => Math.Max(ScaleFloor.Text / (text > 0 ? text : FamilyType.Body.FontSize), item.Controls > 0 ? ScaleFloor.Glyph / (item.ControlsHeight / 2) : 0) / Grown(item);

    /// <summary>What the item's buttons ask over the base's own size: the thin row's, whose glyph is under the floor there; a hair more, so it is over it.</summary>
    private static double Grown(RowParts item) => item.Controls > 0 && item.ControlsHeight / 2 < ScaleFloor.Glyph ? (ScaleFloor.Glyph + LayoutMath.Tolerance) / (item.ControlsHeight / 2) : 1;

    /// <summary>The room of <paramref name="count"/> ordinary names (<see cref="MusicFace.OrdinaryName"/>).</summary>
    private static double Name(int count) => count == 0 ? 0 : Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, count * MusicFace.OrdinaryName));

    /// <summary>The card a content of <paramref name="content"/> stands in with its insets, <see cref="FamilySpace.Within"/> turned round.</summary>
    public static double Card(double content)
    {
        for (var card = content + (2 * FamilySpace.LeastInset); ; card += 0.5)
        {
            if (FamilySpace.Within(card) >= content - Close)
            {
                return card;
            }
        }
    }

    /// <summary>The item's shape on <paramref name="on"/>: the row's two lines whatever shows ([S-16525]); no lead, the cover is the picture.</summary>
    public static ItemShape Shaped(IReadOnlyCollection<MusicPart> parts, ItemBase on)
        => MusicFace.Shape(on == ItemBase.Thin ? MusicStyle.Strip : MusicStyle.Stacked, parts);

    /// <summary>The parts' room at scale 1, the widest times there are.</summary>
    private static RowParts Measure(IReadOnlyCollection<MusicPart> parts, ItemBase on)
    {
        var thin = on == ItemBase.Thin;
        var titled = parts.Contains(MusicPart.Title);
        var second = parts.Any(p => Names.Contains(p));
        var end = MusicFace.ValueWidth(MusicFace.WidestTemplate, parts);
        var buttons = parts.Count(p => Buttons.Contains(p));
        return new RowParts
        {
            Thin = thin,
            Title = titled || second ? Name(1) : 0,
            Subtitle = titled && second ? Name(1) : 0,
            End = end,
            EndHeight = end > 0 ? FamilyType.Body.LineHeight : 0,
            EndText = end > 0 ? FamilyType.Body.FontSize : 0,
            Controls = thin ? ItemControls.Width(buttons) : ItemControls.SlotWidth(buttons),
            ControlsHeight = buttons == 0 ? 0 : thin ? ItemControls.Square : ItemControls.SlotSquare,
            Slider = parts.Contains(MusicPart.Bar) ? ItemSliders.Least : 0,
            Line = FamilySpace.Within(ItemBases.Size(on, Shaped(parts, on), ItemGrid.Default()).Height),
        };
    }
}
