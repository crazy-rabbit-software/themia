using System.Text.Json.Serialization.Metadata;
using Microsoft.UI.Xaml;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-14604] One kind of a single-metric family as a module: its descriptor made from its <see cref="MetricKind"/> (the
/// one sizing, <see cref="MetricRules.SizingOf"/>; at home in its family's add-page folder, in the family's order), its
/// menu (the family's source line, then the hours its graph covers, [S-21973]) and its view (the family's, over the one card). A family's kinds are sealed modules of this, one per id.
/// </summary>
public abstract class MetricModule : IWidgetModule
{
    /// <param name="kind">The kind.</param>
    /// <param name="json">The family's source-generated JSON metadata.</param>
    /// <param name="folder">The family's add-page folder.</param>
    /// <param name="rank">Its place there: the family's order.</param>
    /// <param name="links">What it takes part in on its view's links (a drive's card, a place's weather).</param>
    /// <param name="lights">[S-22958] Whether the whole card lights as an item does under the pointer (a drive's).</param>
    protected MetricModule(MetricKind kind, IJsonTypeInfoResolver json, AddFolderId folder, int rank, LinkUse? links = null, bool lights = false)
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

            Traits = lights ? WidgetTraits.HasItems : WidgetTraits.None,
            Links = links ?? LinkUse.None,
            Sources = _ => kind.Sources,
            Colours = Colours,
            Add = new(folder, 0, rank),
            // [S-14713] [S-16638] A removed graph kind it stands in for is its card, in the box the graph had.
            Merges = kind.Merges,
        };
    }

    /// <summary>The kind this module is: its data (what it shows, its class, what a click opens, [S-14706]).</summary>
    public MetricKind Kind { get; }

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; }

    /// <summary>[S-14603] Its options, all on its page ([S-3719]): the family's source line, then the graph's hours.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        SourceLines(menu, config);
        MetricMenuLines.Add(menu, config);
    }

    /// <summary>The line of what the metric is about (a place, a drive, an adapter, a host); none by default.</summary>
    protected virtual void SourceLines(WidgetMenuLines menu, WidgetConfig config)
    {
    }

    /// <summary>[S-24915] The metric's own colours (<see cref="WidgetDescriptor.Colours"/>); none by default: a value in the text's colour.</summary>
    protected virtual IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => [];

    public abstract FrameworkElement CreateView(IWidgetHost host);
}
