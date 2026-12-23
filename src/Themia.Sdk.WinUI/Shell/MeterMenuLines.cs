using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-17720] The line a graphed reading's page has under its Style picker: the graph's type (Area, Line, Bars, Candles), the
/// shared chart setting ([S-6752], [S-11750]), while its style draws the graph (Graph behind, Graph below); none on a style
/// without one (the number alone, a gauge).
/// </summary>
public static class MeterMenuLines
{
    /// <summary>Add the graph's type to the page's style lines while <paramref name="config"/>'s style draws the graph.</summary>
    public static void Graph(WidgetMenuLines menu, GraphedReadingConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        if (config.DrawsGraph)
        {
            ChartMenuLines.Add(menu, config);
        }
    }

    /// <summary>[S-20965] The span the graph, the peak and the average are of, on every meter's page the one line: a minute to an hour.</summary>
    public static void Span(WidgetMenuLines menu, ITimeSpan config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.TimeSpan, menu.Steps(Glyphs.Hours, Str.Readings_TimeSpan.Text(),
            [.. MeterTiming.SpanChoices.Select(span => (span, MeterTiming.SpanLabel(span)))],
            MeterTiming.NearestSpan(config.SpanSeconds),
            span => config.SpanSeconds = span)));
    }
}
