using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21050] The two steps a pressed card writes in, and [S-21068] the least form of the smaller one.</summary>
public enum PressStep
{
    Caption,
    Body,

    /// <summary>9, the least a text is drawn (<see cref="ScaleFloor.Text"/>), on the Caption's line.</summary>
    Least,
}

/// <summary>[S-21050] A text of a pressed card: its words, step and place; always whole. <paramref name="Lines"/> 2: broken between two words.</summary>
public sealed record PressText(string Text, PressStep Step, GraphBox Box, bool Centred = false, int Lines = 1);

/// <summary>[S-21057] One way to say what a pressed card is.</summary>
/// <param name="Rank">How much it says: 0 all of it, more the less it does. A larger card never says one of a higher rank.</param>
/// <param name="Tail">The rest of it on a line of its own under it (armed: "Click again", "to shut down"); such a way stands only with it.</param>
/// <param name="Brief">The first of its rank where a tile or a low card says it ("Display off").</param>
public sealed record PressName(string Text, int Rank = 0, string? Tail = null, bool Brief = false);

/// <summary>[S-21057] The ways to say what a pressed card is, the one that says most first: which one is drawn is measured.</summary>
public sealed record PressNames(IReadOnlyList<PressName> Ways)
{
    /// <summary>A name, and the shorter one a box takes that the whole one does not fit ("Quiet"); null: none.</summary>
    public PressNames(string name, string? small = null)
        : this(small is null ? [new PressName(name)] : [new PressName(name), new PressName(small, 1)])
    {
    }

    /// <summary>The ways in the order a tile and a low card take them.</summary>
    public IEnumerable<PressName> BriefFirst => Ways.OrderBy(w => w.Rank).ThenBy(w => w.Brief ? 0 : 1);
}

/// <summary>[S-21050] What a pressed card holds, for its layout.</summary>
/// <param name="Disc">The glyph stands in a round button (a toggle), not bare (a power button).</param>
/// <param name="WordFirst">[S-21061] A box too low for glyph and name says the name (a power button at rest) rather than the glyph.</param>
/// <param name="Runs">[S-21065] A line runs out at its foot (an armed power button).</param>
public sealed record PressCard(PressNames Names, CardFacts Facts, bool Disc, bool WordFirst = false, bool Runs = false)
{
    /// <summary>
    /// [S-21068] The names every card of the kind can have in this language: the held sample that says whether a box has a label and in which size, so
    /// cards of one size look alike. Its own alone where nothing says so.
    /// </summary>
    public IReadOnlyList<PressNames> Peers { get; init; } = [Names];
}

/// <summary>[S-21050] What a pressed card's layout asks of the text: how wide a text is on a step, and its line's height.</summary>
/// <param name="Bare">The card is Transparent: nothing keeps an inset ([S-20055]).</param>
public sealed record PressMeasures(Func<string, PressStep, double> Width, bool Bare = false)
{
    public double Inset => CardForms.Side(Bare);

    /// <summary>The family's step a text is drawn in.</summary>
    public static TypeStep StepOf(PressStep step)
    {
        var caption = FamilyType.Caption;
        return step switch
        {
            PressStep.Body => FamilyType.Body,
            PressStep.Least => caption with { FontSize = caption.FontSize * ScaleFloor.Text / FamilyType.CaptionSize },
            _ => caption,
        };
    }

    /// <summary>The Caption line's height at the user's text size.</summary>
    public static double Caption => Math.Ceiling(FamilyType.Caption.LineHeight);

    /// <summary>The Body line's height at the user's text size.</summary>
    public static double Body => Math.Ceiling(FamilyType.Body.LineHeight);

    /// <summary>
    /// The first of <paramref name="facts"/>' wordings from <paramref name="from"/> on that has a place in <paramref name="room"/>, as it is
    /// drawn, on up to <paramref name="lines"/> lines.
    /// </summary>
    public (string Text, int Lines, int Rung)? Say(CardFacts facts, int from, double room, int lines = 1)
    {
        ArgumentNullException.ThrowIfNull(facts);
        for (var i = from; i < facts.Words.Count; i++)
        {
            var words = facts.Words[i];
            if (words.In(room, t => Width(t, PressStep.Caption)) is { } whole)
            {
                return (whole, 1, i);
            }

            if (lines > 1 && Broken(words.Held, room) is not null && Broken(words.Text, room) is { } broken)
            {
                return (broken, 2, i);
            }
        }

        return null;
    }

    /// <summary><paramref name="text"/> in Caption on two lines, broken at the space that leaves the wider one least; null where one of them is wider than the room.</summary>
    public string? Broken(string text, double room)
    {
        ArgumentNullException.ThrowIfNull(text);
        string? best = null;
        var least = double.PositiveInfinity;
        for (var at = text.IndexOf(' ', StringComparison.Ordinal); at > 0; at = text.IndexOf(' ', at + 1))
        {
            var wide = Math.Max(Width(text[..at], PressStep.Caption), Width(text[(at + 1)..], PressStep.Caption));
            if (wide <= room && wide < least)
            {
                (best, least) = (text[..at] + "\n" + text[(at + 1)..], wide);
            }
        }

        return best;
    }

    public bool Fits(string text, PressStep step, double room) => Width(text, step) <= room;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<IReadOnlyList<PressNames>, HeldLabels> _held = new();

    /// <summary>[S-21068] The room the labels of <paramref name="peers"/> need, measured once.</summary>
    internal HeldLabels Held(IReadOnlyList<PressNames> peers) => _held.GetOrAdd(peers, all =>
    {
        double Line(PressName way) => way.Tail is null ? Width(way.Text, PressStep.Caption) : double.PositiveInfinity;
        double Two(PressName way) => way.Tail is { } tail ? Math.Max(Width(way.Text, PressStep.Caption), Width(tail, PressStep.Caption))
            : Broken(way.Text, double.PositiveInfinity) is { } broken ? broken.Split('\n').Max(l => Width(l, PressStep.Caption)) : double.PositiveInfinity;
        double Most(Func<PressName, double> room) => all.Max(p => p.Ways.Min(room));
        return new HeldLabels(
            Most(Line),
            Most(w => Math.Min(Line(w), Two(w))),
            Most(w => w.Tail is null ? Width(w.Text, PressStep.Least) : double.PositiveInfinity),
            all.Max(p => Width(p.Ways[0].Text, PressStep.Caption)),
            all.Max(p => Width(p.Ways[0].Text, PressStep.Body)));
    });
}

/// <summary>[S-21068] The least room in which every label of a kind stands: some way to say it on one line of Caption, or on up to two; on one of the least form; whole in Caption and in Body.</summary>
internal readonly record struct HeldLabels(double Line, double TwoLines, double Least, double Whole, double Body);

/// <summary>[S-21050] Where everything on a pressed card stands. A part that is null is not drawn.</summary>
public sealed record PressPlan
{
    /// <summary>The glyph's box: the round button's, or for a bare glyph the box it is centred in.</summary>
    public GraphBox? Mark { get; init; }

    public PressText? Name { get; init; }

    public PressText? Fact { get; init; }

    /// <summary>Windows' own switch (the Switch style).</summary>
    public GraphBox? Switch { get; init; }

    /// <summary>The warning sign beside the switch after a refusal.</summary>
    public GraphBox? Warning { get; init; }

    /// <summary>The rows' box, the card's (or a half's) whole width: they keep their own sides. Its rows are <see cref="RowsShown"/>.</summary>
    public GraphBox? Rows { get; init; }

    public IReadOnlyList<FactRow> RowsShown { get; init; } = [];

    /// <summary>[S-21065] The line that runs out.</summary>
    public GraphBox? Run { get; init; }

    /// <summary>[S-21057] How much the name says (<see cref="PressName.Rank"/>).</summary>
    public int Rank { get; init; } = int.MaxValue;

    /// <summary>[S-21056] Which wording of the card's fact stands (<see cref="CardFacts.Words"/>); null: none, or a name's tail in its place.</summary>
    public int? Rung { get; init; }

    /// <summary>
    /// [S-21051] The one of <paramref name="plans"/> that says the most, the first of equals: the name before all, then the switch, a fact, the
    /// rows, the longer wording; a name's tail counts as a fact. Every form is asked in every box it can stand in, so a larger card is never the lesser one.
    /// </summary>
    internal static PressPlan? Most(IEnumerable<PressPlan?> plans)
    {
        PressPlan? best = null;
        foreach (var plan in plans)
        {
            if (plan is not null && (best is null || plan.Says.CompareTo(best.Says) > 0))
            {
                best = plan;
            }
        }

        return best;
    }

    private (int Name, bool Switch, bool Fact, int Rows, int Wording) Says => (-Rank, Switch is not null, Fact is not null, RowsShown.Count, -(Rung ?? 0));
}
