using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>[S-911] The view bar's three sizes, as in the original (M, L, XL).</summary>
public enum ViewBarSize
{
    Medium,
    Large,
    ExtraLarge,
}

/// <summary>
/// [S-5400] [S-13400] How the view bar offers its views, its style: every one inline, only the shown one to pick
/// from, a dot per view, the shown one between Previous and Next, or one button that steps to the next.
/// Stored by number, so a new style is added at the end.
/// </summary>
public enum ViewBarType
{
    /// <summary>A row (or column) of chips, one per view on the bar, side by side ([S-906]).</summary>
    Inline,

    /// <summary>One button with the shown view alone; a click opens the list of the bar's views to pick another ([S-5401]).</summary>
    Select,

    /// <summary>[S-13401] A dot per view on the bar, the shown one a longer accent pill: the pager's look; its name in the tooltip.</summary>
    Dots,

    /// <summary>[S-13402] The shown view between a Previous and a Next button; its label opens the list of the bar's views.</summary>
    Arrows,

    /// <summary>[S-13403] One button with the shown view: a click shows the next view on the bar, after the last the first.</summary>
    Cycle,
}

/// <summary>[S-5405] What names a view on the bar: its icon (or initials) and its name, the icon alone, or the name alone.</summary>
public enum ViewBarLabels
{
    IconAndText,
    IconOnly,
    TextOnly,
}

/// <summary>[S-917] The chips a view bar draws: their indexes in bar order, and whether the rest go behind an overflow chip.</summary>
public sealed record ViewBarFit(IReadOnlyList<int> Shown, bool Overflow);

/// <summary>[S-5406] A text-only name's colour dot: drawn, its room kept empty (a column's names start on one line), or none.</summary>
public enum ViewBarDot
{
    None,
    Drawn,
    Room,
}

/// <summary>[S-918] The side of the bar a menu opens on.</summary>
public enum ViewBarMenuSide
{
    Above,
    Below,
    Left,
    Right,
}

/// <summary>
/// The rules of a view switch wherever one is drawn: the display's view bar ([S-906]) and the View switcher widget
/// ([S-24610]). What its styles draw, how it fits and overflows, what a step, a wheel and a typed letter do. Pure, so they
/// are tested without a window; where the bar sits and which views it offers are the bar's own.
/// </summary>
public static class ViewSwitchRules
{
    /// <summary>The square of a step, the least a part of it is high and an icon alone wide.</summary>
    public static double Square(ViewBarSize size) => size switch
    {
        ViewBarSize.ExtraLarge => ShellMetrics.ViewBar.SquareXl,
        ViewBarSize.Large => ShellMetrics.ViewBar.SquareL,
        _ => ShellMetrics.ViewBar.SquareM,
    };

    /// <summary>
    /// [S-13400] Whether the style draws a chip per view (inline, and the dots, [S-13401]): those stack at the side
    /// anchors ([S-910]), fit their room and overflow ([S-917]), and in edit mode are dragged to reorder ([S-914]).
    /// The other styles show the shown view alone and are a row at every anchor.
    /// </summary>
    public static bool HasChips(ViewBarType type) => type is ViewBarType.Inline or ViewBarType.Dots;

    /// <summary>[S-13401] Whether the Labels setting ([S-5405]) applies: every style but the dots, which name a view in its tooltip only.</summary>
    public static bool UsesLabels(ViewBarType type) => type != ViewBarType.Dots;

    /// <summary>[S-13404] One notch of a mouse wheel (Windows' <c>WHEEL_DELTA</c>).</summary>
    public const double WheelNotch = 120;

    /// <summary>
    /// [S-13404] The view <paramref name="delta"/> steps away from the shown one among the views on the bar, in the
    /// user's order, round from the last to the first and back (Previous, Next, the one button, the wheel). The
    /// views are the bar's ([S-908]), so a view the bar leaves out is never stepped onto. A display showing a view
    /// the bar does not offer steps onto the first (forward) or the last (back). Null when there is nowhere to go:
    /// no view, or the one view is already shown.
    /// </summary>
    /// <param name="viewIds">The views on the bar, in bar order (<c>ViewBarRules.VisibleViews</c>).</param>
    /// <param name="shownId">The view the display shows.</param>
    /// <param name="delta">How many views on: positive forward, negative back.</param>
    public static string? Step(IReadOnlyList<string> viewIds, string? shownId, int delta)
    {
        ArgumentNullException.ThrowIfNull(viewIds);

        var count = viewIds.Count;
        if (count == 0 || delta == 0)
        {
            return null;
        }

        var at = shownId is null ? -1 : IndexOf(viewIds, shownId);
        int next;
        if (at < 0)
        {
            next = delta > 0 ? Mod(delta - 1, count) : Mod(delta, count);
        }
        else
        {
            next = Mod(at + delta, count);
        }

        return next == at ? null : viewIds[next];
    }

    /// <summary>
    /// [S-13404] A wheel turned over the bar: how many views to step (positive towards the user, which is Next;
    /// negative away, Previous) and what is kept for the next event. A notch is one view; a touchpad's small
    /// deltas add up to a notch first; turning the other way starts again from nothing, so a hesitating finger
    /// never steps back twice.
    /// </summary>
    /// <param name="kept">What the last event kept (0 at first).</param>
    /// <param name="delta">The event's wheel delta: positive away from the user, as Windows reports it.</param>
    public static (int Steps, double Kept) Wheel(double kept, double delta)
    {
        if (!double.IsFinite(delta) || delta == 0)
        {
            return (0, double.IsFinite(kept) ? kept : 0);
        }

        var start = double.IsFinite(kept) && Math.Sign(kept) == Math.Sign(delta) ? kept : 0;
        var total = start + delta;
        var notches = (int)Math.Truncate(total / WheelNotch);
        return (-notches, total - (notches * WheelNotch));
    }

    /// <summary>
    /// [S-13403] Where the shown view stands among the views on the bar, for the one button's "2/4": its index in bar
    /// order and how many there are; null when the bar does not offer it (or offers nothing).
    /// </summary>
    public static (int Index, int Count)? Position(IReadOnlyList<string> viewIds, string? shownId)
    {
        ArgumentNullException.ThrowIfNull(viewIds);

        var at = shownId is null ? -1 : IndexOf(viewIds, shownId);
        return at < 0 ? null : (at, viewIds.Count);
    }

    private static int IndexOf(IReadOnlyList<string> ids, string id)
    {
        for (var i = 0; i < ids.Count; i++)
        {
            if (string.Equals(ids[i], id, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private static int Mod(int value, int count) => ((value % count) + count) % count;

    /// <summary>[S-5405] Whether a chip, the select button and the menu's rows draw the view's icon (or initials).</summary>
    public static bool ShowsMark(ViewBarLabels labels) => labels != ViewBarLabels.TextOnly;

    /// <summary>[S-5405] Whether a chip and the select button draw the view's name. The menu's rows always do: a list of marks alone cannot be read.</summary>
    public static bool ShowsName(ViewBarLabels labels) => labels != ViewBarLabels.IconOnly;

    /// <summary>
    /// [S-5406] Text only: whether a name carries a dot in its view's colour, the cue the icon carried.
    /// A view without a colour has none; on a column every chip keeps the dot's room when one view
    /// on the bar has one, so the names start on one line.
    /// </summary>
    /// <returns>Draw a dot, keep its room empty, or neither.</returns>
    public static ViewBarDot Dot(ViewBarLabels labels, bool vertical, bool hasColour, bool anyHasColour)
        => labels != ViewBarLabels.TextOnly ? ViewBarDot.None
            : hasColour ? ViewBarDot.Drawn
            : vertical && anyHasColour ? ViewBarDot.Room
            : ViewBarDot.None;

    /// <summary>
    /// [S-5405] A chip's tooltip outside edit mode: the name where the chip does not say it (icon
    /// only), the default view's note where there is one, [S-25041] the view's key where it has one; none where the name is
    /// on the chip already and there is no more to say.
    /// </summary>
    public static string? ChipTip(ViewBarLabels labels, string name, string? defaultNote, int number = 0)
        => NumberKey(number) is null && defaultNote is null && ShowsName(labels) ? null : WithKey(defaultNote ?? name, NumberKey(number));

    /// <summary>[S-25041] The key that shows the <paramref name="number"/>-th view (Ctrl+1 to Ctrl+9); null for none.</summary>
    public static KeyChord? NumberKey(int number) => number is >= 1 and <= 9 ? KeyChord.Ctrl(ChordKey.D1 + (number - 1)) : null;

    /// <summary>[S-25041] The key of the view before (negative) or after the one shown.</summary>
    public static KeyChord StepKey(int step) => KeyChord.Alt(step < 0 ? ChordKey.Left : ChordKey.Right);

    /// <summary>[S-25041] <paramref name="words"/> with the key that does the same, as every tooltip writes it: "Work (Ctrl+2)".</summary>
    public static string WithKey(string words, KeyChord? key)
        => key is { } chord ? Str.Shell_Menu_LabelWithShortcut.Format(("label", words), ("shortcut", KeyChordText.Format(chord))) : words;

    /// <summary>
    /// [S-917] Which chips the bar draws when they do not all fit in <paramref name="room"/>, the way a
    /// Windows command bar overflows: the chips in the user's order from the start, as many as fit
    /// beside a final overflow chip, and the shown view's chip always among them (it takes the place
    /// of the last chip that would have fit). Every chip that fits is drawn; nothing is reordered.
    /// </summary>
    /// <param name="lengths">Each chip's length along the bar's axis, in bar order.</param>
    /// <param name="shown">The index of the shown view's chip, or -1 when the bar does not offer it.</param>
    /// <param name="room">The bar's whole length budget ([S-917] <c>ViewBarRules.Room</c>).</param>
    /// <param name="fixedLength">What the bar spends besides chips: its padding at both ends, and the grip with its gap in edit mode.</param>
    /// <param name="spacing">The gap between two chips (and between the last chip and the overflow chip).</param>
    /// <param name="overflowLength">The overflow chip's length.</param>
    public static ViewBarFit Fit(IReadOnlyList<double> lengths, int shown, double room, double fixedLength, double spacing, double overflowLength)
    {
        ArgumentNullException.ThrowIfNull(lengths);

        var count = lengths.Count;
        var whole = fixedLength + lengths.Sum() + (spacing * Math.Max(0, count - 1));
        if (count == 0 || whole <= room || !double.IsFinite(room))
        {
            return new ViewBarFit([.. Enumerable.Range(0, count)], Overflow: false);
        }

        var budget = room - fixedLength - overflowLength - spacing;
        var keep = new SortedSet<int>();
        var used = 0.0;

        if (shown >= 0 && shown < count)
        {
            // The shown view is drawn even when it alone overruns the budget: the bar says which view
            // this is, and placement pins it inside the area ([S-909]).
            keep.Add(shown);
            used = lengths[shown];
        }

        for (var i = 0; i < count; i++)
        {
            if (i == shown)
            {
                continue;
            }

            var need = lengths[i] + (keep.Count > 0 ? spacing : 0);
            if (used + need > budget)
            {
                break;
            }

            keep.Add(i);
            used += need;
        }

        return new ViewBarFit([.. keep], Overflow: keep.Count < count);
    }

    /// <summary>
    /// [S-5402] The views the bar's menu lists, as indexes in bar order: a select bar, the arrows' label
    /// ([S-13402]) and the one button's right-click ([S-13403]) list every view on the bar; the overflow chip of
    /// a bar of chips (inline, dots: [S-918], [S-13401]) lists the ones <paramref name="fit"/> left out. One menu.
    /// </summary>
    public static IReadOnlyList<int> MenuViews(ViewBarType type, int count, ViewBarFit fit)
    {
        ArgumentNullException.ThrowIfNull(fit);

        if (!HasChips(type))
        {
            return [.. Enumerable.Range(0, Math.Max(0, count))];
        }

        var drawn = new HashSet<int>(fit.Shown);
        return [.. Enumerable.Range(0, Math.Max(0, count)).Where(i => !drawn.Contains(i))];
    }

    /// <summary>
    /// [S-5403] Type-ahead in the bar's menu: the next view after <paramref name="from"/> whose name
    /// starts with the typed character, wrapping round, so pressing a letter again steps through the
    /// views that start with it. Case-insensitive; -1 when no name starts with it.
    /// </summary>
    /// <param name="names">The menu's view names, in menu order.</param>
    /// <param name="from">The focused item, or negative when none is.</param>
    public static int TypeAhead(IReadOnlyList<string> names, int from, string typed)
    {
        ArgumentNullException.ThrowIfNull(names);

        var key = (typed ?? string.Empty).Trim();
        if (key.Length == 0 || names.Count == 0)
        {
            return -1;
        }

        var start = from < 0 || from >= names.Count ? -1 : from;
        for (var step = 1; step <= names.Count; step++)
        {
            var i = (start + step) % names.Count;
            if ((names[i] ?? string.Empty).TrimStart().StartsWith(key, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// [S-914] Which chip slot a dragged chip is over: the one whose centre is nearest the pointer
    /// along the bar's axis, so the drag keeps working when the pointer leaves the bar.
    /// </summary>
    /// <param name="centres">Each chip's centre along the bar's axis, in bar order.</param>
    /// <returns>The nearest index, or -1 for no chips.</returns>
    public static int NearestSlot(IReadOnlyList<double> centres, double pointer)
    {
        ArgumentNullException.ThrowIfNull(centres);

        var best = -1;
        var bestDistance = double.PositiveInfinity;
        for (var i = 0; i < centres.Count; i++)
        {
            var distance = Math.Abs(pointer - centres[i]);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }
}
