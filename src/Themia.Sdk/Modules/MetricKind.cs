using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Sdk;

/// <summary>
/// [S-14604] One kind of a single-metric family, as data: its id, the metric's key in its family (a system sheet's fact
/// key, a reading's name), its glyph on the add page and in menus, its class ([S-21960]: how it is typed, its natural size), its name
/// (translated), its name and description on the add page, its search words, its config (a sealed type a kind: a config's type is how it
/// knows its id, [S-6902]).
/// </summary>
public sealed record MetricKind(
    string Id,
    string Key,
    string Glyph,
    FactClass Class,
    LocalText Name,
    LocalText Label,
    LocalText Description,
    IReadOnlyList<string> Keywords,
    Func<WidgetConfig> Create)
{
    /// <summary>The config's type.</summary>
    public Type ConfigType { get; } = Create().GetType();

    /// <summary>[S-14713] The removed kinds it stands in for, a placed one replaced in place.</summary>
    public IReadOnlyList<MergeFrom> Merges { get; init; } = [];

    /// <summary>
    /// [S-14706] What a click on the card opens and its card menu's line: its family's source, the page its own widgets
    /// open (<see cref="MetricOpens"/>); null for a kind with no source to open (it lights nothing under the pointer).
    /// </summary>
    public MetricOpen? Opens { get; init; }

    /// <summary>[S-23400] The outside services its reading comes from; none by default.</summary>
    public IReadOnlyList<DataSource> Sources { get; init; } = [];

    /// <summary>[S-21970] Whether it has the style Gauge: a share of a whole that does not change (a drive's space, a battery's health), nothing else; its config says so.</summary>
    public bool Gauge => typeof(IMetricStyle).IsAssignableFrom(ConfigType);

    /// <summary>[S-21973] The hours its graph can cover; null: its graph has no such choice.</summary>
    public MetricHours? Hours { get; init; }

    /// <summary>A natural size of its own; null: its class's.</summary>
    public (double Width, double Height)? Natural { get; init; }

    /// <summary>[S-19842] The figures its add-page description writes (<c>WidgetDescriptor.DescriptionFacts</c>); none by default.</summary>
    public IReadOnlyList<StringArg> DescriptionFacts { get; init; } = [];

    /// <summary>[S-14706] <paramref name="kinds"/>, each opening <paramref name="open"/>: a family's one source.</summary>
    public static IReadOnlyList<MetricKind> Opening(IReadOnlyList<MetricKind> kinds, MetricOpen open)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(open);
        return [.. kinds.Select(kind => kind with { Opens = open })];
    }
}
