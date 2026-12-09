using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-6300] [S-11000] The meters' shared rules on the family's blocks ([S-6717]): the least gauge and the role a pressure
/// paints in. The sizes the atoms state are <see cref="MeterSizing"/>'s.
/// </summary>
public static class MeterPlan
{
    /// <summary>The least gauge a reading atom draws.</summary>
    public const double GaugeFloor = FamilyShape.IconHuge;

    /// <summary>
    /// [S-1123] [S-6706] The role a reading's pressure paints its chart in: the accent while it is normal
    /// or healthy (no success green), Caution when elevated, Critical when critical; the disabled role for
    /// a thing not on this PC ([S-1940]). Never the reading's own text, which stays legible.
    /// </summary>
    public static ColourRole Role(MeterPressure pressure, bool absent) => absent ? ColourRole.TextDisabled : pressure switch
    {
        MeterPressure.Critical => ColourRole.Critical,
        MeterPressure.Elevated => ColourRole.Caution,
        _ => ColourRole.Accent,
    };

}
