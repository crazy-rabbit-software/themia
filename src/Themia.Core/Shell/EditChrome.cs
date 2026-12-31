using Themia.Core.Geometry;

namespace Themia.Core.Shell;

/// <summary>
/// [S-23580] How much of edit mode's look a display shows, each part 0 (gone) to 1 (whole): the edit bar with what hangs from it, the
/// whole grid, the two centre lines ([S-23423]), the widgets' marks, and the marks of the widgets no gesture holds.
/// <paramref name="Editing"/>: edit mode itself, whole while it lasts whatever steps aside in it (a widget that hides itself shows at it, [S-873]).
/// </summary>
public readonly record struct EditChromeLook(double Editing, double Bar, double Grid, double Centre, double Marks, double OtherMarks)
{
    /// <summary>The strength of the other widgets' marks on plates drawn at <see cref="Marks"/> already.</summary>
    public double OthersOnPlates => Marks > 0 ? Math.Min(1, OtherMarks / Marks) : 1;

    /// <summary>
    /// [S-23588] The strength of one widget's marks on plates drawn at <see cref="Marks"/>: whole while a gesture holds it
    /// (<paramref name="held"/>), else the other widgets' strength, or the local grid's where it stands near what is held
    /// (<paramref name="near"/>, <see cref="LocalGrid.Borders"/>), whichever is more.
    /// </summary>
    public double MarksOf(bool held, double near)
        => held ? 1 : Math.Max(OthersOnPlates, double.IsFinite(near) ? Math.Clamp(near, 0, 1) : 0);

    /// <summary>Nothing of edit mode: the locked desktop.</summary>
    public static EditChromeLook None => default;

    /// <summary>All of it: edit mode with nothing held.</summary>
    public static EditChromeLook Whole { get; } = new(1, 1, 1, 1, 1, 1);
}

/// <summary>
/// [S-23580]..[S-23585] What edit mode shows and how it comes and goes. Entering and leaving fade every part in and out as one, the
/// bar sliding from the top edge with it. While a gesture carries widgets (a move, a resize, a placement) the bar and the whole grid
/// step aside with the marks of the other widgets, so only the local grid ([S-11874]), the held widgets' corners and those of the
/// widgets near them ([S-23588]) stand round what moves; the centre lines stay, since that is when they help. Pure: the surface draws what this says, frame by frame; a change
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
    /// display (or a placement aims them) the centre lines and the held widgets' own marks alone. [S-24183]
    /// <paramref name="judgesLook"/>: an Appearance page stands open on any display, so nothing but the bar is drawn over or under the widgets. [S-24390] <paramref name="addsView"/>: add-view mode shows a view here, and nothing of edit mode stands round it.
    /// </summary>
    /// <param name="lassos">[S-24884] A lasso is drawn over the widgets of any display: the bar is out of its way, the grid and the marks stay, for they say what it catches.</param>
    public static EditChromeLook Wanted(bool editing, bool holds, bool judgesLook = false, bool addsView = false, bool lassos = false)
        => lassos ? Wanted(editing, holds, judgesLook, addsView) with { Bar = 0 }
            : !editing ? EditChromeLook.None
            : addsView ? new EditChromeLook(1, 0, 0, 0, 0, 0)
            : holds ? new EditChromeLook(1, 0, 0, 1, 1, 0)
            : judgesLook ? new EditChromeLook(1, 1, 0, 0, 0, 0)
            : EditChromeLook.Whole;

    /// <summary>[S-23582] How long the change to <paramref name="to"/> takes: leaving edit mode, stepping aside, or coming (back).</summary>
    public static double Ms(EditChromeLook to)
        => to == EditChromeLook.None ? GoMs : to.Grid < 1 || to.Bar < 1 ? AsideMs : ComeMs;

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
            Part(from.Editing, to.Editing),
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
