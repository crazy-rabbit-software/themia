namespace Themia.App.Services.Licensing;

/// <summary>
/// [S-1067] Themia's ids in the Microsoft Store.
/// <para>
/// The add-on is Partner Center > Themia Widgets (app <c>9NHLPKKJPCV4</c>) > Add-ons > <c>themia-pro</c>,
/// product type "Durable". Anything that is not a Store id here
/// (<see cref="Themia.Core.Licensing.LicenseRules.IsStoreId"/>) makes the Upgrade button say Pro is not
/// on sale and matches no add-on licence, so it never unlocks Pro. Until the add-on's own submission
/// is published the Store sells nothing under this id: the purchase ends without a licence.
/// </para>
/// </summary>
internal static class StoreIds
{
    /// <summary>The durable "Themia Pro" add-on (product id <c>themia-pro</c>).</summary>
    public const string ProAddOn = "9NS1KCMDH31Z";
}
