using System.Text.Json.Serialization.Metadata;
using Microsoft.UI.Xaml;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-14604] One kind of a single-metric family as a module: its descriptor made from its <see cref="MetricKind"/> (the
/// one sizing, <see cref="MetricRules.SizingOf"/>; at home in its family's add-page folder, in the family's order), its
/// menu (the family's source line, then the trend's and, while it draws its graph, the graph's chart look, [S-14603],
/// [S-14703]) and its view (the family's, over the base face). A family's kinds are sealed modules of this, one per id.
/// </summary>
public abstract class MetricModule : IWidgetModule
{
    /// <summary>[S-14713] [S-16638] What a removed graph kind's placed card takes as the metric: its graph shown.</summary>
    internal const string GraphShown = """{"style":"graphBelow"}""";

    /// <param name="kind">The kind.</param>
    /// <param name="json">The family's source-generated JSON metadata.</param>
    /// <param name="folder">The family's add-page folder.</param>
    /// <param name="rank">Its place there: the family's order.</param>
    /// <param name="links">What it takes part in on its view's links (a drive's card).</param>
    protected MetricModule(MetricKind kind, IJsonTypeInfoResolver json, AddFolderId folder, int rank, LinkUse? links = null)
    {
        Kind = kind ?? throw new ArgumentNullException(nameof(kind));
        Descriptor = new()
        {
            Id = new(kind.Id),
            ConfigType = kind.ConfigType,
            CreateDefault = kind.Create,
            Json = json,
            Keywords = kind.Keywords,
            Label = kind.Label,
            Description = kind.Description,
            DescriptionFacts = kind.DescriptionFacts,
            Glyph = kind.Glyph,
            Sizing = MetricRules.SizingOf,
            // [S-18674] An online reading (weather, air) shows the message with Retry when its load fails with nothing held.
            ShowsMessage = typeof(WeatherConfig).IsAssignableFrom(kind.ConfigType),
            Traits = WidgetTraits.HasItems,
            Links = links ?? LinkUse.None,
            Add = new(folder, 0, rank),
            // [S-14713] [S-16638] A removed graph kind it stands in for shows its graph: the Graph below style ([S-19400]).
            Merges = [.. kind.Merges.Select(m => m.Fold is null && m.Writes is null ? m with { Writes = GraphShown } : m)],
        };
    }

    /// <summary>The kind this module is: its data (what it shows, its history, what a click opens, [S-14706]).</summary>
    public MetricKind Kind { get; }

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; }

    /// <summary>[S-14603] Its options, all on its page ([S-3719]): the family's source line, then the trend's.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        SourceLines(menu, config);
        if (config is IMetricTrend trend)
        {
            MetricMenuLines.Add(menu, trend);
        }
    }

    /// <summary>The line of what the metric is about (a place, a drive, an adapter, a host); none by default.</summary>
    protected virtual void SourceLines(WidgetMenuLines menu, WidgetConfig config)
    {
    }

    public abstract FrameworkElement CreateView(IWidgetHost host);
}
