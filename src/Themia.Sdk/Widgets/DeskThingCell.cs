using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk;

/// <summary>[S-21770] Where the parts a live thing adds to a desktop icon stand, in the icon's box, in DIPs from its top-left.</summary>
/// <param name="Name">The name's one line.</param>
/// <param name="Answer">The answer's line; null where the look draws none (icon only).</param>
/// <param name="Level">A List's row's level, or null: the thing has none now, the row no room for it, or a cell, whose tile has it ([S-23770]).</param>
public readonly record struct DeskThingPlaces(DipRect Name, DipRect? Answer, DipRect? Level);

/// <summary>
/// [S-21770]..[S-21774] The cell of a desktop icon that stands for a live thing: a file icon's own, whose name takes one line,
/// whose second name line is the thing's answer; its level is on the picture (<see cref="DeskThingTile"/>), a List's row has it at its end. The
/// box, the highlight, the picture's place and the name's first line are the file icon's and never change, and nothing moves
/// as the thing goes away or comes back.
/// </summary>
public static class DeskThingCell
{
    /// <summary>The level's width where it stands in a line beside the words: a List's row.</summary>
    public const double RowLevel = 60;

    /// <summary>[S-21773] The least width of a List's one-line row that draws the level (<see cref="Draw"/>): under it the answer alone.</summary>
    public const double CompactLevelFrom = 360;

    /// <summary>[S-21773] The least width of a List's two-line row that draws the level.</summary>
    public const double RowLevelFrom = 240;

    /// <summary>[S-21773] The least between the name and the answer on one line, and between the answer and the level after it.</summary>
    public const double Apart = FamilySpace.S3;

    /// <summary>What the level takes of a row's words.</summary>
    private const double LevelRoom = RowLevel + Apart;

    /// <summary>[S-21773] Whether the name and the answer share one line: the one-line row of a List.</summary>
    public static bool OneLine(DesktopLook look) => look.IsRow && look.Density == ItemDensity.Compact;

    /// <summary>
    /// [S-24022] [S-24104] Whether a cell's label is the name alone, as a file's: the picture says the number, or the thing is there and has nothing to say (a
    /// power action at rest). One that is read or away keeps the answer's line, so nothing moves as it comes back.
    /// </summary>
    public static bool NameAlone(double side, DeskThingFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Tile is not LeafTile && (DeskThingTile.Says(side, face) || face is { State: DeskThingState.Here, Words.Count: 0 });
    }

    /// <summary>Whether the words stand from their start (beside the icon, a row) or centred under it.</summary>
    public static bool FromStart(DesktopLook look) => look.Drawn == DesktopIconLayout.Beside;

    /// <summary>
    /// The places in a box of <paramref name="width"/> × <paramref name="height"/>. In a one-line row the name's place is all
    /// that both words share, and the answer's the same: <see cref="Share"/> parts it by the words.
    /// </summary>
    /// <param name="level">Whether the thing has a level now: a List's row draws it.</param>
    /// <param name="beside">Whether a List's row keeps the level's room beside its words (<see cref="Draw"/> says from where on).</param>
    public static DeskThingPlaces Of(DesktopLook look, double width, double height, bool level, bool beside = true)
    {
        var side = look.IconSide;
        var line = FamilyType.CaptionLine;
        if (look.IsRow)
        {
            var x = FamilySpace.Inset + side + FamilySpace.GlyphGap;
            var right = Math.Max(x, width - FamilySpace.Inset);
            if (OneLine(look))
            {
                // An away thing's answer keeps the end it has beside a level.
                var end = beside ? right - LevelRoom : right;
                var title = FamilyType.BodyLine;
                return new(
                    new(x, (height - title) / 2, end - x, title),
                    new(x, (height - line) / 2, end - x, line),
                    level && beside ? new(right - RowLevel, (height - FamilyShape.Track) / 2, RowLevel, FamilyShape.Track) : null);
            }

            var top = (height - FamilyType.BodyLine - line) / 2;
            var under = top + FamilyType.BodyLine;
            return new(
                new(x, top, right - x, FamilyType.BodyLine),
                new(x, under, (beside ? right - LevelRoom : right) - x, line),
                level && beside ? new(right - RowLevel, under + ((line - FamilyShape.Track) / 2), RowLevel, FamilyShape.Track) : null);
        }

        // [S-23770] A cell's level is on its tile, so the words have the whole line.
        switch (look.Layout)
        {
            case DesktopIconLayout.IconOnly:
                return new(new((width - side) / 2, ((height - side) / 2) + side + DesktopCell.Gap, side, 0), null, null);

            case DesktopIconLayout.Beside:
            {
                // The block of a file's two name lines, centred beside the icon.
                var x = DesktopCell.BesideInset + side + DesktopCell.BesideGap;
                var top = (height - (2 * line)) / 2;
                var room = Math.Max(0, width - DesktopCell.BesideInset - x);
                return new(new(x, top, room, line), new(x, top + line, room, line), null);
            }

            default:
            {
                var room = Math.Max(0, width - (2 * DesktopCell.SideInset));
                var top = DesktopCell.HighlightTop + DesktopCell.IconTop + side + DesktopCell.Gap;
                return new(new(DesktopCell.SideInset, top, room, line), new(DesktopCell.SideInset, top + line, room, line), null);
            }
        }
    }

    /// <summary>
    /// The cell drawn: its places and what it says in them. [S-21774] A List's row draws its level from the width on at which the
    /// words a narrower row said still stand whole beside it, so a wider row never says less.
    /// </summary>
    public static (DeskThingPlaces Places, string Name, DeskThingWord? Answer) Draw(
        DesktopLook look, double width, double height, bool level, IReadOnlyList<string> names, IReadOnlyList<DeskThingWord> words, Func<string, double> name, Func<DeskThingWord, double> answer)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(answer);
        var places = Of(look, width, height, level, beside: false);
        if (look.IsRow)
        {
            words = [.. words.Where(w => !w.Bare)];
            var one = OneLine(look);
            var taken = one ? name(names[0]) + Apart : 0;
            var needs = words.Where(w => !one || !w.OwnLine).Select(w => taken + answer(w)).ToList();
            var least = (one ? CompactLevelFrom : RowLevelFrom) - (width - places.Answer!.Value.Width);
            if (places.Answer.Value.Width >= LevelFrom(needs, least))
            {
                places = Of(look, width, height, level);
            }
        }

        var (said, word) = Say(look, places, names, words, name, answer);
        return (places, said, word);
    }

    /// <summary>
    /// [S-21774] The words' room from which the level stands beside them: the least at which one of their wordings, which need
    /// <paramref name="needs"/> (the longest first), fits with the level and no longer one would fit without it.
    /// </summary>
    private static double LevelFrom(List<double> needs, double least)
    {
        var from = double.PositiveInfinity;
        var longer = double.PositiveInfinity;
        foreach (var need in needs)
        {
            var at = Math.Max(least, need + LevelRoom);
            if (at < longer)
            {
                from = at;
            }

            longer = Math.Min(longer, need);
        }

        return from;
    }

    /// <summary>
    /// [S-21771] What a cell says of its thing: the longest wording of the name and of the answer that fits its room whole. In a
    /// one-line row the answer gives way to the name: its longest wording beside which the whole name stands, else its
    /// shortest, and the name then as it fits beside that.
    /// </summary>
    /// <param name="names">The name's wordings, the longest first (<see cref="DeskThings.Names"/>).</param>
    /// <param name="words">The answer's, or none.</param>
    /// <param name="name">How wide a name is, <paramref name="answer"/> a wording of the answer (in its weight, its <see cref="DeskThingWord.Measure"/>).</param>
    public static (string Name, DeskThingWord? Answer) Say(
        DesktopLook look, DeskThingPlaces places, IReadOnlyList<string> names, IReadOnlyList<DeskThingWord> words, Func<string, double> name, Func<DeskThingWord, double> answer)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(answer);
        if (!OneLine(look))
        {
            return (DeskThings.Fit(names, places.Name.Width, name), places.Answer is { } line ? DeskThings.Answer(words, line.Width, answer) : null);
        }

        List<DeskThingWord> forms = [.. words.Where(w => !w.OwnLine)];
        if (forms.Count == 0)
        {
            return (DeskThings.Fit(names, places.Name.Width, name), null);
        }

        ArgumentNullException.ThrowIfNull(name);
        var word = DeskThings.Fit(forms, places.Name.Width - Apart - name(names[0]), answer);
        return (DeskThings.Fit(names, Share(places, answer(word)), name), word);
    }

    /// <summary>[S-21771] The least fill of a level that warns.</summary>
    private const double LeastFill = FamilySpace.S2;

    /// <summary>[S-21771] How much of a level <paramref name="width"/> wide is filled: its share, where it warns at least 8 or a third, whichever is less.</summary>
    public static double Fill(double share, double width, bool warns)
        => warns && width > 0 ? Math.Max(share, Math.Min(LeastFill, width / 3) / width) : share;

    /// <summary>[S-21773] The name's room in a one-line row beside an answer <paramref name="answer"/> wide.</summary>
    public static double Share(DeskThingPlaces places, double answer) => Math.Max(DesktopCell.MinNameWidth, places.Name.Width - (answer > 0 ? answer + Apart : 0));
}
