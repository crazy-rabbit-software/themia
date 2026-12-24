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

    public void Show(ForecastWeek week, ForecastPlan plan, double width, ForecastWidths widths, AnswerMeasure measure, bool old)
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

        var plot = ForecastCurve.Of(week, plan.Across, width, plan.Height, widths, old);

        // The sheet's own foot is the axis; what stands under it are the days' words.
        var graph = new AnswerGraph(width, plot.Axis + AnswerAxis.Band, 0, measure);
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

        if (plot.Lined)
        {
            graph.Rule(plot.Axis);
        }

        Children.Add(graph);
        foreach (var word in plot.Words)
        {
            var text = AnswerWords.Of(word.Text, AnswerType.Caption, word.Role);
            text.IsHitTestVisible = false;
            SetLeft(text, Math.Round(word.X - (measure(word.Text, AnswerType.Caption) / 2)));
            SetTop(text, word.Top);
            Children.Add(text);
        }

        foreach (var sky in plot.Skies)
        {
            var glyph = Family.Glyph(WeatherGlyph.Of(WeatherReport.Look(week.Days[sky.Day].Code)), FamilyShape.Icon, ColourRole.TextPrimary);
            glyph.IsHitTestVisible = false;
            SetLeft(glyph, sky.X);
            SetTop(glyph, sky.Top);
            Children.Add(glyph);
        }
    }
}
