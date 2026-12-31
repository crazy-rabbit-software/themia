using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.App.Shell;
using Themia.Core.Settings;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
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
            menu.Lines.Add(Metrics(menu, Glyphs.View, Str.Readings_Metrics.Text(), config, config.Metrics, keys => config.Metrics = keys));
            if (config.Head.Place != HeadPlace.Hidden)
            {
                menu.Lines.Add(Metrics(menu, Glyphs.Tag, Str.Readings_HeadMetrics.Text(), config, [.. config.InHead.Select(static m => m.Key)], keys => config.HeadMetrics = keys));
            }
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

    /// <summary>
    /// [S-24835] [S-24888] [S-24889] Metrics to pick, and those picked in their order: they stand first and are dragged (or moved with Ctrl+Up and Down); the
    /// others follow as the kind offers them, with nothing to order.
    /// </summary>
    private static SettingsLine Metrics(WidgetMenuLines menu, string glyph, string title, MeterConfig config, IReadOnlyList<string> now, Action<List<string>> set)
    {
        List<string> picked = [.. now];
        void Move(int from, int to)
        {
            if (from >= 0 && from < picked.Count && to >= 0 && to < picked.Count && from != to)
            {
                var key = picked[from];
                picked.RemoveAt(from);
                picked.Insert(to, key);
                set(picked);
            }
        }

        var ordered = ItemOrder.Ordered(config.Choices, static m => m.Key, picked);
        var count = picked.Count;
        List<SettingsLine> lines = [];
        foreach (var metric in ordered)
        {
            var (key, name) = (metric.Key, metric.Name.Text());
            var at = picked.IndexOf(key);
            var flip = menu.Command(null, name, () =>
            {
                if (!picked.Remove(key))
                {
                    picked.Add(key);
                }

                set(picked);
            });
            lines.Add(new SettingsItem(key, name, null,
                [new SettingsTool("show", at >= 0 ? Glyphs.Checked : Glyphs.Unchecked, Str.Items_Show.Text(), SettingsToolKey.None) { Run = flip.Run }])
            {
                Order = at < 0 ? null : new SettingsOrder(at, count, (from, to) => menu.Command(null, name, () => Move(from, to)).Run()),
            });
        }

        return WidgetMenuLines.Submenu(glyph, title, lines, count == 0 ? null : LocaleFormat.Integer(count));
    }
}
