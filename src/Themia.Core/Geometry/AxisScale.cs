namespace Themia.Core.Geometry;

/// <summary>
/// [S-20891] One axis of a screen an arrangement is made on or shown on: its grid's lines and the lines of it that are
/// visible, the first <paramref name="Area"/> (what lies past them is behind a taskbar).
/// </summary>
public readonly record struct ScaleAxis(int Lines, int Area);

/// <summary>
/// [S-20891] One widget on one axis, in whole cells: where it starts and ends, the least cells it is given, and what holds
/// its size: <paramref name="Fixed"/> as it is (a rolled-up head), or <paramref name="Block"/> 0 or more, a desktop icon, which keeps its size and its place in its
/// block of icons.
/// </summary>
internal readonly record struct AxisSpan(int Start, int End, int Least = 1, bool Fixed = false, int Block = -1)
{
    public int Size => End - Start;

    public bool IsIcon => Block >= 0;
}

/// <summary>[S-20892] Widget <paramref name="A"/> ends before <paramref name="B"/> starts, and is to there too.</summary>
internal readonly record struct AxisPair(int A, int B);

/// <summary>
/// [S-20891] [S-20892] The lines of an arrangement put on another screen's lines, one axis alone. What is mapped is lines,
/// not boxes: every edge of a card at one line is one line there too, so what met still meets and what stood flush still
/// does. The lines wanted are the scaled ones; the lines taken are whole ones that keep, in this order of precedence as far
/// as the screen has the cells: everything inside the screen and flush edges flush, every widget's least size, the order of
/// the lines, a cell of room where widgets had room between them; and among all that keep them, those whose greatest
/// distance from the wanted ones is the least (the longest forward and backward push, met halfway). Then, where no line
/// goes more than <see cref="Give"/> cells from its place for it, equal small gaps and equal sizes stay equal.
/// <para>
/// [S-20893] Growing and shrinking back is the identity: a grown axis is checked to shrink to where it came from (its even
/// form where that does, else the plain one, which always does: its lines are within half a cell of a solution), and a
/// shrink first asks whether the axis is one that was grown.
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
    private const int WidestGap = 4;

    /// <summary>[S-6608] The visible minimum in cells, which a widget hung over an edge keeps on the screen.</summary>
    private static readonly int Visible = GridSpace.Up(GridGeometry.MinVisibleDip / GridGeometry.CellDip);

    /// <summary>[S-20891] <paramref name="spans"/> of <paramref name="from"/> as they stand on <paramref name="to"/>; as they are on one of as many lines, as many of them visible.</summary>
    public static AxisSpan[] Map(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> meets, ScaleAxis from, ScaleAxis to)
    {
        if (to == from || spans.Length == 0)
        {
            return [.. spans];
        }

        if (to.Area >= from.Area)
        {
            return Grow(spans, pairs, meets, from, to);
        }

        var plain = Solve(spans, pairs, meets, from, to, even: false);
        return Same(Grow(plain, pairs, meets, to, from), spans) ? plain : Solve(spans, pairs, meets, from, to, even: true);
    }

    private static AxisSpan[] Grow(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> meets, ScaleAxis from, ScaleAxis to)
    {
        var even = Solve(spans, pairs, meets, from, to, even: true);
        return Same(Solve(even, pairs, meets, to, from, even: false), spans) ? even : Solve(spans, pairs, meets, from, to, even: false);
    }

    private static bool Same(AxisSpan[] a, AxisSpan[] b)
    {
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i].Start != b[i].Start || a[i].End != b[i].End)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Where position <paramref name="x"/> of <paramref name="from"/> is wanted on <paramref name="to"/>: scaled over the visible part, past it over the strip behind the taskbar, off the screen as far off as it was.</summary>
    private static double Wanted(double x, ScaleAxis from, ScaleAxis to)
        => x <= 0 || from.Area <= 0 ? x
            : x <= from.Area ? x * to.Area / from.Area
            : x <= from.Lines ? to.Area + ((x - from.Area) * (to.Lines - to.Area) / (from.Lines - from.Area))
            : to.Lines + (x - from.Lines);

    private static AxisSpan[] Solve(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, IReadOnlyList<AxisPair> meets, ScaleAxis from, ScaleAxis to, bool even)
    {
        // The nodes: the screen's first line, each line a card has an edge on, each block of icons.
        var lines = spans.Where(s => !s.IsIcon).SelectMany(s => new[] { s.Start, s.End }).Distinct().Order().ToList();
        var lineNode = new Dictionary<int, int>(lines.Count);
        foreach (var line in lines)
        {
            lineNode[line] = lineNode.Count + 1;
        }

        var blocks = spans.Where(s => s.IsIcon).GroupBy(s => s.Block).Select(g => (g.Key, Start: g.Min(s => s.Start), End: g.Max(s => s.End))).ToList();
        var blockNode = new Dictionary<int, (int Node, int Start)>(blocks.Count);
        foreach (var block in blocks)
        {
            blockNode[block.Key] = (lines.Count + blockNode.Count + 1, block.Start);
        }

        (int Node, int Off) Start(AxisSpan s) => s.IsIcon ? (blockNode[s.Block].Node, s.Start - blockNode[s.Block].Start) : (lineNode[s.Start], 0);
        (int Node, int Off) End(AxisSpan s) => s.IsIcon ? (blockNode[s.Block].Node, s.End - blockNode[s.Block].Start) : (lineNode[s.End], 0);

        var wanted = new double[lines.Count + blocks.Count + 1];
        foreach (var line in lines)
        {
            wanted[lineNode[line]] = Wanted(line, from, to);
        }

        foreach (var (key, start, end) in blocks)
        {
            // A block keeps its size: its place is a share of the room it can go in, so one at an edge stays at it.
            var (room, there) = (from.Area - (end - start), to.Area - (end - start));
            wanted[blockNode[key].Node] = start < 0 ? start : start <= room && room > 0 ? start * (double)Math.Max(0, there) / room : there + (start - room);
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
                held.Least(node, 0, -(line < from.Area ? to.Area : to.Lines));
            }
        }

        foreach (var (key, start, end) in blocks)
        {
            var node = blockNode[key].Node;
            if (start >= 0)
            {
                held.Least(0, node, 0);
            }

            if (end <= from.Area)
            {
                held.Least(node, 0, end - start - to.Area);
            }

            if (start == 0)
            {
                held.Equal(0, node, 0);
            }
            else if (end == from.Area)
            {
                held.Equal(0, node, to.Area - (end - start));
            }
        }

        foreach (var s in spans)
        {
            if (s.Start < 0)
            {
                held.Least(0, End(s).Node, Math.Min(s.End, Visible) - End(s).Off);
            }

            if (s.End > from.Area)
            {
                held.Least(Start(s).Node, 0, Start(s).Off + Math.Min(from.Area - s.Start, Visible) - to.Area);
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

        if (even)
        {
            Even(spans, pairs, held, wanted, (to.Area) / (double)Math.Max(1, from.Area), s => lineNode[s.Start], s => lineNode[s.End]);
        }

        var at = held.Place(wanted);
        return [.. spans.Select(s =>
        {
            var (start, end) = (Start(s), End(s));
            return s with { Start = at[start.Node] + start.Off, End = at[end.Node] + end.Off };
        })];
    }

    /// <summary>
    /// [S-20892] Equal gaps and equal sizes stay equal: each group (the widgets facing each other one gap apart, the cards of
    /// one size) takes one size there, the nearest to the scaled one that can be, all of it or none.
    /// </summary>
    private static void Even(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, Constraints held, double[] wanted, double scale, Func<AxisSpan, int> start, Func<AxisSpan, int> end)
    {
        var give = Math.Max(Give, held.Farthest(wanted));
        var gaps = pairs.Where(p => !spans[p.A].IsIcon && !spans[p.B].IsIcon)
            .Select(p => (Size: spans[p.B].Start - spans[p.A].End, From: end(spans[p.A]), To: start(spans[p.B])))
            .Where(g => g.Size is >= 1 and <= WidestGap)
            .Distinct().GroupBy(g => g.Size).OrderBy(g => g.Key);
        foreach (var group in gaps)
        {
            Take([.. group.Select(g => (g.From, g.To))], group.Key, 1);
        }

        var sizes = spans.Where(s => !s.IsIcon && !s.Fixed)
            .Select(s => (s.Size, Least: Math.Max(1, Math.Min(s.Least, s.Size)), From: start(s), To: end(s)))
            .Distinct().GroupBy(s => s.Size).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
        foreach (var group in sizes)
        {
            Take([.. group.Select(s => (s.From, s.To))], group.Key, group.Max(s => s.Least));
        }

        void Take(List<(int From, int To)> group, int size, int least)
        {
            // The scaled size's nearest first, then ever farther from it: where icons push, one a few cells less is still one size.
            var near = Math.Max(least, GridSpace.Nearest(size * scale));
            var side = size * scale > near ? 1 : -1;
            var next = 0;
            foreach (var to in Enumerable.Range(0, 1 + (2 * Math.Clamp((int)give, 1, MostSteps))).Select(i => Math.Max(least, near + ((i + 1) / 2 * (i % 2 == 1 ? side : -side)))))
            {
                if (to == next)
                {
                    continue; // the least again
                }

                next = to;
                var before = held.Save();
                if (group.TrueForAll(g => held.Equal(g.From, g.To, to)) && held.Farthest(wanted) <= give + Lattice.Epsilon)
                {
                    return;
                }

                held.Restore(before);
            }
        }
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
