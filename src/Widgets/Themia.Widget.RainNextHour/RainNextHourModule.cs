using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Themia.Widget.RainNextHour;

[assembly: ThemiaWidget("rainNextHour", typeof(RainNextHourModule))]

namespace Themia.Widget.RainNextHour;

/// <summary>
/// [S-19850] The rain's kind as a single metric's data: its id, glyph and class, its name and words, what a click opens (MSN Weather's
/// forecast, [S-2037]), a natural size that holds its graph ([S-19841]) and the parts it was split into once folding back into it ([S-16201]).
/// </summary>
public static class RainKind
{
    public static MetricKind Kind { get; } = new MetricKind(
        "rainNextHour",
        "Rain",
        Glyphs.Rain,
        FactClass.Live,
        RainNextHourStr.Online_Rain_Label.Local(),
        RainNextHourStr.Online_Rain_Label.Local(),
        RainNextHourStr.Online_Rain_Desc.Local(),
        ["rain", "precipitation", "shower", "umbrella", "radar", "nowcast", "drizzle", "weather"],
        () => new RainNextHourConfig())
    {
        Opens = MetricOpens.Weather,
        Natural = (300, 120),
        DescriptionFacts = [("minutes", (long)RainRules.Step.TotalMinutes)],

        // [S-16201] The parts it was split into 21-22 Nov (its sentence and its total, both gone) fold back into it where placed.
        Merges = [new MergeFrom("rainOutlook") { Fold = MergeFold.Touching }, new MergeFrom("rainTotal") { Fold = MergeFold.Touching }],
    };
}

/// <summary>
/// [S-5120] [S-19850] Rain in the next two hours at a place, a single metric (<see cref="MetricModule"/>: the one card): the
/// sentence its name, the total its figure, the intensity and chance its context, a bar a quarter hour its graph. At home under Weather. SPEC.md beside this file.
/// </summary>
public sealed class RainNextHourModule() : MetricModule(RainKind.Kind, RainNextHourJsonContext.Default, AddFolderId.Weather, 3)
{
    /// <summary>[S-5127] The weather family's place, then the source's credit.</summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
        => RainNextHourMenu.Lines(menu, (RainNextHourConfig)config);

    public override FrameworkElement CreateView(IWidgetHost host) => new RainNextHourView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RainNextHourConfig))]
internal sealed partial class RainNextHourJsonContext : JsonSerializerContext;
