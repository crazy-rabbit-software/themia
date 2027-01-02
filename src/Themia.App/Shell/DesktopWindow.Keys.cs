using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;

namespace Themia.App.Shell;

/// <summary>
/// [S-70], [S-1970]..[S-1976] The edit-mode keys the surface carries out. Which key means what is
/// Core <see cref="EditKeys"/>'s; the nudge maths is <see cref="KeyboardNudge"/>'s and the Tab order
/// <see cref="SelectionRules.Cycle"/>'s.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>
    /// [S-1972] A run of arrow presses not yet committed: one press-and-hold is one undo step, so
    /// the commit waits for the arrow to come up (or for any other command, or for the surface to
    /// lose the keyboard).
    /// </summary>
    private UndoAction? _nudging;

    /// <summary>
    /// [S-1972] [S-15662] Where the run of arrow presses has put each nudged widget (by id): shown by its card, landed as the
    /// run's one step when it ends (<see cref="FlushNudge"/>), never written into the state before.
    /// </summary>
    private readonly Dictionary<string, FracRect> _nudged = new(StringComparer.Ordinal);

    /// <summary>[S-1972] Where <paramref name="card"/> stands: where the run of arrows put it, [S-20220] where a move held over its fence makes it stand, else its stored rect.</summary>
    private FracRect Standing(WidgetCard card)
        => _nudged.TryGetValue(card.Model.Id, out var at) || _fencing?.Rects.TryGetValue(card.Model.Id, out at) == true ? at : card.Model.Rect;

    /// <summary>Carry out one edit-mode key. False when it is not one, so it carries on.</summary>
    private bool RunEditKey(EditKeyAction action)
    {
        // [S-804] A text box (the picker's search) owns every key it is typed with.
        if (TextHasFocus())
        {
            return false;
        }

        // A key on the edit bar or a notice is that control's: arrows, Tab and Enter work its buttons.
        if (FocusOnChrome() && action.Command is EditCommand.Move or EditCommand.Resize or EditCommand.Cycle
            or EditCommand.FocusProperties or EditCommand.OpenMenu)
        {
            return false;
        }

        // [S-2327] The keyboard in an edit bar's flyout is the flyout's: no edit key reaches the
        // selection from there but the undo and redo of what it changed, and F6.
        if (_flyout is { } flyout && FocusIsIn(flyout) && action.Command is not (EditCommand.Undo or EditCommand.Redo or EditCommand.SwitchPane))
        {
            return false;
        }

        // [S-14913] While the gallery covers the desktop no key acts on the widgets under it but undo, redo and Escape (which closes it).
        if (_widgetGallery is not null && action.Command is not (EditCommand.Undo or EditCommand.Redo or EditCommand.Back))
        {
            return true;
        }

        if (action.Command is not (EditCommand.Move or EditCommand.Resize))
        {
            FlushNudge();
        }

        switch (action.Command)
        {
            case EditCommand.Copy:
                _host.CopySelected();
                return true;

            case EditCommand.Cut:
                _host.CutSelected();
                return true;

            case EditCommand.Paste:
                // [S-74] The ghost appears on the display under the pointer, not the one holding the
                // keyboard. Those differ exactly when it matters: copy on one screen, point at the
                // other, paste.
                _host.Paste();
                return true;

            case EditCommand.CopyStyle:
                _host.CopyStyle();
                return true;

            case EditCommand.PasteStyle:
                _host.PasteStyle();
                return true;

            case EditCommand.Undo:
                _host.Undo();
                return true;

            case EditCommand.Redo:
                _host.Redo();
                return true;

            case EditCommand.SelectAll:
                // [S-1582] Everything on the display under the pointer.
                _host.SelectAllUnderCursor();
                return true;

            case EditCommand.Delete:
                _host.DeleteSelected();
                return true;

            case EditCommand.ShowView:
                _ = _host.SwitchByKey(this, new ViewKey(action.ViewNumber, 0)); // ignore: there is no such view
                return true;

            case EditCommand.StepView:
                _ = _host.SwitchByKey(this, new ViewKey(0, action.Backwards ? -1 : 1)); // ignore: there is no other view
                return true;

            case EditCommand.Back:
                BackOneStep();
                return true;

            case EditCommand.Move:
            case EditCommand.Resize:
                return Nudge(action);

            case EditCommand.Cycle:
                return CycleSelection(action.Backwards);

            case EditCommand.FocusProperties:
                return FocusProperties();

            case EditCommand.OpenMenu:
                return OpenMenuFromKeyboard();

            case EditCommand.SwitchPane:
                SwitchPane(action.Backwards);
                return true;

            case EditCommand.AddWidget:
                // [S-1998] The hotkey's own path: the display under the pointer, placement dropped.
                _host.OpenAddMenu();
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// [S-1583] Escape backs out one step: out of placing, then the selection, then editing. While
    /// placing, the placement's keyboard watch ([S-1594]) takes Escape before any window sees it; the
    /// first step here is for a surface that has the keyboard when that watch could not start.
    /// </summary>
    private void BackOneStep()
    {
        if (BarMenuOpen)
        {
            // [S-2327] Escape closes the open flyout before it ends edit mode.
            CloseFlyout(focusEntry: false);
        }
        else if (_host.Placing is not null)
        {
            _host.CancelPlacement();
        }
        else if (_host.Painting)
        {
            // [S-24997] Painting ends; what is selected stays.
            _host.StopPainting();
        }
        else if (_host.StepOutOfSelection())
        {
            if (_host.Selection.IsEmpty)
            {
                _root.Focus(FocusState.Keyboard);
            }
        }
        else
        {
            _host.SetEditMode(false);
        }
    }

    /// <summary>[S-1970]/[S-1971] One arrow press on every selected widget of this display.</summary>
    private bool Nudge(EditKeyAction action)
    {
        var metrics = Metrics;
        var layout = Layout;
        if (!metrics.IsUsable || _host.Placing is not null
            || !string.Equals(_host.Selection.ViewId, layout.View.Id, StringComparison.Ordinal))
        {
            return false;
        }

        var cards = new List<WidgetCard>();
        foreach (var id in SelectionRules.InView(layout, _host.Selection.Ids))
        {
            if (CardFor(id) is { Visibility: Visibility.Visible } card)
            {
                cards.Add(card);
            }
        }

        if (cards.Count == 0)
        {
            return false;
        }

        // [S-25109] With an icon of the icon grid among them a press is one of its cells.
        var cell = DesktopIconGrid.Press(layout, metrics, [.. cards.Select(c => c.Model.Id)]);

        // [S-2464] Several resized by the keys are one block, as the selection's frame resizes them.
        IReadOnlyList<FracRect> Press(IReadOnlyList<FracRect> from) => action.Command == EditCommand.Move
            ? KeyboardNudge.Move(from, action.Direction, action.Step, metrics, cell)
            : cards.Count > 1
                ? BlockResize.Nudge(from, [.. cards.Select(c => c.Limits)], action.Direction, action.Step, metrics)
                : [.. from.Select((rect, i) => KeyboardNudge.Resize(rect, action.Direction, action.Step, metrics, cards[i].Limits))];

        // [S-20909] Where it would stand decides: a press the scaled view does not show goes on.
        IReadOnlyList<FracRect> Shown(IReadOnlyList<FracRect> asked)
        {
            var places = Settle(cards.Select((c, i) => (c.Model.Id, Rect: asked[i])).ToDictionary(c => c.Id, c => c.Rect, StringComparer.Ordinal));
            return [.. cards.Select((c, i) => places?.Place(c.Model.Id) ?? asked[i])];
        }

        IReadOnlyList<FracRect> start = action.Command == EditCommand.Move ? [.. cards.Select(Standing)] : [.. cards.Select(Pressed)];
        var rects = _host.Settles(this) ? KeyboardNudge.Until(start, [.. cards.Select(c => c.LiveRect)], Press, Shown) : Press(start);

        for (var i = 0; i < cards.Count; i++)
        {
            // [S-2445] [S-14502] A resize by keys lands as a drag does: the rect alone, its config as it was.
            _nudged[cards[i].Model.Id] = rects[i];
        }

        _nudging = action.Command == EditCommand.Move ? UndoAction.Move : UndoAction.Resize;

        // [S-2244] A nudge is no drag: the nudged cards join where they now stand.
        StandNudged();
        JoinCards();

        return true;
    }

    /// <summary>[S-20904] Where the widgets of <paramref name="places"/> will stand, let go there now; null: there. The fences take the icons they would.</summary>
    private SettledPlaces? Settle(IReadOnlyDictionary<string, FracRect> places)
    {
        var settled = _host.Settle(this, places, _host.FencePreview(this, places, null, null));
        settled?.Search.Finish();
        return settled;
    }

    /// <summary>The rect the next resize by keys starts from: where the run has the card, not where it will stand ([S-20904]), or a step smaller than that difference would never leave it.</summary>
    private FracRect Pressed(WidgetCard card) => _nudged.TryGetValue(card.Model.Id, out var at) ? at : card.LiveRect;

    /// <summary>[S-1972] The nudged cards where the run of arrows has put them; [S-20904] where they will stand once it lands.</summary>
    private void StandNudged()
    {
        if (_nudged.Count == 0)
        {
            return;
        }

        var places = Settle(_nudged);
        foreach (var (id, rect) in _nudged)
        {
            if (CardFor(id) is { } card)
            {
                PositionCard(card, places?.Place(id) ?? rect);
            }
        }

        FollowFences(_cards.Where(c => _nudged.ContainsKey(c.Model.Id)).ToList());
        _iconCells.Show(
            _nudging == UndoAction.Resize ? [] : [.. AppHost.IconLanding(this, _nudged, _host.FencePreview(this, _nudged, null, null)?.Landed).Values], Metrics.Local(), RasterScale);
    }

    /// <summary>[S-1972] The run of nudges ends: persist it as one undo step.</summary>
    private void FlushNudge()
    {
        if (_nudging is not { } action)
        {
            return;
        }

        _nudging = null;
        var landings = _nudged.Select(n => new Landing(n.Key, n.Value)).ToList();
        var refused = action == UndoAction.Move ? _host.NudgeRefused(this, new Dictionary<string, FracRect>(_nudged, StringComparer.Ordinal)) : null;
        _nudged.Clear();
        _iconCells.Show([], Metrics, RasterScale);
        LetGoFences();

        // [S-25130] The keys took an icon out of a fence that takes it back: it stands where it was, and the reason is said.
        if (refused is not null)
        {
            foreach (var card in landings.Select(l => CardFor(l.Id)).OfType<WidgetCard>())
            {
                PositionCard(card, Standing(card));
            }

            JoinCards();
            _host.SayTakenBack(refused);
            return;
        }

        // [S-15662] The run lands as one step; [S-13041] nudged icons land in a fence or out of one as a move's do.
        _host.Land(this, landings, action);
    }

    private void OnKeyUp(object sender, KeyRoutedEventArgs args)
    {
        if (EditMode && EditKeys.IsArrow((int)args.Key))
        {
            FlushNudge();
        }
    }

    /// <summary>[S-1973] Tab: select the next widget of this display in reading order, and focus it.</summary>
    private bool CycleSelection(bool backwards)
    {
        if (_host.Placing is not null)
        {
            return true; // ignore: a ghost follows the pointer; Tab must not walk focus off the surface under it
        }

        // [S-1973] The widgets in reading order, one at a time.
        if (_host.CycleSelection(Layout, backwards, HiddenIds()) is not { } next)
        {
            return true; // ignore: no widget on this display; focus stays on the surface
        }

        CardFor(next)?.Focus(FocusState.Keyboard);
        return true;
    }

    /// <summary>The selected widget's card on this display (the primary of a multi-selection).</summary>
    private WidgetCard? SelectedCardHere()
    {
        var view = ViewForThisMonitor(_host.State);
        return string.Equals(_host.Selection.ViewId, view.Id, StringComparison.Ordinal) && _host.Selection.Primary is { } id
            ? CardFor(id)
            : null;
    }

    /// <summary>[S-1974] The Menu key or Shift+F10: the selection's menu on its card, else the surface's.</summary>
    private bool OpenMenuFromKeyboard()
    {
        try
        {
            if (SelectedCardHere() is { Visibility: Visibility.Visible } card)
            {
                // [S-14321] Through the surface's menu anchor, as every desktop menu.
                return OpenCardMenu(card, null);
            }

            var area = WorkArea;
            return OpenSurfaceMenu(new Windows.Foundation.Point(area.X + (area.Width / 2), area.Y + (area.Height / 2)));
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not open the menu from the keyboard", ex);
            return true;
        }
    }

    /// <summary>
    /// [S-1975] F6 walks the surface's panes: the widgets, the edit bar, its open flyout ([S-3520]), the view bar (when it shows),
    /// the notices (while there are any), and round again; Shift+F6 the other way. A pane lands on its first control; the widgets
    /// on the selected one, else the surface itself.
    /// </summary>
    private void SwitchPane(bool backwards)
    {
        var panes = new List<FrameworkElement?> { null };

        // [S-23580] Not while it stands aside for a gesture or a placement.
        if (_chromeTo.Bar > 0)
        {
            panes.Add(_editBar);
        }

        if (_flyout is { } flyout)
        {
            panes.Add(flyout);
        }

        if (_viewBar.Visibility == Visibility.Visible)
        {
            panes.Add(_viewBar);
        }

        if (_noticeLayer is { } notices && FocusManager.FindFirstFocusableElement(notices) is not null)
        {
            panes.Add(notices);
        }

        var at = panes.FindIndex(p => p is not null && FocusIsIn(p));
        var next = panes[((at < 0 ? 0 : at) + (backwards ? panes.Count - 1 : 1)) % panes.Count];

        if (ReferenceEquals(next, _viewBar))
        {
            _viewBar.FocusFirstChip();
        }
        else if (next is not null)
        {
            if (FocusManager.FindFirstFocusableElement(next) is Control first)
            {
                first.Focus(FocusState.Keyboard);
            }
        }
        else if (SelectedCardHere() is { } card)
        {
            card.Focus(FocusState.Keyboard);
        }
        else
        {
            _root.Focus(FocusState.Keyboard);
        }
    }

    /// <summary>
    /// [S-1974] Enter: the keyboard goes into the selection's page, on its first control,
    /// as F6 reaches it ([S-1975]); Escape there hands it back. Nothing while the menu is away (no
    /// selection on this display, a drag), so Enter goes on to whatever else takes it.
    /// </summary>
    private bool FocusProperties()
    {
        if (!_selectionOffer.Shows)
        {
            return false;
        }

        OpenSelectionPage(focus: true);
        return _flyout is { } flyout && FocusIsIn(flyout);
    }

    /// <summary>Whether the keyboard is on the surface's chrome (the edit bar, its open flyout, the view bar, a notice) rather than the widgets.</summary>
    private bool FocusOnChrome() => FocusIsIn(_editBar) || (_flyout is { } flyout && FocusIsIn(flyout)) || FocusIsIn(_viewBar) || (_noticeLayer is { } notices && FocusIsIn(notices));

    /// <summary>Whether the focused element is <paramref name="container"/> or inside it.</summary>
    private bool FocusIsIn(DependencyObject container)
    {
        if (_root.XamlRoot is not { } xamlRoot)
        {
            return false;
        }

        for (var node = FocusManager.GetFocusedElement(xamlRoot) as DependencyObject; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, container))
            {
                return true;
            }
        }

        return false;
    }
}
