using Themia.Core.Accounts;

namespace Themia.Sdk;

/// <summary>
/// [S-6910] A provider module: an account or data service widgets read from, declared with
/// <c>[assembly: ThemiaProvider(id, typeof(M))]</c> (docs/WIDGET-KIT.md section 4.3). It has no UI.
/// </summary>
public interface IProviderModule
{
    /// <summary>Its id ([S-6900]): the name an account of it is written under in <c>accounts.json</c> ([S-501]).</summary>
    ProviderId Id { get; }

    /// <summary>What settings › Accounts and an account's subtitle call it.</summary>
    LocalText Label { get; }

    /// <summary>[S-20650] Its brand's logo, shown wherever an account of it has an icon; null for one that is a protocol (a server's kind), whose glyph shows.</summary>
    Core.Settings.MenuPicture? Logo => null;

    /// <summary>[S-502] What its accounts can feed a widget.</summary>
    FeatureSet Features { get; }

    /// <summary>How its accounts prove themselves on every request.</summary>
    AccountAuth Auth { get; }

    /// <summary>Its place in settings › Accounts › Add account (lower first).</summary>
    int AddRank { get; }

    /// <summary>
    /// [S-3562] Whether a new account of it may be added: settings › Accounts › Add account lists it and a
    /// widget's Set up counts what it feeds. False holds a provider back (one whose sign-in may not be
    /// offered yet) without a branch anywhere else: its accounts already signed in still load, sync,
    /// sign in again and sign out.
    /// </summary>
    bool Offered => true;

    /// <summary>
    /// [S-3780] Its own cadence, or null when its accounts follow the
    /// host's Accounts row (every account provider of today).
    /// </summary>
    CadenceRow? Cadence { get; }

    /// <summary>[S-9910] How its accounts sign in in the browser; null for a provider whose accounts the host adds through a password form (IMAP, CalDAV, CardDAV).</summary>
    Services.OAuthPkceLoopback? SignIn => null;

    /// <summary>
    /// [S-9917] Its key in <c>THEMIA_CLIENT_SECRETS</c> when its sign-in needs a secret:
    /// <see cref="Services.ClientSecretRule.BuildTime"/>; null otherwise.
    /// </summary>
    string? BuildSecret => null;
}

/// <summary>
/// The features the host itself serves from a signed-in account ([S-502]).
/// </summary>
public static class HostFeatures
{
    public static readonly FeatureId Mail = new("mail");
    public static readonly FeatureId Calendar = new("calendar");
    public static readonly FeatureId Contacts = new("contacts");
    public static readonly FeatureId Tasks = new("tasks");
}

/// <summary>
/// An immutable set of <see cref="FeatureId"/>s: what an account offers, what the signed-in
/// accounts offer together. Equal when the members are, whatever the order they were given in.
/// </summary>
public sealed class FeatureSet : IEquatable<FeatureSet>
{
    private readonly FeatureId[] _members;

    private FeatureSet(FeatureId[] members) => _members = members;

    public static FeatureSet None { get; } = new([]);

    public static FeatureSet Of(params ReadOnlySpan<FeatureId> features) => Of((IEnumerable<FeatureId>)features.ToArray());

    public static FeatureSet Of(IEnumerable<FeatureId> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var members = features.Where(f => f.Value is not null).Distinct().OrderBy(f => f.Value, StringComparer.Ordinal).ToArray();
        return members.Length == 0 ? None : new FeatureSet(members);
    }

    public IReadOnlyList<FeatureId> Members => _members;

    public bool IsEmpty => _members.Length == 0;

    public bool Has(FeatureId feature) => Array.IndexOf(_members, feature) >= 0;

    public FeatureSet Without(FeatureId feature) => Of(_members.Where(m => m != feature));

    public FeatureSet Union(FeatureSet other) => Of(_members.Concat((other ?? throw new ArgumentNullException(nameof(other)))._members));

    public static FeatureSet operator |(FeatureSet left, FeatureSet right) => (left ?? throw new ArgumentNullException(nameof(left))).Union(right);

    public static implicit operator FeatureSet(FeatureId feature) => Of(feature);

    public bool Equals(FeatureSet? other) => other is not null && _members.AsSpan().SequenceEqual(other._members);

    public override bool Equals(object? obj) => Equals(obj as FeatureSet);

    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var member in _members)
        {
            hash.Add(member);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => _members.Length == 0 ? "(none)" : string.Join(", ", _members);
}

/// <summary>
/// [S-3780] One shared refresh cadence for every widget of a kind of source, set on any of those widgets' pages
/// ([S-20660]): the least its service takes and its default. Its steps are the one row every cadence has
/// ([S-20662]); [S-24830] this PC's own figures have theirs in seconds.
/// </summary>
public sealed record CadenceRow
{
    public required CadenceId Id { get; init; }

    public required LocalText Label { get; init; }

    /// <summary>[S-20661] Whom it is for, as the mark on its line says it: "All weather widgets".</summary>
    public required LocalText Everyone { get; init; }

    /// <summary>[S-24830] Whether its amounts are seconds: this PC's own figures alone. All others are minutes.</summary>
    public bool InSeconds { get; init; }

    /// <summary>The least its service takes, in minutes (<see cref="InSeconds"/>: in seconds); the steps below it are not offered.</summary>
    public required int Least { get; init; }

    /// <summary>[S-20662] The offered amounts, ascending: <see cref="Themia.Core.Sync.UpdateCadence.Steps"/> from <see cref="Least"/> on.</summary>
    public IReadOnlyList<int> Choices => Themia.Core.Sync.UpdateCadence.From(Least, InSeconds);

    /// <summary>What a new state, or one without this row's entry, uses; one of <see cref="Choices"/>.</summary>
    public required int Default { get; init; }

    /// <summary>Its place among the cadences (lower first).</summary>
    public required int Rank { get; init; }
}
