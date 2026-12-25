using Themia.Core.Model;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Widgets;

/// <summary>[S-22800] What a quick toggle's card has to say, for its layout.</summary>
/// <param name="Peers">Every toggle's names in this language: the held sample, so toggles of one size look alike ([S-21068]).</param>
/// <param name="Trouble">Why it cannot be switched, or that Windows refused: said on the card where it has room; none: nothing to say.</param>
public sealed record ToggleCard(PressNames Names, IReadOnlyList<PressNames> Peers, CardFacts Trouble);

/// <summary>[S-22800] What a toggle's layout asks of its text: how wide it is on a step.</summary>
/// <param name="Bare">The card is Transparent: nothing keeps an inset ([S-20055]).</param>
public sealed record ToggleMeasures(Func<string, MeterStep, double> Width, bool Bare = false);

/// <summary>[S-22800] A text of a toggle's card: its words, step and place; always whole.</summary>
/// <param name="AtEnd">It is drawn against its box's end.</param>
public sealed record ToggleText(string Text, MeterStep Step, GraphBox Box, bool Centred = false, int Lines = 1, bool AtEnd = false);

/// <summary>[S-22800] Where everything on a quick toggle's card stands. A part that is null is not drawn.</summary>
public sealed record TogglePlan
{
    /// <summary>What the state fills: the whole card, the button, the switch's track or the light bar.</summary>
    public GraphBox? Lamp { get; init; }

    /// <summary>The lamp is the whole card: it takes the card's corners, and is no part of its own while off.</summary>
    public bool Whole { get; init; }

    /// <summary>[S-22803] The switch's knob, at the end that says the state; the glyph stands on it.</summary>
    public GraphBox? Knob { get; init; }

    public GraphBox? Glyph { get; init; }

    /// <summary>The glyph stands on the lamp or its knob, not on the card.</summary>
    public bool OnLamp { get; init; }

    public ToggleText? Name { get; init; }

    /// <summary>[S-22806] Why it cannot be switched, or that Windows refused.</summary>
    public ToggleText? Trouble { get; init; }

    /// <summary>The hairline under the title.</summary>
    public GraphBox? Line { get; init; }
}

/// <summary>
/// [S-22800]..[S-22806] The quick toggle's four layouts (owner, 2026-12-25, shown five beside the old look: "i like multiple of them, make them into
/// different layouts then: 1, 2, 4, 5"). The box alone picks the form, the steps and the places, never the name or the state (WR-176); a larger card
/// says no more, its lamp fills it (WR-180). Pure.
/// </summary>
public static class ToggleLayout
{
    /// <summary>What a button keeps round its glyph at the least.</summary>
    private const double LeastRoom = 2;

    private const double LeastGlyph = 12;

    /// <summary>Between a switch's knob and its track.</summary>
    private const double KnobGap = 2;

    /// <summary>The least length a switch has: a shorter one is a button.</summary>
    private const double LeastSwitch = 40;

    /// <summary>[S-22804] The light bar's length at the end of a strip's line.</summary>
    private const double StripBar = 48;

    /// <summary>From this height on a name has room over a bar along the foot.</summary>
    private const double LineFrom = 28;

    /// <summary>The length of the button or switch at the end of a line under 60 high: one at every height, so a higher card never takes the name's room.</summary>
    private const double LineLamp = 44;

    /// <summary>The room a title bar's own body has at the least, over and under its lamp.</summary>
    private const double TightEdge = 6;

    /// <summary>The title bar: its height with the hairline, and where its text begins, as the system widgets' ([S-22601]).</summary>
    private static double Bar => CardForms.Row;

    /// <summary>[S-22805] The one margin of a card, by its shorter side: 12, 8 on a small card, 4 on a strip, 2 on the least.</summary>
    public static double Margin(double width, double height)
        => Math.Min(width, height) switch { < 28 => 2, < 44 => FamilySpace.S1, var side when side < CardForms.Of(100) => FamilySpace.S2, _ => FamilySpace.Inset };

    /// <param name="on">Which end the switch's knob stands at.</param>
    public static TogglePlan Of(ToggleCard card, QuickToggleStyle style, bool on, double width, double height, ToggleMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        return style switch
        {
            QuickToggleStyle.Filled => Centred(card, new GraphBox(0, 0, width, height), width, m) with { Lamp = new GraphBox(0, 0, width, height), Whole = true, OnLamp = true },
            QuickToggleStyle.Bar => LightBar(card, width, height, m),
            QuickToggleStyle.Switch => Titled(card, width, height, m, on),
            _ => Titled(card, width, height, m, null),
        };
    }

    // ---- the name ----------------------------------------------------------------------------

    /// <summary>
    /// [S-21068] The step every toggle's name can stand in, whole first: <paramref name="large"/> where each whole name has <paramref name="room"/>,
    /// else <paramref name="small"/> and then <paramref name="least"/> where each has some way to be said. Null: a box without names.
    /// </summary>
    private static (string Text, MeterStep Step)? Say(ToggleCard card, double room, MeterStep large, MeterStep small, MeterStep? least, ToggleMeasures m)
    {
        if (card.Peers.All(p => m.Width(p.Ways[0].Text, large) <= room))
        {
            return (card.Names.Ways[0].Text, large);
        }

        foreach (var step in new[] { small, least }.OfType<MeterStep>())
        {
            if (card.Peers.All(p => p.Ways.Any(w => m.Width(w.Text, step) <= room)))
            {
                // The first way that is whole in the larger of the small steps too: a larger box never says less.
                var way = card.Names.Ways.FirstOrDefault(w => m.Width(w.Text, small) <= room) ?? card.Names.Ways.First(w => m.Width(w.Text, step) <= room);
                return (way.Text, step);
            }
        }

        return null;
    }

    /// <summary>[S-22806] The longest wording of the trouble that has a place, in Caption on up to <paramref name="lines"/> lines.</summary>
    private static (string Text, int Lines)? Why(ToggleCard card, double room, int lines, ToggleMeasures m)
    {
        double Wide(string text) => m.Width(text, MeterStep.Caption);
        foreach (var words in card.Trouble.Words)
        {
            if (lines >= 1 && words.In(room, Wide) is { } whole)
            {
                return (whole, 1);
            }

            if (lines >= 2 && PressMeasures.Broken(words.Text, room, Wide) is { } broken)
            {
                return (broken, 2);
            }
        }

        return null;
    }

    // ---- icon and name in the middle -----------------------------------------------------------

    /// <summary>
    /// [S-22801] [S-22804] The glyph and the name as one object in the middle of <paramref name="room"/>: one over the other, on a low card beside
    /// each other, the glyph alone where no size of name has room.
    /// </summary>
    private static TogglePlan Centred(ToggleCard card, GraphBox room, double width, ToggleMeasures m)
    {
        var glyph = GlyphIn(room.Width, room.Height, 130);
        var beside = Beside();
        return (room.Height < CardForms.Of(64) ? beside ?? Over() : Over() ?? beside) ?? new TogglePlan { Glyph = Square(room, glyph) };

        TogglePlan? Beside()
        {
            var side = width < CardForms.Of(100) ? FamilySpace.S1 : FamilySpace.S2;
            var free = room.Width - (2 * side) - glyph - FamilySpace.S2;
            if (Say(card, free, MeterStep.Body, MeterStep.Caption, null, m) is not { } name || room.Height < MeterSteps.Line(name.Step))
            {
                return null;
            }

            var said = Math.Ceiling(m.Width(name.Text, name.Step));
            var tall = MeterSteps.Line(name.Step);
            var why = Why(card, free, (int)Math.Floor((room.Height - tall) / MeterSteps.Line(MeterStep.Caption)), m);
            var under = why is { } w ? w.Lines * MeterSteps.Line(MeterStep.Caption) : 0;
            var wide = Math.Max(said, why is { } y ? Math.Ceiling(Widest(y.Text, m)) : 0);
            var x = room.X + Math.Floor((room.Width - glyph - FamilySpace.S2 - wide) / 2);
            var top = room.Y + Math.Floor((room.Height - tall - under) / 2);
            var text = x + glyph + FamilySpace.S2;
            return new TogglePlan
            {
                Glyph = new GraphBox(x, room.Y + Math.Floor((room.Height - glyph) / 2), glyph, glyph),
                Name = new ToggleText(name.Text, name.Step, new GraphBox(text, top, wide, tall)),
                Trouble = why is { } s ? new ToggleText(s.Text, MeterStep.Caption, new GraphBox(text, top + tall, wide, under), Lines: s.Lines) : null,
            };
        }

        TogglePlan? Over()
        {
            var side = width < CardForms.Of(100) ? FamilySpace.S1 : FamilySpace.S2;
            var gap = room.Height < CardForms.Of(56) ? FamilySpace.S1 : FamilySpace.S2;
            var free = room.Width - (2 * side);
            if (Say(card, free, MeterStep.Body, MeterStep.Caption, MeterStep.Least, m) is not { } name)
            {
                return null;
            }

            var tall = MeterSteps.Line(name.Step);
            var over = room.Height - glyph - gap - tall;
            if (over < 2 * LeastRoom)
            {
                return null;
            }

            var why = Why(card, free, (int)Math.Floor((over - (2 * LeastRoom)) / MeterSteps.Line(MeterStep.Caption)), m);
            var under = why is { } w ? w.Lines * MeterSteps.Line(MeterStep.Caption) : 0;
            var top = room.Y + Math.Floor((over - under) / 2);
            return new TogglePlan
            {
                Glyph = new GraphBox(room.X + Math.Floor((room.Width - glyph) / 2), top, glyph, glyph),
                Name = new ToggleText(name.Text, name.Step, new GraphBox(room.X + side, top + glyph + gap, free, tall), Centred: true),
                Trouble = why is { } s ? new ToggleText(s.Text, MeterStep.Caption, new GraphBox(room.X + side, top + glyph + gap + tall, free, under), Centred: true, Lines: s.Lines) : null,
            };
        }
    }

    /// <summary>[S-22804] The light bar: the glyph and the name over a thick bar along the foot; on a strip the bar at the end of their line.</summary>
    private static TogglePlan LightBar(ToggleCard card, double width, double height, ToggleMeasures m)
    {
        var margin = Margin(width, height);
        var side = m.Bare ? 0 : margin;
        if (height < 44 && width >= CardForms.Narrow)
        {
            var inset = CardForms.Side(m.Bare);
            var x = inset + FamilyShape.Icon + FamilySpace.S2;
            var room = width - x - FamilySpace.S3 - StripBar - inset;

            // Over a bar along the foot a name has the whole width: the line stands only where it says every name as whole, or is too low for that.
            var stands = height < LineFrom || card.Peers.All(p => m.Width(p.Ways[0].Text, MeterStep.Caption) <= room);
            if (stands && Say(card, room, MeterStep.Body, MeterStep.Caption, null, m) is { } name && height >= MeterSteps.Line(name.Step))
            {
                var why = AtEnd(card, x + m.Width(name.Text, name.Step), width - inset, height, m);
                return new TogglePlan
                {
                    Trouble = why,
                    Glyph = new GraphBox(inset, Math.Floor((height - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon),
                    Name = new ToggleText(name.Text, name.Step, Beside(why, x, room, height, name.Step)),
                    Lamp = why is not null ? null : new GraphBox(width - inset - StripBar, Math.Floor((height - FamilySpace.S2) / 2), StripBar, FamilySpace.S2),
                };
            }
        }

        var thick = margin switch { <= 2 => 3, FamilySpace.S1 => 4, _ => margin };
        var top = height - (m.Bare ? 0 : margin) - thick;
        return Centred(card, new GraphBox(0, 0, width, top), width, m) with { Lamp = new GraphBox(side, top, width - (2 * side), thick) };
    }

    // ---- the title bar and the button or switch ------------------------------------------------

    /// <summary>
    /// [S-22802] [S-22803] The system widgets' title bar with the name, and the button or the switch filling what is under it to one margin all round; on
    /// a lower card the name at the left and the lamp at the end; on one too small for a name the lamp alone.
    /// </summary>
    private static TogglePlan Titled(ToggleCard card, double width, double height, ToggleMeasures m, bool? knob)
    {
        var margin = Margin(width, height);
        var inset = CardForms.Side(m.Bare);
        if (width >= CardForms.Narrow && height >= CardForms.Of(80))
        {
            return Headed(margin);
        }

        if (width >= CardForms.Narrow)
        {
            var end = m.Bare ? 0 : height < 44 ? FamilySpace.S2 : margin;
            var tall = height - (2 * (m.Bare ? 0 : margin));
            var wide = height < CardForms.Head ? LineLamp : Math.Round(tall * 1.25);
            var room = width - inset - FamilySpace.S2 - wide - end;

            // From 60 high there is a title bar to go to: the line stands only where it says every name as whole as that does.
            var stands = height < CardForms.Head || card.Peers.All(p => m.Width(p.Ways[0].Text, MeterStep.CaptionStrong) <= room);
            if (stands && Say(card, room, MeterStep.BodyStrong, MeterStep.CaptionStrong, null, m) is { } name && height >= MeterSteps.Line(name.Step))
            {
                var why = AtEnd(card, inset + m.Width(name.Text, name.Step), width - inset, height, m);
                return (why is not null ? new TogglePlan { Trouble = why } : Lamp(new GraphBox(width - end - wide, Math.Floor((height - tall) / 2), wide, tall), why: false)) with
                {
                    Name = new ToggleText(name.Text, name.Step, Beside(why, inset, room, height, name.Step)),
                };
            }

            if (height >= CardForms.Head)
            {
                return Headed(TightEdge);
            }
        }

        var alone = m.Bare ? 0 : margin;
        return Lamp(new GraphBox(alone, alone, width - (2 * alone), height - (2 * alone)), why: true);

        TogglePlan Headed(double edge)
        {
            var side = m.Bare ? 0 : edge;
            var foot = m.Bare ? 0 : edge;
            var body = new GraphBox(side, Bar + edge, width - (2 * side), height - Bar - edge - foot);
            var name = Say(card, width - (2 * inset), MeterStep.BodyStrong, MeterStep.CaptionStrong, MeterStep.Least, m);
            return Lamp(body, why: true) with
            {
                Line = new GraphBox(inset, Bar - 1, width - (2 * inset), 1),
                Name = name is { } said
                    ? new ToggleText(said.Text, said.Step, new GraphBox(inset, Math.Floor((Bar - 1 - MeterSteps.Line(said.Step)) / 2) + 1, width - (2 * inset), MeterSteps.Line(said.Step)))
                    : null,
            };
        }

        TogglePlan Lamp(GraphBox box, bool why)
        {
            if (why && Why(card, box.Width - (2 * FamilySpace.S1), (int)Math.Floor(box.Height / MeterSteps.Line(MeterStep.Caption)), m) is { } words)
            {
                // [S-22608]'s rule: why there is nothing to press is said in its place.
                var tall = words.Lines * MeterSteps.Line(MeterStep.Caption);
                return new TogglePlan
                {
                    Lamp = box,
                    Trouble = new ToggleText(words.Text, MeterStep.Caption, new GraphBox(box.X + FamilySpace.S1, box.Y + Math.Floor((box.Height - tall) / 2), box.Width - (2 * FamilySpace.S1), tall), Centred: true, Lines: words.Lines),
                };
            }

            if (knob is not { } on || Math.Max(box.Width, box.Height) < LeastSwitch)
            {
                return new TogglePlan { Lamp = box, Glyph = Square(box, GlyphIn(box.Width, box.Height, 100)), OnLamp = true };
            }

            // Along the longer side: to the right is on, and up is on.
            var (wide, high) = (box.Width - (2 * KnobGap), box.Height - (2 * KnobGap));
            GraphBox at;
            if (box.Height > box.Width)
            {
                var half = Math.Floor(high / 2);
                at = new GraphBox(box.X + KnobGap, on ? box.Y + KnobGap : box.Y + box.Height - KnobGap - half, wide, half);
            }
            else
            {
                var half = Math.Floor(wide / 2);
                at = new GraphBox(on ? box.X + box.Width - KnobGap - half : box.X + KnobGap, box.Y + KnobGap, half, high);
            }

            return new TogglePlan { Lamp = box, Knob = at, Glyph = Square(at, GlyphIn(at.Width, at.Height, 100)), OnLamp = true };
        }
    }

    /// <summary>[S-22806] The trouble on one line at a low card's end, in the lamp's place; null: none, or no wording has room after the name.</summary>
    private static ToggleText? AtEnd(ToggleCard card, double from, double to, double height, ToggleMeasures m)
    {
        var x = Math.Ceiling(from) + FamilySpace.S3;
        return Why(card, to - x, 1, m) is { } why
            ? new ToggleText(why.Text, MeterStep.Caption, new GraphBox(x, Math.Floor((height - MeterSteps.Line(MeterStep.Caption)) / 2), to - x, MeterSteps.Line(MeterStep.Caption)), AtEnd: true)
            : null;
    }

    /// <summary>A name's box on a low card's line: the names' room, or up to the trouble at the line's end.</summary>
    private static GraphBox Beside(ToggleText? why, double x, double room, double height, MeterStep step)
        => new(x, Math.Floor((height - MeterSteps.Line(step)) / 2), why is null ? room : why.Box.X - FamilySpace.S3 - x, MeterSteps.Line(step));

    /// <summary>[S-22805] The glyph: 16, 32 where both sides have <paramref name="large"/>, and smaller only in a box under its own, not under 12 while that has room.</summary>
    private static double GlyphIn(double width, double height, double large)
    {
        var least = Math.Floor(Math.Min(width, height));
        return least >= CardForms.Of(large) ? FamilyShape.IconLarge : Math.Max(1, Math.Min(FamilyShape.Icon, Math.Max(least - (2 * LeastRoom), Math.Min(LeastGlyph, least - LeastRoom))));
    }

    private static GraphBox Square(GraphBox room, double side)
        => new(room.X + Math.Floor((room.Width - side) / 2), room.Y + Math.Floor((room.Height - side) / 2), side, side);

    private static double Widest(string text, ToggleMeasures m) => text.Split('\n').Max(l => m.Width(l, MeterStep.Caption));
}
