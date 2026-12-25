using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7037] [S-7038] The check layout (a look whose <see cref="IKitLook.Checks"/>: the check look's): rows with a check
/// lead in one or two columns, filled column by column, whole lines only, the done group under its heading ([S-781], [S-782], [S-784]); a click on
/// the check toggles it at once ([S-597]); the title renamed in place and new items typed into the add
/// row under the list ([S-599], [S-600], [S-788], [S-3850]); a row dragged to a new place ([S-786]).
/// The widget carries the changes out (<see cref="Renamed"/>, <see cref="Added"/>,
/// <see cref="Reordered"/>); the list never writes.
/// </summary>
public sealed partial class KitList
{
    /// <summary>The pointer's distance from the viewport edge at which a drag scrolls the list.</summary>
    private const double AutoScrollEdge = 16;

    private KitRowsPanel? _checks;
    private KitListHost? _checkHost;
    private AddFooterRow? _addRow;

    /// <summary>The check lead of each drawn row, by place, for the click that toggles it.</summary>
    private readonly Dictionary<int, FrameworkElement> _checksByRow = [];

    /// <summary>The open editor: renaming an item (its id) or adding one (null), and the row it stands in (its ring on while it is open).</summary>
    private (InlineBox Box, string? Id, RowBlock Row)? _editor;

    private Border? _pressRow;
    private uint _pressPointer;
    private Point _pressAt;
    private Point _grab;
    private bool _dragging;
    private bool _dragEnded;

    /// <summary>[S-600] A title renamed in place: the item and the text the user typed (the widget refuses a blank or unchanged one).</summary>
    public Action<KitItem, string>? Renamed { get; init; }

    /// <summary>[S-599] A new item typed into the add row; the list stays open for the next one.</summary>
    public Action<string>? Added { get; init; }

    /// <summary>[S-786] [S-3802] The items' new order (by id) after a drag or Alt+Shift+Up / Down; an unchanged order is never raised.</summary>
    public Action<IReadOnlyList<string>>? Reordered { get; init; }

    /// <summary>[S-808] An editor wants the keyboard (true) or is done with it: the widget asks its surface.</summary>
    public Action<bool>? TextInput { get; init; }

    /// <summary>Whether an editor is open (the widget holds back what would rebuild it).</summary>
    public bool Editing => _editor is not null;

    private bool Checked => _look.Checks;

    /// <summary>The check look's parts, in the list's rows: the host under the column header, the add row under it.</summary>
    private void BuildCheckParts()
    {
        _checks = new KitRowsPanel();
        _scroll.Content = _checks;
        _scroll.VerticalAlignment = VerticalAlignment.Stretch;
        _checkHost = new KitListHost(_scroll, _checks);
        SetRow(_checkHost, 1);

        _addRow = new AddFooterRow(_spec.AddLabel?.Invoke() ?? string.Empty, OpenAddEditor);
        SetRow(_addRow.Element, 2);

        // [S-3850] [S-12834] The add row stands on the card's foot (WR-110: "add task should be sticked to the bottom"): the
        // rows take the room between the list's top and it, from its top (a shorter list leaves the room under its last row
        // empty, over the add row), and a longer list's last row is cut by the add row's top.
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
    }

    /// <summary>[S-1110] The add row's words again, after a language change.</summary>
    public void Relabel()
    {
        if (_addRow is not null)
        {
            _addRow.Label = _spec.AddLabel?.Invoke() ?? string.Empty;
        }
    }

    /// <summary>
    /// [S-7038] Put <paramref name="element"/> over the list's own slot (above the add row): a widget's
    /// state panel, so its sentence centres over the rows it stands for.
    /// </summary>
    public void Overlay(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        SetRow(element, 1);
        Children.Add(element);
        _overlay = element;
        SpanOverlay();
    }

    private FrameworkElement? _overlay;

    /// <summary>
    /// [S-12835] [S-15786] The state over the list takes the list's room down to the foot (its empty rows, WR-10); with the
    /// add row under it, the room between the list's top and the add row on the card's foot (WR-110), so its line stands
    /// between the head and the add row (the face kept, never the line and the add row alone over an empty card).
    /// </summary>
    private void SpanOverlay()
    {
        if (_overlay is null)
        {
            return;
        }

        var under = _addRow?.Element.Visibility == Visibility.Visible;
        SetRowSpan(_overlay, under ? 1 : 2);
    }

    /// <summary>
    /// [S-3850] The add row for the plan: shown when the plan has room for it and the list is drawn,
    /// or while it holds an editor; at the rows' density and inset.
    /// </summary>
    private void FitAddRow(bool shown)
    {
        _addRow?.Fit((shown && _plan.AddRow) || _editor is { Id: null });
        SpanOverlay();
    }

    /// <summary>[S-3850] Without a list (another screen) the add row goes, unless it holds the user's words.</summary>
    private void HideAddRow(KitPlan plan)
    {
        if (_addRow is null)
        {
            return;
        }

        _plan = plan;
        FitAddRow(shown: false);
    }

    /// <summary>
    /// [S-7037] Whether a show must wait: never under a lifted row (it would vanish mid-drag; the drop
    /// draws), never under the user's typing in a row's editor while that item is still listed (the
    /// editor's commit or cancel draws). An editor whose item has gone goes with it.
    /// </summary>
    private bool HoldBack(IReadOnlyList<KitItem> items)
    {
        if (_dragging)
        {
            return true;
        }

        if (_editor is { Id: { } editing })
        {
            if (items.Any(i => i.Id == editing))
            {
                return true;
            }

            CloseEditor();
        }

        return false;
    }

    private void BuildChecks(KitDraw draw)
    {
        var panel = _checks!;
        panel.Columns = _plan.Columns;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            draw.Index = i;

            // [S-784] A group's heading over its first row, where a heading earns its line.
            if (_plan.Headings && item.Group is { Heading: not null } group && (i == 0 || _items[i - 1].Group?.Key != group.Key))
            {
                panel.Children.Add(_look.Heading(group, draw));
            }

            var row = Item(_look.Draw(item, draw), item, i);
            panel.Children.Add(row);
            _rowElements.Add(row);
        }

        panel.ResetOrder();
        FitAddRow(shown: true);
        Repitch();
    }

    /// <summary>
    /// [S-781] [S-6712] The scroll shows only the lines that fit whole in the list's room (the view's
    /// area less the bottom inset and the add row), never ending on a heading: the rows' heights are
    /// the plan's, so the cap is decided here rather than from a measure that may not have run yet.
    /// </summary>
    private void CapToWholeLines()
    {
        if (!_area.IsMeasured || _checks is not { } panel)
        {
            _scroll.MaxHeight = double.PositiveInfinity;
            return;
        }

        var (places, lines) = KitChecks.Places([.. panel.Children.Select(c => c is not Border)], panel.Columns);
        var headings = HeadingLines(panel, places, lines);
        var heights = new KitHeights(_plan, headings);
        var total = heights.Total;

        // [S-14811] Less the add row under them, at its own size.
        var room = KitPlanner.ListHeight(_area) - (_addRow?.Element.Visibility == Visibility.Visible ? _plan.FootHeight : 0);

        // [S-14810] The lines keep their size: a longer list's viewport is the room, the last line in it cut by its end, never
        // ending in a heading ([S-639], KitChecks.ViewEnd).
        _scroll.MaxHeight = total <= room + LayoutMath.Tolerance ? double.PositiveInfinity : KitChecks.ViewEnd([.. headings.Select((_, line) => heights.Start(line + 1))], room, headings);
    }

    /// <summary>Per line, whether it is a heading ([S-21609]).</summary>
    private static bool[] HeadingLines(KitRowsPanel panel, IReadOnlyList<(int Line, int Column)> places, int lines)
    {
        var headings = new bool[lines];
        for (var i = 0; i < places.Count; i++)
        {
            headings[places[i].Line] |= panel.Children[i] is not Border;
        }

        return headings;
    }

    /// <summary>
    /// [S-12834] [S-14810] The rows and headings standing take the plan's pitch (built, or a new size under an editor or a
    /// drag): each line its one fixed size on whole device pixels (<see cref="KitHeights"/>), the add row its own.
    /// </summary>
    private void Repitch()
    {
        if (_checks is not { } panel)
        {
            return;
        }

        var (places, lines) = KitChecks.Places([.. panel.Children.Select(c => c is not Border)], panel.Columns);
        var heights = new KitHeights(_plan, HeadingLines(panel, places, lines));
        for (var k = 0; k < panel.Children.Count; k++)
        {
            var height = heights.Height(places[k].Line);
            switch (panel.Children[k])
            {
                case Border { Child: RowBlock row }:
                    row.Height = height;
                    break;
                case Grid heading:
                    heading.Height = height;
                    SectionHeading.Fill(heading.Children.OfType<TextBlock>().First(), height);
                    break;
            }
        }

        if (_addRow is not null && _plan.FootHeight > 0)
        {
            _addRow.Element.Height = _plan.FootHeight;
        }

        // [S-17332] The add row's + on the rows' lead column, its words on their titles' line.
        _addRow?.LeadSide(FamilyShape.Icon);

        CapToWholeLines();
    }

    /// <summary>
    /// [S-597] A row's check, as its look drew it: a click on it toggles the item (and is never the row's double-click), its
    /// tooltip what that does.
    /// </summary>
    private void HookCheck(FrameworkElement check, int index)
    {
        _checksByRow[index] = check;
        check.Tag = index;
        ToolTipService.SetToolTip(check, index < _items.Count ? _actions(_items[index]).FirstOrDefault(a => a.Kind == KitActionKind.Toggle)?.Label : null);
        check.Tapped += OnCheckTapped;
        check.DoubleTapped += OnCheckDoubleTapped;
        _rowHooks.Add(new Unhook(() =>
        {
            check.Tapped -= OnCheckTapped;
            check.DoubleTapped -= OnCheckDoubleTapped;
        }));
    }

    /// <summary>[S-597] A click on the check toggles the item, drawn at once; the widget's write follows.</summary>
    private void OnCheckTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;
        Tick(sender);
    }

    private void Tick(object sender)
    {
        if (sender is FrameworkElement { Tag: int index } marker && index < _items.Count)
        {
            Toggle(index, marker);
        }
    }

    /// <summary>[S-23846] Two quick ticks are two ticks, not a rename: the second comes as a double tap, which the row must not see.</summary>
    private void OnCheckDoubleTapped(object sender, DoubleTappedRoutedEventArgs args)
    {
        args.Handled = true;
        Tick(sender);
    }

    /// <summary>[S-597] Toggle an item: its check flips on screen first (optimistic), then its action runs.</summary>
    private bool Toggle(int index, FrameworkElement? marker = null)
    {
        var item = _items[index];
        if (_actions(item).FirstOrDefault(a => a.Kind == KitActionKind.Toggle && a.Runnable) is not { } toggle)
        {
            return false;
        }

        if ((marker ?? _checksByRow.GetValueOrDefault(index)) is { } check)
        {
            _look.Toggled(check, item, !item.Lead.IsDone);
        }

        Run(item, toggle);
        return true;
    }

    /// <summary>[S-787] A click on a row (not its check) focuses it, and is the row's ([S-2004]).</summary>
    private void OnCheckRowTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;

        if (ConsumeDragEnd() || _editor is not null || sender is not Border { Tag: int index })
        {
            return;
        }

        Focus(index);
    }

    // ---- the editors ([S-599], [S-600], [S-788]) -----------------------------------------------

    /// <summary>
    /// [S-600] Rename in place: the title becomes a box holding the whole title. Enter or leaving it
    /// commits, Escape cancels, Tab commits and opens the next row's box. [S-13950] The box stands in the
    /// title's own box (its line, its type, its text edge); the check, the due and a second line stay as they
    /// were, and the row's ring says where the keys are.
    /// </summary>
    public void BeginRename(KitItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var index = IndexOf(item.Id);
        if (!Checked || index < 0 || index >= _rowElements.Count || _rowElements[index].Child is not RowBlock body)
        {
            return;
        }

        CancelEdit();
        Open(NewEditor(body.Words, item.Title), item.Id, body);
    }

    private void OpenAddEditor() => BeginAdd();

    /// <summary>[S-599] Open the add row's box, as a tap on the row does, holding <paramref name="text"/> (a render's typed words).</summary>
    public void BeginAdd(string text = "")
    {
        if (_editor is { Id: null } || _addRow is null)
        {
            return;
        }

        CancelEdit();

        // [S-15793] Empty, the box says the row's own words where they stood (WR-111): a click changes nothing but the caret.
        var box = NewEditor(_addRow.Words, text);
        box.PlaceholderText = _addRow.Label;
        _addRow.Fit(true);
        SpanOverlay();
        Open(box, null, _addRow.Row);
    }

    /// <summary>[S-13950] The one inline box over <paramref name="words"/>, its keys and focus heard here.</summary>
    private InlineBox NewEditor(TextBlock words, string text)
    {
        var box = new InlineBox(words, text);
        box.KeyDown += OnEditorKeyDown;
        box.PreviewKeyDown += OnEditorPreviewKeyDown;
        box.LostFocus += OnEditorLostFocus;
        box.GotFocus += OnEditorGotFocus;
        return box;
    }

    /// <summary>[S-13950] The box in its words' place, the row's ring on, the keys asked for.</summary>
    private void Open(InlineBox box, string? id, RowBlock row)
    {
        box.StandIn();
        row.Focused = true;
        _editor = (box, id, row);
        StartTyping(box);
    }

    /// <summary>
    /// Ask for the keyboard first: outside edit mode the surface is unfocusable, so without this the
    /// caret would blink here while the letters went to whatever window had focus.
    /// </summary>
    private void StartTyping(InlineBox box)
    {
        TextInput?.Invoke(true);
        box.TakeKeys();
    }

    private void OnEditorGotFocus(object sender, RoutedEventArgs args) => TextInput?.Invoke(_editor is not null);

    private void OnEditorKeyDown(object sender, KeyRoutedEventArgs args)
    {
        switch (args.Key)
        {
            case VirtualKey.Enter:
                args.Handled = true;
                CommitEdit(keepAdding: true);
                break;

            case VirtualKey.Escape:
                args.Handled = true;
                CancelEdit();
                Redraw();
                break;
        }
    }

    /// <summary>
    /// [S-788] Tab, caught before focus navigation takes it: in a rename box it commits and opens the
    /// next row's box (none past the last); in the add box it commits and stays open for the next item.
    /// Shift+Tab commits and closes.
    /// </summary>
    private void OnEditorPreviewKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Tab || _editor is not { } editor)
        {
            return;
        }

        args.Handled = true;
        var backwards = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);

        if (editor.Id is not { } editing)
        {
            CommitEdit(keepAdding: !backwards);
            return;
        }

        var next = KitChecks.NextEditor([.. _items.Select(i => i.Id)], editing, backwards);
        CommitEdit(keepAdding: false);

        if (next is not null && !_detached && IndexOf(next) is var at and >= 0)
        {
            BeginRename(_items[at]);
        }
    }

    private void OnEditorLostFocus(object sender, RoutedEventArgs args) => CommitEdit(keepAdding: false);

    /// <summary>
    /// Commit what the editor holds. Enter in the add row leaves it open for the next item, so a list
    /// can be typed in one go; leaving the box commits and closes it.
    /// </summary>
    private void CommitEdit(bool keepAdding)
    {
        if (_editor is not { } editor)
        {
            return;
        }

        var text = editor.Box.Text;
        if (editor.Id is null && keepAdding && text.Trim().Length > 0)
        {
            // [S-23821] The next item is typed into the same box, emptied: a new one takes no keys until it is loaded, and the
            // first letters after Enter hung on how soon that was.
            editor.Box.Text = string.Empty;
            Added?.Invoke(text);
            Redraw();
            return;
        }

        CloseEditor();

        if (editor.Id is { } id)
        {
            if (IndexOf(id) is var at and >= 0)
            {
                Renamed?.Invoke(_items[at], text);
            }

            Redraw();
            return;
        }

        Added?.Invoke(text);
        Redraw();
    }

#if DEBUG
    /// <summary>[S-23821] Debug checks: Enter in the box that stands open.</summary>
    internal void DebugEnter() => CommitEdit(keepAdding: true);
#endif

    /// <summary>Take an open editor down without committing it.</summary>
    public void CancelEdit() => CloseEditor();

    /// <summary>Take the editor down without committing it, and give the keyboard back.</summary>
    private void CloseEditor()
    {
        if (_editor is not { } editor)
        {
            return;
        }

        _editor = null;
        editor.Box.KeyDown -= OnEditorKeyDown;
        editor.Box.PreviewKeyDown -= OnEditorPreviewKeyDown;
        editor.Box.LostFocus -= OnEditorLostFocus;
        editor.Box.GotFocus -= OnEditorGotFocus;

        // The words come back where the box stood; the ring goes unless the cursor is on that row.
        editor.Box.StandOut();
        editor.Row.Focused = _cursorIndex >= 0 && _cursorIndex < _rowElements.Count && ReferenceEquals(_rowElements[_cursorIndex].Child, editor.Row);

        TextInput?.Invoke(false);
    }

    /// <summary>Draw again what the list last showed, or the show held back meanwhile (an editor closed, a drag let go).</summary>
    private void Redraw()
    {
        if (_detached)
        {
            return;
        }

        if (_held is { } held)
        {
            Show(held.Items, held.Plan, held.Area, held.Now);
            return;
        }

        Show(_items, _plan, _area, Clock());
    }

    // ---- the drag ([S-786]) ---------------------------------------------------------------------

    private void HookDrag(Border row)
    {
        if (Reordered is null)
        {
            return;
        }

        row.PointerPressed += OnRowPointerPressed;
        row.PointerMoved += OnRowPointerMoved;
        row.PointerReleased += OnRowPointerReleased;
        row.PointerCaptureLost += OnRowPointerCaptureLost;
        _rowHooks.Add(new Unhook(() =>
        {
            row.PointerPressed -= OnRowPointerPressed;
            row.PointerMoved -= OnRowPointerMoved;
            row.PointerReleased -= OnRowPointerReleased;
            row.PointerCaptureLost -= OnRowPointerCaptureLost;
        }));
    }

    private bool ConsumeDragEnd()
    {
        var ended = _dragEnded;
        _dragEnded = false;
        return ended;
    }

    private void OnRowPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        _dragEnded = false;

        if (sender is not Border { Tag: int index } row || _editor is not null || _dragging || _checks is null)
        {
            return;
        }

        var point = args.GetCurrentPoint(row);

        // The check is a button of its own: a press there toggles the item and arms nothing.
        if (!point.Properties.IsLeftButtonPressed || IsInCheck(args.OriginalSource as DependencyObject, row, index))
        {
            return;
        }

        _pressRow = row;
        _pressPointer = args.Pointer.PointerId;
        _pressAt = args.GetCurrentPoint(_checks).Position;
        _grab = point.Position;
    }

    private void OnRowPointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (_pressRow is not { Tag: int index } row || !ReferenceEquals(sender, row) || args.Pointer.PointerId != _pressPointer || _checks is not { } panel || index >= _items.Count)
        {
            return;
        }

        if (!args.GetCurrentPoint(row).Properties.IsLeftButtonPressed)
        {
            // Released somewhere this row did not hear about.
            _pressRow = null;
            return;
        }

        var at = args.GetCurrentPoint(panel).Position;

        if (!_dragging)
        {
            if (!KitChecks.IsDrag(at.X - _pressAt.X, at.Y - _pressAt.Y) || !row.CapturePointer(args.Pointer))
            {
                return;
            }

            _dragging = true;
            ToolTipService.SetToolTip(row, null);
            panel.Lift(row);
            ItemFill.Paint(row, ItemRole.Row, ItemState.Hover);
        }

        // One column: the row moves up and down only. Two: it follows the pointer between them.
        var x = panel.Columns > 1 ? at.X - _grab.X : 0;
        panel.MoveLifted(new Point(x, at.Y - _grab.Y));

        var group = _items[index].Group?.Key;
        var current = panel.SlotOf(row);
        var target = KitChecks.Retarget(panel.Slots, current, at.X, at.Y,
            slot => panel.ChildAt(slot) is Border { Tag: int other } && other < _items.Count && _items[other].Group?.Key == group);

        if (target != current)
        {
            panel.MoveTo(row, target);
        }

        AutoScroll(args);
        args.Handled = true;
    }

    /// <summary>Near an edge of the viewport the list scrolls a little with each move, so a drag can reach a row out of sight.</summary>
    private void AutoScroll(PointerRoutedEventArgs args)
    {
        var y = args.GetCurrentPoint(_scroll).Position.Y;
        var step = y < AutoScrollEdge ? -FamilySpace.S2 : y > _scroll.ActualHeight - AutoScrollEdge ? FamilySpace.S2 : 0;

        if (step != 0)
        {
            _scroll.ChangeView(null, Math.Clamp(_scroll.VerticalOffset + step, 0, _scroll.ScrollableHeight), null, disableAnimation: true);
        }
    }

    private void OnRowPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_dragging && ReferenceEquals(sender, _pressRow))
        {
            args.Handled = true;
            FinishDrag(commit: true);
        }

        _pressRow = null;
    }

    /// <summary>Capture taken away mid-drag (edit mode switched on, the window lost): the rows go back.</summary>
    private void OnRowPointerCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        if (_dragging && ReferenceEquals(sender, _pressRow))
        {
            FinishDrag(commit: false);
            _pressRow = null;
        }
    }

    private void FinishDrag(bool commit)
    {
        if (_pressRow is not { } row || _checks is not { } panel)
        {
            return;
        }

        _dragging = false;
        _dragEnded = true;
        row.ReleasePointerCaptures();
        ItemMark.Mark(row);
        ItemFill.Paint(row, ItemRole.Row);

        var ids = panel.InSlotOrder().OfType<Border>().Select(b => b.Tag).OfType<int>().Where(i => i < _items.Count).Select(i => _items[i].Id).ToList();
        panel.Settle();

        if (commit && !ids.SequenceEqual(_items.Select(i => i.Id)))
        {
            Reordered?.Invoke(ids);
            return;
        }

        // Let go without a move: the rows go back, and a show held back while the row was lifted (a
        // refresh, a tick) happens now.
        panel.ResetOrder();
        Redraw();
    }

    private bool IsInCheck(DependencyObject? source, Border row, int index)
    {
        var check = _checksByRow.GetValueOrDefault(index);

        for (var node = source; node is not null && !ReferenceEquals(node, row); node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, check))
            {
                return true;
            }
        }

        return false;
    }

    private void CancelDrag()
    {
        if (_dragging)
        {
            FinishDrag(commit: false);
        }

        _pressRow = null;
        _dragEnded = false;
    }

    /// <summary>[S-3802] Move the item at <paramref name="index"/> one place; the order goes to the widget.</summary>
    private bool Move(int index, int step)
    {
        if (Reordered is null || index < 0 || index >= _items.Count)
        {
            return false;
        }

        var ids = _items.Select(i => i.Id).ToList();
        var to = index + step;
        if (to < 0 || to >= ids.Count || _items[to].Group?.Key != _items[index].Group?.Key)
        {
            return false;
        }

        (ids[index], ids[to]) = (ids[to], ids[index]);
        Reordered(ids);
        return true;
    }
}
