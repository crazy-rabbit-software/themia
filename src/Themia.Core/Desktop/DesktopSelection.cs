using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-5540] One desktop item widget as it sits on the screen now: its item's key, the display it is on
/// (left to right, so the order runs over the displays as the eye does) and its box in one coordinate
/// space shared by every display (the virtual screen's physical pixels). [S-13045] <paramref name="Fence"/>: the widget is
/// a fence, which gives way to the icons in the selection. [S-5540] <paramref name="Widget"/>: the widget that shows it there
/// (an item two displays show has a widget on each).
/// </summary>
public readonly record struct DesktopBox(string Key, int Display, double X, double Y, double Width, double Height, bool Fence = false, string? Widget = null)
{
    public double CenterX => X + (Width / 2);

    public double CenterY => Y + (Height / 2);
}

/// <summary>
/// [S-5540] [S-5541] Where the desktop's items are, as Explorer's desktop orders and walks them: down a
/// column, then the next column, display by display; an arrow goes to the nearest item that way. Pure.
/// </summary>
public static class DesktopNav
{
    /// <summary>
    /// [S-5540] The items in the desktop's order: by display, then by column (left edge), then by row
    /// (top edge), the key breaking a tie. The selection holds an item once, so an item shown twice (in the views of two
    /// displays) holds one place: its place on <paramref name="display"/> (the display the last gesture was on) when that
    /// display shows it, else its first (the owner, 2026-11-20: "there are two quartus desktop icons and i cannot select
    /// them together": the one Today showed held Home's place, so a range or an arrow on Today ran through Home).
    /// </summary>
    public static IReadOnlyList<DesktopBox> Order(IEnumerable<DesktopBox> boxes, int? display = null)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var shown = Shown(boxes);
        var kept = new Dictionary<string, DesktopBox>(DesktopItemKeys.Comparer);
        foreach (var box in shown)
        {
            if (!kept.TryGetValue(box.Key, out var first) || (box.Display == display && first.Display != display))
            {
                kept[box.Key] = box;
            }
        }

        var seen = new HashSet<string>(DesktopItemKeys.Comparer);
        return [.. shown.Where(b => kept[b.Key] == b && seen.Add(b.Key))];
    }

    /// <summary>
    /// [S-5544] Every box the displays show, in the desktop's order (<see cref="Order"/>'s, an item two displays show
    /// once on each): what a band catches, so it catches an item where the display it runs over shows it.
    /// </summary>
    public static IReadOnlyList<DesktopBox> Shown(IEnumerable<DesktopBox> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        return [.. boxes
            .Where(b => DesktopItemKeys.IsValid(b.Key) && b.Width > 0 && b.Height > 0)
            .OrderBy(b => b.Display)
            .ThenBy(b => Math.Round(b.X, 3))
            .ThenBy(b => Math.Round(b.Y, 3))
            .ThenBy(b => b.Key, DesktopItemKeys.Comparer)];
    }

    /// <summary>
    /// [S-5570] Where <paramref name="key"/> stands in the desktop's order, as a screen reader says it
    /// ("3 of 12"): its one-based place and the count, or null when it is not shown.
    /// </summary>
    public static (int Position, int Count)? PositionOf(IReadOnlyList<DesktopBox> ordered, string? key)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        if (key is null)
        {
            return null;
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            if (DesktopItemKeys.Comparer.Equals(ordered[i].Key, key))
            {
                return (i + 1, ordered.Count);
            }
        }

        return null;
    }

    /// <summary>
    /// [S-5541] The item an arrow moves to from <paramref name="from"/>: of the items whose centre lies
    /// that way, the nearest one in the same column (Up, Down) or row (Left, Right), their boxes
    /// overlapping across the arrow; with none there, the nearest centre within 45 degrees of the
    /// arrow (the next display, a column that does not line up); with none, null: the focus stays, as
    /// at the end of Explorer's column. Home and End are the first and last in <see cref="Order"/>.
    /// </summary>
    public static string? Step(IReadOnlyList<DesktopBox> ordered, string from, SelectionMove move)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        if (ordered.Count == 0)
        {
            return null;
        }

        switch (move)
        {
            case SelectionMove.Home:
                return ordered[0].Key;
            case SelectionMove.End:
                return ordered[^1].Key;
        }

        var at = ordered.FirstOrDefault(b => DesktopItemKeys.Comparer.Equals(b.Key, from));
        if (at.Key is null)
        {
            return ordered[0].Key;
        }

        var (dx, dy) = move switch
        {
            SelectionMove.Up or SelectionMove.PageUp => (0, -1),
            SelectionMove.Down or SelectionMove.PageDown => (0, 1),
            SelectionMove.Left => (-1, 0),
            SelectionMove.Right => (1, 0),
            _ => (0, 0),
        };

        if (dx == 0 && dy == 0)
        {
            return null;
        }

        DesktopBox? lined = null;
        var linedDistance = double.MaxValue;
        var linedOffset = double.MaxValue;
        DesktopBox? coned = null;
        var conedDistance = double.MaxValue;

        foreach (var box in ordered)
        {
            if (DesktopItemKeys.Comparer.Equals(box.Key, at.Key))
            {
                continue;
            }

            var along = ((box.CenterX - at.CenterX) * dx) + ((box.CenterY - at.CenterY) * dy);
            if (along <= 0.5)
            {
                continue;
            }

            var across = dx != 0 ? box.CenterY - at.CenterY : box.CenterX - at.CenterX;
            var overlaps = dx != 0
                ? box.Y < at.Y + at.Height && at.Y < box.Y + box.Height
                : box.X < at.X + at.Width && at.X < box.X + box.Width;

            if (overlaps && (along < linedDistance - 0.5 || (Math.Abs(along - linedDistance) <= 0.5 && Math.Abs(across) < linedOffset)))
            {
                lined = box;
                linedDistance = along;
                linedOffset = Math.Abs(across);
            }

            var distance = (along * along) + (across * across);
            if (Math.Abs(across) <= along && distance < conedDistance)
            {
                coned = box;
                conedDistance = distance;
            }
        }

        return (lined ?? coned)?.Key;
    }
}

/// <summary>
/// [S-5540]..[S-5544] The one selection of the desktop's items, across every item widget on every
/// display, as Explorer's desktop keeps its icons': the SDK's <see cref="ItemSelection"/> over the
/// items in <see cref="DesktopNav.Order"/>, the arrows by the items' places, type-to-find
/// (<see cref="TypeAhead"/>) and the band. The host feeds it the layout and the gestures and paints
/// what it says. Pure: the clock of type-to-find is passed in.
/// </summary>
public sealed class DesktopSelection
{
    private readonly ItemSelection _selection = new(DesktopItemKeys.Comparer);
    private readonly TypeAhead _typeAhead = new();
    private IReadOnlyList<DesktopBox> _ordered = [];
    private IReadOnlyList<DesktopBox> _boxes = [];
    private HashSet<string> _fences = new(DesktopItemKeys.Comparer);
    private Dictionary<string, DesktopBox> _places = new(DesktopItemKeys.Comparer);
    private IReadOnlyList<string> _names = [];
    private string? _pendingKey;
    private string? _again;

    /// <summary>The items in the desktop's order, as last laid out: each once, on the display of the last gesture where it shows ([S-5540]).</summary>
    public IReadOnlyList<DesktopBox> Ordered => _ordered;

    /// <summary>[S-5544] Every box the displays show, an item two displays show once on each: what a band catches.</summary>
    public IReadOnlyList<DesktopBox> Boxes => _boxes;

    /// <summary>
    /// [S-5540] Where <paramref name="key"/> stands for the desktop now, or null when it is not shown: of the displays that show
    /// it, the one the last gesture was on, else the first (<see cref="DesktopNav.Order"/>'s place). The one rule by which a
    /// key finds "its" widget (<see cref="DesktopBox.Widget"/>): F2's box, Properties, a menu's anchor, a layout opened on its
    /// display, Hide from this view, a drag's source all act where the user is.
    /// </summary>
    public DesktopBox? PlaceOf(string? key) => key is not null && _places.TryGetValue(key, out var box) ? box : null;

    /// <summary>The selected keys, in the desktop's order.</summary>
    public IReadOnlyList<string> Selected => _selection.Selected;

    /// <summary>The focused item's key (the one F2, the Menu key and the arrows start from), or null.</summary>
    public string? Focus => _selection.Focus;

    public int Count => _selection.Count;

    public bool IsSelected(string key) => _selection.IsSelected(key);

    /// <summary>[S-6628] Whether <paramref name="key"/> draws the focus cue: focused, and the keys moved it there.</summary>
    public bool ShowsFocus(string key) => _selection.Cues && _selection.IsFocus(key);

    /// <summary>
    /// The items as they sit now (every display's shown item widgets) and the names type-to-find
    /// reads. Selected items no longer shown leave the selection; the rest keep it. An item asked
    /// for with <see cref="SelectWhenShown"/> is selected alone once it is shown. [S-5540] <paramref name="display"/>: the
    /// display the last gesture was on, where an item two displays show takes its place in the order (a range, the arrows).
    /// </summary>
    public void SetLayout(IEnumerable<DesktopBox> boxes, Func<string, string?> nameOf, int? display = null)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        ArgumentNullException.ThrowIfNull(nameOf);

        _boxes = DesktopNav.Shown(boxes);
        _ordered = DesktopNav.Order(_boxes, display);
        _places = _ordered.ToDictionary(b => b.Key, DesktopItemKeys.Comparer);
        _fences = new HashSet<string>(_boxes.Where(b => b.Fence).Select(b => b.Key), DesktopItemKeys.Comparer);
        _names = [.. _ordered.Select(b => nameOf(b.Key) ?? DesktopItemKeys.FallbackName(b.Key))];
        _selection.SetOrder([.. _ordered.Select(b => b.Key)]);

        if (_pendingKey is { } pending && _selection.SelectOnly(pending))
        {
            _pendingKey = null;
        }

        IconsFirst();
    }

    /// <summary>
    /// [S-13045] Icons before a fence (the owner, 2026-11-19: "when selecting icons it should always take presedence over the
    /// fence selection, as soon as there is one icon selected the fence should not be selected anymore"): a selection that
    /// holds a desktop icon (free, in a fence, an own icon: any key that is no card's) lets go of every fence; a fence is
    /// selected only while no icon is. Other cards stay with the icons ([S-12954]). The one place of the rule: every
    /// gesture of this class ends here.
    /// </summary>
    private void IconsFirst()
    {
        if (_fences.Count > 0 && _selection.Selected.Any(key => DesktopItemKeys.WidgetOf(key) is null))
        {
            _selection.Deselect(_fences.Contains);
        }
    }

    /// <summary>[S-5543] Select <paramref name="key"/> alone as soon as it is shown (a renamed item under its new key, a pasted one).</summary>
    public void SelectWhenShown(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        _pendingKey = _selection.SelectOnly(key) ? null : key;
        IconsFirst();
    }

    /// <summary>[S-5543] The item waited for by <see cref="SelectWhenShown"/> is <paramref name="key"/> now; null: none comes any more.</summary>
    public void Expect(string? key) => _pendingKey = key;

    /// <summary>
    /// [S-23203] The user went on to something else: an item still waited for (<see cref="SelectWhenShown"/>) no longer takes
    /// the selection when it comes. A name committed by a click elsewhere leaves the selection where that click put it.
    /// </summary>
    private void MovedOn()
    {
        _pendingKey = null;
        _again = null;
    }

    /// <summary>
    /// [S-6621] A left press on an item: Ctrl toggles, Shift selects the range, a press on a selected item narrows only on release.
    /// [S-23204] <paramref name="active"/>: the desktop had the keyboard before the press, so a plain press on the one icon
    /// selected is a second click on it (<see cref="Release"/>), as Explorer counts it.
    /// </summary>
    public void Press(string key, bool ctrl, bool shift, bool active = false)
    {
        _typeAhead.Reset();
        MovedOn();
        _again = active && !ctrl && !shift && _selection.Count == 1 && _selection.IsSelected(key) && DesktopItemKeys.Comparer.Equals(_selection.Focus, key) ? key : null;
        _selection.Press(_selection.IndexOf(key), ctrl, shift);
        IconsFirst();
    }

    /// <summary>
    /// [S-6621] The release of a press that was no drag. [S-23204] Whether it was a second click on the one icon already
    /// selected: on its name, a rename follows unless the click becomes a double-click.
    /// </summary>
    public bool Release(string key)
    {
        var again = _again is not null && DesktopItemKeys.Comparer.Equals(_again, key);
        _again = null;
        _selection.Release(_selection.IndexOf(key));
        IconsFirst();
        return again;
    }

    /// <summary>A drag ran from the press: the selection stays as it was.</summary>
    public void CancelPress()
    {
        _again = null;
        _selection.CancelPress();
    }

    /// <summary>[S-6622] A right press on an item: outside the selection it becomes the selection; inside, the selection stays.</summary>
    public void Context(string key)
    {
        MovedOn();
        _selection.Context(_selection.IndexOf(key));
        IconsFirst();
    }

    /// <summary>
    /// [S-5541] [S-6623] The selection's keys: the arrows by the items' places (Shift extends, Ctrl moves
    /// the focus only), Home and End, Page Up and Down as Up and Down, Space and Ctrl+Space, Ctrl+A.
    /// False for any other key (Enter, F2, Delete, the clipboard: the host's commands).
    /// </summary>
    public bool Key(WidgetKey key, bool shift)
    {
        var used = Keyed(key, shift);
        IconsFirst();
        return used;
    }

    private bool Keyed(WidgetKey key, bool shift)
    {
        var (move, extend, focusOnly) = key switch
        {
            WidgetKey.Up => (SelectionMove.Up, shift, false),
            WidgetKey.Down => (SelectionMove.Down, shift, false),
            WidgetKey.PageUp => (SelectionMove.Up, shift, false),
            WidgetKey.PageDown => (SelectionMove.Down, shift, false),
            WidgetKey.Left => (SelectionMove.Left, false, false),
            WidgetKey.Right => (SelectionMove.Right, false, false),
            WidgetKey.ShiftLeft => (SelectionMove.Left, true, false),
            WidgetKey.ShiftRight => (SelectionMove.Right, true, false),
            WidgetKey.Home => (SelectionMove.Home, shift, false),
            WidgetKey.End => (SelectionMove.End, shift, false),
            WidgetKey.FocusUp => (SelectionMove.Up, false, true),
            WidgetKey.FocusDown => (SelectionMove.Down, false, true),
            WidgetKey.FocusLeft => (SelectionMove.Left, false, true),
            WidgetKey.FocusRight => (SelectionMove.Right, false, true),
            _ => ((SelectionMove?)null, false, false),
        };

        if (move is { } step)
        {
            if (_ordered.Count == 0)
            {
                return false;
            }

            _typeAhead.Reset();
            MovedOn();
            var target = _selection.Focus is { } from
                ? DesktopNav.Step(_ordered, from, step) ?? from
                : step == SelectionMove.End ? _ordered[^1].Key : _ordered[0].Key;
            return _selection.MoveTo(_selection.IndexOf(target), extend, focusOnly);
        }

        return key switch
        {
            WidgetKey.Space or WidgetKey.ToggleSelection => _selection.ToggleFocus(),
            WidgetKey.SelectAll => SelectAll(),
            _ => false,
        };
    }

    /// <summary>[S-5542] A character typed: the next item whose name starts with what was typed is selected alone. False when it does not type or nothing matches.</summary>
    public bool Type(char character, long nowMs)
    {
        if (_typeAhead.Type(character, nowMs, _names, _selection.FocusIndex) is not { } found)
        {
            return false;
        }

        MovedOn();
        _selection.Type(found);
        IconsFirst();
        return true;
    }

    /// <summary>[S-6623] Ctrl+A: every item shown on every display.</summary>
    public bool SelectAll()
    {
        if (_ordered.Count == 0)
        {
            return false;
        }

        _selection.SelectAll();
        IconsFirst();
        return true;
    }

    /// <summary>[S-5544] [S-6625] A band starts on empty desktop: Ctrl toggles, Shift adds, neither starts from nothing.</summary>
    public void BeginBand(bool ctrl, bool shift)
    {
        _typeAhead.Reset();
        MovedOn();
        _selection.BeginBand(SelectionBand.Mode(ctrl, shift));
        IconsFirst();
    }

    /// <summary>[S-5544] The band covers <paramref name="keys"/> now (live: an item it leaves goes back to how it was).</summary>
    public void Band(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        _selection.Band(keys.Select(_selection.IndexOf).Where(i => i >= 0).Distinct().Order());
        IconsFirst();
    }

    public void EndBand()
    {
        _selection.EndBand();
        IconsFirst();
    }

    /// <summary>[S-5502] A press on empty desktop: nothing selected. Returns whether anything was.</summary>
    public bool Clear()
    {
        _typeAhead.Reset();
        MovedOn();
        return _selection.Clear();
    }

    /// <summary>[S-6626] The keyboard went elsewhere: the selection stays, the focus cue goes.</summary>
    public void Deactivate()
    {
        _typeAhead.Reset();
        _selection.Deactivate();
    }
}
