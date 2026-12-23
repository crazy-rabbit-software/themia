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
    /// <summary>[S-20895] How often a design's lines are corrected by what they miss there before the design moves to that screen's grid.</summary>
    private const int MostCorrections = 4;

    /// <summary>
    /// [S-20891] Lay <paramref name="target"/> as <paramref name="design"/> stands on <paramref name="on"/>: a placement of every
    /// widget of the design in its drawing order (the target's own of a widget where it has one, so a card showing it keeps
    /// it), each on whole cells of that screen; on a screen of the design's own grid its very boxes.
    /// <paramref name="shows"/>: which items a searched fence shows (<see cref="DesktopFences.Lay"/>).
    /// </summary>
    public static void Derive(Arrangement design, Arrangement target, ScaleTarget on, Func<string, string, bool>? shows = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(target);
        if (ReferenceEquals(design, target))
        {
            throw new ArgumentException("an arrangement scaled from itself", nameof(target));
        }

        var had = target.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        var placed = design.Widgets.Select(w => had.TryGetValue(w.Widget, out var kept) ? kept : new WidgetInstance(w.Widget)).ToList();
        target.MadeOn(on.Screen.Grid, on.Screen.Area);
        target.Hold(placed);
        if (on.Screen.Grid == design.Grid)
        {
            for (var i = 0; i < placed.Count; i++)
            {
                placed[i].Rect = design.Widgets[i].Rect;
            }

            return;
        }

        var from = new ScaleScreen(design.Grid, design.Area);
        var held = HeldIcons(design);
        var free = Enumerable.Range(0, placed.Count).Where(i => !held.Contains(design.Widgets[i])).ToList();
        var items = free.Select(i => Item(design.Widgets[i], design.Grid, on)).ToList();
        var boxes = ArrangementScale.Boxes(items, from, on.Screen);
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
    /// [S-20895] What a change made of <paramref name="shown"/> (the view as <paramref name="on"/> shows it, whose boxes were
    /// <paramref name="before"/>, by widget) written into the view's design, so that it shows there exactly as the change left
    /// it: nothing the user did not move stands elsewhere. On an axis on which that screen has at least the design's cells the
    /// design moves to that screen's grid, its boxes the shown ones: nothing is lost, for growing and shrinking back is the
    /// identity ([S-20893]). On a coarser axis the design keeps its grid and every line the change left alone; a line it moved
    /// goes to the design line of what it meets there now, else to its scaled place. What that shows is looked at each time and
    /// corrected; where no design on the finer grid shows it exactly, the design moves to that screen's grid whole. Returns
    /// which of these it was.
    /// </summary>
    public static WrittenBack WriteBack(Arrangement shown, IReadOnlyDictionary<ViewWidget, FracRect> before, ScaleTarget on)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(before);
        var design = shown.View.Design;
        if (ReferenceEquals(shown, design))
        {
            throw new ArgumentException("a design has nothing to be written back into itself", nameof(shown));
        }

        var probe = new Arrangement(shown.View);
        if (Shows(design, shown, probe, on))
        {
            return WrittenBack.Nothing;
        }

        // Nothing stood on the design yet: it is made here.
        var (finerX, finerY) = (on.Screen.Grid.Cols >= design.Grid.Cols, on.Screen.Grid.Rows >= design.Grid.Rows);
        if ((finerX && finerY) || before.Count == 0)
        {
            Take(design, shown, on);
            return WrittenBack.OnThatGrid;
        }

        var made = new Arrangement(shown.View);
        made.MadeOn(
            new GridSpace(finerX ? on.Screen.Grid.Cols : design.Grid.Cols, finerY ? on.Screen.Grid.Rows : design.Grid.Rows),
            new GridSpace(finerX ? on.Screen.Area.Cols : design.Area.Cols, finerY ? on.Screen.Area.Rows : design.Area.Rows));

        var had = design.Widgets.ToDictionary(w => w.Widget, w => GridBoxes.Cells(w.Rect, design.Grid).Box, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        var now = shown.Widgets.Select(w => GridBoxes.Cells(w.Rect, shown.Grid).Box).ToArray();
        CellBox? Was(int i) => before.TryGetValue(shown.Widgets[i].Widget, out var rect) ? GridBoxes.Cells(rect, shown.Grid).Box : null;
        CellBox? Had(int i) => had.TryGetValue(shown.Widgets[i].Widget, out var box) && before.ContainsKey(shown.Widgets[i].Widget) ? box : null;
        var across = finerX
            ? [.. now.Select(b => (b.X, b.Right))]
            : Lines([.. now.Select((b, i) => new Edited(b.X, b.Right, b.Y, b.Bottom, Was(i) is { } w ? (w.X, w.Right) : null, Had(i) is { } h ? (h.X, h.Right) : null))], on.Screen.Area.Cols, design.Area.Cols);
        var down = finerY
            ? [.. now.Select(b => (b.Y, b.Bottom))]
            : Lines([.. now.Select((b, i) => new Edited(b.Y, b.Bottom, b.X, b.Right, Was(i) is { } w ? (w.Y, w.Bottom) : null, Had(i) is { } h ? (h.Y, h.Bottom) : null))], on.Screen.Area.Rows, design.Area.Rows);

        var cells = now.Select((_, i) => new CellBox(across[i].Start, down[i].Start, Math.Max(1, across[i].End - across[i].Start), Math.Max(1, down[i].End - down[i].Start))).ToArray();
        for (var i = 0; i < cells.Length; i++)
        {
            // An icon is its box on every screen.
            if (shown.Widgets[i].Config is IDesktopItemConfig)
            {
                cells[i] = cells[i] with { W = now[i].W, H = now[i].H };
            }
        }

        for (var correction = 0; correction <= MostCorrections; correction++)
        {
            made.Hold(shown.Widgets.Select((w, i) => new WidgetInstance(w.Widget) { Rect = made.Grid.Frac(cells[i]) }));
            DesktopFences.Lay(made, new ScaleScreen(made.Grid, made.Area).Metrics);
            if (Shows(made, shown, probe, on))
            {
                Take(design, made);
                return WrittenBack.OnItsGrid;
            }

            // Each line by as much as it is off there, in the design's cells.
            for (var i = 0; i < cells.Length; i++)
            {
                var got = GridBoxes.Cells(probe.Widgets[i].Rect, probe.Grid).Box;
                var (left, right) = (Off(now[i].X - got.X, finerX, design.Area.Cols, on.Screen.Area.Cols), Off(now[i].Right - got.Right, finerX, design.Area.Cols, on.Screen.Area.Cols));
                var (top, bottom) = (Off(now[i].Y - got.Y, finerY, design.Area.Rows, on.Screen.Area.Rows), Off(now[i].Bottom - got.Bottom, finerY, design.Area.Rows, on.Screen.Area.Rows));
                cells[i] = shown.Widgets[i].Config is IDesktopItemConfig
                    ? cells[i] with { X = cells[i].X + left, Y = cells[i].Y + top }
                    : new CellBox(cells[i].X + left, cells[i].Y + top, Math.Max(1, cells[i].W + right - left), Math.Max(1, cells[i].H + bottom - top));
            }
        }

        Take(design, shown, on);
        return WrittenBack.OnThatGrid;

        static int Off(int cells, bool finer, int design, int there)
            => finer ? 0 : cells == 0 ? 0 : Math.Sign(cells) * Math.Max(1, GridSpace.Nearest(Math.Abs(cells) * design / (double)there));
    }

    /// <summary>Whether <paramref name="design"/> shows on <paramref name="on"/> just as <paramref name="shown"/> stands (its fences' icons aside: they are laid by their fence); it is laid on <paramref name="probe"/>.</summary>
    private static bool Shows(Arrangement design, Arrangement shown, Arrangement probe, ScaleTarget on)
    {
        Derive(design, probe, on);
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
        design.MadeOn(made.Grid, made.Area);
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
        var scaled = from.Grid.Rows == on.Screen.Grid.Rows ? was.H : was.H * on.Screen.Area.Rows / (double)from.Area.Rows;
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
