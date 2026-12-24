using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// The Gauge look's words and glyph, one for every kind that offers it ([S-19402]), and the gap before an item's inline controls.
/// </summary>
public static class BaseStyles
{
    /// <summary>The Gauge option for <paramref name="value"/>.</summary>
    public static StyleOption Gauge<T>(T value) where T : struct, Enum => StyleOption.Of(value, Str.Items_Base_Gauge.Local(), 0xEC4A);

    /// <summary>
    /// [S-18656] The gap before an item's inline controls in <paramref name="room"/> (what the name and that gap share on the
    /// line): the 12 while the name has room, then what is left of it, down to none where the name is gone, the controls then
    /// standing the glyph gap after the lead.
    /// </summary>
    public static double BeforeControls(double room) => double.IsFinite(room) ? Math.Clamp(room, 0, FamilySpace.S3) : FamilySpace.S3;
}
