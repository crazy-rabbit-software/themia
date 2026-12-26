using Themia.Sdk.Kit;

namespace Themia.Core.Links;

/// <summary>[S-24532] How one part a widget draws stands against what is pointed at and picked.</summary>
public enum LinkLight
{
    /// <summary>Neither.</summary>
    None = 0,

    /// <summary>Under this widget's own pointer: a row in the item layer's hover fill.</summary>
    Pointed = 1,

    /// <summary>What another widget's pointer means: whole while the others step back; a card on its own is marked. Never the hover fill.</summary>
    Meant = 2,

    /// <summary>The thing picked: a row in the selected fill with the accent pill at its start.</summary>
    Picked = 3,
}

/// <summary>[S-24532] [S-11902] How far the parts that are not the thing step back, one measure for every kind.</summary>
public static class LinkEmphasis
{
    /// <summary>
    /// [S-11902] The factor on a mark's own opacity: whole when it is pointed at or picked, or while nothing
    /// is; else <see cref="FamilyShape.LinkPicked"/> while something is picked and
    /// <see cref="FamilyShape.LinkPointed"/> while something is only pointed at.
    /// </summary>
    public static double Strength<T>(T? part, T? pointed, T? picked)
        where T : class
        => part is not null && (part.Equals(pointed) || part.Equals(picked)) ? 1 : Others(pointed is not null, picked is not null);

    /// <summary>[S-11902] How strong the parts that are not the thing stay.</summary>
    public static double Others(bool pointed, bool picked)
        => picked ? FamilyShape.LinkPicked : pointed ? FamilyShape.LinkPointed : 1;

    /// <summary>
    /// [S-11900] The value as this widget shows it: itself when it is among <paramref name="shown"/>, else
    /// null (a value the widget does not draw dims nothing in it).
    /// </summary>
    public static T? Shown<T>(T? value, IEnumerable<T> shown)
        where T : class
        => value is not null && shown.Contains(value) ? value : null;
}
