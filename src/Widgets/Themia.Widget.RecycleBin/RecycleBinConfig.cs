namespace Themia.Core.Model;

/// <summary>[S-4860] Recycle Bin: the item base it is drawn in ([S-18645]).</summary>
public sealed class RecycleBinConfig : WidgetConfig, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    public override WidgetConfig Clone() => new RecycleBinConfig { Base = Base };
}
