using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-24835] The room the added metrics take under a meter's graph, by the card's size and their number alone.</summary>
/// <param name="Columns">How many stand side by side.</param>
/// <param name="Lines">How many lines of them stand; 0: there is no room.</param>
/// <param name="Whole">A bit for each that can be said whole in its column; the others are said on hover alone.</param>
public readonly record struct MeterRows(int Columns, int Lines, ulong Whole = ulong.MaxValue)
{
    /// <summary>The least a column is wide beside another, and the least the graph keeps over the lines.</summary>
    private const double Column = 120, Least = FamilySpace.S4;

    /// <summary>[S-24887] The same on a card of lines alone, whose text is larger: "Download 000.0 MB/s" in full.</summary>
    private const double WideColumn = 148;

    private static double Line => MeterSteps.Line(MeterStep.Caption);

    /// <summary>[S-24887] The step they are written on: small under a graph, the text's own where they are the card.</summary>
    internal static MeterStep Step(MeterStyle style) => style == MeterStyle.Values ? MeterStep.Body : MeterStep.Caption;

    /// <summary>What they take of the body's height under a graph, the gap over them with it.</summary>
    public double Taken => Lines == 0 ? 0 : (Lines * Line) + FamilySpace.S2;

    /// <summary>
    /// As many whole lines of <paramref name="count"/> metrics as leave the graph its least; none on a card that says its value in words, or that is
    /// too narrow for a name beside a figure.
    /// </summary>
    public static MeterRows Of(int count, MeterFacts? facts, MeterRoom room)
    {
        var (side, end) = MeterLayout.Edge(room);
        var inner = Math.Floor(room.Width) - (2 * side);
        if (room.Style == MeterStyle.Values)
        {
            // [S-24887] The card's own lines, from its top; a card without the room for one is a figure in words, as every small meter is.
            var across = Math.Clamp((int)((inner + FamilySpace.S4) / (CardForms.Of(WideColumn) + FamilySpace.S4)), 1, Math.Max(1, count));
            return count == 0 || inner < CardForms.Of(80) || facts is { Bare: true }
                ? default
                : new(across, Math.Min((count + across - 1) / across, (int)Math.Max(0, (room.Height - room.Bar - (2 * end)) / MeterSteps.Line(Step(room.Style)))));
        }

        if (count == 0 || inner < CardForms.Of(80) || !MeterSize.Alone(facts, room))
        {
            return default;
        }

        var columns = Math.Clamp((int)((inner + FamilySpace.S4) / (CardForms.Of(Column) + FamilySpace.S4)), 1, count);
        var free = room.Height - room.Bar - (2 * end) - FamilySpace.S2 - Least;
        var rows = new MeterRows(columns, Math.Min((count + columns - 1) / columns, (int)Math.Max(0, free / Line)));

        // Without a title bar the graph's own card must not become so low that it is a line of words.
        return MeterSize.Alone(facts, rows.Under(room)) ? rows : default;
    }

    /// <summary>The same for what <paramref name="facts"/> has: only metrics whose name, in some wording, is whole beside their widest figure.</summary>
    public static MeterRows Of(MeterFacts? facts, MeterRoom room, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        var lines = In(facts, room);
        var all = Of(lines.Count, facts, room);
        if (facts is null || all.Lines == 0)
        {
            return default;
        }

        var wide = all.ColumnIn(room);
        var whole = 0UL;
        for (var i = 0; i < Math.Min(lines.Count, 64); i++)
        {
            var row = lines[i];
            whole |= row.Figures.Any(f => Said(row.Names[^1], f, ruler, Step(room.Style)) <= wide) ? 1UL << i : 0;
        }

        var rows = Of(System.Numerics.BitOperations.PopCount(whole), facts, room);
        return rows.Lines == 0 ? default : rows with { Whole = whole };
    }

    /// <summary>The lines a card of the style has: the added metrics, or all it says where there is no graph.</summary>
    internal static IReadOnlyList<MeterRow> In(MeterFacts? facts, MeterRoom room)
        => facts is null ? [] : room.Style == MeterStyle.Values ? facts.Listed(room) : facts.Rows;

    /// <summary>How wide a column of them is.</summary>
    internal double ColumnIn(MeterRoom room) => Math.Floor((Math.Floor(room.Width) - (2 * MeterLayout.Edge(room).Side) - ((Columns - 1) * FamilySpace.S4)) / Columns);

    /// <summary>What a name takes beside the widest its figure can become.</summary>
    internal static double Said(string name, MeterWording figure, MeterRuler ruler, MeterStep step)
        => Math.Ceiling(ruler(name, step)) + FamilySpace.S2 + Math.Ceiling(Math.Max(ruler(figure.Text, step), ruler(figure.Held, step)));

    /// <summary>The room that is left over them.</summary>
    public MeterRoom Under(MeterRoom room) => room with { Height = room.Height - Taken };

    /// <summary>[S-24887] A new card of <paramref name="count"/> lines and no graph.</summary>
    internal static WidgetSizing Listed(WidgetSizing sizing, int count) => WidgetSizing.Of(sizing.Natural.Width, (count * MeterSteps.Line(MeterStep.Body)) + (2 * FamilySpace.Inset));

    /// <summary>A new card's size with <paramref name="count"/> metrics in it: its graph as large as without them.</summary>
    internal static WidgetSizing Natural(WidgetSizing sizing, int count)
    {
        if (count == 0)
        {
            return sizing;
        }

        var (width, height) = (sizing.Natural.Width, Math.Max(sizing.Natural.Height, (2 * FamilySpace.Inset) + Least));
        var rows = Of(count, null, new MeterRoom(width, height + (count * Line) + FamilySpace.S2 + 1, 1));
        return WidgetSizing.Of(width, height + rows.Taken);
    }
}

public static partial class MeterLayout
{
    /// <summary>[S-24835] A new card of <paramref name="config"/>, without its title bar: its style's, and the lines its metrics need.</summary>
    /// <param name="two">Whether it says two directions.</param>
    public static WidgetSizing NaturalIn(MeterConfig config, bool two = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == MeterStyle.Values
            ? MeterRows.Listed(NaturalIn(config.Style, two), config.Shown is { Count: > 0 } shown ? shown.Count : config.Readings.Count)
            : MeterRows.Natural(NaturalIn(config.Style, two), config.Shown.Count);
    }

    /// <summary>
    /// [S-24888] The title bar's wordings where the user chose what it says: all of it with the names, with the shorter names, then the last of them
    /// left out one after the other. A figure is never without its name but the reading's own, which the bar's title names. Nothing chosen: the name alone.
    /// </summary>
    private static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, int Brief) Chosen(MeterFacts facts)
    {
        var dim = facts.Stale is null ? ColourRole.TextSecondary : ColourRole.TextTertiary;
        var (own, brief) = Overview(facts with { Answers = [null], Change = null, Detail = null });
        List<MeterRun> Said(int count, bool small)
        {
            List<MeterRun> runs = [];
            foreach (var row in facts.Answers.Take(count))
            {
                if (runs.Count > 0)
                {
                    runs.Add(new("   ", MeterStep.Caption, dim));
                }

                if (row is null)
                {
                    runs.AddRange(own[small ? own.Count - 1 - brief : 0]);
                    continue;
                }

                var figure = MeterWord.Of((small ? row.Figures[^1] : row.Figures[0]).Text);
                runs.Add(new((small ? row.Names[^1] : row.Names[0]) + " ", MeterStep.Caption, dim));
                runs.Add(new(figure.Value, MeterStep.BodyStrong, facts.Stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary));
                runs.Add(new(figure.Unit, MeterStep.Caption, dim));
            }

            return runs;
        }

        var all = facts.Answers.Count;
        return all == 0 ? ([[]], 0) : ([Said(all, false), .. Enumerable.Range(0, all).Select(left => (IReadOnlyList<MeterRun>)Said(all - left, true))], 0);
    }

    private sealed partial class Pen
    {
        /// <summary>
        /// [S-24835] The added metrics under the graph, in the user's order ([S-24889]), row by row, [S-24887] or the lines that are the card: the name at its column's start, the figure at its end.
        /// Those that have no room are said on hover alone.
        /// </summary>
        public void Rows(MeterRows rows)
        {
            if (rows.Lines == 0)
            {
                return;
            }

            var (side, end) = Edge(room);
            var wide = rows.ColumnIn(room);
            var step = MeterRows.Step(room.Style);
            var top = room.Style == MeterStyle.Values ? end : _h - end + FamilySpace.S2;
            var line = MeterSteps.Line(step);
            var shown = MeterRows.In(f, room).Where((_, i) => i < 64 && (rows.Whole >> i & 1) != 0).Take(rows.Lines * rows.Columns)
                .Select(row => (row.Names, Figure: row.Figures.First(w => MeterRows.Said(row.Names[^1], w, ruler, step) <= wide))).ToList();

            // All in the wording of one length: never "Data received" over "Sent since start".
            var brief = 0;
            while (shown.Exists(r => brief < r.Names.Count - 1 && MeterRows.Said(r.Names[brief], r.Figure, ruler, step) > wide))
            {
                brief++;
            }

            foreach (var ((names, figure), i) in shown.Select(static (row, i) => (row, i)))
            {
                var (x, y) = (side + (i % rows.Columns * (wide + FamilySpace.S4)), top + (i / rows.Columns * line));
                var taken = Wide(figure.Text, step);
                Text(names[Math.Min(brief, names.Count - 1)], step, Quiet, x, y, wide - taken - FamilySpace.S2);
                Text([new(figure.Text, step, Dim ? ColourRole.TextTertiary : ColourRole.TextPrimary)], x + wide - taken, y, line, atEnd: true, most: wide);
            }
        }
    }
}
