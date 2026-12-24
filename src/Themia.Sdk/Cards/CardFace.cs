using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Cards;

/// <summary>[S-21661] Where a text stands in its box.</summary>
public enum CardAlign
{
    Start = 0,
    Middle,
    End,
}

/// <summary>[S-21661] A piece of a card's text: its words on one of the family's steps in one of its colours.</summary>
public readonly record struct CardRun(string Text, TypeStep Step, ColourRole Role = ColourRole.TextPrimary);

/// <summary>[S-21661] One part of a card's face, in the card's own whole DIPs from its top left.</summary>
public abstract record CardPart(GraphBox Box);

/// <summary>[S-21661] A text, its pieces on one baseline; <paramref name="Lines"/> at most, <paramref name="Cut"/> where its room is less than it needs.</summary>
public sealed record CardText(GraphBox Box, IReadOnlyList<CardRun> Runs, CardAlign Align = CardAlign.Start, int Lines = 1, bool Cut = false) : CardPart(Box)
{
    /// <summary>The whole text.</summary>
    public string Text => string.Concat(Runs.Select(r => r.Text));

    /// <summary>The largest step in it.</summary>
    public TypeStep Step => Runs.Select(r => r.Step).MaxBy(s => s.LineHeight)!;

    public bool Equals(CardText? other)
        => other is not null && Box == other.Box && Align == other.Align && Lines == other.Lines && Cut == other.Cut && Runs.SequenceEqual(other.Runs);

    public override int GetHashCode() => HashCode.Combine(Box, Align, Lines, Cut, Text);
}

/// <summary>[S-21661] A glyph as large as its box.</summary>
public sealed record CardGlyph(GraphBox Box, string Glyph, ColourRole Role = ColourRole.TextSecondary) : CardPart(Box);

/// <summary>[S-21661] A bar filled to <paramref name="Share"/> (0..1); <paramref name="Quiet"/>: its fill in the second shade, beside the card's own bar.</summary>
public sealed record CardBar(GraphBox Box, double Share, ColourRole Role = ColourRole.Accent, bool Quiet = false) : CardPart(Box);

/// <summary>[S-21661] A hairline between two parts of a card, along it or down it.</summary>
public sealed record CardRule(GraphBox Box) : CardPart(Box);

/// <summary>[S-21661] A person's initials on their round ground; without any, <paramref name="Glyph"/>.</summary>
public sealed record CardDisc(GraphBox Box, string Initials, string Glyph) : CardPart(Box);

/// <summary>[S-21661] A button: <paramref name="Label"/>, or <paramref name="Glyph"/> with the label as its name. <paramref name="Key"/>: what it does, the view's to run.</summary>
public sealed record CardButton(GraphBox Box, string Key, string Glyph, string Name, bool Worded = false) : CardPart(Box);

/// <summary>[S-21661] The ground a coloured figure brings where the card has none (<see cref="ColourRole.CriticalGround"/>): it lies under a text that stands whole in it.</summary>
public sealed record CardPlate(GraphBox Box, ColourRole Role) : CardPart(Box);

/// <summary>[S-21661] What a card's pure rule draws with: how wide a text is on a step, and the parts it has placed. Pure.</summary>
public sealed class CardFace(Func<string, TypeStep, double> wide)
{
    private readonly List<CardPart> _parts = [];

    public IReadOnlyList<CardPart> Parts => _parts;

    /// <summary>A step's line, whole.</summary>
    public static double Line(TypeStep step) => Math.Ceiling(step.LineHeight);

    /// <summary>Caption in the strong weight: what is read in a card one line of Caption high.</summary>
    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>How wide <paramref name="text"/> is on <paramref name="step"/>.</summary>
    public double Wide(string text, TypeStep step) => text.Length == 0 ? 0 : Math.Ceiling(wide(text, step));

    /// <summary>How wide <paramref name="runs"/> are in one line.</summary>
    public double Wide(IReadOnlyList<CardRun> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);
        return runs.Sum(r => Wide(r.Text, r.Step));
    }

    /// <summary>Whether <paramref name="text"/> is whole on <paramref name="step"/> in <paramref name="room"/>.</summary>
    public bool Fits(string text, TypeStep step, double room) => Wide(text, step) <= room;

    public void Add(CardPart part) => _parts.Add(part);

    /// <summary>One line of <paramref name="runs"/> with its top at <paramref name="y"/>, cut where <paramref name="width"/> is too little; nothing for no words or no room.</summary>
    public void Text(double x, double y, double width, IReadOnlyList<CardRun> runs, CardAlign align = CardAlign.Start)
    {
        ArgumentNullException.ThrowIfNull(runs);
        if (width <= 0 || runs.Count == 0 || runs.All(r => r.Text.Length == 0))
        {
            return;
        }

        _parts.Add(new CardText(new GraphBox(x, y, width, runs.Max(r => Line(r.Step))), runs, align, Cut: Wide(runs) > width));
    }

    /// <inheritdoc cref="Text(double, double, double, IReadOnlyList{CardRun}, CardAlign)"/>
    public void Text(double x, double y, double width, string text, TypeStep step, ColourRole role = ColourRole.TextPrimary, CardAlign align = CardAlign.Start)
        => Text(x, y, width, [new CardRun(text, step, role)], align);
}
