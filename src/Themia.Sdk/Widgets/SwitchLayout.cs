using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21055] The one arrangement of a quick toggle's Switch style: the name, one fact, Windows' own switch at the end; no glyph. A
/// card too small for the switch beside its whole name is the Round style's (<see cref="PressLayout"/>). The lines, steps and rows are the
/// same as there, and so is the choice between the forms. Pure.
/// </summary>
public static class SwitchLayout
{
    /// <summary>Windows' switch as it stands on a card.</summary>
    public const double Width = ControlsRules.SwitchWidth, Height = 20;

    /// <summary>Between the switch and its words in a card lower or narrower than a whole tile.</summary>
    private const double SmallGap = 6;

    /// <summary>The plan of <paramref name="card"/>.</summary>
    /// <param name="able">Whether it has a switch at all: none where the setting cannot be switched.</param>
    /// <param name="refused">Whether Windows refused the last click: the warning sign stands beside the switch.</param>
    public static PressPlan Of(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var round = PressLayout.Of(card, width, height, m);
        var (low, small) = (height < CardForms.Head, width < CardForms.Narrow);

        // Too small for it; or no switch to show, and no room for the reason beside the name: the round form's glyph says which one it is.
        if (height < Height || width < CardForms.Head || (small && (low || refused)) || (low && !able && (width < PressLayout.TileEnd || height < CardForms.Row)))
        {
            return round;
        }

        if (small)
        {
            return Small(card, able, width, height, m);
        }

        // Refused, the switch stands only with what Windows did beside it: until then the round form says it, its glyph the warning sign.
        PressPlan? Own(PressPlan? plan) => refused && plan is not { Rung: not null } ? null : plan;
        return PressPlan.Most(low
            // The name alone until the switch has its place: a fact there would give way to it in a wider card.
            ? [Own(OneLine(card, able, refused, width, height, m)), refused || !able ? round : round with { Fact = null, Rung = null }]
            : [width < PressLayout.TileEnd ? Own(Tile(card, able, refused, width, height, m))
                : PressLayout.LineOrTile(
                    card,
                    PressLayout.LineRoom(PressLayout.Half(card, width, height, m), 0, End(able, refused: false), m),
                    () => Own(Wide(card, able, refused, width, height, m)),
                    () => Own(Tile(card, able, refused, width, height, m)),
                    m), round])!;
    }

    private static GraphBox? SwitchAt(bool able, double x, double middle) => able ? new GraphBox(x, middle - (Height / 2), Width, Height) : null;

    private static GraphBox? WarningAt(bool refused, double x, double middle) => refused ? new GraphBox(x, middle - (FamilyShape.Icon / 2), FamilyShape.Icon, FamilyShape.Icon) : null;

    private static double SwitchX(double width, PressMeasures m) => width - m.Inset - Width;

    /// <summary>What stands at a line's end: the switch, and the warning sign before it.</summary>
    private static double End(bool able, bool refused) => (able ? Width : 0) + (refused ? FamilyShape.Icon + FamilySpace.S3 : 0);

    /// <summary>Lower than 60: the whole name and the switch, from a tile's width on in Body with the fact between them; a strip says no fact.</summary>
    private static PressPlan? OneLine(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var room = TopLine.Room(width, m.Inset, End(able, refused), m.Bare);
        var middle = Math.Floor(height / 2);

        // [S-21057] A shorter name with the switch would give way to the whole one without it in a larger card: the switch stands where every
        // toggle's whole name does beside it ([S-21068]), else the round form.
        var way = card.Names.Ways[0];
        var plan = width >= PressLayout.TileEnd && height >= CardForms.Row && PressLayout.WholeIn(card, PressStep.Body, room, m)
            ? PressLayout.InLine(way, card.Facts, m.Inset, room, FamilySpace.S3, height, m)
            : PressLayout.WholeIn(card, PressStep.Caption, room, m)
            ? new PressPlan { Rank = way.Rank, Name = new PressText(way.Text, PressStep.Caption, new GraphBox(m.Inset, Math.Floor((height - PressMeasures.Caption) / 2), room, PressMeasures.Caption)) }
            : null;
        return plan is { } line
            ? line with
            {
                Switch = SwitchAt(able, SwitchX(width, m), middle),
                Warning = WarningAt(refused, SwitchX(width, m) - FamilySpace.S3 - FamilyShape.Icon, middle),
            }
            : null;
    }

    /// <summary>[S-21067] Under 100 wide: the switch over its words in the middle, at one place whatever the name; the glyph of one that has no switch stands where it would.</summary>
    private static PressPlan Small(PressCard card, bool able, double width, double height, PressMeasures m)
    {
        var (words, top) = PressLayout.Over(card, Height, SmallGap, width, height, m, steady: true);
        var box = new GraphBox(Math.Floor((width - Width) / 2), top, Width, Height);
        return words with { Mark = able ? null : box, Switch = able ? box : null };
    }

    /// <summary>A tile, everything on its left inset: the name, the brief fact, and the switch under them at the gap; what is left is empty at the foot. Under a whole tile's height as many lines as a small card has, closer.</summary>
    private static PressPlan? Tile(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var whole = height >= PressLayout.TileFrom;
        var (gap, tall) = (whole ? FamilySpace.S3 : SmallGap, able ? Height : 0);
        var lines = Math.Min(2, Math.Floor((height - (2 * PressLayout.Edge) - SmallGap - Height) / PressMeasures.Caption)) * PressMeasures.Caption;
        var top = whole ? m.Inset : Math.Min(m.Inset, Math.Floor((height - SmallGap - Height - lines) / 2));
        var foot = whole ? height - Math.Max(m.Inset, FamilySpace.S1) - (able ? gap + tall : 0) : top + lines;
        if (PressLayout.Under(card, m.Inset, _ => top, width - (2 * m.Inset), foot, m) is not { } words)
        {
            // No label has a place: the switch alone, in the middle.
            return able ? new PressPlan { Switch = SwitchAt(able, Math.Floor((width - Width) / 2), Math.Floor(height / 2)) } : null;
        }

        // One that has no switch says why; where that has no place its glyph stands where the switch would, over the name.
        if (!able && words.Fact is null)
        {
            var (name, over) = PressLayout.Over(card, Height, SmallGap, width, height, m, steady: true);
            return name with { Mark = new GraphBox(m.Inset, over + ((Height - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon) };
        }

        var last = words.Fact?.Box ?? words.Name!.Box;
        var middle = last.Y + last.Height + gap + (Height / 2);
        return words with
        {
            Switch = SwitchAt(able, m.Inset, middle),
            Warning = WarningAt(refused, m.Inset + Width + FamilySpace.S3, middle),
        };
    }

    private static PressPlan? Wide(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var half = PressLayout.Half(card, width, height, m);
        var line = PressLayout.Lined(card, half, m, end: End(able, refused), endHeight: Height);

        // What Windows did is said in words before it is shown by the sign.
        if (refused && line is not { Rung: not null } && PressLayout.Lined(card, half, m, end: Width, endHeight: Height) is { Rung: not null } worded)
        {
            (line, refused) = (worded, false);
        }

        if (line is null)
        {
            return null;
        }

        var middle = CardForms.Middle(CardForms.Head, 0);
        return PressLayout.Rows(
            line with { Switch = SwitchAt(able, SwitchX(half, m), middle), Warning = WarningAt(refused, SwitchX(half, m) - FamilySpace.S3 - FamilyShape.Icon, middle) },
            card.Facts,
            width,
            height,
            m);
    }
}
