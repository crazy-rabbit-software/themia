namespace Themia.Core.Geometry;

/// <summary>
/// [S-20891] One axis of a screen an arrangement is made on or shown on: its grid's lines and the lines of it that are
/// visible, the first <paramref name="Area"/> (what lies past them is behind a taskbar).
/// </summary>
public readonly record struct ScaleAxis(int Lines, int Area);

/// <summary>
/// [S-20891] One widget on one axis, in whole cells: where it starts and ends, the least cells it is given, and what holds
/// its size: <paramref name="Fixed"/> as it is (a rolled-up head), <paramref name="Pitch"/> above 0 a lead and whole pitches
/// (a fence's icon boxes), or <paramref name="Block"/> 0 or more, a desktop icon, which keeps its size and its place in its
/// block of icons.
/// </summary>
internal readonly record struct AxisSpan(int Start, int End, int Least = 1, int Lead = 0, int Pitch = 0, bool Fixed = false, int Block = -1)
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

    /// <summary>[S-20892] The widest room between two widgets that is a gap, whose equality shows; more is just room.</summary>
    private const int WidestGap = 4;

    /// <summary>[S-6608] The visible minimum in cells, which a widget hung over an edge keeps on the screen.</summary>
    private static readonly int Visible = GridSpace.Up(GridGeometry.MinVisibleDip / GridGeometry.CellDip);

    /// <summary>[S-20891] <paramref name="spans"/> of <paramref name="from"/> as they stand on <paramref name="to"/>; as they are on one of as many lines.</summary>
    public static AxisSpan[] Map(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, ScaleAxis from, ScaleAxis to)
    {
        if (to.Lines == from.Lines || spans.Length == 0)
        {
            return [.. spans];
        }

        if (to.Area >= from.Area)
        {
            return Grow(spans, pairs, from, to);
        }

        var plain = Solve(spans, pairs, from, to, even: false);
        return Same(Grow(plain, pairs, to, from), spans) ? plain : Solve(spans, pairs, from, to, even: true);
    }

    private static AxisSpan[] Grow(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, ScaleAxis from, ScaleAxis to)
    {
        var even = Solve(spans, pairs, from, to, even: true);
        return Same(Solve(even, pairs, to, from, even: false), spans) ? even : Solve(spans, pairs, from, to, even: false);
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

    private static AxisSpan[] Solve(AxisSpan[] spans, IReadOnlyList<AxisPair> pairs, ScaleAxis from, ScaleAxis to, bool even)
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

        // 2. The sizes: what keeps its size, a fence's whole boxes, every other widget's least.
        var ends = spans.Where(s => !s.IsIcon).SelectMany(s => new[] { s.Start, s.End }).GroupBy(l => l).ToDictionary(g => g.Key, g => g.Count());
        foreach (var s in spans)
        {
            if (s.IsIcon)
            {
                continue;
            }

            var (a, b) = (lineNode[s.Start], lineNode[s.End]);
            if (s.Fixed || s.Pitch > 0)
            {
                var size = s.Fixed ? s.Size : Pitched(Wanted(s.End, from, to) - Wanted(s.Start, from, to), s);
                while (!held.Equal(a, b, size) && !s.Fixed && size - s.Pitch > s.Lead)
                {
                    size -= s.Pitch;
                }

                // An end no other widget has goes where the size puts it, so the widget's start is not pulled along.
                if (ends[s.End] == 1 && s.End != from.Area)
                {
                    wanted[b] = wanted[a] + size;
                }
                else if (ends[s.Start] == 1 && s.Start != 0)
                {
                    wanted[a] = wanted[b] - size;
                }
            }
            else
            {
                held.Least(a, b, Math.Max(1, Math.Min(s.Least, s.Size)));
            }
        }

        // 3. The order of the lines.
        for (var i = 1; i < lines.Count; i++)
        {
            held.Least(lineNode[lines[i - 1]], lineNode[lines[i]], 0);
        }

        // 4. Room stays room, and nothing comes over an icon.
        foreach (var pair in pairs)
        {
            var (a, b) = (spans[pair.A], spans[pair.B]);
            var room = b.Start - a.End;
            held.Least(End(a).Node, Start(b).Node, End(a).Off - Start(b).Off + (room > 0 && !a.IsIcon && !b.IsIcon ? 1 : 0));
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

    /// <summary>The lead and whole pitches nearest <paramref name="size"/>, at least one.</summary>
    private static int Pitched(double size, AxisSpan s) => s.Lead + (Math.Max(1, GridSpace.Nearest((size - s.Lead) / s.Pitch)) * s.Pitch);

    /// <summary>
    /// [S-20892] Equal gaps and equal sizes stay equal: each group (the widgets facing each other one gap apart, the cards of
    /// one size) takes one size there, the scaled one's nearest or the next, all of it or none.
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

        var sizes = spans.Where(s => !s.IsIcon && !s.Fixed && s.Pitch == 0)
            .Select(s => (s.Size, Least: Math.Max(1, Math.Min(s.Least, s.Size)), From: start(s), To: end(s)))
            .Distinct().GroupBy(s => s.Size).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
        foreach (var group in sizes)
        {
            Take([.. group.Select(s => (s.From, s.To))], group.Key, group.Max(s => s.Least));
        }

        void Take(List<(int From, int To)> group, int size, int least)
        {
            var near = Math.Max(least, GridSpace.Nearest(size * scale));
            var next = Math.Max(least, size * scale > near ? near + 1 : near - 1);
            foreach (var to in near == next ? [near] : new[] { near, next })
            {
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
    /// What the lines keep: for each pair of nodes the least one stands past the other (the longest path through everything
    /// said, kept whole as each is added, so whether one more can hold is one look-up). Node 0 is the screen's first line.
    /// </summary>
    private sealed class Constraints(int nodes)
    {
        private const int None = int.MinValue / 4;

        private int[] _past = Fresh(nodes);

        private static int[] Fresh(int nodes)
        {
            var past = new int[nodes * nodes];
            Array.Fill(past, None);
            for (var i = 0; i < nodes; i++)
            {
                past[(i * nodes) + i] = 0;
            }

            return past;
        }

        public int[] Save() => [.. _past];

        public void Restore(int[] saved) => _past = saved;

        /// <summary><paramref name="v"/> stands at least <paramref name="by"/> past <paramref name="u"/>; false, and nothing said, where what is said already forbids it.</summary>
        public bool Least(int u, int v, int by)
        {
            if (_past[(u * nodes) + v] >= by)
            {
                return true;
            }

            if (_past[(v * nodes) + u] is var back and > None && back + by > 0)
            {
                return false;
            }

            for (var i = 0; i < nodes; i++)
            {
                var to = _past[(i * nodes) + u];
                if (to == None)
                {
                    continue;
                }

                for (var j = 0; j < nodes; j++)
                {
                    var on = _past[(v * nodes) + j];
                    if (on != None && to + by + on > _past[(i * nodes) + j])
                    {
                        _past[(i * nodes) + j] = to + by + on;
                    }
                }
            }

            return true;
        }

        /// <summary><paramref name="v"/> stands exactly <paramref name="by"/> past <paramref name="u"/>; false, and nothing said, where it cannot.</summary>
        public bool Equal(int u, int v, int by)
        {
            var (ahead, back) = (_past[(u * nodes) + v], _past[(v * nodes) + u]);
            return (ahead == None || ahead <= by) && (back == None || back <= -by) && Least(u, v, by) && Least(v, u, -by);
        }

        /// <summary>Whole lines that keep everything said, the farthest from its wanted place as near as it can be.</summary>
        public int[] Place(double[] wanted) => [.. Halfway(wanted).At.Select(GridSpace.Nearest)];

        /// <summary>How far, before rounding, the farthest line goes from its wanted place.</summary>
        public double Farthest(double[] wanted) => Halfway(wanted).Farthest;

        private (double[] At, double Farthest) Halfway(double[] wanted)
        {
            var held = new double[nodes];
            for (var i = 0; i < nodes; i++)
            {
                var (low, high) = (_past[i], _past[i * nodes]);
                held[i] = Math.Max(low == None ? double.NegativeInfinity : low, Math.Min(high == None ? double.PositiveInfinity : -high, wanted[i]));
            }

            var at = new double[nodes];
            var farthest = 0.0;
            for (var i = 0; i < nodes; i++)
            {
                var (forward, backward) = (held[i], held[i]);
                for (var j = 0; j < nodes; j++)
                {
                    if (_past[(j * nodes) + i] is var from and > None)
                    {
                        forward = Math.Max(forward, held[j] + from);
                    }

                    if (_past[(i * nodes) + j] is var on and > None)
                    {
                        backward = Math.Min(backward, held[j] - on);
                    }
                }

                at[i] = (forward + backward) / 2;
                farthest = Math.Max(farthest, Math.Abs(at[i] - wanted[i]));
            }

            return (at, farthest);
        }
    }
}
