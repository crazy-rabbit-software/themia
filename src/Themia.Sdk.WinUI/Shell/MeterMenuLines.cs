using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.Sdk.WinUI;

/// <summary>The lines every system meter's page has: its graph's type ([S-22966]) and the span ([S-20965]).</summary>
public static class MeterMenuLines
{
    /// <summary>[S-20965] The span the graph, the peak and the average are of, on every meter's page the one line: a minute to an hour; under the styles the type of the graph while it draws one.</summary>
    public static void Add(WidgetMenuLines menu, MeterConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ChartMenuLines.Add(menu, config);
        menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.TimeSpan, menu.Steps(Glyphs.Hours, Str.Readings_TimeSpan.Text(),
            [.. MeterTiming.SpanChoices.Select(span => (span, MeterTiming.SpanLabel(span)))],
            MeterTiming.NearestSpan(config.SpanSeconds),
            span => config.SpanSeconds = span)));
    }
}
