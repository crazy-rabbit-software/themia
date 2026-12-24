using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Facts;

/// <summary>[S-21960] How wide a text is on a step, whole: every "if it fits" of the card asks it.</summary>
public delegate double FactMeasure(string text, TypeStep step);

/// <summary>[S-21960] What a placed part says of the card.</summary>
public enum FactSpot
{
    Name,
    Figure,
    Note,
    Context,
    Picture,
    Rows,
    Causes,
    Graph,
}

/// <summary>[S-21960] A part of the card where the plan stands it, in whole DIPs from the card's top left.</summary>
public abstract record FactPart(FactSpot Spot, GraphBox Box);

/// <summary>A stretch of a line in one step and colour.</summary>
public readonly record struct FactRun(string Text, TypeStep Step, ColourRole Role);

/// <summary>One line of text, its runs on one baseline; its box is as wide as it is.</summary>
public sealed record FactText(FactSpot Spot, GraphBox Box, IReadOnlyList<FactRun> Runs) : FactPart(Spot, Box)
{
    public string Text => string.Concat(Runs.Select(r => r.Text));
}

/// <summary>A filled bar, mark or dot.</summary>
public sealed record FactShape(FactSpot Spot, GraphBox Box, ColourRole Role, double Radius = 0) : FactPart(Spot, Box);

/// <summary>A dashed hairline across.</summary>
public sealed record FactDash(FactSpot Spot, GraphBox Box) : FactPart(Spot, Box);

public sealed record FactGlyph(FactSpot Spot, GraphBox Box, string Glyph, ColourRole Role) : FactPart(Spot, Box);

public sealed record FactMoon(FactSpot Spot, GraphBox Box, double Phase, bool Southern) : FactPart(Spot, Box);

/// <summary>The bare line of the newest readings, <paramref name="Top"/> its box's top.</summary>
public sealed record FactSpark(FactSpot Spot, GraphBox Box, IReadOnlyList<double> Values, double Top) : FactPart(Spot, Box);

/// <summary>Rows of 30; the box holds their own sides.</summary>
public sealed record FactRowsPart(FactSpot Spot, GraphBox Box, IReadOnlyList<FactLine> Lines) : FactPart(Spot, Box);

/// <summary>A history's plot, its peak marked where a line over it names that.</summary>
public sealed record FactPlot(FactSpot Spot, GraphBox Box, MeterPlot Plot, bool Marked) : FactPart(Spot, Box);

/// <summary>A forecast's or a year's curve; a bare one has no axis and no words.</summary>
public sealed record FactCurve(FactSpot Spot, GraphBox Box, FactCourse Course, bool Bare, double Inset) : FactPart(Spot, Box);

/// <summary>[S-21970] The gauge's arc, filled to <paramref name="Share"/>, with a mark inside it at each level.</summary>
public sealed record FactArc(FactSpot Spot, GraphBox Box, double? Share, ColourRole Role, IReadOnlyList<double> Marks) : FactPart(Spot, Box);

/// <summary>[S-21971] What a box of this size may show at most, so what a view asks its feeds for: nothing a card this small never says.</summary>
/// <param name="Context">A second line, or the context of the one line: the fact's neighbours in words.</param>
/// <param name="Rows">Partner facts: from the first box whose figure keeps their place.</param>
/// <param name="Causes">What the fact comes from (the processes, the other drives).</param>
/// <param name="Graph">Its own history or forecast.</param>
/// <param name="Other">A graph of another reading, or the year's.</param>
/// <param name="Wide">The longer time a graph from 560 wide has room for.</param>
public readonly record struct FactReach(bool Context, bool Rows, bool Causes, bool Graph, bool Other, bool Wide)
{
    /// <summary>What a card <paramref name="width"/> by <paramref name="height"/> of <paramref name="kind"/> may show.</summary>
    public static FactReach Of(FactClass kind, double width, double height)
    {
        double G(double length) => Cards.CardForms.Of(length);
        var body = width >= G(100) && height >= G(88);
        var live = kind != FactClass.Constant;
        return new FactReach(
            Context: width >= G(60) && (height >= G(50) || width >= G(260)),
            Rows: body,
            Causes: body && height >= (width >= G(560) ? G(95) : G(142)),
            Graph: live && body,
            Other: live && body && height >= G(200),
            Wide: width >= G(560));
    }
}

/// <summary>[S-21960] The card laid in its box: the parts that stand, and nothing else.</summary>
public sealed record FactPlan(IReadOnlyList<FactPart> Parts)
{
    public bool Shows(FactSpot spot) => Parts.Any(p => p.Spot == spot);
}
