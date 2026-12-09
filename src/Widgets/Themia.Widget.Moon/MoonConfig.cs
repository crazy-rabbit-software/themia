namespace Themia.Core.Model;

/// <summary>
/// [S-3100] The moon where the observer is: its phase, rise and set. One look, the disc's item ([S-11120]; the phase month
/// retired 2026-12-09, [S-6050]): no Style choice.
/// </summary>
public sealed class MoonConfig : SkyPlaceConfig
{
    public override WidgetConfig Clone() => CopyPlaceTo(new MoonConfig());
}
