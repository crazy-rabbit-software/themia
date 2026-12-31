using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.App.Shell;
using Themia.Core.Model;

namespace Themia.Sdk.WinUI;

/// <summary>The lines every system meter's page has: its graph's type ([S-22966]), the metrics added to it ([S-24835]) and the span ([S-20965]).</summary>
public static class MeterMenuLines
{
    /// <summary>[S-20965] [S-24223] While it draws a graph over time: its type under the styles, and the time it is of, Automatic or half a minute to an hour.</summary>
    public static void Add(WidgetMenuLines menu, MeterConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ChartMenuLines.Add(menu, config);
        if (config.Offered.Count > 0)
        {
            menu.Lines.Add(WidgetMenuLines.Submenu(Glyphs.View, Str.Readings_Metrics.Text(),
                [.. config.Offered.Select(m => menu.Toggle(null, m.Name.Text(), config.Metrics.Contains(m.Key), on => config.Show(m.Key, on)))],
                config.Shown.Count == 0 ? null : LocaleFormat.Integer(config.Shown.Count)));
        }

        if (!SharedSettings.TimeSpan.Holds(config))
        {
            return;
        }

        menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.TimeSpan, menu.Steps(Glyphs.Hours, Str.Readings_TimeSpan.Text(),
            [(MeterTiming.Automatic, Str.Facts_Span_Automatic.Text()), .. config.Spans.Select(span => (span, MeterTiming.SpanLabel(span)))],
            config.SpanSeconds,
            span => config.TimeSpanSeconds = span)));
    }
}
