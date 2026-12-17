using Themia.Core.Accounts;
using Themia.Sdk;

namespace Themia.App.Services.Accounts;

/// <summary>One account as widgets and settings › Accounts see it: no secrets, plus whether it works.</summary>
/// <param name="Problem">
/// Why the account cannot be used right now, in words for settings › Accounts — a revoked sign-in, a
/// token sealed on another PC. Null when it is fine. The account is kept either way.
/// </param>
public sealed record AccountInfo(
    string Id,
    ProviderId Provider,
    string Address,
    string DisplayName,
    string? Nickname,
    string? ServerUrl,
    string? Problem)
{
    /// <summary>The nickname, else the person's name, else the address.</summary>
    public string Label => Nickname ?? (DisplayName.Length > 0 ? DisplayName : Address);

    /// <summary>[S-3563] The categories switched off for this account (WR-106); none for a new account.</summary>
    public FeatureSet Off { get; init; } = FeatureSet.None;

    /// <summary>[S-3563] What its provider offers, every category on or off: what the Accounts page has a switch for.</summary>
    public FeatureSet Offered => ProviderCatalog.FeaturesOf(Provider);

    /// <summary>[S-3565] What it feeds a widget: what its provider offers less what is switched off (<see cref="AccountCategories.Synced"/>).</summary>
    public FeatureSet Features => AccountCategories.Synced(Offered, Off);

    public bool NeedsSignIn => Problem is not null;
}
