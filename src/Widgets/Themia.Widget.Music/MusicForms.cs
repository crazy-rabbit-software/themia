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
/// [S-20874] The forms of Stacked and Full art, data over <see cref="FormFit"/> (WR-157). The track wins: the times go first (the
/// quiet part, [S-16521]), then previous and next, then play, then the progress, then the artist and album; the cover alone is
/// the last. Each set stands on a line or under each other, whichever <see cref="RowForms"/> draws larger, and where the cover
/// leaves room for it: under it (Stacked), over its foot (Full art), or beside it in a strip. The room is counted on an ordinary
/// track's widest names and times, never on the one that plays, so a new track or a second moves nothing (WR-15). Pure.
/// </summary>
public static class MusicForms
{
    /// <summary>The most of a card's height Full art's item covers.</summary>
    public const double FootShare = 0.4;

    /// <summary>The most of a strip's width its cover takes: a square of the strip's height, else this.</summary>
    public const double BesideShare = 0.4;

    /// <summary>Stacked's cover keeps at least this share of the card's height, and is never flatter than this share of its width.</summary>
    public const double CoverShare = 0.5;

    /// <summary>One form: what it leaves out, and whether it is drawn only at its natural size or larger.</summary>
    /// <param name="Detail">How much it says.</param>
    /// <param name="Without">The parts it leaves out.</param>
    /// <param name="Whole">Only a line at scale 1 or more: the design as it is at its natural size.</param>
    /// <param name="Line">Only on a line: the times stand at its end, never over the title.</param>
    public sealed record Form(int Detail, IReadOnlyCollection<MusicPart> Without, bool Whole = false, bool Line = false);

    private static readonly MusicPart[] Times = [MusicPart.Elapsed, MusicPart.Length];
    private static readonly MusicPart[] Skips = [MusicPart.Previous, MusicPart.Next];
    private static readonly MusicPart[] Buttons = [.. Skips, MusicPart.PlayPause];
    private static readonly MusicPart[] Names = [MusicPart.Artist, MusicPart.Album];

    /// <summary>The forms, the richest first; under the last the cover stands alone.</summary>
    public static IReadOnlyList<Form> All { get; } =
    [
        new(8, [], Whole: true, Line: true),
        new(7, Times, Whole: true, Line: true),
        new(6, Times),
        new(5, [.. Times, .. Skips]),
        new(4, Buttons, Line: true),
        new(3, [.. Times, .. Buttons]),
        new(2, [.. Times, .. Buttons, MusicPart.Bar]),
        new(1, [.. Times, .. Buttons, MusicPart.Bar, .. Names]),
    ];

    /// <summary>What <paramref name="style"/> showing <paramref name="shown"/> draws in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static MusicPlace Fit(MusicStyle style, IReadOnlyCollection<MusicPart> shown, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var alone = new MusicPlace([MusicPart.Cover], PictureSpec.Bare, 0, 1);
        if (!shown.Any(p => p != MusicPart.Cover) || !(width > 0) || !(height > 0) || !double.IsFinite(width) || !double.IsFinite(height))
        {
            return alone;
        }

        var side = Math.Min(height, width * BesideShare);
        var beside = Best(shown, PictureItemAt.Beside, width - side, height);
        if (style == MusicStyle.FullArt)
        {
            // The cover is the card: the parts lie on it wherever any of them can, beside it only in a strip too flat for that.
            return Best(shown, PictureItemAt.Over, width, height * FootShare) ?? beside ?? alone;
        }

        var under = Best(shown, PictureItemAt.Under, width, height - Math.Max(height * CoverShare, width * CoverShare));
        if (under is null || beside is null)
        {
            return under ?? beside ?? alone;
        }

        return beside.Detail > under.Detail || (beside.Detail == under.Detail && beside.Scale > under.Scale) ? beside : under;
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

    /// <summary>The richest form a room of <paramref name="width"/> by <paramref name="height"/> beside the cover holds; null: none is legible in it.</summary>
    private static MusicPlace? Best(IReadOnlyCollection<MusicPart> shown, PictureItemAt at, double width, double height)
    {
        if (width < WidgetSizing.Least / 2 || height < WidgetSizing.Least / 2)
        {
            return null;
        }

        var needs = new List<FormNeed>();
        var made = new List<(List<MusicPart> Parts, ItemBase On, FormNeed Need)>();
        foreach (var form in All)
        {
            var parts = shown.Except(form.Without).ToList();
            if (!Says(parts, shown))
            {
                continue;
            }

            foreach (var on in new[] { ItemBase.Row, ItemBase.Thin })
            {
                foreach (var arranged in new[] { RowForm.Full, RowForm.FullStack, RowForm.Bare })
                {
                    // Under each other only on the row, never a design kept whole; a name alone may be cut shorter than a line's.
                    var stands = arranged switch
                    {
                        RowForm.FullStack => on == ItemBase.Row && !form.Line,
                        RowForm.Bare => form.Detail == 1,
                        _ => true,
                    };
                    if (!stands)
                    {
                        continue;
                    }

                    if (RowForms.Need(Measure(parts, on), arranged) is not { } need)
                    {
                        continue;
                    }

                    // On the thin row's one line the title comes before the progress: it keeps the start a reader knows it by.
                    if (on == ItemBase.Thin && parts.Contains(MusicPart.Bar) && need.Cut > 0)
                    {
                        var more = RowForms.NameLeast - ItemSliders.NameLeast;
                        need = need with { Cut = need.Cut + more, Width = Math.Max(need.Width, need.Cut + more) };
                    }

                    // A design at its natural size: its text at the floor there, so it is legible from scale 1 up.
                    needs.Add(need with { Detail = form.Detail, Text = form.Whole ? ScaleFloor.Text : need.Text });
                    made.Add((parts, on, need));
                }
            }
        }

        if (needs.Count == 0)
        {
            return null;
        }

        var chosen = FormFit.Fit(needs, width, height);
        if (!FormFit.Legible(needs[chosen.Index], chosen.Scale))
        {
            return null;
        }

        var (kept, itemBase, taken) = made[chosen.Index];
        var room = at == PictureItemAt.Beside ? width : Math.Min(height, Room(taken, chosen.Scale));
        var spec = new PictureSpec(
            Item: itemBase,
            At: at,
            Shape: Shape(kept, itemBase),
            Controls: kept.Count(p => Buttons.Contains(p))) { ItemRoom = room };
        return new MusicPlace(kept, spec, needs[chosen.Index].Detail, chosen.Scale);
    }

    /// <summary>A set worth drawing: a name, or what the user shows in place of one. A button never stands for the widget.</summary>
    private static bool Says(IReadOnlyCollection<MusicPart> parts, IReadOnlyCollection<MusicPart> shown)
        => parts.Any(p => p != MusicPart.Cover)
            && (parts.Any(p => p == MusicPart.Title || Names.Contains(p)) || !shown.Any(p => p == MusicPart.Title || Names.Contains(p)));

    /// <summary>The height a form at <paramref name="scale"/> takes with its insets, <see cref="FamilySpace.InsetAt"/> turned round.</summary>
    public static double Room(FormNeed need, double scale)
    {
        var content = need.Height * scale;
        var least = content + (2 * FamilySpace.LeastInset);
        for (var room = least; ; room += 0.5)
        {
            if (room - (2 * need.InsetAt(room)) >= content - 1e-6)
            {
                return room;
            }
        }
    }

    /// <summary>The item's shape on <paramref name="on"/>: the row's two lines whatever shows ([S-16525]); no lead, the cover is the picture.</summary>
    public static ItemShape Shape(IReadOnlyCollection<MusicPart> parts, ItemBase on)
        => MusicFace.Shape(on == ItemBase.Thin ? MusicStyle.Strip : MusicStyle.Stacked, parts);

    /// <summary>The parts' room: names as long as a form ever counts one, the widest times there are.</summary>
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
            Title = titled || second ? RowForms.NameMost : 0,
            Subtitle = titled && second ? RowForms.NameMost : 0,
            End = end,
            EndHeight = end > 0 ? FamilyType.Body.LineHeight : 0,
            EndText = end > 0 ? FamilyType.Body.FontSize : 0,
            Controls = thin ? ItemControls.Width(buttons) : ItemControls.SlotWidth(buttons),
            ControlsHeight = buttons == 0 ? 0 : thin ? ItemControls.Square : ItemControls.SlotSquare,
            Slider = parts.Contains(MusicPart.Bar) ? ItemSliders.Least : 0,
            Line = FamilySpace.Within(ItemBases.Size(on, Shape(parts, on), ItemGrid.Default()).Height),
        };
    }
}
