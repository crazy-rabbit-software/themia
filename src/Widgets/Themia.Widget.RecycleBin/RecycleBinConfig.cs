using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>[S-4860] Recycle Bin: one design, so nothing to choose of its look ([S-21696]); what its title bar remembers.</summary>
public sealed class RecycleBinConfig : WidgetConfig, IHeaded
{
    /// <summary>[S-20160] [S-20290] [S-20299] Where its title bar stands, whether and how it rolls up, the user's name for it.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20160] The title bar repaired.</summary>
    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "recycleBin")];

    public override WidgetConfig Clone() => new RecycleBinConfig { Head = Head.Clone() };
}
