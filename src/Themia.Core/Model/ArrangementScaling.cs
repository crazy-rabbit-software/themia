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
        var from = ArrangementScreens.Made(design, on.Screen);
        if (on.Screen == from && ArrangementScreens.InReach(design, on.Screen))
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
        var boxes = (kept ?? new ScaleSolution()).Boxes(items, from, on.Screen, design.View.IconLaw);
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
    /// and down, or of its grid with less of it visible, the design moves to that screen's grid, its boxes the shown ones: nothing is lost, for growing and shrinking
    /// back is the identity ([S-20893]). On any other the design keeps its grid and every box the change left alone, whatever
    /// that screen forced them to: only the widgets the change moved, sized or placed get a design box, the one whose place there
    /// is nearest to where they were left (<see cref="Settling"/>). <paramref name="kept"/>: how <paramref name="shown"/> was worked out ([S-20902]);
    /// <paramref name="previewed"/>: the last place a gesture showed there, taken as it is where the change left just that ([S-20904]).
    /// Returns which of these it was.
    /// </summary>
    public static WrittenBack WriteBack(Arrangement shown, IReadOnlyDictionary<ViewWidget, FracRect> before, ScaleTarget on, ScaleSolution? kept = null, Settling? previewed = null)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(before);
        var design = shown.View.Design;
        if (ReferenceEquals(shown, design))
        {
            throw new ArgumentException("a design has nothing to be written back into itself", nameof(shown));
        }

        // Nothing stood on the design yet: it is made here.
        if (before.Count == 0 || TakesIts(design, on))
        {
            if (Shows(design, shown, new Arrangement(shown.View), on, kept))
            {
                return WrittenBack.Nothing;
            }

            Take(design, shown, on);
            return WrittenBack.OnThatGrid;
        }

        var had = design.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        if (shown.Widgets.All(w => had.ContainsKey(w.Widget) && before.TryGetValue(w.Widget, out var was) && Lattice.Same(was, w.Rect))
            && design.Widgets.Select(w => w.Widget).SequenceEqual(shown.Widgets.Select(w => w.Widget), ReferenceEqualityComparer.Instance))
        {
            return WrittenBack.Nothing;
        }

        // [S-20904] What the gesture showed last where the change left just that, worked out to its end; else worked out here.
        var asked = Settling.Of(design, shown, before, on);
        var settled = previewed is not null && previewed.Asks(asked) ? previewed : asked;
        settled.Finish();
        Take(design, shown, settled, ArrangementScreens.Made(design, on.Screen));
        return WrittenBack.OnItsGrid;
    }

    /// <summary>
    /// [S-20895] Whether an edit on <paramref name="on"/> puts <paramref name="design"/> on that screen: one at least as fine, across and down,
    /// [S-24502] or of the design's very grid, however much of it is visible (a taskbar or a dock more). It lands just where it was let go then.
    /// Not on its own screen, where it is shown otherwise only for what cannot be reached.
    /// </summary>
    internal static bool TakesIts(Arrangement design, ScaleTarget on)
        => on.Screen is var there && ArrangementScreens.Made(design, there) is var made && there != made
            && (there.Grid == made.Grid || (there.Grid.Cols >= made.Grid.Cols && there.Grid.Rows >= made.Grid.Rows && there.Area.Cols >= made.Area.Cols && there.Area.Rows >= made.Area.Rows));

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

    /// <summary>[S-20900] The design as it is, the widgets the change edited on the boxes <paramref name="settled"/> found and in the change's order, on the screen it was <paramref name="made"/> on; the fences lay their icons.</summary>
    private static void Take(Arrangement design, Arrangement shown, Settling settled, ScaleScreen made)
    {
        var had = design.Widgets.ToDictionary(w => w.Widget, w => w, (IEqualityComparer<ViewWidget>)ReferenceEqualityComparer.Instance);
        design.Hold([.. shown.Widgets.Select((w, i) =>
        {
            var known = had.TryGetValue(w.Widget, out var kept);
            var placed = known ? kept! : new WidgetInstance(w.Widget);
            if (settled.Design(i) is { } box)
            {
                placed.Rect = design.Grid.Frac(box);
            }
            else if (!known)
            {
                // An icon new in a fence: its size, the fence says where.
                placed.Rect = design.Grid.Frac(GridBoxes.Cells(w.Rect, shown.Grid).Box with { X = 0, Y = 0 });
            }

            return placed;
        })]);
        _ = DesktopFences.Lay(design, made.Metrics); // ignore: whether an icon of a fence moved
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

    /// <summary>The icons the fences of <paramref name="arrangement"/> hold.</summary>
    internal static HashSet<WidgetInstance> HeldIcons(Arrangement arrangement)
    {
        var free = new HashSet<WidgetInstance>(DesktopFences.FreeIcons(arrangement), ReferenceEqualityComparer.Instance);
        return new HashSet<WidgetInstance>(arrangement.Widgets.Where(w => w.Config is IDesktopItemConfig && !free.Contains(w)), ReferenceEqualityComparer.Instance);
    }

    /// <summary>A widget as the scale takes it: the box it stands in on the design's grid, its least size on the screen it goes to.</summary>
    internal static ScaleItem Item(WidgetInstance widget, GridSpace grid, ScaleTarget on)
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

        return Open(GridBoxes.Cells(widget.Rect, from.Grid).Box.H, stands, up: true, FenceCells.AtFoot(widget.Config), from, on.Screen);
    }

    /// <summary>[S-13012] The box a widget of <paramref name="open"/> rows in the design keeps on another screen where it stands in <paramref name="stands"/>: that, or, rolled up, its open one from the edge its head stands on.</summary>
    internal static CellBox Open(int open, CellBox stands, bool up, bool foot, ScaleScreen from, ScaleScreen there)
    {
        if (!up)
        {
            return stands;
        }

        var height = Math.Max(stands.H, GridSpace.Nearest(from.Down == there.Down ? open : open * there.Area.Rows / (double)from.Area.Rows));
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
