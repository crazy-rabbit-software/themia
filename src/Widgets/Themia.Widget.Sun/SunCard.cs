using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Sun;

/// <summary>[S-21250] The sun's words in the weather group's frame: what the card says in which form (<see cref="AnswerPlan"/> says where).</summary>
public static class SunCard
{
    /// <summary>The path at a tile's foot.</summary>
    public const double TileFoot = 26;

    /// <summary>[S-21252] From this width the noon has its label between the two ends.</summary>
    public const double NoonFrom = 260;

    public static AnswerSheet Sheet(SunWords words, bool path)
    {
        ArgumentNullException.ThrowIfNull(words);
        var wide = words.Widest ?? words;

        // [S-21251] Every wording asks for the room of the same one at its widest time and length.
        AnswerText Text(Func<SunWords, AnswerText> say) => say(words).Holding(say(wide));
        AnswerText[] Texts(Func<SunWords, IReadOnlyList<string>> say) => [.. say(words).Zip(say(wide), (text, held) => ((AnswerText)text).Holding(held))];
        AnswerLine[] Said(params AnswerLine[] lines) => [.. lines.Where(line => line.Wordings[0].Words.Length > 0)];

        var figured = words.Figure.Value.Length > 0;
        return new AnswerSheet
        {
            Dot = [Text(w => w.Dot)],
            Tag = words.Tag.Unit.Length > 0 ? [Text(w => AnswerText.Figure(w.Tag.Value, w.Tag.Unit)), Text(w => w.Dot)] : [Text(w => w.Tag.Value)],
            PairName = Texts(w => w.Pair.Names),
            PairValue = Texts(w => w.Pair.Values),
            Stack = Lines(words, Texts(w => w.Stack), Text(w => w.Tag.Value)),
            TwoLines = [AnswerLine.Caption(Texts(w => w.TwoLines.Over)), AnswerLine.Strong(Text(w => w.TwoLines.Reading))],
            Tile = Said(AnswerLine.Caption(Texts(w => w.Tile.Over)), AnswerLine.Title(Text(w => Span(w.Tile.Figure))), AnswerLine.Caption(Text(w => w.Tile.Under))),
            TileFoot = path ? TileFoot : 0,
            TileFootEdge = true,
            Answer = [.. Texts(w => w.Answer).Select((text, i) => i < words.AnswerHeld.Count ? text.Holding([.. words.AnswerHeld[i].Select(held => (AnswerText)held)]) : text)],
            Line = Texts(w => w.Line),
            NarrowLine = Texts(w => w.LineWithTime),
            StripLine = Texts(w => w.LineWithTime),
            NoStripFigure = true,
            Figure = figured ? Text(w => w.Figure.Value) : null,
            FigureLine = words.Figure.Under.Length > 0 ? Text(w => w.Figure.Under) : null,
            Graph = path,
            Facts = columns => [.. words.Facts(columns).Select(Facts)],
            FigureFacts = Facts(words.FigureFacts),
        };
    }

    /// <summary>A narrow box's lines: the reading strong between its name and its span; a state with no name of its own is the reading.</summary>
    private static AnswerLine[] Lines(SunWords words, AnswerText[] said, AnswerText hours)
        => words.Short.Length == 0 ? [AnswerLine.Strong(said[0]), .. said.Skip(1).Select(text => AnswerLine.Caption(text))]
            : [AnswerLine.Caption(said[0], words.Short), AnswerLine.Strong(said[1]), .. said.Skip(2).Select(text => AnswerLine.Caption(text, hours))];

    /// <summary>A span with its units quiet: "5h 56m" as its figures, the h and the m at their size in 400.</summary>
    private static AnswerText Span(string span)
    {
        if (!char.IsDigit(span[0]))
        {
            return span;
        }

        var runs = new List<AnswerRun>();
        for (var from = 0; from < span.Length;)
        {
            var to = from;
            while (to < span.Length && char.IsDigit(span[to]) == char.IsDigit(span[from]))
            {
                to++;
            }

            var figure = char.IsDigit(span[from]);
            runs.Add(new AnswerRun(span[from..to], figure ? null : ColourRole.TextSecondary, figure));
            from = to;
        }

        return new AnswerText(runs);
    }

    private static FactRow[] Facts(IReadOnlyList<SunFact> facts) => [.. facts.Select(f => new FactRow(f.Name, [.. f.Values.Select(FactValue.Plain)]) { Shorter = f.Shorter is { } brief ? [brief] : [] })];
}
