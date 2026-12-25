using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Facts;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-14706] What a click on a single metric opens (owner, 2026-11-20: "they should open the datasource when clicked /
/// page that shows that metric"), declared on its kind (<see cref="MetricKind.Opens"/>): the target for a card's config
/// (null: nothing now, a place not set) and the card menu's line that opens it ("Open Task Manager", "Open on MSN Weather").
/// </summary>
public sealed record MetricOpen(LocalText Label, Func<WidgetConfig, CardOpen?> Target);

/// <summary>
/// [S-14706] The targets the single metrics' families open, each the one their family's own widgets open ([S-2006],
/// [S-2011], [S-2019], [S-2023], [S-2032]): Task Manager (the processor, the memory, the graphics), Settings' Network &amp;
/// internet (the network, the ping), Settings' Power &amp; battery (the battery), MSN Weather's forecast for the card's
/// place (the weather, the air), the drive in File Explorer (a drive's facts).
/// </summary>
public static class MetricOpens
{
    /// <summary>[S-2011] Task Manager.</summary>
    public static MetricOpen TaskManager { get; } = new(Str.Metric_Open_TaskManager.Local(), _ => CardOpen.TaskManager);

    /// <summary>[S-2019] Settings' Network &amp; internet.</summary>
    public static MetricOpen Network { get; } = new(Str.Metric_Open_Network.Local(), _ => CardOpen.Settings("network-status"));

    /// <summary>[S-2023] Settings' Power &amp; battery.</summary>
    public static MetricOpen Battery { get; } = new(Str.Metric_Open_Battery.Local(), _ => CardOpen.Settings("batterysaver"));

    /// <summary>[S-2006] MSN Weather's forecast for the card's place, in the language's market and the unit shown; no place, nothing.</summary>
    public static MetricOpen Weather { get; } = new(Str.Metric_Open_Weather.Local(),
        config => config is WeatherConfig weather ? WeatherPages.Forecast(weather, RegionFormat.Current.Temperature, Strings.Current) : null);

    /// <summary>[S-2032] The card's drive in File Explorer (the system drive while none is chosen), as the Drive widget opens it.</summary>
    public static MetricOpen Drive { get; } = new(Str.Metric_Open_Drive.Local(),
        config => config is IDriveChoice drive ? CardOpen.Place(DiskRules.Root(drive.Drive) ?? DiskRules.Root(SystemDrive.Root)) : null);
}

/// <summary>[S-21960] A single metric's config: the kind it is.</summary>
public interface IMetric
{
    /// <summary>The kind it is.</summary>
    [JsonIgnore]
    MetricKind Kind { get; }
}

/// <summary>[S-21970] A single metric that is a share of a fixed whole: it has the meters' three styles ([S-22600]). Every other one has none.</summary>
public interface IMetricStyle : IMetric, IMeterStyle;

/// <summary>[S-21973] A single metric whose graph covers hours: how many is a setting (<see cref="MetricKind.Hours"/>).</summary>
public interface IMetricSpan : IMetric
{
    /// <summary>The hours its graph covers; 0: by the card's width.</summary>
    int Span { get; set; }
}

/// <summary>[S-21973] The hours a kind's graph can cover.</summary>
/// <param name="Automatic">What it covers by itself.</param>
/// <param name="Wide">What it covers by itself on a card from 560 wide.</param>
/// <param name="Choices">What the user can fix it to, the fewest first.</param>
public sealed record MetricHours(int Automatic, int Wide, IReadOnlyList<int> Choices)
{
    /// <summary>The weather's: a day, two on a wide card.</summary>
    public static MetricHours Weather { get; } = new(24, 48, [12, 24, 48]);

    /// <summary>The air's: the four days its forecast has.</summary>
    public static MetricHours Air { get; } = new(96, 96, [24, 48, 96]);

    /// <summary>The hours covered with <paramref name="stored"/> set, on a card from 560 wide or on a narrower one.</summary>
    public int Of(int stored, bool wide) => Choices.Contains(stored) ? stored : wide ? Wide : Automatic;
}

/// <summary>
/// [S-21960] The single-metric widget's rules around its card: its styles, its natural size, a stored span, and a value as the plainest
/// record. What stands on the card is the family's record (<see cref="FactCard"/>) laid by the one plan (<see cref="FactCardPlan"/>).
/// </summary>
public static class MetricRules
{
    /// <summary>[S-14602] What stands where a value would, without a reading.</summary>
    public const string Default = FactCard.None;

    /// <summary>Whether <paramref name="config"/> draws as the gauge.</summary>
    public static bool IsGauge(WidgetConfig? config) => config is IMetricStyle { Style: MeterStyle.Gauge };

    /// <summary>[S-21960] The natural size: by the fact's class; the gauge has its own.</summary>
    public static WidgetSizing SizingOf(WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config is not IMetric metric)
        {
            throw new ArgumentException($"{config.GetType().Name} is not a single metric", nameof(config));
        }

        var (width, height) = IsGauge(config) ? FactCardPlan.NaturalGauge : metric.Kind.Natural ?? FactCardPlan.Natural(metric.Kind.Class);
        return WidgetSizing.Of(width, height);
    }

    /// <summary>[S-21973] A stored span its kind does not offer is the nearest one it does, loudly; null when it holds.</summary>
    public static string? RepairSpan(IMetricSpan config, string kind)
    {
        ArgumentNullException.ThrowIfNull(config);
        var choices = config.Kind.Hours?.Choices ?? [];
        if (config.Span == 0 || choices.Contains(config.Span))
        {
            return null;
        }

        var stored = config.Span;
        config.Span = choices.Count == 0 || stored < 0 ? 0 : choices.MinBy(s => Math.Abs((long)s - stored));
        return $"{kind}: span {stored} is not offered; {config.Span}";
    }

    /// <summary>
    /// [S-14604] [S-21960] The fact of a system sheet <paramref name="kind"/> shows, as the plainest card: its name and its value. A fact
    /// this read has not is "--", why the word it says in place of a figure ("Checking…"), else the sheet's note.
    /// </summary>
    public static FactCard Plain(MetricKind kind, DetailSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(sheet);
        var fact = sheet.Facts.FirstOrDefault(f => string.Equals(f.Key, kind.Key, StringComparison.Ordinal));
        if (fact is { Available: true } && !sheet.Absent)
        {
            return Plain(kind, fact.Value, fact.Label);
        }

        return Unread(kind, fact is { Available: false, Value: { Length: > 0 } said } && said != Default ? said : sheet.Note, fact.Label);
    }

    /// <summary>
    /// [S-21960] A value as written, on the plainest card of <paramref name="kind"/>; <paramref name="name"/> where the read names it more
    /// exactly. The em dash of a reading the source did not send is no figure: "--".
    /// </summary>
    public static FactCard Plain(MetricKind kind, string value, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentException.ThrowIfNullOrEmpty(value);
        if (value is "—" or Default)
        {
            return Unread(kind, null, name);
        }

        return new FactCard(kind.Class, Names(kind, name), [FactFigure.Read(value)])
        {
            Kind = char.IsDigit(value.TrimStart('-', '−', '+').FirstOrDefault()) ? FigureKind.Number : FigureKind.Text,
        };
    }

    /// <summary>[S-21969] The card of <paramref name="kind"/> without a reading, <paramref name="why"/> its one context.</summary>
    public static FactCard Unread(MetricKind kind, string? why, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return FactCard.Unread(kind.Class, Names(kind, name), [], why is { Length: > 0 } ? [(FactWords)why] : []);
    }

    /// <summary>The kind's names, the one that says its subject first ("CPU speed", "Speed"); a read's own alone.</summary>
    private static IReadOnlyList<string> Names(MetricKind kind, string? name)
        => name is { Length: > 0 } && name != kind.Name.Text() ? [name] : [.. new[] { kind.Label.Text(), kind.Name.Text() }.Distinct().OrderByDescending(n => n.Length)];
}
