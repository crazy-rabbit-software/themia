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

    /// <summary>The plan of <paramref name="card"/>.</summary>
    /// <param name="able">Whether it has a switch at all: none where the setting cannot be switched.</param>
    /// <param name="refused">Whether Windows refused the last click: the warning sign stands beside the switch.</param>
    public static PressPlan Of(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var form = CardForms.For(width, height, BlockReach.Tile);
        var round = PressLayout.Of(card, width, height, m);
        if (form == CardForm.Strip || width < CardForms.Head || (refused && width < CardForms.Narrow))
        {
            return round;
        }

        // Refused, the switch stands only with what Windows did beside it: until then the round form says it, its glyph the warning sign.
        PressPlan? Own(PressPlan? plan) => refused && plan is not { Rung: not null } ? null : plan;
        var stack = refused || form == CardForm.Line ? null : Stack(card, able, width, height, m);
        return PressPlan.Most(form switch
        {
            CardForm.Line => [Own(OneLine(card, able, refused, width, height, m)), round],
            CardForm.Stack => [stack, round],
            CardForm.Block => [Own(Tile(card, able, refused, width, height, m)), stack, round],
            _ => [Own(Wide(card, able, refused, width, height, m)), PressLayout.IsTall(height) ? Own(Tile(card, able, refused, width, height, m)) : null, stack, round],
        })!;
    }

    private static GraphBox? SwitchAt(bool able, double x, double middle) => able ? new GraphBox(x, middle - (Height / 2), Width, Height) : null;

    private static GraphBox? WarningAt(bool refused, double x, double middle) => refused ? new GraphBox(x, middle - (FamilyShape.Icon / 2), FamilyShape.Icon, FamilyShape.Icon) : null;

    private static double SwitchX(double width, PressMeasures m) => width - m.Inset - Width;

    /// <summary>What stands at a line's end: the switch, and the warning sign before it.</summary>
    private static double End(bool able, bool refused) => (able ? Width : 0) + (refused ? FamilyShape.Icon + FamilySpace.S3 : 0);

    private static PressPlan? OneLine(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var room = TopLine.Room(width, m.Inset, End(able, refused), m.Bare);
        var middle = Math.Floor(height / 2);
        
        // [S-21057] A shorter name with the switch would give way to the whole one without it in a larger card: the whole one or the round form.
        return PressPlan.Most(card.Names.Ways.Where(way => way.Rank == 0).Select(way => PressLayout.InLine(way, card.Facts, m.Inset, room, FamilySpace.S3, height, m) is { } line
            ? line with
            {
                Switch = SwitchAt(able, SwitchX(width, m), middle),
                Warning = WarningAt(refused, SwitchX(width, m) - FamilySpace.S3 - FamilyShape.Icon, middle),
            }
            : null));
    }

    private static PressPlan? Stack(PressCard card, bool able, double width, double height, PressMeasures m)
    {
        const double Gap = 6;
        var (wide, tall) = able ? (Width, Height) : (FamilyShape.Icon, FamilyShape.Icon);
        if (PressLayout.Centred(card, tall, Gap, width, height, m, Tile(card, able, false, Math.Max(width, CardForms.Narrow), Math.Max(height, PressLayout.TileFrom), m)) is not var (words, top))
        {
            return null;
        }

        var box = new GraphBox(Math.Floor((width - wide) / 2), top, wide, tall);
        return words with { Mark = able ? null : box, Switch = able ? box : null };
    }

    /// <summary>A tile, everything on its left inset: the name, the brief fact, and the switch under them at the gap; what is left is empty at the foot.</summary>
    private static PressPlan? Tile(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var under = able ? FamilySpace.S3 + Height : 0;
        if (PressLayout.Words(card, m.Inset, _ => m.Inset, width - (2 * m.Inset), height - Math.Max(m.Inset, FamilySpace.S1) - under, m) is not { } words)
        {
            return null;
        }

        var last = words.Fact?.Box ?? words.Name!.Box;
        var middle = last.Y + last.Height + FamilySpace.S3 + (Height / 2);
        return words with
        {
            Switch = SwitchAt(able, m.Inset, middle),
            Warning = WarningAt(refused, m.Inset + Width + FamilySpace.S3, middle),
        };
    }

    private static PressPlan? Wide(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var half = PressLayout.Half(card, width, height, m);
        var line = PressLayout.Lined(card, half, width, m, end: End(able, refused), endHeight: Height);

        // What Windows did is said in words before it is shown by the sign.
        if (refused && line is not { Rung: not null } && PressLayout.Lined(card, half, width, m, end: Width, endHeight: Height) is { Rung: not null } worded)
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
