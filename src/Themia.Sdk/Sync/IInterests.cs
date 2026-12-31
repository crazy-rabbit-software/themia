using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Sync;

/// <summary>
/// [S-2608] [S-6906] What a widget wants the background sync to keep fresh. Implemented by its
/// config, so the host's <c>SyncInterests.From</c> collects every widget's wants without a switch over
/// config types; a config without it wants nothing synced.
/// </summary>
public interface IInterests
{
    /// <summary>
    /// [S-20660] The shared cadence its data is asked at, whose Refresh line its page has; null for data with none (a table
    /// asked at a fixed interval, a list kept on this PC). Implemented explicitly: it is nothing a config stores.
    /// </summary>
    CadenceUse? Cadence { get; }

    void AddInterests(InterestsBuilder interests);
}

/// <summary>
/// [S-20660] A widget's use of a shared cadence: the row, and the least this widget's own source takes where that is
/// more than the row's (air quality on the weather's cadence is never asked more than hourly, [S-5101]).
/// </summary>
public sealed record CadenceUse(CadenceRow Row, int Least)
{
    public CadenceUse(CadenceRow row)
        : this(row, row?.Least ?? throw new ArgumentNullException(nameof(row)))
    {
    }

    /// <summary>The steps this widget's page offers.</summary>
    public IReadOnlyList<int> Choices => UpdateCadence.From(Math.Max(Least, Row.Least), Row.InSeconds);

    /// <summary>How often this widget's source is asked under <paramref name="preferences"/>, in the row's minutes or seconds.</summary>
    public int Amount(RefreshPreferences preferences) => Math.Max(Least, UpdateCadence.Amount(preferences, Row));

    /// <summary>[S-20660] The cadence <paramref name="config"/>'s data is read at: its online source's, else [S-24830] this PC's figures'; null: none.</summary>
    public static CadenceUse? Of(WidgetConfig config) => (config as IInterests)?.Cadence ?? (config as SystemData.IReadsSystem)?.Cadence;
}

/// <summary>
/// [S-2608] The wants of every widget on every view, collected once per state change: each widget's
/// <see cref="IInterests"/> adds to the list its source reads (<see cref="Of{T}"/>, one list per
/// interest type), at the shared cadences ([S-3780]). The SDK names no source: the host reads back
/// the lists of the interest types its services serve.
/// </summary>
public sealed class InterestsBuilder
{
    private readonly Dictionary<Type, object> _lists = [];

    public InterestsBuilder(RefreshPreferences refresh, TemperatureUnit unit)
    {
        ArgumentNullException.ThrowIfNull(refresh);

        Refresh = refresh;
        Unit = unit;
        AccountInterval = UpdateCadence.Interval(refresh, HostCadences.Accounts);
        FeedInterval = UpdateCadence.Interval(refresh, HostCadences.Feeds);
    }

    /// <summary>[S-3780] The shared cadences, from the state itself, so the sync follows a change on the same state change.</summary>
    public RefreshPreferences Refresh { get; }

    /// <summary>[S-3770] The shared temperature scale.</summary>
    public TemperatureUnit Unit { get; }

    /// <summary>[S-24100] The device's location, for what stands there without a copy of its config at it (a desktop icon).</summary>
    public DeviceLocation Device { get; init; }

    public TimeSpan AccountInterval { get; }

    public TimeSpan FeedInterval { get; }

    /// <summary>The wants of one interest type, in the order the widgets added them.</summary>
    public List<T> Of<T>()
        where T : class
    {
        if (_lists.TryGetValue(typeof(T), out var list))
        {
            return (List<T>)list;
        }

        var created = new List<T>();
        _lists[typeof(T)] = created;
        return created;
    }
}
