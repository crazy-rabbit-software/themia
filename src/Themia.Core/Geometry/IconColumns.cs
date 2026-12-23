using Themia.Core.Widgets;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-20905] The desktop icons of an arrangement laid for another screen before the cards are scaled round them.
/// <para>
/// The <b>columns</b> that begin less than an icon box from the screen's left or right edge, and the next ones beside them, keep their cells from it and from the top, or from the card over
/// them. What holds there: the order down a column never changes; a hole in it stays while the column fits with it, and closes from the
/// foot up only as far as needed; what does not fit goes on, in order, as a run in a column of its own beside it, the next columns moving
/// over; and where a column fits, an icon taken out or put back moves no other, for each one's place is said by its own cell.
/// </para>
/// Icons out among the cards are scaled with them, those that stand together as one block. Pure: the arrangement as it is stored decides alone.
/// </summary>
internal sealed class IconColumns
{
    private readonly IReadOnlyList<ScaleItem> _items;
    private readonly int[] _group;
    private readonly int[] _place;
    private readonly int[] _x;
    private readonly bool[] _moved;
    private readonly List<AxisBlock> _groups = [];
    private readonly List<AxisBlock> _places = [];
    private readonly List<AxisPair> _runs = [];
    private int _scaled;
    private readonly List<CellBox> _whole = [];
    private readonly List<List<int>> _members = [];

    /// <summary>[S-20908] The icon each card that lies over icons goes with; -1: it is scaled as a card, or an icon.</summary>
    private readonly int[] _over;

    /// <summary>The columns of an edge, and which cards stand over or under each: their places down follow the cards across.</summary>
    private readonly List<List<int>> _edges = [];
    private readonly ScaleScreen _from;
    private readonly ScaleScreen _to;

    private IconColumns(IReadOnlyList<ScaleItem> items, ScaleScreen from, ScaleScreen to)
    {
        (_items, _from, _to) = (items, from, to);
        _over = [.. Enumerable.Range(0, items.Count).Select(i => items[i].Icon || Touches(i) ? -1 : Under(items[i].Box, j => items[j].Icon ? items[j].Box : null, items.Count) ?? -1)];
        Want = new AxisWant(from.Across, to.Across);
        (_group, _place, _x, _moved) = (new int[items.Count], new int[items.Count], new int[items.Count], new bool[items.Count]);
    }

    /// <summary>
    /// [S-20908] Of <paramref name="count"/> widgets the icon a card on <paramref name="card"/> goes with: the one its first corner lies on, else
    /// of those it lies over the one nearest to that corner; null: it lies over none. <paramref name="icon"/>: an icon's box, null for anything else.
    /// </summary>
    internal static int? Under(CellBox card, Func<int, CellBox?> icon, int count)
    {
        (int Off, int Icon)? near = null;
        for (var j = 0; j < count; j++)
        {
            if (icon(j) is { } box && box.Overlaps(card) && (box.Overlaps(card with { W = 1, H = 1 }) ? 0 : Math.Abs(box.X - card.X) + Math.Abs(box.Y - card.Y)) is var off && (near is not { } n || off < n.Off))
            {
                near = (off, j);
            }
        }

        return near?.Icon;
    }

    /// <summary>Whether card <paramref name="i"/> shares an edge with another: it stays by that one then.</summary>
    private bool Touches(int i)
    {
        var a = _items[i].Box;
        return _items.Any(o => !o.Icon && o.Box is var b
            && (((a.Right == b.X || b.Right == a.X) && a.Y < b.Bottom && b.Y < a.Bottom) || ((a.Bottom == b.Y || b.Bottom == a.Y) && a.X < b.Right && b.X < a.Right)));
    }

    /// <summary>[S-20908] Whether <paramref name="i"/> is a card that lies over icons: it goes with one of them and parts none.</summary>
    public bool Over(int i) => _over[i] >= 0;

    /// <summary>The cards over icons put by their icon on one axis: as many cells from it, as large as the screen makes them; hung over the first line, by their share over it.</summary>
    private void Follow(bool across)
    {
        for (var i = 0; i < _over.Length; i++)
        {
            if (_over[i] is not (>= 0 and var j))
            {
                continue;
            }

            var (item, icon) = (_items[i], _items[j].Box);
            var (at, size, least, by, area, there) = across
                ? (item.Box.X, item.Box.W, item.LeastW, icon.X, _from.Across, _to.Across)
                : (item.Box.Y, item.Box.H, item.KeepsHeight ? item.Box.H : item.LeastH, icon.Y, _from.Down, _to.Down);
            var length = !across && item.KeepsHeight ? size : Math.Max(Math.Min(least, size), GridSpace.Nearest(size * there.Area / (double)Math.Max(1, area.Area)));
            var hangs = at < 0;
            var on = across ? _groups[_group[j]] : _places[_place[j]];
            var inside = across ? _x[j] - on.Start : icon.Y - on.Start;
            var block = hangs ? new AxisBlock(at, length, 0, GridSpace.Nearest(at * there.Area / (double)Math.Max(1, area.Area)), Hangs: true)
                : new AxisBlock(at, length, on.Line, on.Off + inside + at - by);
            if (across)
            {
                (_x[i], _group[i]) = (at, _groups.Count);
                _groups.Add(block);
            }
            else
            {
                _place[i] = _places.Count;
                _places.Add(block);
            }
        }
    }

    /// <summary>Where the lines across are wanted: the columns at either edge take their cells first.</summary>
    public AxisWant Want { get; private set; }

    /// <summary>The blocks of columns across the screen: each keeps its columns side by side.</summary>
    public IReadOnlyList<AxisBlock> Groups => _groups;

    /// <summary>Where each icon stands down the screen.</summary>
    public IReadOnlyList<AxisBlock> Places => _places;

    /// <summary>Who stands under whom in a column.</summary>
    public IReadOnlyList<AxisPair> Runs => _runs;

    /// <summary>Whether icon <paramref name="i"/> went on in a column beside its own.</summary>
    public bool Moved(int i) => _moved[i];

    /// <summary>Whether two are icons of one block of columns.</summary>
    public bool Rigid(int i, int j) => _items[i].Icon && _items[j].Icon && _group[i] == _group[j];

    /// <summary>The icons of the block of <paramref name="i"/>; a widget alone.</summary>
    public IReadOnlyList<int> With(int i) => _items[i].Icon ? _members[_group[i]] : [i];

    /// <summary>The cells the whole block of icon <paramref name="i"/> stood in; null for a widget.</summary>
    public CellBox? Whole(int i) => _items[i].Icon ? _whole[_group[i]] : null;

    /// <summary>Icon (or card over icons) <paramref name="i"/> on the axis across, in its block.</summary>
    public AxisSpan Across(int i) => new(_x[i], _x[i] + (Over(i) ? _groups[_group[i]].Size : _items[i].Box.W), Block: _group[i]);

    /// <summary>Icon (or card over icons) <paramref name="i"/> on the axis down.</summary>
    public AxisSpan Down(int i) => new(_items[i].Box.Y, _items[i].Box.Y + (Over(i) ? _places[_place[i]].Size : _items[i].Box.H), Block: _place[i]);

    /// <summary>The icons of <paramref name="items"/>, made on <paramref name="from"/>, laid for <paramref name="to"/>.</summary>
    public static IconColumns Of(IReadOnlyList<ScaleItem> items, ScaleScreen from, ScaleScreen to)
    {
        var laid = new IconColumns(items, from, to);
        var left = Enumerable.Range(0, items.Count).Where(i => items[i].Icon).ToList();
        while (left.Count > 0)
        {
            var first = left.FindIndex(i => AtLeft(items[i].Box) || AtRight(items[i].Box));
            var (edge, start) = (first >= 0, Math.Max(0, first));
            var right = edge && !AtLeft(items[left[start]].Box);
            var group = Together(items, left, left[start], edge);
            var whole = laid.Around(group);
            laid._members.Add(group);
            laid.Lay(group, whole, !edge && whole.H <= to.Area.Rows && whole.W <= to.Area.Cols ? null : right);
        }

        laid._scaled = laid._places.Count;
        laid.Follow(across: true);
        return laid;

        bool AtLeft(CellBox box) => box.X < box.W;

        bool AtRight(CellBox box) => from.Area.Cols - box.Right < box.W;
    }

    /// <summary>The icons of <paramref name="left"/> that stand together with <paramref name="first"/>, taken out of it: within half a box of one another; in columns also those of one column, and of the next one within two boxes up and down, so that one icon taken out parts nothing.</summary>
    private static List<int> Together(IReadOnlyList<ScaleItem> items, List<int> left, int first, bool columns)
    {
        List<int> group = [first];
        left.Remove(first);
        for (var at = 0; at < group.Count; at++)
        {
            var a = items[group[at]].Box;
            group.AddRange(left.Where(j => Near(a, items[j].Box)));
            left.RemoveAll(j => Near(a, items[j].Box));
        }

        group.Sort();
        return group;

        bool Near(CellBox a, CellBox b)
        {
            var (across, down) = (Math.Max(b.X - a.Right, a.X - b.Right), Math.Max(b.Y - a.Bottom, a.Y - b.Bottom));
            return 2 * across < a.W && (columns ? a.X == b.X || down < 2 * a.H : 2 * down < a.H);
        }
    }

    /// <summary>Lay one block; <paramref name="right"/>: its columns keep their cells from the right edge or the left, null: it is scaled as it stands.</summary>
    private void Lay(List<int> group, CellBox whole, bool? right)
    {
        var (from, to) = (_from, _to);
        if (right is null)
        {
            foreach (var i in group)
            {
                (_x[i], _place[i], _group[i]) = (_items[i].Box.X, _places.Count, _groups.Count);
            }

            _places.Add(new AxisBlock(whole.Y, whole.H, 0, Share(whole.Y, whole.H, from.Area.Rows, to.Area.Rows)));
            _groups.Add(new AxisBlock(whole.X, whole.W, 0, Share(whole.X, whole.W, from.Area.Cols, to.Area.Cols)));
            _whole.Add(whole);
            return;
        }

        // From the edge inwards: a column that goes on moves the next ones over.
        var away = right.Value ? -1 : 1;
        var wide = group.Max(i => _items[i].Box.W);
        var columns = group.GroupBy(i => _items[i].Box.X).OrderBy(c => away * c.Key).ToList();
        var pitch = columns.Zip(columns.Skip(1), (a, b) => Math.Abs(b.Key - a.Key)).Where(p => p >= wide && 2 * p < 3 * wide).DefaultIfEmpty(wide).Min();
        var over = 0;
        foreach (var column in columns)
        {
            var more = 0;
            foreach (var i in column)
            {
                _x[i] = column.Key + (over * away * pitch);
            }

            if (Shorter)
            {
                foreach (var (icons, above, under) in Segments(column, i => (_items[i].Box.X, _items[i].Box.Right)))
                {
                    more = Math.Max(more, LaySegment(icons, above, under, (i, run) => _x[i] += run * away * pitch));
                }
            }
            else
            {
                _edges.Add([.. column]);
            }

            over += more;
        }

        var (start, end) = (group.Min(i => _x[i]), group.Max(i => _x[i] + _items[i].Box.W));
        foreach (var i in group)
        {
            _group[i] = _groups.Count;
        }

        var at = right.Value ? to.Area.Cols - (from.Area.Cols - end) - (end - start) : start;
        _groups.Add(new AxisBlock(start, end - start, 0, Math.Max(0, Math.Min(at, to.Area.Cols - (end - start)))));
        _whole.Add(whole);

        // The cards leave the columns their cells, out to the last one that is half full on the lower of the two screens (so it is the same both ways): beside a shorter one there is room under it.
        var full = group.GroupBy(i => _x[i]).Where(c => 2 * c.Sum(i => _items[i].Box.H) >= Math.Min(from.Area.Rows, to.Area.Rows)).ToList();
        if (full.Count > 0)
        {
            var last = full.MaxBy(c => away * c.Key)!;
            var shift = _groups[^1].Off - start;
            Want = right.Value
                ? Want with { Foot = Wider(Want.Foot, (from.Area.Cols - last.Min(i => _items[i].Box.X), to.Area.Cols - last.Key - shift)) }
                : Want with { Head = Wider(Want.Head, (last.Max(i => _items[i].Box.Right), last.Max(i => _x[i] + _items[i].Box.W) + shift)) };
        }

        static (int, int) Wider((int Here, int There) a, (int Here, int There) b) => b.There > a.There ? b : a;
    }

    /// <summary>Whether the other screen has fewer rows: a column may go on beside itself then, and is laid by the cards that stand over and under it here; on one of more rows by those that will there.</summary>
    private bool Shorter => _to.Area.Rows < _from.Area.Rows;

    /// <summary>
    /// Where everything stands across there, worked out: on a screen of as many rows or more the columns of the edges are laid down by the cards over and
    /// under them there. So what is laid by a card on the finer of two screens is on both, and comes back ([S-20893]).
    /// </summary>
    public void StandAcross(AxisSpan[] across)
    {
        _places.RemoveRange(_scaled, _places.Count - _scaled);
        if (_edges.Count > 0)
        {
            _runs.Clear();
        }

        foreach (var column in _edges)
        {
            foreach (var (icons, above, under) in Segments(column, i => (across[i].Start, across[i].End)).ToList())
            {
                _ = LaySegment(icons, above, under, static (_, _) => { }); // ignore: a column that fitted fits
            }
        }

        Follow(across: false);
    }

    /// <summary>The place of a block of <paramref name="size"/> cells: the same share of the room it can go in, so one at an edge stays at it.</summary>
    private static int Share(int at, int size, int from, int to)
        => from <= size ? Math.Max(0, Math.Min(at, to - size)) : Math.Clamp(GridSpace.Nearest(at * (double)(to - size) / (from - size)), 0, Math.Max(0, to - size));

    /// <summary>The icons of one column parted by the cards that stand in it, down the screen: the line each part begins after and the one it ends before.</summary>
    private IEnumerable<(List<int> Icons, int? Above, int? Under)> Segments(IEnumerable<int> column, Func<int, (int Start, int End)> across)
        => column.Select(i =>
        {
            var box = _items[i].Box;
            var (start, end) = across(i);
            int? above = null, under = null;
            for (var j = 0; j < _items.Count; j++)
            {
                if (_items[j] is not { Icon: false } card || Over(j) || across(j) is var (left, right) && (left >= end || right <= start || card.Box.X >= box.Right || card.Box.Right <= box.X))
                {
                    continue;
                }

                above = card.Box.Bottom <= box.Y ? Math.Max(above ?? card.Box.Bottom, card.Box.Bottom) : above;
                under = card.Box.Y >= box.Bottom ? Math.Min(under ?? card.Box.Y, card.Box.Y) : under;
            }

            return (Icon: i, Above: above, Under: under);
        }).GroupBy(i => (i.Above, i.Under)).Select(g => (g.Select(i => i.Icon).OrderBy(i => _items[i].Box.Y).ThenBy(i => i).ToList(), g.Key.Above, g.Key.Under));

    /// <summary>The icons between two lines of a column laid down it, in as many columns side by side as they take; how many more than the one.</summary>
    private int LaySegment(List<int> icons, int? above, int? under, Action<int, int> place)
    {
        var (from, to) = (_from, _to);
        var (first, last) = (above ?? 0, under ?? from.Area.Rows);
        var (low, high) = (Scaled(first), under is null ? to.Area.Rows : Scaled(last));
        var tall = icons.Max(i => _items[i].Box.H);

        // The line of the card under it may lie half a cell short: the card gives that one, no icon moves for it.
        var foothold = under is null ? high : high + 1;

        // The cards over and under it give up to a quarter of theirs before a column goes on beside.
        var room = foothold - low + (above is null && under is null ? 0 : (to.Area.Rows - (high - low)) / 4);
        var most = !Shorter ? icons.Count : Math.Max(1, room / tall);
        var full = 2 * icons.Count * tall > last - first;
        var top = 0;
        for (var run = 0; run * most < icons.Count; run++)
        {
            var part = icons.Skip(run * most).Take(most).ToList();
            var at = new int[part.Count];
            for (var k = 0; k < at.Length; k++)
            {
                // From the line over it, or, near the one under it, from that; a column that fills its room hangs from its top.
                var box = _items[part[k]].Box;
                at[k] = run > 0 ? top + (k * tall)
                    : !full && 2 * (last - box.Bottom) < tall ? high - (last - box.Y)
                    : low + box.Y - first;
            }

            // Up from the foot, as far as needed; never over what is above.
            for (int k = at.Length - 1, foot = foothold; k >= 0; k--)
            {
                foot = at[k] = Math.Min(at[k], foot - _items[part[k]].Box.H);
            }

            for (int k = 0, head = low; k < at.Length; k++)
            {
                at[k] = Math.Max(at[k], head);
                head = at[k] + _items[part[k]].Box.H;
            }

            top = run == 0 ? at[0] : top;

            for (var k = 0; k < at.Length; k++)
            {
                var i = part[k];
                var box = _items[i].Box;
                (_place[i], _moved[i]) = (_places.Count, run > 0);
                _places.Add(new AxisBlock(box.Y, box.H, first, at[k] - low));
                place(i, run);
                if (k > 0 && _items[part[k - 1]].Box.Bottom <= box.Y)
                {
                    _runs.Add(new AxisPair(part[k - 1], i));
                }
            }
        }

        return ((icons.Count + most - 1) / most) - 1;

        int Scaled(int line) => GridSpace.Nearest(new AxisWant(from.Down, to.Down).Of(line));
    }

    private CellBox Around(List<int> icons)
    {
        var (x, y) = (icons.Min(i => _items[i].Box.X), icons.Min(i => _items[i].Box.Y));
        return new CellBox(x, y, icons.Max(i => _items[i].Box.Right) - x, icons.Max(i => _items[i].Box.Bottom) - y);
    }
}
