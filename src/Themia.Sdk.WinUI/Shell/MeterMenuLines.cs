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
}
