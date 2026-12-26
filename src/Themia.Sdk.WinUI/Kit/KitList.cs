using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell.Motion;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7037] [S-7060] The check list (Tasks, the habit tracker), the shell its rows stand in: it knows no look. A look
/// (<see cref="IKitLook"/>) draws each item as the family's Row block ([S-6711]); the list lays the rows for the plan
/// (<see cref="KitChecks.Plan"/>) at their one fixed size ([S-14810]), full-bleed with their own inset ([S-190]), a group's
/// heading over its first row, as many as the card reaches under a scroll, the add row under them. Every other list of a
/// widget is the item base's (<see cref="Themia.Sdk.WinUI.Items.ItemList"/>, [S-16958]).
/// <para>
/// One focus model, <see cref="KitKeys"/>: a click focuses a row, a double-click or Enter runs its primary action
/// ([S-1288]); the card makes the list inert in edit mode ([S-1751]), so it checks nothing itself. Every row's menu is built
/// from its actions by <see cref="KitMenu"/>, fresh on each right-tap. Everything a row shows was written by somebody else
/// and is set as text, never as markup.
/// </para>
/// </summary>
public sealed partial class KitList : Grid, IStatusRoom
{
    private const string Scope = "kit";

    private readonly IWidgetHost _host;
    private readonly KitSpec _spec;
    private readonly IKitLook _look;
    private readonly Func<KitItem, IReadOnlyList<KitAction>> _actions;
    private readonly Action<KitItem, KitAction> _run;

    private readonly ScrollViewer _scroll;
    private readonly List<IDisposable> _rowHooks = [];
    private readonly List<Border> _rowElements = [];

    /// <summary>[S-2050] The clock a redraw of its own reads (the binding's).</summary>
    internal Func<DateTimeOffset> Clock { get; set; } = static () => DateTimeOffset.Now;

    /// <summary>[S-7037] A show held back under a drag or an editor, drawn when they let go.</summary>
    private (IReadOnlyList<KitItem> Items, KitPlan Plan, WidgetArea Area, DateTimeOffset Now)? _held;
    private IReadOnlyList<KitItem> _items = [];
    private KitPlan _plan;
    private WidgetArea _area;

    /// <summary>The keyboard cursor, by item id, and where it was (for an item that left the list).</summary>
    private string? _cursorId;
    private int _cursorIndex = -1;
    private bool _detached;

    /// <param name="actions">An item's actions, as its spec gives them (read fresh for every menu).</param>
    /// <param name="run">Carries out an action the user chose (<see cref="KitBinding"/>'s runner).</param>
    /// <param name="look">How the rows are drawn.</param>
    public KitList(IWidgetHost host, KitSpec spec, Func<KitItem, IReadOnlyList<KitAction>> actions, Action<KitItem, KitAction> run, IKitLook look)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(look);

        _host = host;
        _spec = spec;
        _look = look;
        _actions = actions;
        _run = run;

        _scroll = new ScrollViewer
        {
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };

        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // [S-7037] The check layout's host gives the scroll only its whole lines and fades them; the
        // add row sits under it ([S-3850]).
        BuildCheckParts();
        Children.Add(_checkHost!);
        Children.Add(_addRow!.Element);
    }

    /// <summary>A widget's own touch on a drawn row, in every look (a device's links).</summary>
    public Action<KitItem, FrameworkElement>? Decorate { get; init; }

    /// <summary>Called before the rows are drawn again, so a widget forgets what it touched on the old ones.</summary>
    public Action? Redrawing { get; init; }

    /// <summary>The items shown, in order.</summary>
    public IReadOnlyList<KitItem> Items => _items;

    /// <summary>[S-1564] An empty list takes no keyboard.</summary>
    public bool WantsKeys => _items.Count > 0;

    /// <summary>[S-12815] A line of the widget's own stands over the list (a day's line): the rows start under it, not on the card's top edge.</summary>
    public bool UnderLine { get; set; }

    /// <summary>Drawn again from now on; once per attach.</summary>
    public void Attach() => _detached = false;

    /// <summary>Draw <paramref name="items"/> for <paramref name="plan"/> in <paramref name="area"/>; the cursor follows its item.</summary>
    public void Show(IReadOnlyList<KitItem> items, KitPlan plan, WidgetArea area, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (_detached)
        {
            return;
        }

        if (HoldBack(items))
        {
            _held = (items, plan, area, now);

            // [S-12834] A new size still lays the rows at its pitch (whole cells): under an editor or a drag nothing is
            // rebuilt, the rows standing take the new height.
            if (area.IsMeasured && (plan.RowHeight != _plan.RowHeight || plan.HeadingHeight != _plan.HeadingHeight || plan.Reach != _plan.Reach))
            {
                _plan = _plan with { RowHeight = plan.RowHeight, HeadingHeight = plan.HeadingHeight, Reach = plan.Reach };
                _area = area;
                Repitch();
            }

            return;
        }

        _held = null;
        _items = items;
        _plan = plan;
        _area = area;

        // [S-12815] The rows stand on the card's top edge unless a line of the widget's own
        // stands over them.
        var part = _checkHost!;
        if (UnderLine)
        {
            part.Margin = default;
        }
        else
        {
            ListEdge.Apply(part);
        }

        if (_cursorId is not null)
        {
            var at = IndexOf(_cursorId);
            _cursorIndex = at >= 0 ? at : ListKeys.AfterRemoval(_cursorIndex, items.Count);
            _cursorId = _cursorIndex >= 0 ? items[_cursorIndex].Id : null;
        }

        BuildRows();

        // The fade is the host's arrange, which rows built again at the same size would not ask for.
        InvalidateMeasure();
        _checkHost?.InvalidateArrange();

        // Last: the frame may size the list again for it.
        TellNeed();
    }

    /// <summary>Take every row down (an empty or problem screen is up).</summary>
    public void Clear() => Clear(_plan);

    /// <summary>Take every row down for another screen; a check layout's add row follows <paramref name="plan"/> (none without a list).</summary>
    public void Clear(KitPlan plan)
    {
        if (_editor is { Id: not null })
        {
            CloseEditor();
        }

        ClearRows();
        _items = [];
        HideAddRow(plan);
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        CancelDrag();
        CloseEditor();
        _detached = true;
        ClearRows();
        _addRow?.Detach();
    }

    // ---- rows --------------------------------------------------------------------------------

    private void BuildRows()
    {
        ClearRows();
        InvalidateMeasure();
        BuildChecks(new KitDraw(_host, _spec, _plan, HookCheck));

        if (_cursorIndex >= 0 && _cursorIndex < _rowElements.Count)
        {
            Mark(_cursorIndex, true);
        }

        ApplyRoom();
    }

    private double _statusRoom;
    private FrameworkElement? _roomed;

    /// <summary>
    /// [S-12813] [S-12834] The status glyph over the card's top end corner (a stale list's warning, the busy ring) stands
    /// beside the top end row's text, never over it: that row (the first of the last column, or the table's column
    /// titles over the rows) ends that much sooner, as a facts list's first row does.
    /// </summary>
    public void StatusRoom(double width)
    {
        _statusRoom = TakesStatus && double.IsFinite(width) ? Math.Max(0, width) : 0;
        ApplyRoom();
    }

    /// <summary>
    /// [S-12834] [S-18800] Whether the list stands at the content's top end, under the status's corner (true by default). A
    /// list under a head (root [S-18800]) is not: the head takes the mark before its search icon, the list's top row whole.
    /// </summary>
    public bool TakesStatus { get; set; } = true;

    private void ApplyRoom()
    {
        var top = TopEndRow();
        if (_roomed is not null && !ReferenceEquals(_roomed, top))
        {
            EndRoom(_roomed, 0);
        }

        _roomed = top;
        var end = top is null ? null : EndRoom(top, _statusRoom);
        if (TakesStatus)
        {
            KitStatus.Before(this, end);
        }
    }

    /// <summary>The row (or heading) standing at the list's top end corner, under the status.</summary>
    private FrameworkElement? TopEndRow()
        => _checks is { Children.Count: > 0 } panel ? panel.ChildAt(panel.TopEnd()) as FrameworkElement : null;

    /// <summary>
    /// A row's (a heading's) room for the mark: an item face's from its texts, its end kept where every row's is (WR-21), the
    /// part returned the mark stands before ([S-17332], <see cref="ItemView.Room"/>); any other row's end inset the side
    /// inset and <paramref name="room"/> more, the mark in the corner (null).
    /// </summary>
    private static FrameworkElement? EndRoom(FrameworkElement row, double room)
    {
        var part = row is Border { Child: FrameworkElement child } ? child : row;
        switch (part)
        {
            case RowBlock block when KitItemFace.FaceOf(block) is { } face:
                return face.Room(room);
            case Control control:
                control.Padding = control.Padding with { Right = FamilySpace.Inset + room };
                break;
            case Grid grid:
                grid.Padding = grid.Padding with { Right = FamilySpace.Inset + room };
                break;
            case Border border:
                border.Padding = border.Padding with { Right = FamilySpace.Inset + room };
                break;
        }

        return null;
    }

    /// <summary>A full-width item around a row: the item layer's fill and hover, its tag, menu, tooltip and pointer.</summary>
    private Border Item(FrameworkElement content, KitItem item, int index)
    {
        var row = new Border { Child = content, Tag = index };
        ItemMark.Mark(row);
        ItemFill.Paint(row, ItemRole.Row);
        WidgetItems.Mark(row);
        _rowHooks.Add(Fluent.Hover(row));
        _rowHooks.Add(ItemMenu.Attach(row, () => index < _items.Count ? Entries(_items[index]) : []));

        if ((item.Tooltip ?? item.Link?.OriginalString) is { } tip)
        {
            ToolTipService.SetToolTip(row, tip);
        }

        row.Tapped += OnCheckRowTapped;
        row.DoubleTapped += OnRowDoubleTapped;
        HookDrag(row);
        Decorate?.Invoke(item, row);
        return row;
    }

    /// <summary>[S-1288] The keyboard's ring on a row (the Row block's own, over its whole width).</summary>
    private void Mark(int index, bool focused)
    {
        if (index >= 0 && index < _rowElements.Count && _rowElements[index].Child is RowBlock block)
        {
            block.Focused = focused;
        }
    }

    private void ClearRows()
    {
        Redrawing?.Invoke();
        foreach (var hook in _rowHooks)
        {
            hook.Dispose();
        }

        _rowHooks.Clear();

        foreach (var row in _rowElements)
        {
            row.Tapped -= OnCheckRowTapped;
            row.DoubleTapped -= OnRowDoubleTapped;
            if (row.Child is RowBlock block)
            {
                block.Detach();
            }
        }

        _rowElements.Clear();
        _roomed = null;
        _checksByRow.Clear();
        _checks?.Children.Clear();
    }

    // ---- pointer, menu, keys -----------------------------------------------------------------

    /// <summary>A double-click runs the row's primary action.</summary>
    private void OnRowDoubleTapped(object sender, DoubleTappedRoutedEventArgs args)
    {
        if (sender is Border { Tag: int index } && index < _items.Count && KitMenu.Primary(_actions(_items[index])) is { } primary)
        {
            args.Handled = true;
            Run(_items[index], primary);
        }
    }

    /// <summary>[S-7011] An item's menu lines as the one menu builder's entries.</summary>
    private IEnumerable<ItemMenuEntry> Entries(KitItem item)
    {
        if (_detached)
        {
            return [];
        }

        return KitMenu.Lines(_actions(item)).Select(line => ItemMenu.Entry(line, () => Run(item, line.Action)));
    }

    /// <summary>
    /// [S-20939] Lend the menu of the item <paramref name="id"/>'s row to <paramref name="cell"/>, an element that stands for the item
    /// where the rows do not: the same entries, read fresh on each right-tap. Disposing the result takes the menu off again. An
    /// item that is not here lends nothing.
    /// </summary>
    public IDisposable Lend(UIElement cell, string id)
    {
        ArgumentNullException.ThrowIfNull(cell);
        ArgumentNullException.ThrowIfNull(id);
        if (_detached || IndexOf(id) < 0)
        {
            Log.Warn(Scope, "no item to lend the menu of");
            return new NoMenu();
        }

        return new LentMenu(this, cell, id);
    }

    /// <summary>[S-20939] Open the menu of the item <paramref name="id"/>'s row at <paramref name="at"/>, as the Menu key does at the row; whether it opened.</summary>
    public bool OpenMenu(string id, FrameworkElement at)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(at);
        if (_detached || IndexOf(id) is not (>= 0 and var index))
        {
            Log.Warn(Scope, "no item to open the menu of");
            return false;
        }

        return ItemMenu.Open(at, Entries(_items[index]));
    }

    /// <summary>[S-20939] A row's menu on another element until it is disposed; none once its item is gone.</summary>
    internal sealed class LentMenu : IDisposable
    {
        private readonly KitList _list;
        private readonly string _id;
        private readonly IDisposable _hook;

        public LentMenu(KitList list, UIElement cell, string id)
        {
            _list = list;
            _id = id;
            _hook = ItemMenu.Attach(cell, Entries);
        }

        public bool Lent { get; private set; } = true;

        public IEnumerable<ItemMenuEntry> Entries() => Lent && _list.IndexOf(_id) is >= 0 and var index ? _list.Entries(_list._items[index]) : [];

        public void Dispose()
        {
            Lent = false;
            _hook.Dispose();
        }
    }

    /// <summary>What an item that is not here lends.</summary>
    private sealed class NoMenu : IDisposable
    {
        public void Dispose()
        {
        }
    }

    private void Run(KitItem item, KitAction action)
    {
        if (!_detached && action.Runnable)
        {
            _run(item, action);
        }
    }

    /// <summary>
    /// [S-7020] A key from the shell's keyboard lease ([S-800]; a click in the widget takes it).
    /// Returns whether the list used it.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached)
        {
            return false;
        }

        // [S-808] An open editor owns its keys; the lease ending while one is open only forgets the
        // row, and the box's blur commits it.
        if (_editor is not null)
        {
            if (key == WidgetKey.Escape)
            {
                Release();
            }

            return false;
        }

        if (_items.Count == 0)
        {
            return false;
        }

        var had = _cursorIndex;
        var decision = KitKeys.Decide(key, _cursorIndex, _items.Count);

        // [S-21600] In columns Up and Down go to the item over or under, not beside.
        if (_plan.Columns > 1 && had >= 0 && key is WidgetKey.Down or WidgetKey.Up && decision.Command == KitKeyCommand.Focus)
        {
            decision = decision with { Index = Math.Clamp(had + (key == WidgetKey.Down ? _plan.Columns : -_plan.Columns), 0, _items.Count - 1) };
        }

        switch (decision.Command)
        {
            case KitKeyCommand.Focus:
                Focus(decision.Index);
                if (had != decision.Index)
                {
                    SystemMotion.Reveal(_rowElements[decision.Index]);
                }

                return had != decision.Index;

            case KitKeyCommand.Release:
                Release();
                return had >= 0;

            case KitKeyCommand.Menu when decision.Index < _rowElements.Count:
                return ItemMenu.Open(_rowElements[decision.Index], Entries(_items[decision.Index]));

            case KitKeyCommand.Open:
                return RunKind(decision.Index, null);

            case KitKeyCommand.Toggle:
                return Toggle(decision.Index);

            case KitKeyCommand.MoveUp or KitKeyCommand.MoveDown:
                return Move(decision.Index, decision.Command == KitKeyCommand.MoveUp ? -1 : 1);

            case KitKeyCommand.Rename:
                return RunKind(decision.Index, KitActionKind.Rename);

            case KitKeyCommand.Delete:
                return RunKind(decision.Index, KitActionKind.Delete);

            case KitKeyCommand.Copy:
                return RunCopy(decision.Index);

            default:
                return false;
        }
    }

    /// <summary>Run the focused item's action of <paramref name="kind"/> (null: its primary one), if it has one that can run.</summary>
    private bool RunKind(int index, KitActionKind? kind)
    {
        if (index < 0 || index >= _items.Count)
        {
            return false;
        }

        var item = _items[index];
        var actions = _actions(item);
        var action = kind is { } k ? actions.FirstOrDefault(a => a.Kind == k && a.Runnable) : KitMenu.Primary(actions);

        if (action is null)
        {
            return false;
        }

        Run(item, action);
        return true;
    }

    /// <summary>[S-7020] Ctrl+C: the focused item's first copy, as its menu says.</summary>
    private bool RunCopy(int index)
    {
        var item = _items[index];
        var copy = _actions(item).FirstOrDefault(a => a.Kind is KitActionKind.CopyLink or KitActionKind.CopyText);
        if (copy is not { Runnable: true })
        {
            return false;
        }

        Run(item, copy);
        return true;
    }

    /// <summary>Put the cursor on the item at <paramref name="index"/>.</summary>
    public void Focus(int index)
    {
        if (index < 0 || index >= _rowElements.Count)
        {
            return;
        }

        if (_cursorIndex >= 0 && _cursorIndex < _rowElements.Count)
        {
            Mark(_cursorIndex, false);
        }

        _cursorIndex = index;
        _cursorId = _items[index].Id;

        Mark(index, true);
        CursorMoved?.Invoke(_items[index]);
    }

    /// <summary>Drop the cursor.</summary>
    public void Release()
    {
        if (_cursorIndex >= 0 && _cursorIndex < _rowElements.Count)
        {
            Mark(_cursorIndex, false);
        }

        var had = _cursorIndex >= 0;
        _cursorIndex = -1;
        _cursorId = null;
        if (had)
        {
            CursorMoved?.Invoke(null);
        }
    }

    /// <summary>[S-3307] The cursor moved onto an item (null: it let go): a widget publishing its item on its view's links hears it.</summary>
    public Action<KitItem?>? CursorMoved { get; init; }

    private int IndexOf(string id)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>A hook undone on dispose (a handler pair a row's part added).</summary>
    private sealed class Unhook(Action undo) : IDisposable
    {
        private Action? _undo = undo;

        public void Dispose()
        {
            _undo?.Invoke();
            _undo = null;
        }
    }
}
