namespace Themia.Core.Geometry;

/// <summary>
/// [S-20891] One axis of a screen an arrangement is made on or shown on: its grid's lines and the lines of it that are
/// visible, the first <paramref name="Area"/> (what lies past them is behind a taskbar).
/// </summary>
public readonly record struct ScaleAxis(int Lines, int Area);

/// <summary>
/// [S-20891] Where a line of one screen is wanted on another: scaled by the visible part, beyond its edges too, so of a widget hung over one the same share
/// is over it there ([S-20907]). [S-20905] What icon columns take at either end (<paramref name="Head"/> and <paramref name="Foot"/>, cells here and there) is
/// taken off first, so the cards share what the icons leave.
/// </summary>
internal readonly record struct AxisWant(ScaleAxis From, ScaleAxis To, (int Here, int There) Head = default, (int Here, int There) Foot = default)
{
    /// <summary>The same the other way.</summary>
    public AxisWant Back => new(To, From, (Head.There, Head.Here), (Foot.There, Foot.Here));

    public double Of(double x)
    {
        var (from, to) = (From.Area, To.Area);
        if (from <= 0)
        {
            return x;
        }

        var (here, there) = (from - Head.Here - Foot.Here, to - Head.There - Foot.There);
        if (x <= 0 || x >= from || here <= 0 || there <= 0)
        {
            return x * to / from;
        }

        return x < Head.Here ? x * Head.There / Head.Here
            : x > from - Foot.Here ? to - ((from - x) * Foot.There / Foot.Here)
            : Head.There + ((x - Head.Here) * there / here);
    }
}

/// <summary>
/// [S-20891] One widget on one axis, in whole cells: where it starts and ends, the least cells it is given, and what holds
/// its size: <paramref name="Fixed"/> as it is (a rolled-up head), or <paramref name="Block"/> 0 or more, a desktop icon, which keeps its size and its place in that
/// <see cref="AxisBlock"/>.
/// </summary>
internal readonly record struct AxisSpan(int Start, int End, int Least = 1, bool Fixed = false, int Block = -1)
{
    public int Size => End - Start;

    public bool IsIcon => Block >= 0;
}

/// <summary>
/// [S-20905] What desktop icons stand in on one axis, laid out already (<see cref="IconColumns"/>): it starts at <paramref name="Start"/>
/// in the cells its icons are given in, is <paramref name="Size"/> cells long, and belongs on the other screen <paramref name="Off"/> cells from
/// where line <paramref name="Line"/> of this one comes to stand there. The cards make room for it. A card that lies over icons is one too ([S-20908]);
/// it may hang over the screen's edge (<paramref name="Hangs"/>).
/// </summary>
internal readonly record struct AxisBlock(int Start, int Size, int Line, int Off, bool Hangs = false);

/// <summary>[S-20892] Widget <paramref name="A"/> ends before <paramref name="B"/> starts, and is to there too.</summary>
internal readonly record struct AxisPair(int A, int B);

/// <summary>
/// [S-20891] [S-20892] The lines of an arrangement put on another screen's lines, one axis alone. What is mapped is lines,
/// not boxes: every edge of a card at one line is one line there too, so what met still meets and what stood flush still
/// does. The lines wanted are the scaled ones; the lines taken are whole ones that keep, in this order of precedence as far
/// as the screen has the cells: everything inside the screen and flush edges flush, every widget's least size, the order of
/// the lines, a cell of room where widgets had room between them; and among all that keep them, those whose greatest
/// distance from the wanted ones is the least (the longest forward and backward push, met halfway). Two equal cards side by side
/// are equal there whenever they can be ([S-20906]); then, where no line goes more than <see cref="Give"/> cells from its place for it,
/// equal small gaps and equal sizes anywhere stay equal.
/// <para>
/// [S-20893] Growing and shrinking back is the identity wherever equal neighbours allow it: a grown axis is checked to shrink to
/// where it came from, and of its forms the first that comes back nearest is taken.
/// </para>
/// Pure and deterministic.
/// </summary>
internal static class AxisScale
{
    /// <summary>[S-20892] How far, in cells, a line may go from its scaled place to keep equal gaps and equal sizes equal.</summary>
    private const double Give = 1.5;

    /// <summary>[S-20892] How many cells from the scaled size, at the most, one size for a group is looked for.</summary>
    private const int MostSteps = 6;

    /// <summary>[S-20892] The widest room between two widgets that is a gap, whose equality shows; more is just room.</summary>
    internal const int WidestGap = 4;

    /// <summary>[S-6608] The visible minimum in cells, which a widget hung over an edge keeps on the screen.</summary>
    private static readonly int Visible = GridSpace.Up(GridGeometry.MinVisibleDip / GridGeometry.CellDip);

    /// <summary>[S-6608] Where a widget at <paramref name="at"/> stands with its visible minimum (an icon whole) on the first <paramref name="area"/> lines.</summary>
    internal static int Reached(int at, int size, bool icon, int area)
    {
        var least = icon ? size : Math.Min(size, Visible);
        return Math.Max(least - size, Math.Min(at, area - least));
    }

    /// <summary>
    /// [S-20891] <paramref name="spans"/> of <paramref name="from"/> as they stand on <paramref name="to"/>; as they are on one of as many lines, as many of them visible.
    /// <paramref name="pairs"/>: who stands after whom; <paramref name="meets"/>: who touches on the other axis; <paramref name="equals"/>: the pairs of equal
    /// cards side by side; <paramref name="blocks"/>: what the icons stand in.
    /// </summary>
    public static AxisSpan[] Map(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> meets, IReadOnlyList<AxisPair> equals, IReadOnlyList<AxisBlock> blocks, AxisWant want)
    {
        var (from, to) = (want.From, want.To);

        // The same screen, and no column of icons came between the cards.
        if (spans.Length == 0 || (to == from && blocks.All(b => b.Line + b.Off == b.Start) && pairs.All(p => spans[p.A].End <= spans[p.B].Start)))
        {
            return [.. spans];
        }

        var even = Solve(spans, pairs, meets, equals, blocks, want, Evenness.All);
        if (to.Area < from.Area)
        {
            return even;
        }

        var (best, least) = (even, Back(even));
        foreach (var (evenness, wider) in new[] { (Evenness.Neighbours, 0), (Evenness.Neighbours, -1), (Evenness.Neighbours, 1), (Evenness.All, -1), (Evenness.All, 1), (Evenness.None, 0) })
        {
            if (least == 0)
            {
                break;
            }

            var grown = Solve(spans, pairs, meets, equals, blocks, want, evenness, wider: wider);
            if (equals.All(p => grown[p.A].Size == grown[p.B].Size || even[p.A].Size != even[p.B].Size) && Back(grown) is var off && off < least)
            {
                (best, least) = (grown, off);
            }
        }

        return best;

        // How far the farthest line of a card comes back from where it was. The icons are laid from the cards' lines on either screen.
        int Back(AxisSpan[] grown)
        {
            var back = Solve(grown, pairs, meets, equals, [.. blocks.Select(b => new AxisBlock(b.Start, b.Size, 0, 0))], want.Back, Evenness.All, icons: false);
            return Enumerable.Range(0, spans.Length).Where(i => !spans[i].IsIcon).Select(i => Math.Max(Math.Abs(back[i].Start - spans[i].Start), Math.Abs(back[i].End - spans[i].End))).DefaultIfEmpty(0).Max();
        }
    }

    /// <summary>[S-20892] [S-20906] What of equal widgets is kept equal: nothing, equal cards side by side, gaps and sizes anywhere too.</summary>
    private enum Evenness
    {
        None,
        Neighbours,
        All,
    }

    private static AxisSpan[] Solve(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> meets, IReadOnlyList<AxisPair> equals, IReadOnlyList<AxisBlock> blocks, AxisWant want, Evenness evenness, bool icons = true, int wider = 0)
    {
        var (from, to) = (want.From, want.To);

        // The nodes: the screen's first line, each line a card has an edge on, each block of icons.
        var lines = spans.Where(s => !s.IsIcon).SelectMany(s => new[] { s.Start, s.End }).Distinct().Order().ToList();
        var lineNode = new Dictionary<int, int>(lines.Count);
        foreach (var line in lines)
        {
            lineNode[line] = lineNode.Count + 1;
        }

        (int Node, int Off) Start(AxisSpan s) => s.IsIcon ? (lines.Count + 1 + s.Block, s.Start - blocks[s.Block].Start) : (lineNode[s.Start], 0);
        (int Node, int Off) End(AxisSpan s) => s.IsIcon ? (lines.Count + 1 + s.Block, s.End - blocks[s.Block].Start) : (lineNode[s.End], 0);

        var wanted = new double[lines.Count + blocks.Count + 1];
        foreach (var line in lines)
        {
            wanted[lineNode[line]] = want.Of(line);
        }

        for (var b = 0; b < blocks.Count; b++)
        {
            wanted[lines.Count + 1 + b] = GridSpace.Nearest(want.Of(blocks[b].Line)) + blocks[b].Off;
        }

        var held = new Constraints(wanted.Length);

        // 1. Inside the screen, flush where it was flush; hung over an edge by no more than leaves the visible minimum.
        foreach (var line in lines)
        {
            var node = lineNode[line];
            if (line == 0 || line == from.Area)
            {
                held.Equal(0, node, line == 0 ? 0 : to.Area);
            }
            else if (line > 0 && line <= from.Lines)
            {
                held.Least(0, node, 0);
                if (line < from.Area)
                {
                    held.Least(node, 0, -to.Area);
                }
            }
        }

        for (var b = 0; icons && b < blocks.Count; b++)
        {
            if (blocks[b].Hangs)
            {
                continue;
            }

            held.Least(0, lines.Count + 1 + b, 0);
            held.Least(lines.Count + 1 + b, 0, blocks[b].Size - to.Area);
        }

        foreach (var s in spans)
        {
            if (s is { IsIcon: false, Start: < 0 })
            {
                held.Least(0, End(s).Node, Math.Min(s.Size, Visible));
            }

            if (!s.IsIcon && s.End > from.Area)
            {
                held.Least(Start(s).Node, 0, Math.Min(s.Size, Visible) - to.Area);
            }
        }

        // 2. The sizes: what keeps its size, every other widget's least.
        var ends = spans.Where(s => !s.IsIcon).SelectMany(s => new[] { s.Start, s.End }).GroupBy(l => l).ToDictionary(g => g.Key, g => g.Count());
        foreach (var s in spans)
        {
            if (s.IsIcon)
            {
                continue;
            }

            var (a, b) = (lineNode[s.Start], lineNode[s.End]);
            if (s.Fixed)
            {
                _ = held.Equal(a, b, s.Size); // ignore: a screen with no cells for it (Held gives it its least)

                // An end no other widget has goes where the size puts it, so the widget's start is not pulled along.
                if (ends[s.End] == 1 && s.End != from.Area)
                {
                    wanted[b] = wanted[a] + s.Size;
                }
                else if (ends[s.Start] == 1 && s.Start != 0)
                {
                    wanted[a] = wanted[b] - s.Size;
                }
            }
            else
            {
                held.Least(a, b, Math.Max(1, Math.Min(s.Least, s.Size)));
            }
        }

        // 3. The order of the lines.
        var ordered = true;
        for (var i = 1; i < lines.Count; i++)
        {
            ordered &= held.Least(lineNode[lines[i - 1]], lineNode[lines[i]], 0);
        }

        // 4. Room stays room, and nothing comes over an icon. Of the cards after one line the first says it for all, by the order.
        var rooms = new Dictionary<(int U, int V), int>();
        var first = new Dictionary<int, int>();
        foreach (var pair in pairs)
        {
            var (a, b) = (spans[pair.A], spans[pair.B]);
            if (!icons && (a.IsIcon || b.IsIcon))
            {
                continue;
            }

            var (u, v) = (End(a), Start(b));
            var by = u.Off - v.Off + (b.Start > a.End && !a.IsIcon && !b.IsIcon ? 1 : 0);
            if (u.Node == v.Node || (ordered && !a.IsIcon && !b.IsIcon && by == 0))
            {
                continue;
            }

            rooms[(u.Node, v.Node)] = rooms.TryGetValue((u.Node, v.Node), out var known) ? Math.Max(known, by) : by;
            if (!a.IsIcon && !b.IsIcon)
            {
                first[u.Node] = first.TryGetValue(u.Node, out var near) ? Math.Min(near, v.Node) : v.Node;
            }
        }

        foreach (var ((u, v), by) in rooms)
        {
            if (!ordered || u > lines.Count || v > lines.Count || first[u] == v)
            {
                held.Least(u, v, by);
            }
        }

        // 5. Two that touch beside each other on the other axis share a cell of edge on this one, never a corner alone.
        foreach (var pair in meets)
        {
            var (a, b) = (spans[pair.A], spans[pair.B]);
            held.Least(lineNode[b.Start], lineNode[a.End], 1);
            held.Least(lineNode[a.Start], lineNode[b.End], 1);
        }

        // 6. [S-20905] The icons stand where they are laid, and the cards make room; where they cannot, as near as can be.
        for (var b = 0; icons && b < blocks.Count; b++)
        {
            var node = lineNode.GetValueOrDefault(blocks[b].Line);
            _ = held.Equal(node, lines.Count + 1 + b, node == 0 ? GridSpace.Nearest(wanted[lines.Count + 1 + b]) : blocks[b].Off); // ignore: as near as can be then
        }

        if (evenness != Evenness.None)
        {
            Even(spans, pairs, equals, evenness, wider, held, wanted, s => lineNode[s.Start], s => lineNode[s.End]);
        }

        var at = held.Place(wanted);
        return [.. spans.Select(s =>
        {
            var (start, end) = (Start(s), End(s));
            return s with { Start = at[start.Node] + start.Off, End = at[end.Node] + end.Off };
        })];
    }

    /// <summary>
    /// [S-20906] Equal cards side by side stay equal wherever they can be: every row of them takes one size there, the nearest to
    /// the scaled one that can be, and where a whole row cannot, each two of it that can. [S-20892] Then equal gaps (of the widgets facing each other)
    /// and equal sizes anywhere, each group whole or not at all, where no line goes farther from its place for it than <see cref="Give"/>.
    /// <paramref name="wider"/>: cells more (or fewer) than scaled a row takes, a size that may come back nearer ([S-20893]).
    /// </summary>
    private static void Even(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> equals, Evenness evenness, int wider, Constraints held, double[] wanted, Func<AxisSpan, int> start, Func<AxisSpan, int> end)
    {
        foreach (var row in Rows(spans, equals))
        {
            if (!One(row))
            {
                foreach (var pair in equals.Where(p => row.Contains(p.A)))
                {
                    _ = One([pair.A, pair.B]); // ignore: these two cannot be equal there
                }
            }
        }

        if (evenness == Evenness.Neighbours)
        {
            return;
        }

        var give = Math.Max(Give, held.Farthest(wanted));
        var gaps = pairs.Where(p => !spans[p.A].IsIcon && !spans[p.B].IsIcon)
            .Select(p => (Size: spans[p.B].Start - spans[p.A].End, From: end(spans[p.A]), To: start(spans[p.B])))
            .Where(g => g.Size is >= 1 and <= WidestGap)
            .Distinct().GroupBy(g => g.Size).OrderBy(g => g.Key);
        foreach (var group in gaps)
        {
            _ = Take([.. group.Select(g => (g.From, g.To))], 1, Math.Clamp((int)give, 1, MostSteps), give); // ignore: they stay as they fell
        }

        var sizes = spans.Where(s => !s.IsIcon && !s.Fixed)
            .Select(s => (s.Size, Least: Math.Max(1, Math.Min(s.Least, s.Size)), From: start(s), To: end(s)))
            .Distinct().GroupBy(s => s.Size).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
        foreach (var group in sizes)
        {
            _ = Take([.. group.Select(s => (s.From, s.To))], group.Max(s => s.Least), Math.Clamp((int)give, 1, MostSteps), give); // ignore: they stay as they fell
        }

        bool One(IReadOnlyCollection<int> row)
        {
            var size = spans[row.First()].Size;
            return Take([.. row.Select(i => (start(spans[i]), end(spans[i]))).Distinct()], row.Max(i => Math.Max(1, Math.Min(spans[i].Least, size))), null, double.PositiveInfinity);
        }

        bool Take(List<(int From, int To)> group, int least, int? steps, double most)
        {
            // As large as they are wanted, on the whole.
            var scaled = group.Average(g => wanted[g.To] - wanted[g.From]) + (double.IsPositiveInfinity(most) ? wider : 0);
            // The scaled size's nearest first, then ever farther from it: where icons push, one a few cells less is still one size.
            var near = Math.Max(least, GridSpace.Nearest(scaled));
            var side = scaled > near ? 1 : -1;
            var next = 0;
            foreach (var to in Enumerable.Range(0, 1 + (2 * (steps ?? (int)scaled + 1))).Select(i => Math.Max(least, near + ((i + 1) / 2 * (i % 2 == 1 ? side : -side)))))
            {
                if (to == next)
                {
                    continue; // the least again
                }

                next = to;
                var before = held.Save();
                if (group.TrueForAll(g => held.Equal(g.From, g.To, to)) && (double.IsPositiveInfinity(most) || held.Farthest(wanted) <= most + Lattice.Epsilon))
                {
                    return true;
                }

                held.Restore(before);
            }

            return false;
        }
    }

    /// <summary>The rows the pairs of <paramref name="equals"/> make: each card with every one it is paired with, over any number of them.</summary>
    private static List<List<int>> Rows(AxisSpan[] spans, IReadOnlyList<AxisPair> equals)
    {
        var rows = new List<List<int>>();
        foreach (var (a, b) in equals)
        {
            var (one, other) = (rows.Find(r => r.Contains(a)), rows.Find(r => r.Contains(b)));
            if (one is not null && ReferenceEquals(one, other))
            {
                continue;
            }

            List<int> joined = [.. one ?? [a], .. other ?? [b]];
            rows.RemoveAll(r => ReferenceEquals(r, one) || ReferenceEquals(r, other));
            rows.Add(joined);
        }

        return [.. rows.OrderByDescending(r => r.Count).ThenBy(r => r.Min(i => spans[i].Start)).ThenBy(r => r.Min())];
    }

    /// <summary>
    /// What the lines keep: how far one stands past another at the least, each said as an edge of a graph beside one set of
    /// places that keep them all, so whether one more can hold is a push from its end alone. Node 0 is the screen's first
    /// line. The places wanted are taken in 1024ths of a cell: every sum of them is exact.
    /// </summary>
    private sealed class Constraints(int nodes)
    {
        private readonly List<(int U, int V, int By, int Next)> _said = [];
        private readonly int[] _first = Enumerable.Repeat(-1, nodes).ToArray();
        private readonly Queue<int> _pushed = new();
        private int[] _kept = new int[nodes];

        public (int Said, int[] Kept) Save() => (_said.Count, [.. _kept]);

        public void Restore((int Said, int[] Kept) saved)
        {
            for (var i = _said.Count - 1; i >= saved.Said; i--)
            {
                _first[_said[i].U] = _said[i].Next;
            }

            _said.RemoveRange(saved.Said, _said.Count - saved.Said);
            _kept = [.. saved.Kept];
        }

        /// <summary><paramref name="v"/> stands at least <paramref name="by"/> past <paramref name="u"/>; false, and nothing said, where what is said already forbids it.</summary>
        public bool Least(int u, int v, int by)
        {
            if (u == v)
            {
                return by <= 0;
            }

            if (_kept[v] < _kept[u] + by && !Push(u, v, by))
            {
                return false;
            }

            _said.Add((u, v, by, _first[u]));
            _first[u] = _said.Count - 1;
            return true;
        }

        /// <summary>The kept places with <paramref name="v"/> pushed <paramref name="by"/> past <paramref name="u"/>, and what stands after it; false, as they were, where that pushes <paramref name="u"/> itself.</summary>
        private bool Push(int u, int v, int by)
        {
            int[] was = [.. _kept];
            _kept[v] = _kept[u] + by;
            _pushed.Clear();
            _pushed.Enqueue(v);
            while (_pushed.TryDequeue(out var at))
            {
                for (var i = _first[at]; i >= 0; i = _said[i].Next)
                {
                    var (_, on, past, _) = _said[i];
                    if (_kept[on] >= _kept[at] + past)
                    {
                        continue;
                    }

                    if (on == u)
                    {
                        _kept = was;
                        return false;
                    }

                    _kept[on] = _kept[at] + past;
                    _pushed.Enqueue(on);
                }
            }

            return true;
        }

        /// <summary><paramref name="v"/> stands exactly <paramref name="by"/> past <paramref name="u"/>; false, and nothing said, where it cannot.</summary>
        public bool Equal(int u, int v, int by)
        {
            var before = Save();
            if (Least(u, v, by) && Least(v, u, -by))
            {
                return true;
            }

            Restore(before);
            return false;
        }

        /// <summary>Whole lines that keep everything said, the farthest from its wanted place as near as it can be.</summary>
        public int[] Place(double[] wanted) => [.. Halfway(wanted).At.Select(GridSpace.Nearest)];

        /// <summary>How far, before rounding, the farthest line goes from its wanted place.</summary>
        public double Farthest(double[] wanted) => Halfway(wanted).Farthest;

        private (double[] At, double Farthest) Halfway(double[] wanted)
        {
            // How low and how high the screen's first line lets each one stand.
            var (low, high) = (new double[nodes], new double[nodes]);
            Array.Fill(low, double.NegativeInfinity);
            Array.Fill(high, double.PositiveInfinity);
            (low[0], high[0]) = (0, 0);
            Forward(low);
            Backward(high);

            var held = new double[nodes];
            for (var i = 0; i < nodes; i++)
            {
                held[i] = Math.Max(low[i], Math.Min(high[i], Exact(wanted[i])));
            }

            double[] forward = [.. held], backward = [.. held];
            Forward(forward);
            Backward(backward);
            var at = new double[nodes];
            var farthest = 0.0;
            for (var i = 0; i < nodes; i++)
            {
                at[i] = (forward[i] + backward[i]) / 2;
                farthest = Math.Max(farthest, Math.Abs(at[i] - Exact(wanted[i])));
            }

            return (at, farthest);
        }

        private static double Exact(double cells) => Math.Round(cells * 1024) / 1024;

        /// <summary>Every place pushed on past what stands before it: up the lines and down them till nothing moves.</summary>
        private void Forward(double[] at)
        {
            for (var moved = true; moved;)
            {
                moved = false;
                for (var n = 0; n < 2 * nodes; n++)
                {
                    var u = n < nodes ? n : (2 * nodes) - 1 - n;
                    for (var i = _first[u]; i >= 0; i = _said[i].Next)
                    {
                        var (_, v, by, _) = _said[i];
                        if (at[u] + by > at[v])
                        {
                            (at[v], moved) = (at[u] + by, true);
                        }
                    }
                }
            }
        }

        /// <summary>Every place pulled back before what stands after it.</summary>
        private void Backward(double[] at)
        {
            for (var moved = true; moved;)
            {
                moved = false;
                for (var n = 0; n < 2 * nodes; n++)
                {
                    var u = n < nodes ? nodes - 1 - n : n - nodes;
                    for (var i = _first[u]; i >= 0; i = _said[i].Next)
                    {
                        var (_, v, by, _) = _said[i];
                        if (at[v] - by < at[u])
                        {
                            (at[u], moved) = (at[v] - by, true);
                        }
                    }
                }
            }
        }
    }
}
