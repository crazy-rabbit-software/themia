using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>
/// [S-21250] The sun's day where the observer is; its single times are the <c>sunTimes</c> atom's. One look, no Style choice: the style a
/// saved widget names ([S-21255]) is not read.
/// </summary>
public sealed class SunConfig : SkyPlaceConfig, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] When the sun rises and sets.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    /// <summary>[S-21256] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    public override WidgetConfig Clone() => CopyPlaceTo(new SunConfig { Head = Head.Clone() });

    /// <summary>[S-21256] A title bar that is missing or rolled up against its own setting is put right.</summary>
    protected override void RepairOwn(List<string> repairs) => repairs.AddRange(RollUps.Repair(this, "sun"));
}
