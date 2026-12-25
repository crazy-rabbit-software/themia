using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-21973] The lines every single-metric widget's page has besides its source's: the hours its graph covers, for the weather's and the
/// air's facts with an hour graph, on the Layout tab; a weather metric's page ends on its data's credit ([S-20393]).
/// </summary>
public static class MetricMenuLines
{
    public static void Add(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        if (config is IGraphLook graph)
        {
            ChartMenuLines.Add(menu, graph);
        }

        if (config is IMetricSpan span && Span(menu, span) is { } line)
        {
            menu.StyleLines.Add(line);
        }

        if (config is WeatherConfig weather)
        {
            menu.Lines.AddRange(WeatherPlaceRows.Credit(weather));
        }
    }

    /// <summary>[S-21973] The graph's hours: Automatic (by the card's width), then what its kind offers, the fewest first; null where it offers none.</summary>
    public static SettingsLine? Span(WidgetMenuLines menu, IMetricSpan config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        return config.Kind.Hours is not { } hours
            ? null
            : WidgetMenuLines.Shared(SharedSettings.MetricSpan, menu.Choice(Glyphs.Hours, Str.WeatherGraph_Window.Text(),
                [(0, Str.Facts_Span_Automatic.Text()), .. hours.Choices.Select(span => (span, SpanLabel(span)))],
                config.Span,
                span => config.Span = span));
    }

    /// <summary>"24 hours", "4 days".</summary>
    public static string SpanLabel(int hours)
        => hours > 48 && hours % 24 == 0
            ? Str.WeatherGraph_WindowDays.Format(("count", LocaleFormat.Integer(Strings.Current, hours / 24)))
            : Str.WeatherGraph_WindowHours.Format(("count", LocaleFormat.Integer(Strings.Current, hours)));
}
