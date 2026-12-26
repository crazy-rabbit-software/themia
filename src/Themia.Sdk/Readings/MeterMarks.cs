using Themia.Core.Model;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>One thing a <see cref="MeterMarks"/> draws, in its box from the field's top left corner.</summary>
public abstract record MeterMark(GraphBox Box)
{
    /// <summary>[S-24531] What of the kind's things it is drawn of, by what the kind calls that (a day), for the links; null: of none, it never steps back.</summary>
    public string? Of { get; init; }
}

/// <summary>A filled box: a bar, a square, a dot (a radius of half its side).</summary>
/// <param name="Strength">Its opacity on its card.</param>
public sealed record MeterFill(GraphBox Box, ColourRole Role, double Strength = 1, double Radius = 0) : MeterMark(Box)
{
    /// <summary>[S-22691] The data's own colour (<c>#RRGGBB</c>) in place of the role's; null: the role's.</summary>
    public string? Colour { get; init; }
}

/// <summary>A stretch of the gauge's band, from <paramref name="From"/> to <paramref name="To"/> of its length; round where it is the band's own end.</summary>
public sealed record MeterBand(MeterArch Arch, double From, double To, ColourRole Role, double Strength = 1) : MeterMark(Arch.Box)
{
    /// <summary>[S-22691] The data's own colour (<c>#RRGGBB</c>) in place of the role's; null: the role's.</summary>
    public string? Colour { get; init; }
}

/// <summary>A picture the kind has (an app's icon), by what the kind calls it; null: its own glyph for none.</summary>
public sealed record MeterIcon(GraphBox Box, string? Key) : MeterMark(Box);

/// <summary>A name beside a row of the picture, on one line, never on what is drawn (WR-187).</summary>
public sealed record MeterName(GraphBox Box, string Text, MeterStep Step, ColourRole Role = ColourRole.TextPrimary, bool AtEnd = false) : MeterMark(Box)
{
    /// <summary>[S-23380] Over or under the middle of what it names, a column of a graph.</summary>
    public bool Centred { get; init; }
}

/// <summary>
/// Where the pointer finds one of the picture's things: nothing is drawn, so a thin bar can be hit anywhere in its column, and what is
/// drawn under the pointer may change without the pointer leaving it.
/// </summary>
/// <param name="Key">What the kind calls the thing.</param>
/// <param name="Tip">What it is in words, on hover.</param>
public sealed record MeterTarget(GraphBox Box, string Key, string Tip) : MeterMark(Box)
{
    /// <summary>A band's own shape in place of the box; null: the box.</summary>
    public MeterBand? Along { get; init; }
}

/// <summary>
/// [S-22690] A graph a kind lays itself, in the field the bars of a system widget have (<see cref="MeterFacts.Picture"/>): days, squares, a split
/// bar. The card round it, its title bar, margins and small forms are every meter's. Pure: <paramref name="Lay"/> gives the marks of a field so
/// wide and so high, the lower ones first.
/// </summary>
public sealed record MeterMarks(Func<double, double, IReadOnlyList<MeterMark>> Lay) : MeterPicture;

/// <summary>
/// [S-22967] A graph of steps of time with words and icons round it, never on what is drawn (WR-187): the graph is drawn as every other is, in the
/// look the user chose, in the box <paramref name="Lay"/> leaves it. Pure.
/// </summary>
/// <param name="Empty">Whether no step of it is known yet.</param>
/// <param name="Lay">For a graph drawn so, in a field so wide and so high: what is drawn, where in it, and what stands round that.</param>
public sealed record MeterFramed(bool Empty, Func<ChartType, double, double, MeterFramedLaid> Lay) : MeterPicture
{
    private readonly Dictionary<ChartType, MeterMarks> _rounds = [];

    /// <summary>What stands round the graph, as marks of its own; the same ones for the same look, so nothing is laid again for it.</summary>
    public MeterMarks Round(ChartType chart)
    {
        if (!_rounds.TryGetValue(chart, out var round))
        {
            _rounds[chart] = round = new((width, height) => Lay(chart, width, height).Round);
        }

        return round;
    }
}

/// <summary>[S-22967] A framed graph in one field.</summary>
/// <param name="Graph">The steps there is room for.</param>
/// <param name="Box">Where they are drawn.</param>
/// <param name="Round">What stands round them.</param>
public sealed record MeterFramedLaid(MeterColumns Graph, GraphBox Box, IReadOnlyList<MeterMark> Round);

/// <summary>[S-22690] The sizes every picture's marks have, so a bar, a square and a segment are alike in every widget. Pure.</summary>
public static class MeterMarkLayout
{
    /// <summary>Between two bars of a few, and between two of many.</summary>
    public const double Gap = FamilySpace.S1, Close = FamilyShape.Stroke;

    /// <summary>A bar's or a square's corners, and a thick bar's.</summary>
    public const double Radius = 2, Thick = 5;

    /// <summary>What is not the current one, beside it.</summary>
    public const double Quiet = FamilyShape.SecondShade;

    /// <summary>Where the one at <paramref name="index"/> of <paramref name="count"/> stands over <paramref name="length"/>, on whole DIPs: the first begins at one end, the last ends at the other. Where they have no room for it the gap leaves.</summary>
    public static (double From, double Length) Slot(int index, int count, double length, double gap)
    {
        gap = Between(count, length, gap);
        var from = Math.Round(index * (length + gap) / count);
        return (from, Math.Max(1, Math.Round((index + 1) * (length + gap) / count) - gap - from));
    }

    /// <summary>How many of <paramref name="count"/> have a DIP each over <paramref name="length"/>.</summary>
    public static int Fitting(int count, double length) => Math.Clamp((int)length, 1, Math.Max(1, count));

    /// <summary>The gap that leaves each a DIP.</summary>
    private static double Between(int count, double length, double gap) => count <= 1 ? gap : Math.Clamp(Math.Floor((length - count) / (count - 1)), 0, gap);

    /// <summary>A length split by <paramref name="values"/>, a gap between two: where each stands.</summary>
    public static IReadOnlyList<(double From, double Length)> Split(IReadOnlyList<double> values, double length, double gap)
    {
        ArgumentNullException.ThrowIfNull(values);
        gap = Between(values.Count, length, gap);
        var parts = new List<(double, double)>();
        var room = Math.Max(0, length - (gap * (values.Count - 1)));
        var (sum, at) = (Math.Max(1e-9, values.Sum(v => Math.Max(0, v))), 0.0);
        foreach (var value in values)
        {
            var part = room * Math.Max(0, value) / sum;
            parts.Add((at, part));
            at += part + gap;
        }

        return parts;
    }
}
