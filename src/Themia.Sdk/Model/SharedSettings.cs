using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-11750] One setting that several kinds hold over one config contract (a place, the accounts, a
/// drive, a span): read off any config that has it, compared between two, and copied from one onto
/// another. What is shared is decided by the contract, never by a line's words: a group's page shows
/// it once and sets it on every member that holds it ([S-11751]). It stays each widget's own setting
/// ([S-3590]): the group's row is the same setting set on several widgets at once, not a second home.
/// </summary>
public abstract class SharedSetting
{
    protected SharedSetting(string key) => Key = key;

    /// <summary>The setting's name, the same in every language: what its lines are marked with ([S-11753]).</summary>
    public string Key { get; }

    /// <summary>Whether <paramref name="config"/> holds the setting.</summary>
    public abstract bool Holds(WidgetConfig config);

    /// <summary>Whether two configs that hold it hold the same value; false where either does not hold it.</summary>
    public abstract bool Same(WidgetConfig a, WidgetConfig b);

    /// <summary>Write <paramref name="from"/>'s value onto <paramref name="to"/>: whether <paramref name="to"/> changed.</summary>
    public abstract bool Copy(WidgetConfig from, WidgetConfig to);

    /// <summary>
    /// [S-20661] Whether the value is stored once for every widget rather than on each: the widgets always agree, and a pick on
    /// its line is stored by the line itself, so there is nothing to copy.
    /// </summary>
    public bool OneForAll { get; init; }

    public override string ToString() => Key;
}

/// <summary>[S-11750] A shared setting over the contract <typeparamref name="T"/>, optionally only where <c>where</c> says.</summary>
public sealed class SharedSetting<T> : SharedSetting
    where T : class
{
    private readonly Func<T, T, bool> _same;
    private readonly Action<T, T> _copy;
    private readonly Func<T, bool>? _where;

    public SharedSetting(string key, Func<T, T, bool> same, Action<T, T> copy, Func<T, bool>? where = null)
        : base(key)
    {
        _same = same ?? throw new ArgumentNullException(nameof(same));
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        _where = where;
    }

    public override bool Holds(WidgetConfig config)
        => config is T held && (_where?.Invoke(held) ?? true) && (config is not IOffersShared offers || offers.Offers(Key));

    public override bool Same(WidgetConfig a, WidgetConfig b)
        => Holds(a) && Holds(b) && _same((T)(object)a, (T)(object)b);

    public override bool Copy(WidgetConfig from, WidgetConfig to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (!Holds(from) || !Holds(to) || Same(from, to))
        {
            return false;
        }

        _copy((T)(object)from, (T)(object)to);
        return true;
    }
}

/// <summary>
/// [S-17691] A config that carries a shared setting's contract only for some of what it shows (a graphed reading: its chart
/// type while it draws a graph): it holds the setting only while it offers it, so a group's page sets it
/// once on the members it means something to and never on one it does not, and the page shows its line only then.
/// </summary>
public interface IOffersShared
{
    /// <summary>Whether the setting of <paramref name="key"/> (a <see cref="SharedSetting.Key"/>) is the config's now.</summary>
    bool Offers(string key);
}

/// <summary>[S-11751] How a shared setting reads over several configs: how many hold it, and whether they disagree.</summary>
public readonly record struct SharedReading(int Holders, bool Mixed)
{
    /// <summary>Two or more hold it: a group's page shows it once.</summary>
    public bool Shared => Holders >= 2;
}

/// <summary>
/// [S-11750]..[S-11753] The registry of the settings several kinds share, each over its contract, and
/// the rules over a set of configs: which are shared (held by two or more), whether they agree, and
/// writing one value to every config that holds it. Pure; the host runs a write as one mutation.
/// </summary>
public static class SharedSettings
{
    /// <summary>[S-2848] [S-2850] The place of every widget about one (the weather family, the sky): Use my location, the place and its name.</summary>
    public static SharedSetting<IPlaced> Place { get; } = new(
        "place",
        (a, b) => a.UseDeviceLocation == b.UseDeviceLocation
            && (a.UseDeviceLocation || (a.Latitude == b.Latitude && a.Longitude == b.Longitude)),
        (from, to) =>
        {
            to.Latitude = from.Latitude;
            to.Longitude = from.Longitude;
            to.PlaceName = from.PlaceName;
            to.UseDeviceLocation = from.UseDeviceLocation;
        });

    /// <summary>[S-561] [S-567] The calendar widgets' accounts and, of each, the calendars shown and their colours.</summary>
    public static SharedSetting<CalendarConfig> CalendarAccounts { get; } = new(
        "calendarAccounts",
        (a, b) => a.AccountIds.SequenceEqual(b.AccountIds, StringComparer.Ordinal)
            && SameLists(a.Calendars, b.Calendars)
            && SameMap(a.CalendarColors, b.CalendarColors),
        (from, to) =>
        {
            to.AccountIds = [.. from.AccountIds];
            to.Calendars = from.Calendars.ToDictionary(p => p.Key, p => p.Value.ToList(), StringComparer.Ordinal);
            to.CalendarColors = new Dictionary<string, string>(from.CalendarColors, StringComparer.Ordinal);
        });

    /// <summary>[S-541] The mail widgets' accounts.</summary>
    public static SharedSetting<IChoosesAccounts> MailAccounts { get; } = Accounts("mailAccounts", HostFeatures.Mail);

    /// <summary>[S-7063] The contacts widgets' accounts.</summary>
    public static SharedSetting<IChoosesAccounts> ContactAccounts { get; } = Accounts("contactAccounts", HostFeatures.Contacts);

    /// <summary>[S-3321] The screen-time widgets' period.</summary>
    public static SharedSetting<IScreenTimePeriod> ScreenTimePeriod { get; } = new("screenTimePeriod", (a, b) => a.Period == b.Period, (from, to) => to.Period = from.Period);

    /// <summary>[S-1822] The disk activity atoms' drive: one, or every drive together.</summary>
    public static SharedSetting<IDiskScope> DiskScope { get; } = new(
        "diskScope",
        (a, b) => a.Scope == b.Scope && string.Equals(a.Drive ?? string.Empty, b.Drive ?? string.Empty, StringComparison.OrdinalIgnoreCase),
        (from, to) =>
        {
            to.Scope = from.Scope;
            to.Drive = from.Drive ?? string.Empty;
        });

    /// <summary>[S-11752] The drive space atoms' drive.</summary>
    public static SharedSetting<IDriveChoice> Drive { get; } = new(
        "drive",
        (a, b) => string.Equals(a.Drive ?? string.Empty, b.Drive ?? string.Empty, StringComparison.OrdinalIgnoreCase),
        (from, to) => to.Drive = from.Drive ?? string.Empty);

    /// <summary>[S-15513] The day atoms' day from today.</summary>
    public static SharedSetting<IDayChoice> Day { get; } = new(
        "day",
        (a, b) => a.Day == b.Day,
        (from, to) => to.Day = from.Day,
        held => held.TakesDay);

    /// <summary>[S-2508] The ping atoms' host.</summary>
    public static SharedSetting<IPingHost> PingHost { get; } = new(
        "pingHost",
        (a, b) => string.Equals(PingHosts.Effective(a), PingHosts.Effective(b), StringComparison.OrdinalIgnoreCase),
        (from, to) => to.Host = from.Host);

    /// <summary>[S-433] The GPU atoms' adapter.</summary>
    public static SharedSetting<IGpuAdapter> GpuAdapter { get; } = new("gpuAdapter", (a, b) => a.Adapter == b.Adapter, (from, to) => to.Adapter = from.Adapter);

    /// <summary>[S-14960] The network kinds' adapter: Automatic, or one adapter by its id (its name as last seen with it).</summary>
    public static SharedSetting<IHoldsAdapter> NetworkAdapter { get; } = new(
        "networkAdapter",
        (a, b) => string.Equals(NetworkAdapterRules.Normalise(a.Adapter), NetworkAdapterRules.Normalise(b.Adapter), StringComparison.OrdinalIgnoreCase),
        (from, to) =>
        {
            to.Adapter = NetworkAdapterRules.Normalise(from.Adapter);
            to.AdapterName = to.Adapter is null ? null : from.AdapterName;
        });

    /// <summary>[S-6752] A graph's chart type; written only onto a kind that offers it (a history draws no candles).</summary>
    public static SharedSetting<IChartLooks> ChartType { get; } = new(
        "chartType",
        (a, b) => ChartLooks.Effective(a) == ChartLooks.Effective(b),
        (from, to) => to.Chart = to.ChartTypes.Contains(ChartLooks.Effective(from)) ? ChartLooks.Effective(from) : to.Chart,
        looks => looks.ChartTypes.Count > 1);

    /// <summary>
    /// [S-14603] A single metric's trend (None, Arrow, Line); written onto a kind only as it can draw it (a line where it
    /// has no series is its arrow), held only by a kind whose metric has a history.
    /// </summary>
    public static SharedSetting<IMetricTrend> MetricTrend { get; } = new(
        "metricTrend",
        (a, b) => MetricRules.Effective(a) == MetricRules.Effective(b),
        (from, to) => to.Trend = MetricRules.Effective(MetricRules.Effective(from), to.History),
        held => held.History != MetricHistory.None);

    /// <summary>
    /// [S-14711] A single metric's graph's span, held only by a kind whose graph offers a choice of span; written onto a
    /// kind only when its graph has the same series and offers that span (a day of hours is no span of the hub's): two of
    /// different series read as Mixed, and each keeps the span of its own unit.
    /// </summary>
    public static SharedSetting<IMetricGraph> MetricSpan { get; } = new(
        "metricSpan",
        (a, b) => a.Graph?.Series == b.Graph?.Series && MetricGraphs.EffectiveSpan(a) == MetricGraphs.EffectiveSpan(b),
        (from, to) =>
        {
            var span = MetricGraphs.EffectiveSpan(from);
            if (to.Graph is { } graph && graph.Series == from.Graph?.Series && graph.Spans.Contains(span))
            {
                to.Span = span == graph.Span ? 0 : span;
            }
        },
        held => held.Graph is { Spans.Count: > 1 });

    /// <summary>[S-20965] The span a system meter's graph, peak and average are of.</summary>
    public static SharedSetting<ITimeSpan> TimeSpan { get; } = new("timeSpan", (a, b) => a.SpanSeconds == b.SpanSeconds, (from, to) => to.SpanSeconds = from.SpanSeconds);

    /// <summary>[S-5143] A pair of the ECB's reference rates (<see cref="IExchangePair"/>).</summary>
    public static SharedSetting<IExchangePair> ExchangePair { get; } = new(
        "exchangePair",
        (a, b) => a.BaseCurrency == b.BaseCurrency && a.QuoteCurrency == b.QuoteCurrency,
        (from, to) =>
        {
            to.BaseCurrency = from.BaseCurrency;
            to.QuoteCurrency = from.QuoteCurrency;
        });

    /// <summary>[S-3790] The stock atoms' symbol: its market and its name with it.</summary>
    public static SharedSetting<StockQuoteConfig> StockSymbol { get; } = new(
        "stockSymbol",
        (a, b) => string.Equals(a.Symbol, b.Symbol, StringComparison.Ordinal) && a.Market == b.Market,
        (from, to) =>
        {
            to.Symbol = from.Symbol;
            to.Market = from.Market;
            to.DisplayName = from.DisplayName;
        });

    /// <summary>[S-2778] [S-1308] The stock atoms' period and whether it asks for extended hours.</summary>
    public static SharedSetting<StockQuoteConfig> StockTimeframe { get; } = new(
        "stockTimeframe",
        (a, b) => a.Range == b.Range && a.ShowExtendedHours == b.ShowExtendedHours,
        (from, to) =>
        {
            to.Range = from.Range;
            to.ShowExtendedHours = from.ShowExtendedHours;
        });

    /// <summary>[S-2440] How many lines each row of a list has.</summary>
    public static SharedSetting<IKitRows> ListLines { get; } = new("listLines", (a, b) => a.Lines == b.Lines, (from, to) => to.Lines = from.Lines, rows => rows.OffersLines);

    /// <summary>[S-17330] How dense a list's rows are: Regular or Compact, held only while the list offers the choice.</summary>
    public static SharedSetting<Themia.Sdk.Items.IListDensity> ListDensity { get; } = new("listDensity", (a, b) => a.Density == b.Density, (from, to) => to.Density = from.Density, list => list.OffersDensity);

    /// <summary>[S-18645] The item base a single item is drawn in (the row item, the thin row item, the column item), held while its look draws the item.</summary>
    public static SharedSetting<Themia.Sdk.Bases.IItemBase> ItemBase { get; } = new("itemBase", (a, b) => a.Base == b.Base, (from, to) => to.Base = from.Base, held => held.OffersBase);

    /// <summary>[S-20293] Where a widget's head stands: Top, Bottom, Hidden.</summary>
    public static SharedSetting<IHeaded> HeadPlacement { get; } = new("headPlace", (a, b) => a.Head.Place == b.Head.Place, (from, to) => RollUps.Stand(to.Head, from.Head.Place));

    /// <summary>[S-20161] Whether a click on the head rolls the widget up, held while there is a head to click.</summary>
    public static SharedSetting<IHeaded> HeadRollUp { get; } = new("headRollUp", (a, b) => a.Head.RollUp == b.Head.RollUp, (from, to) => RollUps.Allow(to.Head, from.Head.RollUp), held => held.Head.Place != HeadPlace.Hidden);

    /// <summary>[S-10913] Whether a rolled-up widget opens under the pointer, held while it rolls up.</summary>
    public static SharedSetting<IHeaded> HeadPeek { get; } = new("headPeek", (a, b) => a.Head.HoverPeek == b.Head.HoverPeek, (from, to) => to.Head.HoverPeek = from.Head.HoverPeek, held => RollUps.Rolls(held.Head));

    /// <summary>[S-1464] When the music atoms paint nothing.</summary>
    public static SharedSetting<IHidesWhenIdle> HideWhenIdle { get; } = new("hideWhenIdle", (a, b) => a.HideWhenIdle == b.HideWhenIdle, (from, to) => to.HideWhenIdle = from.HideWhenIdle);

    /// <summary>[S-11752] The sound atoms' output device.</summary>
    public static SharedSetting<IAudioOutput> AudioOutput { get; } = new(
        "audioOutput",
        (a, b) => string.Equals(a.DeviceId, b.DeviceId, StringComparison.Ordinal),
        (from, to) =>
        {
            to.DeviceId = from.DeviceId;
            to.DeviceName = from.DeviceName;
        });

    /// <summary>[S-20660] The key of <paramref name="row"/>'s Refresh line, its mark on every page that has it.</summary>
    public static string RefreshKey(Themia.Sdk.CadenceRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return "refresh/" + row.Id.Value;
    }

    /// <summary>[S-20660] How often a source the widgets share is asked, one per cadence: the one stored value of all its widgets.</summary>
    private static SharedSetting<IInterests> Refresh(Themia.Sdk.CadenceRow row) => new(
        RefreshKey(row),
        (_, _) => true,
        (_, _) =>
        {
            // ignore: one value for all, stored by the line; there is no copy on a widget to write.
        },
        held => held.Cadence?.Row == row)
    {
        OneForAll = true,
    };

    /// <summary>[S-11750] Every shared setting, in the order a group's page shows them: what a widget is about first, then how it shows it.</summary>
    public static IReadOnlyList<SharedSetting> All { get; } =
    [
        Place, CalendarAccounts, MailAccounts, ContactAccounts, DiskScope, Drive, Day, NetworkAdapter, PingHost, GpuAdapter, AudioOutput,
        ExchangePair, StockSymbol, StockTimeframe, ScreenTimePeriod, ChartType, MetricTrend, MetricSpan, ListLines, ListDensity, ItemBase, HeadPlacement, HeadRollUp, HeadPeek, HideWhenIdle,
        .. HostCadences.All.Select(Refresh),
    ];

    /// <summary>The shared setting named <paramref name="key"/>, or null.</summary>
    public static SharedSetting? Find(string? key) => All.FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.Ordinal));

    /// <summary>[S-11751] How <paramref name="setting"/> reads over <paramref name="configs"/>: how many hold it, and whether any two differ.</summary>
    public static SharedReading Read(SharedSetting setting, IEnumerable<WidgetConfig> configs)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(configs);

        WidgetConfig? first = null;
        var holders = 0;
        var mixed = false;
        foreach (var config in configs)
        {
            if (!setting.Holds(config))
            {
                continue;
            }

            holders++;
            if (first is null)
            {
                first = config;
            }
            else if (!setting.Same(first, config))
            {
                mixed = true;
            }
        }

        return new SharedReading(holders, mixed);
    }

    /// <summary>[S-11751] The shared settings two or more of <paramref name="configs"/> hold, in <see cref="All"/>'s order.</summary>
    public static IReadOnlyList<SharedSetting> Among(IReadOnlyList<WidgetConfig> configs)
    {
        ArgumentNullException.ThrowIfNull(configs);
        return [.. All.Where(s => configs.Count(s.Holds) >= 2)];
    }

    /// <summary>
    /// [S-11751] Set <paramref name="from"/>'s value of <paramref name="setting"/> on every one of
    /// <paramref name="configs"/> that holds it (the others are left alone): how many changed. A value
    /// the configs disagreed on is the one value they all hold after.
    /// </summary>
    public static int Spread(SharedSetting setting, WidgetConfig from, IEnumerable<WidgetConfig> configs)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(configs);
        return configs.Count(config => !ReferenceEquals(config, from) && setting.Copy(from, config));
    }

    private static SharedSetting<IChoosesAccounts> Accounts(string key, FeatureId feature) => new(
        key,
        (a, b) => a.ChosenAccounts.SequenceEqual(b.ChosenAccounts, StringComparer.Ordinal),
        (from, to) => to.ChosenAccounts = [.. from.ChosenAccounts],
        held => held.AccountFeature == feature);

    private static bool SameLists(Dictionary<string, List<string>> a, Dictionary<string, List<string>> b)
        => a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var other) && p.Value.SequenceEqual(other, StringComparer.Ordinal));

    private static bool SameMap(Dictionary<string, string> a, Dictionary<string, string> b)
        => a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var other) && string.Equals(p.Value, other, StringComparison.OrdinalIgnoreCase));
}
