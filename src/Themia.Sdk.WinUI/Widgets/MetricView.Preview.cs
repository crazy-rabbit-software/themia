#if DEBUG
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-14605]): a family's own states (its sample, stale, failed, ...) and, for a metric with
/// a history, <c>arrow</c> (the sample with its arrow) and, for one with a series, <c>line</c> (the sample in the Graph below
/// style, [S-19400]), over a reading before and a history made up from the value shown, so a render shows each without
/// waiting for readings to come in. A graph style drawn in any render state with no history of its own gets the same made-up
/// history (a render's sample has none).
/// </summary>
public abstract partial class MetricView : IWidgetPreviewState
{
    private MetricTrend? _previewTrend;
    private MetricStyle? _previewStyle;
    private bool _previewing;

    /// <summary>The family's own render states, in its order.</summary>
    protected virtual IReadOnlyList<string> OwnPreviewStates => [];

    /// <summary>Show one of <see cref="OwnPreviewStates"/>.</summary>
    protected virtual Task ShowOwnPreviewStateAsync(string state) => Task.CompletedTask;

    /// <summary>[S-11603] A trend or line state draws the card as a config of that trend or style would: its base's size.</summary>
    public Themia.Core.Model.WidgetConfig? DrawnConfig
    {
        get
        {
            if ((_previewTrend is null && _previewStyle is null) || _config?.Clone() is not { } copy)
            {
                return null;
            }

            if (_previewTrend is { } trend && copy is IMetricTrend trended)
            {
                trended.Trend = trend;
            }

            if (_previewStyle is { } style && copy is IMetricStyle styled)
            {
                styled.Style = style;
            }

            return copy;
        }
    }

    public IReadOnlyList<string> PreviewStates => History == MetricHistory.None
        ? OwnPreviewStates
        : [.. OwnPreviewStates, "arrow", .. History == MetricHistory.Series ? ["line"] : Array.Empty<string>()];

    public async Task ShowPreviewStateAsync(string state)
    {
        _previewing = true;
        if (state is "arrow" or "line")
        {
            if (OwnPreviewStates.Contains("sample"))
            {
                await ShowOwnPreviewStateAsync("sample");
            }

            (_previewTrend, _previewStyle) = state == "line" ? ((MetricTrend?)null, (MetricStyle?)MetricStyle.GraphBelow) : (MetricTrend.Arrow, null);
            Draw();
            return;
        }

        await ShowOwnPreviewStateAsync(state);
    }

    partial void PreviewTrend(ref MetricShown shown, ref MetricStyle style, ref MetricTrend trend)
    {
        if (_previewStyle is { } forcedStyle)
        {
            style = forcedStyle;
        }

        if (_previewTrend is { } forced)
        {
            trend = forced;
            shown = shown with { Direction = shown.Direction ?? TrendDirection.Up };
        }

        if (!_previewing || MetricRules.GraphAt(style) is null || shown.Series is { Count: > 1 })
        {
            return;
        }

        var number = shown.Value.Number ?? 1;
        var step = Math.Abs(number) > 1 ? Math.Abs(number) * 0.08 : 0.08;
        shown = shown with
        {
            Series = [.. Enumerable.Range(0, MetricRules.LinePoints).Select(i => (double?)(number - (step * 3) + (step * 3 * i / (MetricRules.LinePoints - 1)) + (step * Math.Sin(i * 0.9))))],
        };
    }
}
#endif
