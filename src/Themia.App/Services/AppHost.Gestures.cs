using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.App.Services;

/// <summary>
/// [S-1580] [S-1593] [S-1973] The selection's gestures in edit mode: a press, a click, Escape and Tab, by the
/// selection's rules (<see cref="WidgetSelection"/>). There are no groups: every widget is selected on its own,
/// and several together with Ctrl or Shift or the lasso.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// [S-1593] A press on a widget's card: the widget alone, or a selection that holds it kept so the drag carries
    /// all of it; a press on a resize handle is about that widget alone. Returns whether the selection changed; a
    /// press that kept it lets the release (<see cref="ClickSelect"/>) decide.
    /// </summary>
    public bool PressSelect(string widgetId, bool onHandle)
    {
        if (Find(widgetId) is not var (view, _))
        {
            return false;
        }

        var changed = onHandle ? Selection.Set(view.Id, widgetId) : Selection.Press(view, widgetId);
        ChangeSelection(changed);
        return changed;
    }

    /// <summary>[S-23751] A press on <paramref name="surface"/>: what hangs open from every other display's bar closes.</summary>
    public void PressedOn(DesktopWindow surface)
    {
        foreach (var other in _windows.Where(w => !ReferenceEquals(w, surface)).ToList())
        {
            other.PressedElsewhere();
        }
    }

    /// <summary>[S-23581] Whether the pointer moves or resizes widgets now, on any display.</summary>
    public bool HoldsWidgets { get; private set; }

    /// <summary>[S-24884] Whether a lasso is drawn over the widgets now, on any display.</summary>
    public bool DrawsLasso { get; private set; }

    /// <summary>
    /// [S-23581] A move or a resize really began, or the pointer let go: every display's bar and grid step aside or come back.
    /// [S-24581] Read off the gestures the displays hold, never told: one that ends with its display or its widget ends here too.
    /// </summary>
    public void SyncHolds()
    {
        var (holds, lassos) = (_windows.Exists(w => w.HoldsWidgets), _windows.Exists(w => w.DrawsLasso));
        if (HoldsWidgets == holds && DrawsLasso == lassos)
        {
            return;
        }

        (HoldsWidgets, DrawsLasso) = (holds, lassos);
        foreach (var window in _windows.ToList())
        {
            if (!lassos)
            {
                window.LassoEnded();
            }

            window.SyncChrome();
        }
    }

    /// <summary>[S-24183] An Appearance page stands open on a display: the grid, the lines and the marks are away on all of them.</summary>
    public bool JudgesLook { get; private set; }

    /// <summary>[S-24183] A page of the bar opened, closed or turned to another tab: what edit mode draws follows on every display.</summary>
    public void SyncJudgesLook()
    {
        var judges = _windows.Exists(w => w.JudgesLook);
        if (JudgesLook == judges)
        {
            return;
        }

        JudgesLook = judges;
        foreach (var window in _windows.ToList())
        {
            window.SyncChrome();
        }
    }

    /// <summary>[S-23581] The placement aimed now lands where the pointer lets go (dragged off a display's gallery), not on a click.</summary>
    public bool DragsPlacement => _windows.Exists(w => w.DragsPlacement);

    /// <summary>[S-1593] Released without moving after a press that kept the selection: narrow to the widget.</summary>
    /// <returns>[S-23590] Whether the click opens or closes the widget's settings: it was the one selected already.</returns>
    public bool ClickSelect(string widgetId)
    {
        if (Find(widgetId) is not var (view, _))
        {
            return false;
        }

        var flips = Selection.FlipsSettings(view, widgetId);
        ChangeSelection(Selection.Click(view, widgetId));
        return flips;
    }

    /// <summary>[S-1583] Escape: nothing selected. False when nothing was selected.</summary>
    public bool StepOutOfSelection()
    {
        if (Selection.IsEmpty)
        {
            return false;
        }

        ChangeSelection(Selection.Clear());
        return true;
    }

    /// <summary>[S-1973] Tab on a view: the next widget in reading order. The primary widget after, or null.</summary>
    public string? CycleSelection(Arrangement layout, bool backwards, IReadOnlySet<string>? hidden)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ChangeSelection(Selection.Cycle(layout, backwards, hidden));
        return Selection.Primary;
    }
}
