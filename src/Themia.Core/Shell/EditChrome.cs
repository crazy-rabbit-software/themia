using Themia.Core.Geometry;

namespace Themia.Core.Shell;

/// <summary>
/// [S-23580] How much of edit mode's look a display shows, each part 0 (gone) to 1 (whole): the edit bar with what hangs from it, the
/// whole grid, the two centre lines ([S-23423]), the widgets' marks, and the marks of the widgets no gesture holds.
/// </summary>
public readonly record struct EditChromeLook(double Bar, double Grid, double Centre, double Marks, double OtherMarks)
{
    /// <summary>The strength of the other widgets' marks on plates drawn at <see cref="Marks"/> already.</summary>
    public double OthersOnPlates => Marks > 0 ? Math.Min(1, OtherMarks / Marks) : 1;

    /// <summary>Nothing of edit mode: the locked desktop.</summary>
    public static EditChromeLook None => default;

    /// <summary>All of it: edit mode with nothing held.</summary>
    public static EditChromeLook Whole { get; } = new(1, 1, 1, 1, 1);
}

/// <summary>
/// [S-23580]..[S-23585] What edit mode shows and how it comes and goes. Entering and leaving fade every part in and out as one, the
/// bar sliding from the top edge with it. While a gesture carries widgets (a move, a resize, a placement) the bar and the whole grid
/// step aside with the marks of every other widget, so only the local grid ([S-11874]) and the held widgets' corners stand round
/// what moves; the centre lines stay, since that is when they help. Pure: the surface draws what this says, frame by frame; a change
/// met half way starts from what is drawn then.
/// </summary>
public static class EditChrome
{
    /// <summary>[S-23582] How long a part takes to come, ms: the shell's one glide.</summary>
    public const double ComeMs = PageReveal.Ms;

    /// <summary>[S-23582] How long edit mode's look takes to go, ms: a little less than it came.</summary>
    public const double GoMs = 180;

    /// <summary>[S-23581] How long the bar and the grid take to step aside for a gesture, ms: as the local grid comes in their place.</summary>
    public const double AsideMs = LocalGrid.FadeInMs;

    /// <summary>
    /// [S-23580] What a display shows: everything while <paramref name="editing"/>; while a gesture <paramref name="holds"/> widgets on any
    /// display (or a placement aims them) the centre lines and the held widgets' own marks alone. <paramref name="barTakesDrop"/>: the gallery's
    /// Not on view tab hangs from the bar here and takes what is moved ([S-13713]), so the bar and the gallery stay.
    /// </summary>
    public static EditChromeLook Wanted(bool editing, bool holds, bool barTakesDrop = false)
        => !editing ? EditChromeLook.None
            : holds ? new EditChromeLook(barTakesDrop ? 1 : 0, 0, 1, 1, 0)
            : EditChromeLook.Whole;

    /// <summary>[S-23582] How long the change to <paramref name="to"/> takes: leaving edit mode, stepping aside, or coming (back).</summary>
    public static double Ms(EditChromeLook to)
        => to == EditChromeLook.None ? GoMs : to.Grid < 1 ? AsideMs : ComeMs;

    /// <summary>[S-23582] Where the change from <paramref name="from"/> to <paramref name="to"/> stands <paramref name="elapsedMs"/> in: every part on the shell's one glide (a cubic ease-out).</summary>
    public static EditChromeLook At(EditChromeLook from, EditChromeLook to, double elapsedMs)
    {
        if (Done(to, elapsedMs))
        {
            return to;
        }

        var at = elapsedMs / Ms(to) * PageReveal.Ms;
        double Part(double a, double b) => PageReveal.Glide(a, b, at);
        return new EditChromeLook(
            Part(from.Bar, to.Bar),
            Part(from.Grid, to.Grid),
            Part(from.Centre, to.Centre),
            Part(from.Marks, to.Marks),
            Part(from.OtherMarks, to.OtherMarks));
    }

    /// <summary>[S-23582] Whether the change to <paramref name="to"/> is over <paramref name="elapsedMs"/> in; a time that is none ends it.</summary>
    public static bool Done(EditChromeLook to, double elapsedMs) => !double.IsFinite(elapsedMs) || elapsedMs >= Ms(to);

    /// <summary>[S-23583] How far above its place the bar is drawn at strength <paramref name="bar"/>: past the top edge at 0 (<paramref name="reach"/>, its height and its gap), in place at 1.</summary>
    public static double Lift(double bar, double reach) => -(1 - Math.Clamp(bar, 0, 1)) * reach;
}

/// <summary>
/// [S-23590]..[S-23592] A click on a widget and its settings (owner, 2026-12-25: "only when i click the widget a second time when i have it
/// already open it should open its settings. when i click again it should close the settings again"): the click that selects a widget
/// does nothing to them; one on the widget selected alone flips them. The second click of a double-click never undoes the flip of
/// its first, so a double-click on a selected widget opens (or closes) once, and one on a widget not selected selects and opens it.
/// </summary>
public sealed class SettingsClicks
{
    private (string Widget, long At)? _flipped;

    /// <summary>
    /// A click on <paramref name="widget"/> at <paramref name="atMs"/>; <paramref name="selectedAlone"/>: it was the one selected widget
    /// before the press. True: its settings open where they are closed and close where they are open.
    /// </summary>
    public bool Flips(string widget, bool selectedAlone, long atMs, long doubleClickMs)
    {
        ArgumentNullException.ThrowIfNull(widget);
        if (!selectedAlone)
        {
            _flipped = null;
            return false;
        }

        if (_flipped is { } last && string.Equals(last.Widget, widget, StringComparison.Ordinal) && atMs - last.At <= doubleClickMs)
        {
            return false;
        }

        _flipped = (widget, atMs);
        return true;
    }
}
