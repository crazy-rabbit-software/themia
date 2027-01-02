using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-20900] [S-20904] Where the widgets an edit on a coarser display moved, sized or placed come to stand: the search for the design
/// boxes whose place there is nearest to where they were left, every other widget on its own design box. A line begins at what it
/// meets there (<see cref="Lines"/>), is put right by what it misses, and where that ends beside the drop the boxes a cell or two
/// round it are tried. A widget moved whole keeps its size in the design. What a run of arrows shows before it lands and what its landing stores is one of these, the same one.
/// <para>
/// It holds whole numbers alone, read from the arrangements when it is made (<see cref="Of"/>): it writes nothing, and a change after
/// that says nothing to it. Each try scales the whole view once.
/// </para>
/// </summary>
public sealed class Settling
{
    /// <summary>[S-20900] How often an edited widget's design lines are put right by what they miss there.</summary>
    private const int MostCorrections = 3;

    /// <summary>[S-20900] How many design boxes an edit tries at the most.</summary>
    private const int MostTries = 24;

    /// <summary>[S-20902] The widgets scaled in all the tries of one edit, about: past sixty of them each more takes from the tries.</summary>
    private const int MostScaled = 1500;

    /// <summary>One widget as the search reads it: its box on the display now, before the edit (null: it joined with it) and in the design, its least size there, and what holds its size. One a fence holds is that alone: its fence places it.</summary>
    /// <param name="Head">The rows of a rolled-up widget's head; 0: it is open.</param>
    private readonly record struct Fact(CellBox Now, CellBox? Was, CellBox? Made, int LeastW, int LeastH, int Head, bool Foot, bool Icon, bool Held)
    {
        public bool Edited => !Held && (Made is null || Was != Now);

        /// <summary>[S-13012] What it stands in of its box <paramref name="box"/>: the box, or, rolled up, its head at the edge it stands on.</summary>
        public CellBox Stands(CellBox box)
        {
            var height = Head == 0 ? box.H : Math.Min(box.H, Head);
            return box with { Y = Foot && Head > 0 ? box.Bottom - height : box.Y, H = height };
        }
    }

    private readonly Fact[] _facts;
    private readonly CellBox[] _wanted;

    /// <summary>The way back of the lines on each axis, from the display to the design.</summary>
    private readonly AxisWant _across, _down;
    private readonly ScaleScreen _design;
    private readonly ScaleScreen _there;

    /// <summary>[S-25106] What the free icons are laid by, and the cells of their grid in the design and there; null where they stand free.</summary>
    private readonly IconLaw _law;
    private readonly (IconCells Design, IconCells There)? _cells;
    private bool _done;
    private (CellBox[] Cells, CellBox[] Got) _found;

    private Settling(Fact[] facts, ScaleScreen design, ScaleScreen there, IconLaw law)
    {
        (_facts, _design, _there, _law) = (facts, design, there, law);
        _cells = IconCells.Of(law, design.Metrics) is { } made && IconCells.Of(law, there.Metrics) is { } shown ? (made, shown) : null;
        _across = IconColumns.Of([.. Enumerable.Range(0, facts.Length).Where(i => facts[i] is { Held: false, Icon: true, Edited: false }).Select(i => Item(i, facts[i].Made!.Value))], design, there).Want.Back;
        _down = new AxisWant(there.Down, design.Down);
        _wanted = [.. facts.Select((_, i) => Wanted(i))];
    }

    /// <summary>
    /// The search for what a change made of <paramref name="shown"/> (<paramref name="design"/> on <paramref name="on"/>, whose boxes were
    /// <paramref name="before"/>). <paramref name="held"/> says of an icon by its id whether a fence will hold it, where the
    /// change is not made yet (null: as the arrangement has it).
    /// </summary>
    internal static Settling Of(Arrangement design, Arrangement shown, IReadOnlyDictionary<ViewWidget, FracRect> before, ScaleTarget on, Func<string, bool?>? held = null)
    {
        var had = design.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        var fenced = ArrangementScaling.HeldIcons(shown);
        return new Settling(
            [.. shown.Widgets.Select(w =>
            {
                if (w.Config is IDesktopItemConfig && (held?.Invoke(w.Id) ?? fenced.Contains(w)))
                {
                    return new Fact { Held = true };
                }

                var item = ArrangementScaling.Item(w, shown.Grid, on);
                CellBox? was = before.TryGetValue(w.Widget, out var rect) ? GridBoxes.Cells(rect, shown.Grid).Box : null;
                CellBox? made = was is not null && had.TryGetValue(w.Widget, out var placed) ? GridBoxes.Cells(placed.Rect, design.Grid).Box : null;
                return new Fact(GridBoxes.Cells(w.Rect, shown.Grid).Box, was, made, item.LeastW, item.LeastH,
                    item.KeepsHeight ? FenceCells.HeadRows(w.Config, WidgetScale.For(w, on.Scale)) : 0, FenceCells.AtFoot(w.Config), item.Icon, Held: false);
            })],
            ArrangementScreens.Made(design, on.Screen),
            on.Screen,
            design.View.IconLaw);
    }

    /// <summary>How often the view was scaled for it.</summary>
    internal int Tries { get; private set; }

    /// <summary>Whether the search is over: the places are the ones a landing stores.</summary>
    public bool Done => _done;

    /// <summary>Whether <paramref name="other"/> asks the same: the same boxes, sizes and screens. Its answer is this one's then.</summary>
    internal bool Asks(Settling other) => _design == other._design && _there == other._there && _law == other._law && _facts.AsSpan().SequenceEqual(other._facts);

    /// <summary>[S-20904] The search to its end, once.</summary>
    public void Finish()
    {
        if (!_done)
        {
            Search();
            _done = true;
        }
    }

    /// <summary>The design box found for widget <paramref name="index"/> of the arrangement; null for one the edit left alone and for one a fence holds.</summary>
    internal CellBox? Design(int index) => _done && _facts[index].Edited ? _found.Cells[index] : null;

    /// <summary>[S-20904] Where edited widget <paramref name="index"/> comes to stand on the display (rolled up, its head); null where <see cref="Design"/> is.</summary>
    public FracRect? Place(int index) => _done && _facts[index].Edited ? _there.Grid.Frac(_facts[index].Stands(_found.Got[index])) : null;

    /// <summary>One set of design boxes scaled to the display: what the edited widgets miss there, and what the others do.</summary>
    private readonly record struct Attempt(CellBox[] Cells, CellBox[] Got, (int Off, int Others) Cost);

    /// <summary>The search; what it found is in <see cref="_found"/> at its end.</summary>
    private void Search()
    {
        var facts = _facts;
        var count = facts.Length;
        var free = Enumerable.Range(0, count).Where(i => facts[i].Edited).ToList();
        if (free.Count == 0)
        {
            _found = ([.. facts.Select(f => f.Made ?? default)], [.. facts.Select(f => f.Now)]);
            return;
        }

        // What stands on the desk itself: the icons a fence holds are its own to lay.
        var desk = Enumerable.Range(0, count).Where(i => !facts[i].Held).ToArray();
        var across = new (int Start, int End)[count];
        var down = new (int Start, int End)[count];
        var (columns, rows) = (Lines([.. desk.Select(i => Line(facts[i], wide: true))], _across), Lines([.. desk.Select(i => Line(facts[i], wide: false))], _down));
        for (var k = 0; k < desk.Length; k++)
        {
            (across[desk[k]], down[desk[k]]) = (columns[k], rows[k]);
        }

        // Where to begin: at the lines it meets there; beside the icons it stands by, which keep their places to each other
        // on every screen; at its scaled place.
        var (lined, beside, plain) = (new CellBox[count], new CellBox[count], new CellBox[count]);
        foreach (var i in free)
        {
            var now = facts[i].Now;
            var (x, w) = Plain(now.X, now.W, facts[i].Made?.W, Whole(i, wide: true), _across);
            var (y, h) = Plain(now.Y, now.H, facts[i].Made?.H, Whole(i, wide: false), _down);

            // An icon is its box on every screen.
            var icon = facts[i].Icon;
            plain[i] = icon ? new CellBox(x, y, now.W, now.H) : new CellBox(x, y, w, h);
            lined[i] = icon ? new CellBox(across[i].Start, down[i].Start, now.W, now.H)
                : new CellBox(across[i].Start, down[i].Start, Sized(across[i], w), Sized(down[i], h));
            CellBox? nearer = null;
            if (!icon && Under(i) is { } under)
            {
                // [S-20908] Let go over icons: it goes with the one at its corner.
                var (made, there) = (facts[under].Made!.Value, facts[under].Now);
                lined[i] = plain[i] with { X = now.X < 0 ? x : made.X + now.X - there.X, Y = now.Y < 0 ? y : made.Y + now.Y - there.Y };

                // In the empty part of a column that went on beside its own no place of the design shows there: nearer the icon then.
                nearer = lined[i] with { X = Math.Clamp(lined[i].X, made.X - (made.W / 3), made.X + made.W - 1), Y = Math.Clamp(lined[i].Y, made.Y - (made.H / 3), made.Y + made.H - 1) };
            }

            if (icon && _cells is { } cells)
            {
                // [S-25106] The cell that is shown there; the one as far from the icon next to it as there, which goes where that goes.
                var at = cells.There.Nearest(now);
                lined[i] = cells.Design.Box(cells.There.Back(cells.Design, at));
                beside[i] = NextTo(at, cells.There) is var (other, acrossIt, downIt) ? Stepped(cells.Design, facts[other].Made!.Value, acrossIt, downIt) : lined[i];
                plain[i] = cells.Design.Box(cells.Design.Nearest(plain[i]));
                continue;
            }

            beside[i] = icon && By(i) is { } j ? plain[i] with { X = facts[j].Made!.Value.X + now.X - facts[j].Now.X, Y = facts[j].Made!.Value.Y + now.Y - facts[j].Now.Y } : nearer ?? lined[i];
        }

        var best = Try(lined, free, desk);
        foreach (var start in new[] { beside, plain })
        {
            if (best.Cost.Off > 0 && !start.SequenceEqual(lined))
            {
                best = Try(start, free, desk) is var tried && tried.Cost.CompareTo(best.Cost) < 0 ? tried : best;
            }
        }

        for (var at = best; at.Cost.Off > 0 && Tries <= MostCorrections;)
        {
            // Each line by as much as it is off there, in the design's cells.
            var cells = (CellBox[])at.Cells.Clone();
            foreach (var i in free)
            {
                var (now, got) = (_wanted[i], at.Got[i]);
                if (facts[i].Icon && _cells is { } grid)
                {
                    // By as many cells as it is off there.
                    var (from, to) = (grid.There.Nearest(got), grid.There.Nearest(now));
                    var high = grid.There.Rows;
                    cells[i] = Stepped(grid.Design, cells[i], (to / high) - (from / high), (to % high) - (from % high));
                    continue;
                }

                var (left, right) = (Off(now.X - got.X, _design.Area.Cols, _there.Area.Cols), Off(now.Right - got.Right, _design.Area.Cols, _there.Area.Cols));
                var (top, bottom) = (Off(now.Y - got.Y, _design.Area.Rows, _there.Area.Rows), Off(now.Bottom - got.Bottom, _design.Area.Rows, _there.Area.Rows));
                cells[i] = Pushed(cells[i], left, Whole(i, wide: true) ? left : right, top, Whole(i, wide: false) ? top : bottom);
            }

            at = Try(cells, free, desk);
            best = at.Cost.CompareTo(best.Cost) < 0 ? at : best;
        }

        // Each try scales the whole view: on a crowded desk fewer, so a drop there does not wait ([S-20902]).
        var most = Math.Clamp(MostScaled / Math.Max(1, count), 6, MostTries);

        // Still beside it: a cell or two round the nearest one, one line after the other, as long as that comes nearer.
        for (var nearer = true; nearer && best.Cost.Off > 0;)
        {
            nearer = false;
            foreach (var (left, right, top, bottom) in Steps)
            {
                if (Tries >= most || best.Cost.Off == 0)
                {
                    break;
                }

                if ((left != right && free.TrueForAll(i => Whole(i, wide: true))) || (top != bottom && free.TrueForAll(i => Whole(i, wide: false))))
                {
                    continue;
                }

                var cells = (CellBox[])best.Cells.Clone();
                foreach (var i in free)
                {
                    if (facts[i].Icon && _cells is { } grid)
                    {
                        cells[i] = Stepped(grid.Design, cells[i], left, top);
                        continue;
                    }

                    cells[i] = Pushed(cells[i], left, Whole(i, wide: true) ? left : right, top, Whole(i, wide: false) ? top : bottom);
                }

                if (Try(cells, free, desk) is var tried && tried.Cost.CompareTo(best.Cost) < 0)
                {
                    (best, nearer) = (tried, true);
                }
            }
        }

        // [S-11887] Never an icon on an icon in the design: the nearest free cells there instead.
        var clear = (CellBox[])best.Cells.Clone();
        foreach (var i in free.Where(i => _cells is null && facts[i].Icon && Array.Exists(desk, j => facts[j] is { Icon: true, Edited: false, Made: { } other } && clear[i].Overlaps(other) && !facts[i].Now.Overlaps(facts[j].Now))))
        {
            var screen = _design.Metrics;
            var taken = Occupancy.Of([.. desk.Where(j => j != i).Select(j => _design.Grid.Frac(facts[j].Edited ? clear[j] : facts[j].Made!.Value))], screen);
            var at = _design.Grid.Frac(clear[i]);
            if (DesktopGrid.NearestFree((at.W, at.H), at.X, at.Y, taken, screen) is { } spot)
            {
                clear[i] = GridBoxes.Cells(spot, _design.Grid).Box;
            }
        }

        best = clear.SequenceEqual(best.Cells) ? best : Try(clear, free, desk);
        _found = (best.Cells, best.Got);
    }

    /// <summary>The design with the widgets of <paramref name="free"/> on <paramref name="cells"/>, scaled to the display.</summary>
    private Attempt Try(CellBox[] cells, List<int> free, int[] desk)
    {
        Tries++;

        // [S-6608] In reach on the screen the design was made on too: it alone is brought there, nothing else for it ([S-20900]).
        cells = (CellBox[])cells.Clone();
        foreach (var i in free)
        {
            cells[i] = ArrangementScale.Reached(cells[i], _facts[i].Icon, _design);
        }

        if (_cells is { } grid)
        {
            // [S-25103] [S-25106] An icon in a cell of the design that nothing has: what the drop leaves is in one there and here.
            var icons = desk.Where(i => _facts[i].Icon).ToList();
            var kept = grid.Design.Keep([.. icons.Select(At)], k => _facts[icons[k]].Edited, grid.Design.Touched(desk.Where(i => !_facts[i].Icon).Select(i => _facts[i].Stands(At(i)))));
            for (var k = 0; k < icons.Count; k++)
            {
                if (_facts[icons[k]].Edited)
                {
                    cells[icons[k]] = kept[k];
                }
            }
        }

        var boxes = ArrangementScale.Boxes(
            [.. desk.Select(i => Item(i, At(i)))], _design, _there, _law);
        var got = new CellBox[cells.Length];
        for (var k = 0; k < desk.Length; k++)
        {
            got[desk[k]] = ArrangementScaling.Open(At(desk[k]).H, boxes[k], _facts[desk[k]].Head > 0, _facts[desk[k]].Foot, _design, _there);
        }

        var over = free.Where(i => !_facts[i].Icon && Under(i) is not null).ToHashSet();
        return new Attempt(cells, got, (
            free.Sum(i => Miss(got[i], _wanted[i]) + (Covering * desk.Count(j => _facts[j] is { Edited: false, Made: { } other } && cells[i].Overlaps(other) && !_facts[i].Now.Overlaps(_facts[j].Now) && !(_facts[j].Icon && over.Contains(i)))))
                + free.Where(i => _facts[i].Icon).Sum(i => OnWidget * desk.Count(j => j != i && Comes(i, j))),
            desk.Where(i => !_facts[i].Edited).Sum(i => Miss(got[i], _facts[i].Now))));

        CellBox At(int i) => _facts[i].Edited ? cells[i] : _facts[i].Made!.Value;

        // [S-20900] An icon that would come over a widget on the display, which the edit left beside it.
        bool Comes(int i, int j) => _facts[i].Stands(got[i]).Overlaps(_facts[j].Stands(got[j])) && !_facts[i].Stands(_facts[i].Now).Overlaps(_facts[j].Stands(_facts[j].Now));
    }

    /// <summary>[S-25106] The cell <paramref name="across"/> columns and <paramref name="down"/> rows on from the one <paramref name="icon"/> is in.</summary>
    private static CellBox Stepped(IconCells cells, CellBox icon, int across, int down)
        => cells.Nearest(icon) is var at ? cells.Box(cells.Cell((at / cells.Rows) + across, (at % cells.Rows) + down)) : icon;

    /// <summary>[S-25106] The icon left alone that stands nearest to cell <paramref name="at"/> of the display, and how many columns and rows the cell is from it.</summary>
    private (int Icon, int Across, int Down)? NextTo(int at, IconCells there)
    {
        (int Icon, int Across, int Down)? next = null;
        for (var j = 0; j < _facts.Length; j++)
        {
            if (_facts[j] is { Held: false, Icon: true, Edited: false, Made: not null } other && there.On(other.Now) is { } cell)
            {
                var (across, down) = ((at / there.Rows) - (cell / there.Rows), (at % there.Rows) - (cell % there.Rows));
                if (next is not { } so || Math.Abs(across) + Math.Abs(down) < Math.Abs(so.Across) + Math.Abs(so.Down))
                {
                    next = (j, across, down);
                }
            }
        }

        return next;
    }

    private ScaleItem Item(int i, CellBox design) => new(_facts[i].Stands(design), _facts[i].LeastW, _facts[i].LeastH) { Icon = _facts[i].Icon, KeepsHeight = _facts[i].Head > 0 };

    /// <summary>[S-20908] The icon left alone that card <paramref name="i"/> goes with where it was let go.</summary>
    private int? Under(int i) => IconColumns.Under(_facts[i].Now, j => j != i && _facts[j] is { Held: false, Icon: true, Edited: false } icon ? icon.Now : null, _facts.Length);

    /// <summary>
    /// Where widget <paramref name="i"/> is to stand there: where it was let go. One moved whole that had been squeezed there ([S-20892]) takes the
    /// size its own of the design has there again, from the same first line, or the last one inside the screen; and it stays in reach.
    /// </summary>
    private CellBox Wanted(int i)
    {
        var (fact, now) = (_facts[i], _facts[i].Now);
        if (fact.Icon || fact.Made is not { } made)
        {
            return now;
        }

        var (x, w) = Own(now.X, now.W, made.W, Whole(i, wide: true), _across);
        var (y, h) = Own(now.Y, now.H, made.H, Whole(i, wide: false), _down);
        return ArrangementScale.Reached(new CellBox(x, y, w, h), icon: false, _there);

        static (int At, int Size) Own(int at, int size, int made, bool whole, AxisWant back)
        {
            var (start, there) = (Plain(at, size, made, whole, back).At, back.From.Area);
            return !whole || GridSpace.Nearest(back.Back.Of(start + made) - back.Back.Of(start)) is var own && Math.Abs(own - size) <= 1 ? (at, size)
                : (at + size <= there ? Math.Max(Math.Min(at, 0), Math.Min(at, there - own)) : at, own);
        }
    }

    /// <summary>Whether widget <paramref name="i"/> was moved whole on an axis: an icon always, any other that is as long as before.</summary>
    private bool Whole(int i, bool wide) => _facts[i].Icon || (_facts[i] is { Was: { } was, Now: var now } && (wide ? was.W == now.W : was.H == now.H));

    /// <summary>The icon left alone nearest to icon <paramref name="i"/>, within half a box of it (one block, <see cref="ArrangementScale"/>).</summary>
    private int? By(int i)
    {
        int? near = null;
        for (var j = 0; j < _facts.Length; j++)
        {
            if (_facts[j] is { Held: false, Icon: true, Edited: false }
                && 2 * Gap(i, j, across: true) < _facts[i].Now.W && 2 * Gap(i, j, across: false) < _facts[i].Now.H
                && (near is not { } n || Gap(i, j, across: true) + Gap(i, j, across: false) < Gap(i, n, across: true) + Gap(i, n, across: false)))
            {
                near = j;
            }
        }

        return near;
    }

    private int Gap(int i, int j, bool across)
    {
        var (a, b) = (_facts[i].Now, _facts[j].Now);
        return Math.Max(0, across ? Math.Max(b.X - a.Right, a.X - b.Right) : Math.Max(b.Y - a.Bottom, a.Y - b.Bottom));
    }

    private static Edited Line(Fact fact, bool wide)
    {
        var (now, was, made) = (fact.Now, fact.Was, fact.Made);
        return wide
            ? new Edited(fact.Icon, now.X, now.Right, now.Y, now.Bottom, was is { } w ? (w.X, w.Right) : null, made is { } m ? (m.X, m.Right) : null)
            : new Edited(fact.Icon, now.Y, now.Bottom, now.X, now.Right, was is { } v ? (v.Y, v.Bottom) : null, made is { } n ? (n.Y, n.Bottom) : null);
    }

    /// <summary>The scaled place of a widget on an axis, its design size kept where it was moved whole.</summary>
    private static (int At, int Size) Plain(int at, int size, int? made, bool whole, AxisWant back)
    {
        var (there, design) = (back.From.Area, back.To.Area);
        var scaled = whole && made is { } kept ? kept : Math.Max(1, GridSpace.Nearest(back.Of(at + size) - back.Of(at)));
        var start = GridSpace.Nearest(back.Of(at));
        return (at == 0 ? 0 : at + size == there ? design - scaled : at > 0 && at + size < there ? Math.Max(0, Math.Min(start, design - scaled)) : start, scaled);
    }

    /// <summary>The size between two lines met, unless they stand far closer or farther apart in the design than there.</summary>
    private static int Sized((int Start, int End) line, int scaled)
        => line.End - line.Start is var size && size >= 1 && Math.Abs(size - scaled) <= Math.Max(2, scaled / 4) ? size : scaled;

    private static int Miss(CellBox a, CellBox b) => Math.Abs(a.X - b.X) + Math.Abs(a.Right - b.Right) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Bottom - b.Bottom);

    private static CellBox Pushed(CellBox box, int left, int right, int top, int bottom)
        => new(box.X + left, box.Y + top, Math.Max(1, box.W + right - left), Math.Max(1, box.H + bottom - top));

    private static int Off(int cells, int design, int there)
        => cells == 0 ? 0 : Math.Sign(cells) * Math.Max(1, GridSpace.Nearest(Math.Abs(cells) * design / (double)there));

    /// <summary>[S-20900] What coming over another widget in the design alone weighs, in cells an edge is off the drop: one two cells off is taken first.</summary>
    private const int Covering = 6;

    /// <summary>[S-20900] What an icon coming over a widget on the display weighs, where the edit left it beside: any clear place is nearer.</summary>
    private const int OnWidget = 1000;

    /// <summary>[S-20900] The steps tried round the nearest design box: whole, then one edge of one sized.</summary>
    private static readonly (int Left, int Right, int Top, int Bottom)[] Steps =
    [
        (-1, -1, 0, 0), (1, 1, 0, 0), (0, 0, -1, -1), (0, 0, 1, 1), (-2, -2, 0, 0), (2, 2, 0, 0), (0, 0, -2, -2), (0, 0, 2, 2),
        (0, -1, 0, 0), (0, 1, 0, 0), (0, 0, 0, -1), (0, 0, 0, 1), (-1, 0, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 1, 0),
    ];

    /// <summary>One widget on one axis of an edit: its lines there now, where it stands on the other axis, its lines before the change and the design's (null: it joined with it).</summary>
    private readonly record struct Edited(bool Icon, int Start, int End, int Side, int SideEnd, (int Start, int End)? Was, (int Start, int End)? Made);

    /// <summary>
    /// [S-20895] The design's lines of what stands at <paramref name="items"/> on a coarser axis, whose lines <paramref name="back"/>
    /// takes to the design's: a line the change left alone keeps its own; one it moved
    /// takes the design line of a widget it meets, else its place between the lines around it that stayed, a widget that kept
    /// its size keeping it in the design's cells.
    /// </summary>
    private static (int Start, int End)[] Lines(Edited[] items, AxisWant back)
    {
        var (there, design) = (back.From.Area, back.To.Area);
        // The lines that stayed, as they stand there and in the design: what a place between two of them is read by.
        // Those of the icons do not: they keep their cells, and what they take at an edge the way back knows.
        var known = new SortedDictionary<int, int> { [0] = 0, [there] = design };
        foreach (var edge in new[] { back.Head.Here, there - back.Foot.Here })
        {
            known.TryAdd(edge, GridSpace.Nearest(back.Of(edge)));
        }

        foreach (var item in items.Where(i => !i.Icon))
        {
            if (item is { Was: { } was, Made: { } made })
            {
                if (was.Start == item.Start)
                {
                    known.TryAdd(item.Start, made.Start);
                }

                if (was.End == item.End)
                {
                    known.TryAdd(item.End, made.End);
                }
            }
        }

        var lines = known.ToList();
        for (var i = 1; i < lines.Count; i++)
        {
            // Never backwards: a line pushed there past one the design has it before says nothing about the places between.
            if (lines[i].Value < lines[i - 1].Value)
            {
                lines.RemoveAt(i--);
            }
        }

        return [.. items.Select((item, i) =>
        {
            if (item is not { Was: { } was, Made: { } made })
            {
                return (Meets(i, item.Start) ?? Place(item.Start), Meets(i, item.End) ?? Place(item.End));
            }

            var (stays, ends) = (was.Start == item.Start, was.End == item.End);
            var start = stays ? made.Start : Meets(i, item.Start);
            var end = ends ? made.End : Meets(i, item.End);
            if (item.End - item.Start == was.End - was.Start && !(stays && ends))
            {
                // Moved whole: as wide in the design as it was, from the side that meets something.
                var size = made.End - made.Start;
                var at = start ?? (end is { } foot ? foot - size : Place(item.Start));
                return (at, start is not null && end is { } both ? both : at + size);
            }

            return (start ?? Place(item.Start), end ?? Place(item.End));
        })];

        // The design's line of a widget that stayed and has an edge at this line, one beside or under it first.
        int? Meets(int self, int line)
        {
            int? far = null;
            for (var i = 0; i < items.Length; i++)
            {
                if (i == self || (items[i].Icon && !items[self].Icon) || items[i] is not { Was: { } was, Made: { } made })
                {
                    continue;
                }

                int? at = was.Start == items[i].Start && line == items[i].Start ? made.Start : was.End == items[i].End && line == items[i].End ? made.End : null;
                if (at is null)
                {
                    continue;
                }

                if (items[i].Side <= items[self].SideEnd && items[self].Side <= items[i].SideEnd)
                {
                    return at;
                }

                far ??= at;
            }

            return far;
        }

        int Place(int line)
        {
            if (line <= 0 || line >= there)
            {
                return GridSpace.Nearest(line * design / (double)there);
            }

            var after = lines.FindIndex(l => l.Key >= line);
            var (a, b) = (lines[after - 1], lines[after]);
            return GridSpace.Nearest(a.Value + ((line - a.Key) * (b.Value - a.Value) / (double)(b.Key - a.Key)));
        }
    }
}
