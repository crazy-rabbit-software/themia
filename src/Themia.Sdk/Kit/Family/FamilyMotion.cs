namespace Themia.Sdk.Kit;

/// <summary>
/// [S-6334] The motion the user chose for every widget's values, in force for the family's parts (the host sets it from
/// the design, as <see cref="FamilyLook"/>'s tokens): today one switch, Smooth graphs. Not a look token: motion is the
/// user's own choice, never a style preset's ([S-3529]).
/// </summary>
public static class FamilyMotion
{
    /// <summary>[S-6334] Whether a live history glides between two readings (<see cref="ChartGlide"/>); off: it steps ([S-6330]).</summary>
    public static bool SmoothGraphs { get; private set; }

    /// <summary>Set what is in force; returns whether it changed. App code only.</summary>
    public static bool Set(bool smoothGraphs)
    {
        var changed = smoothGraphs != SmoothGraphs;
        SmoothGraphs = smoothGraphs;
        return changed;
    }
}
