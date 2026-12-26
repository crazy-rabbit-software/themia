using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-21215] The days side by side drawn: a column a day, the item that lights, under the plot (<see cref="ForecastCurve"/>).</summary>
internal sealed partial class ForecastCurveView : Canvas
{
    /// <summary>A day drawn: its place on the view's links.</summary>
    public Action<FrameworkElement, DateOnly>? Linked { get; set; }

    /// <summary>A word or a sky of a day, drawn beside its column.</summary>
    public Action<UIElement, DateOnly>? Echoed { get; set; }

    public void Show(ForecastWeek week, ForecastPlan plan, double width, ForecastWidths widths, AnswerMeasure measure, string? old, bool marks)
    {
        Children.Clear();
        FlowDirection = FlowDirection.LeftToRight;
        foreach (var place in plan.Lay(week.Days.Count))
        {
            var day = week.Days[place.Index];
            var column = new Border { Width = place.Width, Height = place.Height, Background = Family.Brush(ColourRole.Clear) };
            ToolTipService.SetToolTip(column, ForecastSheet.Describe(day, week.Locale));
            ItemMark.Mark(column);
            Linked?.Invoke(column, day.Day);
            SetLeft(column, place.X);
            Children.Add(column);
        }

        var plot = ForecastCurve.Of(week, plan.Across, width, plan.Height, widths, old is not null);

        // The sheet's own foot is the axis; what stands under it are the days' words. Without the rain the lines have it to the card's foot.
        var graph = new AnswerGraph(width, plot.Axis + AnswerAxis.Band ?? plan.Height, 0, measure);
        foreach (var high in plot.Highs)
        {
            graph.Line(high, ColourRole.TextSecondary);
        }

        foreach (var low in plot.Lows)
        {
            graph.Line(low, ColourRole.TextTertiary);
        }

        foreach (var (left, wide, height) in plot.Rain)
        {
            graph.Bar(left, wide, height, ColourRole.Accent);
        }

        if (plot.Axis is { } axis)
        {
            graph.Rule(axis);
        }

        Children.Add(graph);
        foreach (var word in plot.Words)
        {
            var text = AnswerWords.Of(word.Text, AnswerType.Caption, word.Role);
            text.IsHitTestVisible = false;
            SetLeft(text, Math.Round(word.X - (measure(word.Text, AnswerType.Caption) / 2)));
            SetTop(text, word.Top);
            Children.Add(text);
            Echoed?.Invoke(text, week.Days[Math.Clamp((int)(word.X / width * week.Days.Count), 0, week.Days.Count - 1)].Day);
        }

        foreach (var sky in plot.Skies)
        {
            var glyph = Family.Glyph(WeatherGlyph.Of(WeatherReport.Look(week.Days[sky.Day].Code)), FamilyShape.Icon, ColourRole.TextPrimary);
            glyph.IsHitTestVisible = false;
            SetLeft(glyph, sky.X);
            SetTop(glyph, sky.Top);
            Children.Add(glyph);
            Echoed?.Invoke(glyph, week.Days[sky.Day].Day);
        }

        // [S-21218] No title bar says it is old: the mark stands beside the last day's sky, where no text is.
        if (marks && plot.Skies is [.., var last])
        {
            var mark = AnswerStale.Mark();
            ToolTipService.SetToolTip(mark, old);
            SetLeft(mark, last.X + FamilyShape.Icon + FamilySpace.S1);
            SetTop(mark, last.Top);
            Children.Add(mark);
        }
    }
}
