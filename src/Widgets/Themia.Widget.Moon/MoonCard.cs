using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Moon;

/// <summary>[S-21260] The moon's words in the weather group's frame: what the card says in which form (<see cref="AnswerPlan"/> says where). Its picture is the disc.</summary>
public static class MoonCard
{
    public static AnswerSheet Sheet(MoonWords words, bool path)
    {
        ArgumentNullException.ThrowIfNull(words);
        var wide = words.Widest ?? words;

        // [S-21261] Every wording asks for the room of the same one at its widest time, weekday, share and count.
        AnswerText Text(Func<MoonWords, AnswerText> say) => say(words).Holding(say(wide));
        AnswerText[] Texts(Func<MoonWords, IReadOnlyList<string>> say) => [.. say(words).Zip(say(wide), (text, held) => ((AnswerText)text).Holding(held))];

        var over = AnswerLine.Caption(Texts(w => w.TwoLines.Over)) with { Picture = true };
        var reading = AnswerLine.Strong(Text(w => w.TwoLines.Reading));
        return new AnswerSheet
        {
            Picture = true,
            Tag = [Text(w => w.Tag)],
            PairPicture = true,
            PairValue = Texts(w => w.Pair),
            Stack = [AnswerLine.Pictured, AnswerLine.Strong(Text(w => w.Stack.Value)), AnswerLine.Caption(Texts(w => w.Stack.Under))],
            StackMore = [.. words.StackMore.Select((_, i) => AnswerLine.Caption(Texts(w => w.StackMore[i])))],
            TwoLines = [over, reading],
            Tile = [over, reading, AnswerLine.Caption(Texts(w => w.TileUp)) with { Over = FamilySpace.S1 }],
            Answer = Texts(w => w.Answer),
            BarAnswer = [.. Texts(w => w.AnswerUnderBar).Select((text, i) => i == 0 ? text.Holding([.. words.UnderBarHeld.Select(held => (AnswerText)held)]) : text)],

            // 200 x 100 has no bar, yet the disc beside the words says whose full they mean.
            NarrowAnswer = Texts(w => w.AnswerUnderBar),
            Line = Texts(w => w.LitLine),
            StripLine = words.Share is null ? Texts(w => w.Line) : [.. Texts(w => w.LitLine), Text(w => w.Share!)],

            // A row that says how much is lit says it alone.
            LineOver = rows => rows.Any(row => row.Name == words.LitName) ? Texts(w => w.Line) : Texts(w => w.LitLine),
            Figure = Text(w => AnswerText.Figure(w.Figure.Value, w.Figure.Unit)),
            FigureLines = Texts(w => w.Figure.Under),
            NoStripFigure = true,
            Graph = path,
            Facts = columns => [.. words.Facts(columns).Select(column => (IReadOnlyList<FactRow>)[.. column.Select(f => new FactRow(f.Name, [.. f.Values.Select(FactValue.Plain)]) { Led = f.Phase is not null, Shorter = f.Shorter is { } brief ? [brief] : [] })])],
        };
    }

    /// <summary>[S-21263] From these widths the axis names the midnight, and the set with its time.</summary>
    public const double MidnightFrom = 180, SetTimeFrom = 260;
}
