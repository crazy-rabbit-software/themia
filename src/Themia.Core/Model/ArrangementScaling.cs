using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-20891] [S-20895] A display an arrangement is shown on scaled: its metrics, the visible area it is scaled onto, and
/// the widget scale ([S-850]) its widgets' least sizes are taken at.
/// </summary>
public readonly record struct ScaleTarget(ScaleScreen Screen, double Scale);

/// <summary>
/// [S-20891] [S-20895] A view's design put on another screen (<see cref="Derive"/>), and what was edited there put back into the
/// design (<see cref="WriteBack"/>): the pure map of the boxes (<see cref="ArrangementScale"/>) over a view's live widgets. A
/// fence is scaled as any widget and lays its icons itself (<see cref="DesktopFences.Lay"/>); a rolled-up widget is its
/// head, its open height scaled for when it unrolls. Pure and deterministic.
/// </summary>
public static class ArrangementScaling
{
    /// <summary>[S-20900] How often an edited widget's design lines are put right by what they miss there.</summary>
    private const int MostCorrections = 3;

    /// <summary>[S-20900] How many design boxes an edit tries at the most.</summary>
    private const int MostTries = 24;

    /// <summary>[S-20902] The widgets scaled in all the tries of one edit, about: past sixty of them each more takes from the tries.</summary>
    private const int MostScaled = 1500;

    /// <summary>
    /// [S-20891] Lay <paramref name="target"/> as <paramref name="design"/> stands on <paramref name="on"/>: a placement of every
    /// widget of the design in its drawing order (the target's own of a widget where it has one, so a card showing it keeps
    /// it), each on whole cells of that screen; on a screen of the design's own grid and visible area its very boxes.
    /// <paramref name="shows"/>: which items a searched fence shows (<see cref="DesktopFences.Lay"/>).
    /// <paramref name="kept"/>: the last solution for this target, taken again where nothing it came from changed ([S-20902]).
    /// </summary>
    public static void Derive(Arrangement design, Arrangement target, ScaleTarget on, Func<string, string, bool>? shows = null, ScaleSolution? kept = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(target);
        if (ReferenceEquals(design, target))
        {
            throw new ArgumentException("an arrangement scaled from itself", nameof(target));
        }

        var had = target.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        var placed = design.Widgets.Select(w => had.TryGetValue(w.Widget, out var its) ? its : new WidgetInstance(w.Widget)).ToList();
        target.MadeOn(on.Screen.Grid, on.Screen.Area);
        target.Hold(placed);
        var from = new ScaleScreen(design.Grid, design.Area);
        if (on.Screen == from)
        {
            for (var i = 0; i < placed.Count; i++)
            {
                placed[i].Rect = design.Widgets[i].Rect;
            }

            return;
        }

        var held = HeldIcons(design);
        var free = Enumerable.Range(0, placed.Count).Where(i => !held.Contains(design.Widgets[i])).ToList();
        var items = free.Select(i => Item(design.Widgets[i], design.Grid, on)).ToList();
        var boxes = (kept ?? new ScaleSolution()).Boxes(items, from, on.Screen);
        for (var k = 0; k < free.Count; k++)
        {
            placed[free[k]].Rect = on.Screen.Grid.Frac(Open(design.Widgets[free[k]], boxes[k], from, on));
        }

        // A fence's icons are its own to lay: from its corner there.
        for (var i = 0; i < placed.Count; i++)
        {
            if (held.Contains(design.Widgets[i]))
            {
                var cells = GridBoxes.Cells(design.Widgets[i].Rect, design.Grid).Box;
                placed[i].Rect = on.Screen.Grid.Frac(cells with { X = 0, Y = 0 });
            }
        }

        // ignore: whether anything moved; they were laid anew
        _ = DesktopFences.Lay(target, on.Screen.Metrics, shows);
    }

    /// <summary>
    /// [S-20895] [S-20900] What a change made of <paramref name="shown"/> (the view as <paramref name="on"/> shows it, whose boxes were
    /// <paramref name="before"/>, by widget) written into the view's design. On a screen at least as fine as the design's, across
    /// and down, the design moves to that screen's grid, its boxes the shown ones: nothing is lost, for growing and shrinking
    /// back is the identity ([S-20893]). On any other the design keeps its grid and every box the change left alone, whatever
    /// that screen forced them to: only the widgets the change moved, sized or placed get a design box, the one whose place there
    /// is nearest to where they were left (<see cref="Nearest"/>). <paramref name="kept"/>: how <paramref name="shown"/> was worked out ([S-20902]). Returns which of these it was.
    /// </summary>
    public static WrittenBack WriteBack(Arrangement shown, IReadOnlyDictionary<ViewWidget, FracRect> before, ScaleTarget on, ScaleSolution? kept = null)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(before);
        var design = shown.View.Design;
        if (ReferenceEquals(shown, design))
        {
            throw new ArgumentException("a design has nothing to be written back into itself", nameof(shown));
        }

        // Nothing stood on the design yet: it is made here.
        var there = on.Screen;
        if (before.Count == 0 || (there.Grid.Cols >= design.Grid.Cols && there.Grid.Rows >= design.Grid.Rows && there.Area.Cols >= design.Area.Cols && there.Area.Rows >= design.Area.Rows))
        {
            if (Shows(design, shown, new Arrangement(shown.View), on, kept))
            {
                return WrittenBack.Nothing;
            }

            Take(design, shown, on);
            return WrittenBack.OnThatGrid;
        }

        var had = design.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        var edited = Enumerable.Range(0, shown.Widgets.Count)
            .Where(i => shown.Widgets[i] is var w && (!had.ContainsKey(w.Widget) || !before.TryGetValue(w.Widget, out var was) || !Lattice.Same(was, w.Rect))).ToList();
        if (edited.Count == 0 && design.Widgets.Select(w => w.Widget).SequenceEqual(shown.Widgets.Select(w => w.Widget), ReferenceEqualityComparer.Instance))
        {
            return WrittenBack.Nothing;
        }

        Take(design, Nearest(design, shown, had, before, edited, on));
        return WrittenBack.OnItsGrid;
    }

    /// <summary>
    /// [S-20900] The design with the widgets of <paramref name="edited"/> (their places in <paramref name="shown"/>) on the boxes that
    /// show them nearest to where the change left them, every other widget on its own box. A line begins at what it meets there
    /// (<see cref="Lines"/>), is put right by what it misses, and where that ends beside the drop the boxes a cell or two round
    /// it are tried. A widget moved whole keeps its size in the design.
    /// </summary>
    private static Arrangement Nearest(Arrangement design, Arrangement shown, Dictionary<ViewWidget, WidgetInstance> had, IReadOnlyDictionary<ViewWidget, FracRect> before, List<int> edited, ScaleTarget on)
    {
        var widgets = shown.Widgets;
        var now = widgets.Select(w => GridBoxes.Cells(w.Rect, shown.Grid).Box).ToArray();
        var was = widgets.Select(w => before.TryGetValue(w.Widget, out var rect) ? GridBoxes.Cells(rect, shown.Grid).Box : (CellBox?)null).ToArray();
        var made = widgets.Select((w, i) => was[i] is not null && had.TryGetValue(w.Widget, out var placed) ? GridBoxes.Cells(placed.Rect, design.Grid).Box : (CellBox?)null).ToArray();
        var across = Lines([.. now.Select((b, i) => new Edited(b.X, b.Right, b.Y, b.Bottom, was[i] is { } w ? (w.X, w.Right) : null, made[i] is { } h ? (h.X, h.Right) : null))], on.Screen.Area.Cols, design.Area.Cols);
        var down = Lines([.. now.Select((b, i) => new Edited(b.Y, b.Bottom, b.X, b.Right, was[i] is { } w ? (w.Y, w.Bottom) : null, made[i] is { } h ? (h.Y, h.Bottom) : null))], on.Screen.Area.Rows, design.Area.Rows);

        var held = HeldIcons(shown);
        var free = edited.Where(i => !held.Contains(widgets[i])).ToList();
        bool Icon(int i) => widgets[i].Config is IDesktopItemConfig;
        bool Whole(int i, bool wide) => Icon(i) || (was[i] is { } w && (wide ? w.W == now[i].W : w.H == now[i].H));

        // How many widgets left alone it would come over in the design that it is clear of there.
        int Over(int i, CellBox cells) => Enumerable.Range(0, now.Length).Count(j => made[j] is { } other && !held.Contains(widgets[j]) && !edited.Contains(j) && cells.Overlaps(other) && !now[i].Overlaps(now[j]));

        // Where to begin: at the lines it meets there; beside the icons it stands by, which keep their places to each other
        // on every screen; at its scaled place.
        var (lined, beside, plain) = (new CellBox[now.Length], new CellBox[now.Length], new CellBox[now.Length]);
        foreach (var i in edited)
        {
            var (x, w) = Plain(now[i].X, now[i].W, made[i]?.W, Whole(i, wide: true), on.Screen.Area.Cols, design.Area.Cols);
            var (y, h) = Plain(now[i].Y, now[i].H, made[i]?.H, Whole(i, wide: false), on.Screen.Area.Rows, design.Area.Rows);
            // An icon is its box on every screen.
            plain[i] = Icon(i) ? new CellBox(x, y, now[i].W, now[i].H) : new CellBox(x, y, w, h);
            lined[i] = Icon(i) ? new CellBox(across[i].Start, down[i].Start, now[i].W, now[i].H)
                : new CellBox(across[i].Start, down[i].Start, Sized(across[i], w), Sized(down[i], h));
            beside[i] = Icon(i) && By(i) is { } j ? plain[i] with { X = made[j]!.Value.X + now[i].X - now[j].X, Y = made[j]!.Value.Y + now[i].Y - now[j].Y } : lined[i];
        }

        // The icon left alone nearest to icon i, within half a box of it (one block, ArrangementScale).
        int? By(int i)
        {
            int? near = null;
            for (var j = 0; j < now.Length; j++)
            {
                if (j != i && Icon(j) && made[j] is not null && !held.Contains(widgets[j]) && !edited.Contains(j)
                    && 2 * Gap(i, j, across: true) < now[i].W && 2 * Gap(i, j, across: false) < now[i].H
                    && (near is not { } n || Gap(i, j, across: true) + Gap(i, j, across: false) < Gap(i, n, across: true) + Gap(i, n, across: false)))
                {
                    near = j;
                }
            }

            return near;
        }

        int Gap(int i, int j, bool across) => Math.Max(0, across ? Math.Max(now[j].X - now[i].Right, now[i].X - now[j].Right) : Math.Max(now[j].Y - now[i].Bottom, now[i].Y - now[j].Bottom));

        var probe = new Arrangement(shown.View);
        (Arrangement Made, CellBox[] Cells, CellBox[] Got, (int Off, int Others) Cost) Try(CellBox[] cells)
        {
            var arrangement = new Arrangement(shown.View);
            arrangement.MadeOn(design.Grid, design.KnownArea);
            var touched = new HashSet<int>(edited);
            arrangement.Hold(widgets.Select((w, i) => new WidgetInstance(w.Widget) { Rect = touched.Contains(i) ? design.Grid.Frac(cells[i]) : had[w.Widget].Rect }));
            _ = DesktopFences.Lay(arrangement, new ScaleScreen(arrangement.Grid, arrangement.Area).Metrics); // ignore: whether an icon of a fence moved
            Derive(arrangement, probe, on);
            var got = probe.Widgets.Select(w => GridBoxes.Cells(w.Rect, probe.Grid).Box).ToArray();
            return (arrangement, cells, got, (free.Sum(i => Miss(got[i], now[i]) + (Covering * Over(i, cells[i]))), Enumerable.Range(0, now.Length).Where(i => !touched.Contains(i) && !held.Contains(widgets[i])).Sum(i => Miss(got[i], now[i]))));
        }

        var best = Try(lined);
        var tries = 1;
        foreach (var start in new[] { beside, plain })
        {
            if (best.Cost.Off > 0 && !start.SequenceEqual(lined))
            {
                tries++;
                best = Try(start) is var tried && tried.Cost.CompareTo(best.Cost) < 0 ? tried : best;
            }
        }

        for (var at = best; at.Cost.Off > 0 && tries <= MostCorrections; tries++)
        {
            // Each line by as much as it is off there, in the design's cells.
            var cells = (CellBox[])at.Cells.Clone();
            foreach (var i in free)
            {
                var got = at.Got[i];
                var (left, right) = (Off(now[i].X - got.X, design.Area.Cols, on.Screen.Area.Cols), Off(now[i].Right - got.Right, design.Area.Cols, on.Screen.Area.Cols));
                var (top, bottom) = (Off(now[i].Y - got.Y, design.Area.Rows, on.Screen.Area.Rows), Off(now[i].Bottom - got.Bottom, design.Area.Rows, on.Screen.Area.Rows));
                cells[i] = Pushed(cells[i], left, Whole(i, wide: true) ? left : right, top, Whole(i, wide: false) ? top : bottom);
            }

            at = Try(cells);
            if (at.Cost.CompareTo(best.Cost) < 0)
            {
                best = at;
            }
        }

        // Each try scales the whole view: on a crowded desk fewer, so a drop there does not wait ([S-20902]).
        var most = Math.Clamp(MostScaled / Math.Max(1, now.Length), 6, MostTries);

        // Still beside it: a cell or two round the nearest one, one line after the other, as long as that comes nearer.
        for (var nearer = true; nearer && best.Cost.Off > 0;)
        {
            nearer = false;
            foreach (var (left, right, top, bottom) in Steps)
            {
                if (tries >= most || best.Cost.Off == 0)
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
                    cells[i] = Pushed(cells[i], left, Whole(i, wide: true) ? left : right, top, Whole(i, wide: false) ? top : bottom);
                }

                tries++;
                if (Try(cells) is var tried && tried.Cost.CompareTo(best.Cost) < 0)
                {
                    (best, nearer) = (tried, true);
                }
            }
        }

        // [S-11887] Never an icon on an icon in the design: the nearest free cells there instead.
        var clear = (CellBox[])best.Cells.Clone();
        foreach (var i in free.Where(i => Icon(i) && Enumerable.Range(0, now.Length).Any(j => Icon(j) && !held.Contains(widgets[j]) && !edited.Contains(j) && made[j] is { } other && clear[i].Overlaps(other) && !now[i].Overlaps(now[j]))))
        {
            var screen = ArrangementScreens.Own(design);
            var taken = Occupancy.Of([.. Enumerable.Range(0, now.Length).Where(j => j != i && !held.Contains(widgets[j])).Select(j => design.Grid.Frac(edited.Contains(j) ? clear[j] : made[j]!.Value))], screen);
            var at = design.Grid.Frac(clear[i]);
            if (DesktopGrid.NearestFree((at.W, at.H), at.X, at.Y, taken, screen) is { } spot)
            {
                clear[i] = GridBoxes.Cells(spot, design.Grid).Box;
            }
        }

        return clear.SequenceEqual(best.Cells) ? best.Made : Try(clear).Made;

        // The scaled place of a widget, its design size kept where it was moved whole.
        static (int At, int Size) Plain(int at, int size, int? made, bool whole, int there, int design)
        {
            var scaled = whole && made is { } kept ? kept : Math.Max(1, GridSpace.Nearest(size * design / (double)there));
            var (room, off) = (there - size, design - scaled);
            return (at <= 0 || room <= 0 ? Math.Min(at, 0) : at >= room ? off + at - room : GridSpace.Nearest(at * off / (double)room), scaled);
        }

        // The size between two lines met, unless they stand far closer or farther apart in the design than there.
        static int Sized((int Start, int End) line, int scaled)
            => line.End - line.Start is var size && size >= 1 && Math.Abs(size - scaled) <= Math.Max(2, scaled / 4) ? size : scaled;

        static int Miss(CellBox a, CellBox b) => Math.Abs(a.X - b.X) + Math.Abs(a.Right - b.Right) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Bottom - b.Bottom);

        static CellBox Pushed(CellBox box, int left, int right, int top, int bottom)
            => new(box.X + left, box.Y + top, Math.Max(1, box.W + right - left), Math.Max(1, box.H + bottom - top));

        static int Off(int cells, int design, int there)
            => cells == 0 ? 0 : Math.Sign(cells) * Math.Max(1, GridSpace.Nearest(Math.Abs(cells) * design / (double)there));
    }

    /// <summary>[S-20900] What coming over another widget in the design alone weighs, in cells an edge is off the drop: one two cells off is taken first.</summary>
    private const int Covering = 6;

    /// <summary>[S-20900] The steps tried round the nearest design box: whole, then one edge of one sized.</summary>
    private static readonly (int Left, int Right, int Top, int Bottom)[] Steps =
    [
        (-1, -1, 0, 0), (1, 1, 0, 0), (0, 0, -1, -1), (0, 0, 1, 1), (-2, -2, 0, 0), (2, 2, 0, 0), (0, 0, -2, -2), (0, 0, 2, 2),
        (0, -1, 0, 0), (0, 1, 0, 0), (0, 0, 0, -1), (0, 0, 0, 1), (-1, 0, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 1, 0),
    ];

    /// <summary>Whether <paramref name="design"/> shows on <paramref name="on"/> just as <paramref name="shown"/> stands (its fences' icons aside: they are laid by their fence); it is laid on <paramref name="probe"/>.</summary>
    private static bool Shows(Arrangement design, Arrangement shown, Arrangement probe, ScaleTarget on, ScaleSolution? kept)
    {
        Derive(design, probe, on, kept: kept);
        if (probe.Widgets.Count != shown.Widgets.Count)
        {
            return false;
        }

        var held = HeldIcons(shown);
        for (var i = 0; i < probe.Widgets.Count; i++)
        {
            var (a, b) = (probe.Widgets[i], shown.Widgets[i]);
            if (!ReferenceEquals(a.Widget, b.Widget) || (!held.Contains(b) && !Lattice.Same(a.Rect, b.Rect)))
            {
                return false;
            }
        }

        return true;
    }

    private static void Take(Arrangement design, Arrangement shown, ScaleTarget on)
    {
        design.MadeOn(on.Screen.Grid, on.Screen.Area);
        Boxes(design, shown);
    }

    private static void Take(Arrangement design, Arrangement made)
    {
        design.MadeOn(made.Grid, made.KnownArea);
        Boxes(design, made);
    }

    /// <summary>The boxes and the order of <paramref name="from"/> on the design's own placements: a card showing one keeps it.</summary>
    private static void Boxes(Arrangement design, Arrangement from)
    {
        var had = design.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        design.Hold([.. from.Widgets.Select(w =>
        {
            var placed = had.TryGetValue(w.Widget, out var kept) ? kept : new WidgetInstance(w.Widget);
            placed.Rect = w.Rect;
            return placed;
        })]);
    }

    /// <summary>One widget on one axis of an edit: its lines there now, where it stands on the other axis, its lines before the change and the design's (null: it joined with it).</summary>
    private readonly record struct Edited(int Start, int End, int Side, int SideEnd, (int Start, int End)? Was, (int Start, int End)? Made);

    /// <summary>
    /// [S-20895] The design's lines of what stands at <paramref name="items"/> on a coarser axis of <paramref name="there"/>
    /// visible cells, the design's being <paramref name="design"/>: a line the change left alone keeps its own; one it moved
    /// takes the design line of a widget it meets, else its place between the lines around it that stayed, a widget that kept
    /// its size keeping it in the design's cells.
    /// </summary>
    private static (int Start, int End)[] Lines(Edited[] items, int there, int design)
    {
        // The lines that stayed, as they stand there and in the design: what a place between two of them is read by.
        var known = new SortedDictionary<int, int> { [0] = 0, [there] = design };
        foreach (var item in items)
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
                if (i == self || items[i] is not { Was: { } was, Made: { } made })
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
                return line <= 0 ? line : design + (line - there);
            }

            var after = lines.FindIndex(l => l.Key >= line);
            var (a, b) = (lines[after - 1], lines[after]);
            return GridSpace.Nearest(a.Value + ((line - a.Key) * (b.Value - a.Value) / (double)(b.Key - a.Key)));
        }
    }

    /// <summary>The icons the fences of <paramref name="arrangement"/> hold.</summary>
    private static HashSet<WidgetInstance> HeldIcons(Arrangement arrangement)
    {
        var free = new HashSet<WidgetInstance>(DesktopFences.FreeIcons(arrangement), ReferenceEqualityComparer.Instance);
        return new HashSet<WidgetInstance>(arrangement.Widgets.Where(w => w.Config is IDesktopItemConfig && !free.Contains(w)), ReferenceEqualityComparer.Instance);
    }

    /// <summary>A widget as the scale takes it: the box it stands in on the design's grid, its least size on the screen it goes to.</summary>
    private static ScaleItem Item(WidgetInstance widget, GridSpace grid, ScaleTarget on)
    {
        var scale = WidgetScale.For(widget, on.Scale);
        var up = Themia.Sdk.Bases.Head.RollUps.IsUp(widget.Config);
        var stands = GridBoxes.Cells(FenceCells.Standing(widget.Rect, widget.Config, grid, scale), grid).Box;
        if (widget.Config is IDesktopItemConfig)
        {
            return new ScaleItem(stands, stands.W, stands.H) { Icon = true };
        }

        var (leastW, leastH) = Least(widget, on.Screen, scale);
        return new ScaleItem(stands, leastW, leastH) { KeepsHeight = up };
    }

    /// <summary>[S-2438] The least cells a widget is given: its kind's at its content's scale; a kind no module declares the [S-08] floor.</summary>
    private static (int W, int H) Least(WidgetInstance widget, ScaleScreen on, double scale)
    {
        var (w, h) = ModuleCatalog.TryOf(widget.Config, out _) && SizeFit.Limits(widget, on.Metrics, scale) is { } limits
            ? (limits.Width.Min, limits.Height.Min)
            : GridGeometry.MinFraction(on.Metrics);
        return (Math.Max(1, on.Grid.Col(w)), Math.Max(1, on.Grid.Row(h)));
    }

    /// <summary>[S-13012] The box a widget keeps: the one it stands in, or, rolled up, its open one from the edge its head stands on, its height scaled as any is.</summary>
    private static CellBox Open(WidgetInstance widget, CellBox stands, ScaleScreen from, ScaleTarget on)
    {
        if (!Themia.Sdk.Bases.Head.RollUps.IsUp(widget.Config))
        {
            return stands;
        }

        var was = GridBoxes.Cells(widget.Rect, from.Grid).Box;
        var scaled = from.Down == on.Screen.Down ? was.H : was.H * on.Screen.Area.Rows / (double)from.Area.Rows;
        var height = Math.Max(stands.H, GridSpace.Nearest(scaled));
        var foot = FenceCells.AtFoot(widget.Config);
        return stands with { Y = foot ? stands.Bottom - height : stands.Y, H = height };
    }
}

/// <summary>[S-20895] What writing an edit back into the design took.</summary>
public enum WrittenBack
{
    /// <summary>The design shows it already.</summary>
    Nothing,

    /// <summary>The design keeps its grid (its finer axes), only the edited lines moved.</summary>
    OnItsGrid,

    /// <summary>The design is on the grid of the screen edited on.</summary>
    OnThatGrid,
}
