using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21055] The one arrangement of a quick toggle's Switch style: the name, one fact, Windows' own switch at the end; no glyph. A
/// card too small for the switch is the Round style's (<see cref="PressLayout"/>). The lines, steps and rows are the same as
/// there. Pure.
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
        if (form == CardForm.Strip || width < 60 || (refused && width < CardForms.Narrow))
        {
            return PressLayout.Of(card, width, height, m);
        }

        var end = (able ? Width : 0) + (refused ? FamilyShape.Icon + FamilySpace.S3 : 0);
        var plan = form switch
        {
            CardForm.Line => OneLine(card, able, refused, end, width, height, m),
            CardForm.Stack => Stack(card, able, width, height, m),
            CardForm.Block => Tile(card, able, refused, width, height, m),
            _ => Wide(card, able, refused, end, width, height, m) ?? (refused ? null : Stack(card, able, width, height, m)),
        };
        return plan ?? PressLayout.Of(card, width, height, m);
    }

    private static GraphBox? SwitchAt(bool able, double x, double middle) => able ? new GraphBox(x, middle - (Height / 2), Width, Height) : null;

    private static GraphBox? WarningAt(bool refused, double x, double middle) => refused ? new GraphBox(x, middle - (FamilyShape.Icon / 2), FamilyShape.Icon, FamilyShape.Icon) : null;

    private static double SwitchX(double width, PressMeasures m) => width - m.Inset - Width;

    private static PressPlan? OneLine(PressCard card, bool able, bool refused, double end, double width, double height, PressMeasures m)
    {
        var room = TopLine.Room(width, m.Inset, end, m.Bare);
        if (m.First(PressStep.Body, room, card.Names.Name, card.Names.Small) is not { } name)
        {
            return null;
        }

        var said = m.Width(name, PressStep.Body);
        var fact = card.Facts.Short;
        var wide = fact.Length > 0 ? m.Width(fact, PressStep.Caption) : 0;
        var middle = Math.Floor(height / 2);
        return new PressPlan
        {
            Name = new PressText(name, PressStep.Body, new GraphBox(m.Inset, Math.Floor((height - PressMeasures.Body) / 2), said, PressMeasures.Body)),
            Fact = wide > 0 && said + FamilySpace.S3 + wide <= room
                ? new PressText(fact, PressStep.Caption, new GraphBox(m.Inset + room - wide, Math.Floor((height - PressMeasures.Caption) / 2), wide, PressMeasures.Caption))
                : null,
            Switch = SwitchAt(able, SwitchX(width, m), middle),
            Warning = WarningAt(refused, SwitchX(width, m) - FamilySpace.S3 - FamilyShape.Icon, middle),
        };
    }

    private static PressPlan Stack(PressCard card, bool able, double width, double height, PressMeasures m)
    {
        const double Gap = 6;
        var name = m.First(PressStep.Caption, width - 6, card.Names.Name, card.Names.Small);
        var (wide, tall) = able ? (Width, Height) : (FamilyShape.Icon, FamilyShape.Icon);
        var y = Math.Floor((height - tall - (name is null ? 0 : Gap + PressMeasures.Caption)) / 2);
        var box = new GraphBox(Math.Floor((width - wide) / 2), y, wide, tall);
        return new PressPlan
        {
            Mark = able ? null : box,
            Switch = able ? box : null,
            Name = name is null ? null : new PressText(name, PressStep.Caption, new GraphBox(0, y + tall + Gap, width, PressMeasures.Caption), Centred: true),
        };
    }

    private static PressPlan Tile(PressCard card, bool able, bool refused, double width, double height, PressMeasures m)
    {
        var (inset, room) = (m.Inset, width - (2 * m.Inset));
        var name = m.First(PressStep.CaptionStrong, room, card.Names.Name, card.Names.Small);
        var top = height - inset - Height;
        var fact = card.Facts.Short;
        var under = inset + PressMeasures.Caption;
        return new PressPlan
        {
            Name = new PressText(name ?? card.Names.Name, PressStep.CaptionStrong, new GraphBox(inset, inset, room, PressMeasures.Caption), Whole: name is not null),
            Fact = fact.Length == 0 || under + PressMeasures.Caption > top ? null
                : new PressText(fact, PressStep.Caption, new GraphBox(inset, under, room, PressMeasures.Caption), Whole: m.Width(fact, PressStep.Caption) <= room),
            Switch = SwitchAt(able, inset, top + (Height / 2)),
            Warning = WarningAt(refused, inset + Width + FamilySpace.S3, top + (Height / 2)),
        };
    }

    private static PressPlan? Wide(PressCard card, bool able, bool refused, double end, double width, double height, PressMeasures m)
    {
        var half = width >= CardForms.Wide && card.Facts.Rows.Count > 0 ? CardForms.Halves(width, height).Left.Width : width;
        if (PressLayout.Lined(card.Names, null, card.Facts, half, width, m, end: end, endHeight: Height) is not { } line)
        {
            return null;
        }

        // What Windows did is said in words before it is shown by the sign.
        if (refused && line.Fact is null && PressLayout.Lined(card.Names, null, card.Facts, half, width, m, end: Width, endHeight: Height) is { Fact: not null } worded)
        {
            (line, refused) = (worded, false);
        }

        var middle = CardForms.Middle(CardForms.Head, 0);
        var plan = new PressPlan
        {
            Name = line.Name,
            Fact = line.Fact,
            Switch = SwitchAt(able, SwitchX(half, m), middle),
            Warning = WarningAt(refused, SwitchX(half, m) - FamilySpace.S3 - FamilyShape.Icon, middle),
        };
        return PressLayout.Rows(plan, card.Facts, width, height, m);
    }
}
