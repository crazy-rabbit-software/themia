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
    /// <summary>The band marks at a row's end and at a tile's foot, and the tile's foot itself (one Caption line).</summary>
    public const double RowMarks = 80, TileMarks = 60, TileFoot = 16;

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
        var coming = Texts(AirText.Coming(air, reading));

        var held = AirText.Held(air);
        return new AnswerSheet
        {
            Dot = [index],
            Tag = both,
            PairName = [name],
            PairValue = both,
            Stack = [AnswerLine.Caption(name), AnswerLine.Strong(index), AnswerLine.Caption(word)],

            // How long the word holds: never without the word.
            StackMore = air.End is { } end
                ?
                [
                    AnswerLine.Caption(AirQualityStr.Online_Air_Say_UntilLabel.Text()) with { Refers = true },
                    AnswerLine.Caption(Texts([AirText.WhenShort(end), AirText.WhenShort(end, NameWidth.Short)])) with { Refers = true },
                ]
                : ends.Count > 0 ? [AnswerLine.Caption(Texts(ends)) with { Refers = true }] : [],

            // The word on a line of its own: a long one beside the number would leave the number alone.
            TwoLines = [AnswerLine.Caption(Texts([AirQualityStr.Online_Air_Label.Text(), name])), AnswerLine.Strong(index), AnswerLine.Caption(word)],
            Tile =
            [
                AnswerLine.Caption(Texts([AirQualityStr.Online_Air_Label.Text(), name])),
                AnswerLine.Title(word) with { Else = [index] },
                AnswerLine.Caption(Texts(ends)),
            ],
            TileFoot = TileFoot,
            Answer = [AirText.Answer(air, named: true)],
            AnswerElse = [word],
            BarAnswer = [AirText.Answer(air, named: false)],
            NarrowAnswer = [AirText.Bare(air, named: true), AirText.Least(air)],
            Line = coming,
            NarrowLine = Texts(AirText.Narrow(air, reading)),

            // [S-21238] Where the hours say nothing the line is the first of the facts: with a row that says it, it is not said twice.
            LineOver = air.End is null && AirText.Stays(air) is null ? shown => shown.Any(row => row.Name != indexName) ? [] : coming : null,
            Figure = index,
            FigureLines = [indexName, AirText.IndexShort(air.Scale)],
            KeepsFigure = true,
            RowFigure = new AnswerText(new AnswerRun(index), new AnswerRun(" " + indexName, ColourRole.TextSecondary, false, AnswerType.Caption)),
            RowMark = (RowMarks, AirMarks.Height),
            MarkLine = MarkLine,
            FigureFacts = [new FactRow(indexName, FactValue.Plain(index)) { Shorter = [AirQualityStr.Online_Air_Settings_Index_Label.Text()] }],
            Facts = columns => [.. facts.Columns(columns).Select(c => (IReadOnlyList<FactRow>)[.. c.Select(Fact)])],
            Graph = air.Hours.Count > 1,
            Stale = stale,
        }.Holding(text => held.FirstOrDefault(h => text.Words.Contains(h.Part, StringComparison.Ordinal)) is { Part: { } part, Widest: { } widest } ? text.HoldingFor(part, widest) : text);
    }

    private static FactRow Fact(AirFact fact) => new(fact.Name, [.. fact.Values.Distinct(StringComparer.Ordinal).Select(FactValue.Plain)]) { Shorter = fact.Short is { } name ? [name] : [] };

    private static IReadOnlyList<AnswerText> Texts(IEnumerable<string> wordings) => [.. wordings.Distinct(StringComparer.Ordinal).Select(w => (AnswerText)w)];
}
