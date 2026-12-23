using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>[S-20794] What a list's rows keep across a narrow list, every row of it the same.</summary>
public enum RowKeep
{
    /// <summary>Every part.</summary>
    All,

    /// <summary>Without its slider and the bar at its value.</summary>
    Slim,

    /// <summary>Without its buttons too.</summary>
    Plain,

    /// <summary>The lead and the name.</summary>
    Name,

    /// <summary>The lead alone, in the middle.</summary>
    Mark,
}

/// <summary>
/// What a list's rows have across them: the lead's slot, the widest end of any row with the gap before it, that end without its bar,
/// the controls with theirs, and the slider's least (with the name's where it stands on its line).
/// </summary>
public readonly record struct RowWidths(double Lead, double End, double Value, double Controls = 0, double Slider = 0)
{
    /// <summary>The widest of these and <paramref name="row"/>'s.</summary>
    public RowWidths With(RowWidths row)
        => new(Math.Max(Lead, row.Lead), Math.Max(End, row.End), Math.Max(Value, row.Value), Math.Max(Controls, row.Controls), Math.Max(Slider, row.Slider));
}

/// <summary>
/// [S-20794] A list's rows across a narrow list (WR-157; [S-14810]: a row keeps its height). The fields leave in one order: the
/// slider and the end's bar, then the buttons, then the end, last everything but the lead: a value never stands without its name.
/// The rows of a list share one answer, so its columns stay columns. Pure.
/// </summary>
public static class RowNarrow
{
    /// <summary>The least of a name worth drawing: some five letters.</summary>
    public const double NameLeast = 40;

    /// <summary>The narrowest list that names its items, their leads in slots of <paramref name="lead"/> (0: none).</summary>
    public static double Named(double lead) => (2 * FamilySpace.Inset) + Slot(lead) + NameLeast;

    private static double Slot(double lead) => lead > 0 ? lead + FamilySpace.GlyphGap : 0;

    /// <summary>What the rows keep in a list <paramref name="width"/> wide.</summary>
    public static RowKeep Fit(double width, RowWidths row)
    {
        var room = FamilySpace.Within(width) + LayoutMath.Tolerance;
        var lead = Slot(row.Lead);
        if (room >= lead + Math.Max(NameLeast, row.Slider) + row.End + row.Controls)
        {
            return RowKeep.All;
        }

        if (room >= lead + NameLeast + row.Value + row.Controls)
        {
            return RowKeep.Slim;
        }

        if (room >= lead + NameLeast + row.Value)
        {
            return RowKeep.Plain;
        }

        return row.Lead > 0 && room < lead + NameLeast ? RowKeep.Mark : RowKeep.Name;
    }

    /// <summary>
    /// The side a lead's slot of <paramref name="lead"/> is drawn at in a list <paramref name="width"/> wide: its own, or what the
    /// insets leave.
    /// </summary>
    public static double LeadSide(double width, double lead) => Math.Min(lead, FamilySpace.Within(width));
}
