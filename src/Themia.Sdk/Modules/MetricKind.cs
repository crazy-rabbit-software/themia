using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk;

/// <summary>
/// [S-14604] One kind of a single-metric family, as data: its id, the metric's key in its family (a system sheet's fact
/// key, a reading's name), its glyph, what history its metric has (its trends), the row's name (translated), its name
/// and description on the add page, its search words, its config (a sealed type a kind: a config's type is how it knows
/// its id, [S-6902]).
/// </summary>
public sealed record MetricKind(
    string Id,
    string Key,
    string Glyph,
    MetricHistory History,
    LocalText Name,
    LocalText Label,
    LocalText Description,
    IReadOnlyList<string> Keywords,
    Func<WidgetConfig> Create)
{
    /// <summary>The config's type.</summary>
    public Type ConfigType { get; } = Create().GetType();

    /// <summary>
    /// [S-14710] Its graph as data (its series, the chart types that make sense, its default, its spans): every kind whose
    /// history is a series has one, every other none. One generic graph draws it ([S-14220]).
    /// </summary>
    public MetricGraph? Graph { get; init; }

    /// <summary>[S-14713] The removed graph kinds it stands in for, a placed one replaced in place with its graph shown.</summary>
    public IReadOnlyList<MergeFrom> Merges { get; init; } = [];

    /// <summary>[S-14710] This kind with <paramref name="graph"/>; [S-14713] standing in for <paramref name="merges"/>.</summary>
    public MetricKind Graphed(MetricGraph graph, params MergeFrom[] merges) => this with { Graph = graph, Merges = merges };

    /// <summary>
    /// [S-14706] What a click on the card opens and its card menu's line: its family's source, the page its own widgets
    /// open (<see cref="MetricOpens"/>); null for a kind with no source to open (it lights nothing under the pointer).
    /// </summary>
    public MetricOpen? Opens { get; init; }

    /// <summary>
    /// [S-19402] Its gauge, where its reading is a share or a stated range (the Gauge style is offered only then); null for none.
    /// </summary>
    public MetricGauge? Gauge { get; init; }

    /// <summary>
    /// [S-19403] Its widest value as its family writes it in a language (each figure at its widest, its unit; the longest of its
    /// words), where the one every metric states is too narrow for it (<c>MetricRules.WidestValue</c>); null for that one. Its
    /// least width holds it whole and its value block holds its room ([S-19407]).
    /// </summary>
    public Func<Locale, string>? Widest { get; init; }

    /// <summary>
    /// [S-19403] Whether its value is words or a long text (a description, an address, a used of a whole): the tile draws it at
    /// the one default value size and cuts it (WR-91, owner 2026-12-14: "they should get the same tile layout for now").
    /// </summary>
    public bool Long { get; init; }

    /// <summary>
    /// [S-19403] What it says in a language where it has no reading (its compact line, [S-19401]): its least width holds the
    /// longest whole (WR-10); empty for a kind that always has one.
    /// </summary>
    public Func<Locale, IEnumerable<string>> Reasons { get; init; } = static _ => [];

    /// <summary>
    /// [S-19841] The style a new card draws in and its Style picker lists first (<c>MetricRules.Styles</c>): the thin row for
    /// every kind but one that was a chart widget before it was a metric (the rain's next two hours: Graph below). One its kind
    /// does not offer is the thin row.
    /// </summary>
    public MetricStyle DefaultStyle { get; init; } = MetricStyle.ThinRow;

    /// <summary>
    /// [S-19845] The titles a read may carry in place of its name (<c>MetricShown.Name</c>: the rain's sentences) and the details
    /// it may say under it (<c>MetricShown.Detail</c>, [S-19844]), in a language: its least width holds the longest of each whole,
    /// as its name and its reasons (WR-10, WR-18). Empty for a kind whose title is its name and that says no detail.
    /// </summary>
    public Func<Locale, IEnumerable<string>> Titles { get; init; } = static _ => [];

    /// <inheritdoc cref="Titles"/>
    public Func<Locale, IEnumerable<string>> Details { get; init; } = static _ => [];

    /// <summary>[S-19842] The figures its add-page description writes (<c>WidgetDescriptor.DescriptionFacts</c>); none by default.</summary>
    public IReadOnlyList<StringArg> DescriptionFacts { get; init; } = [];

    /// <summary>[S-19403] <paramref name="kinds"/>, each saying <paramref name="reasons"/> without a reading: a family's one source's.</summary>
    public static IReadOnlyList<MetricKind> Saying(IReadOnlyList<MetricKind> kinds, Func<Locale, IEnumerable<string>> reasons)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(reasons);
        return [.. kinds.Select(kind => kind with { Reasons = reasons })];
    }

    /// <summary>
    /// [S-19403] <paramref name="kinds"/>, those named (by their key) in <paramref name="widest"/> stating that widest value, those
    /// in <paramref name="long"/> long values (<see cref="Long"/>).
    /// </summary>
    public static IReadOnlyList<MetricKind> Stating(IReadOnlyList<MetricKind> kinds, IReadOnlyDictionary<string, Func<Locale, string>> widest, params string[] @long)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(widest);
        return [.. kinds.Select(kind => (widest.TryGetValue(kind.Key, out var own) ? kind with { Widest = own } : kind) with { Long = @long.Contains(kind.Key) })];
    }

    /// <summary>[S-14706] <paramref name="kinds"/>, each opening <paramref name="open"/>: a family's one source.</summary>
    public static IReadOnlyList<MetricKind> Opening(IReadOnlyList<MetricKind> kinds, MetricOpen open)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(open);
        return [.. kinds.Select(kind => kind with { Opens = open })];
    }
}
