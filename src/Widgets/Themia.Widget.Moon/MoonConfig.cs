namespace Themia.Core.Model;

/// <summary>[S-21260] The moon where the observer is: its phase, the next full and new moon, its night. One look: no Style choice.</summary>
public sealed class MoonConfig : SkyPlaceConfig, IHeaded
{
    /// <summary>[S-21266] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    public override WidgetConfig Clone() => CopyPlaceTo(new MoonConfig { Head = Head.Clone() });
}
