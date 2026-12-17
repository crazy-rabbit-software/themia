using Themia.App.Services.Accounts;
using Themia.Sdk;

namespace Themia.Core.Accounts;

/// <summary>
/// [S-3563] [S-3565] An account's categories (WR-106): the kinds of data the host syncs for it (mail, calendar,
/// contacts, tasks), each of which the user may switch off for that account alone. The one rule everything asks
/// what an account feeds: the account service's lists, the sync services, the widgets' account pickers and the
/// set-up rule all read <see cref="Synced"/> (through <c>AccountInfo.Features</c>), never the provider's
/// features directly.
/// </summary>
public static class AccountCategories
{
    /// <summary>Every category there is, in the Accounts page's order.</summary>
    public static IReadOnlyList<FeatureId> All { get; } = [HostFeatures.Mail, HostFeatures.Calendar, HostFeatures.Contacts, HostFeatures.Tasks];

    /// <summary>
    /// [S-3563] The categories an account of a provider offering <paramref name="offered"/> has a switch for, in the
    /// page's order. A kit service's feature (its provider's id) is no category: such an account has none.
    /// </summary>
    public static IReadOnlyList<FeatureId> Of(FeatureSet offered)
    {
        ArgumentNullException.ThrowIfNull(offered);
        return [.. All.Where(offered.Has)];
    }

    /// <summary>
    /// [S-3565] What an account feeds: what its provider offers, less the categories switched off for it. A
    /// switched-off value that is no category of the provider changes nothing (the load drops such values, [S-3564]).
    /// </summary>
    public static FeatureSet Synced(FeatureSet offered, FeatureSet off)
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(off);
        return off.IsEmpty ? offered : FeatureSet.Of(offered.Members.Where(f => !(off.Has(f) && All.Contains(f))));
    }

    /// <summary>
    /// [S-3567] The signed-in accounts whose provider offers <paramref name="category"/> and that have it switched off: a
    /// widget that names one of them says the category is off, never that the account is signed out.
    /// </summary>
    public static IReadOnlyList<AccountInfo> SwitchedOff(IReadOnlyList<AccountInfo> accounts, FeatureId category)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        return [.. accounts.Where(a => a.Offered.Has(category) && !a.Features.Has(category))];
    }

    /// <summary>[S-3563] The switched-off set after one category's switch is flipped.</summary>
    public static FeatureSet Switched(FeatureSet off, FeatureId category, bool on)
    {
        ArgumentNullException.ThrowIfNull(off);
        return on ? off.Without(category) : off | category;
    }
}
