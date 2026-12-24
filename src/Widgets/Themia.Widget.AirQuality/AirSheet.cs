using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.AirQuality;

/// <summary>
/// [S-21238] What the air card says, in the weather group's one frame (<see cref="AnswerSheet"/>): the band's word wherever its index
/// stands, then how long it holds, what follows, the facts and the curve. Pure; which of it a box shows is <see cref="AnswerPlan"/>'s.
/// </summary>
public static class AirSheet
{
    /// <summary>The band marks at a tile's foot, and the tile's foot itself (one Caption line).</summary>
    public const double TileMarks = 60, TileFoot = 16;

    /// <summary>The row of a narrow panel that holds the first fact after the index.</summary>
    private const int FirstFact = 2;

    /// <summary>The line of marks under the answer, the marks in its middle.</summary>
    public const double MarkLine = 12;

    /// <summary>The reading and its outlook as a card; <paramref name="stale"/>: since when it holds, where the last refresh failed.</summary>
    public static AnswerSheet Of(AirOutlook air, AirReading reading, string? stale)
    {
        ArgumentNullException.ThrowIfNull(air);
        var index = AirText.Index(air.Index);
        var name = AirQualityStr.Online_Air_Short.Text();
        AnswerText word = AirText.Short(air.Scale, air.Band);

        // The number is what the least box has room for, so no larger one drops it for the word: the two together, else the number.
        IReadOnlyList<AnswerText> both = [AirText.Reading(word.Words, index), index];
        var indexName = AirText.IndexName(air.Scale);
        var ends = AirText.Ends(air);
        var facts = AirFacts.Of(air, reading);
        var figure = AnswerLine.Strong(index) with { Role = IndexRole(stale is not null) };
        var coming = Texts(AirText.Coming(air, reading));

        // A narrow card has a panel's rows one under the other, each a name over its value; a stack says every name short (<c>brief</c>), so its days read alike.
        IReadOnlyList<AnswerLine> Under(bool brief, Func<int, int> row) => [.. facts.Columns(1)[0].SelectMany((fact, i) => new[]
        {
            AnswerLine.Caption(Texts(brief ? [fact.Short ?? fact.Name] : [fact.Name, fact.Short ?? fact.Name])) with { Row = row(i), Refers = true, Over = FamilySpace.S1 },
            AnswerLine.Caption(Texts(fact.Values)) with { Row = row(i), Refers = true, Role = ColourRole.TextPrimary },
        })];
        var held = AirText.Held(air);
        return new AnswerSheet
        {
            Dot = [index],
            Tag = both,
            PairName = [name],
            PairValue = both,
            PairValueFirst = true,
            Stack = [AnswerLine.Caption(name), figure, AnswerLine.Caption(word) with { Refers = true }],

            // How long the word holds, never without the word; then what comes, and the facts.
            StackMore =
            [
                .. AirText.EndsStacked(air).Select(line => AnswerLine.Caption(Texts(line)) with { Refers = true }),
                .. AirText.ComingStacked(air).Select(line => AnswerLine.Caption(line) with { Refers = true, Row = 1, Continues = true }),
                .. Under(brief: true, i => FirstFact + i),
            ],

            // The word on a line of its own: a long one beside the number would leave the number alone.
            TwoLines = [AnswerLine.Caption(Texts([AirQualityStr.Online_Air_Label.Text(), name])), figure, AnswerLine.Caption(word)],
            Tile =
            [
                AnswerLine.Caption(Texts([AirQualityStr.Online_Air_Label.Text(), name])),
                AnswerLine.Title(word) with { Else = [index] },
                .. ends.Count == 0 ? [] : new[] { AnswerLine.Caption(Texts(ends)) },
                .. air.End is null ? [] : new[] { AnswerLine.Caption(coming) with { Row = 1 } },
                // A name over its value takes 36 where a panel's row takes 30: every fifth waits for a row more, so the curve under them keeps its height.
                .. Under(brief: false, i => FirstFact + i + ((i + 3) / 5)),
            ],
            TileFoot = TileFoot,
            Answer = [AirText.Answer(air, named: true)],
            AnswerElse = [word],
            BarAnswer = [AirText.Answer(air, named: false)],
            NarrowAnswer = [AirText.Bare(air, named: true), AirText.Least(air)],
            Line = coming,

            // The end alone where not even the shortest of what comes fits; an old reading's row would take it to have room for since when.
            NarrowLine = Texts([.. AirText.Narrow(air, reading), .. stale is null ? ends.TakeLast(1) : []]),

            // [S-21238] Where the hours say nothing the line is the first of the facts: with a row that says it, it is not said twice.
            LineOver = air.End is null && AirText.Stays(air) is null ? shown => shown.Any(row => row.Name != indexName) ? [] : coming : null,
            Figure = index,
            FigureLines = [indexName, AirText.IndexShort(air.Scale)],
            KeepsFigure = true,
            RowFigure = new AnswerText(new AnswerRun(index), new AnswerRun(" " + indexName, ColourRole.TextSecondary, false, AnswerType.Caption)),
            MarkLine = MarkLine,
            FigureFacts = [new FactRow(indexName, FactValue.Plain(index).In(IndexRole(stale is not null))) { Shorter = [AirQualityStr.Online_Air_Settings_Index_Label.Text()] }],
            Facts = columns => [.. facts.Columns(columns).Select(c => (IReadOnlyList<FactRow>)[.. c.Select(Fact)])],
            Graph = air.Hours.Count > 1,
            Stale = stale,
        }.Holding(text => held.FirstOrDefault(h => text.Words.Contains(h.Part, StringComparison.Ordinal)) is { Part: { } part, Widest: { } widest } ? text.HoldingFor(part, widest) : text);
    }

    /// <summary>[S-21186] The index's colour, wherever the card writes it: an old one is secondary.</summary>
    public static ColourRole IndexRole(bool old) => old ? ColourRole.TextSecondary : ColourRole.TextPrimary;

    private static FactRow Fact(AirFact fact) => new(fact.Name, [.. fact.Values.Distinct(StringComparer.Ordinal).Select(FactValue.Plain)]) { Shorter = fact.Short is { } name ? [name] : [] };

    private static IReadOnlyList<AnswerText> Texts(IEnumerable<string> wordings) => [.. wordings.Distinct(StringComparer.Ordinal).Select(w => (AnswerText)w)];
}
