using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-21212] A day drawn from its cells (<see cref="ForecastRow"/>): its box edge to edge is the item that lights (WR-3).</summary>
internal sealed partial class ForecastDayView : RuledRow
{
    private readonly Parts _parts = new();
    private double _text;

    public ForecastDayView()
    {
        Background = Family.Brush(ColourRole.Clear);
        ItemMark.Mark(this);
        Children.Add(_parts);
    }

    /// <summary>Draw <paramref name="day"/> by <paramref name="plan"/>; <paramref name="old"/>: since when an old forecast holds; <paramref name="marked"/>: this day carries its mark.</summary>
    public void Show(ForecastPlan plan, ForecastWeek week, ForecastDay day, bool bare, ForecastWidths widths, AnswerMeasure measure, string? old, bool marked)
    {
        var cells = ForecastRow.Of(plan.Form, week, day, plan.PartsWidth, plan.ItemHeight, bare, widths, measure, old is not null, marked, plan.Keeps);
        _text = cells.Count > 0 ? cells[0].Box.X : 0;

        // The cells stand in the whole box; the padding tells the lists' own marks (the pill of a selected day, the divider) where the text is.
        var side = ForecastRow.Side(plan.Form, plan.ItemWidth, bare);
        Padding = new Thickness(side, 0, side, 0);
        _parts.Margin = new Thickness(-side, 0, -side, 0);
        _parts.Show(cells, WeatherGlyph.Of(WeatherReport.Look(day.Code)), old);

        // A card of today alone has the card's own words under the pointer.
        ToolTipService.SetToolTip(this, plan.Lists ? ForecastSheet.Describe(day, week.Locale) : null);
    }

    /// <summary>Whether another row stands over it: the design's divider.</summary>
    public void Follows(bool follows) => Divide(follows, _text);

    private sealed partial class Parts : PlacedPanel
    {
        private readonly List<TextBlock> _words = [];
        private readonly ChartBar _range = new();
        private FontIcon? _sky;
        private FontIcon? _mark;
        private string? _old;
        private string _glyph = string.Empty;
        private IReadOnlyList<ForecastCell> _cells = [];

        public Parts() => _range.Role(ColourRole.TextTertiary);

        public void Show(IReadOnlyList<ForecastCell> cells, string glyph, string? old)
        {
            (_cells, _glyph, _old) = (cells, glyph, old);
            Again();
        }

        protected override void Lay(double width, double height)
        {
            var words = 0;
            foreach (var cell in _cells)
            {
                switch (cell.Kind)
                {
                    case ForecastCellKind.Text:
                        if (_words.Count == words)
                        {
                            var made = Family.Text(FamilyType.Body);
                            Family.Figures(made);
                            _words.Add(made);
                        }

                        var text = _words[words++];
                        text.TextAlignment = cell.End ? TextAlignment.Right : cell.Middle ? TextAlignment.Center : TextAlignment.Left;
                        AnswerWords.Write(text, cell.Text!, cell.Step, cell.Role);
                        Put(text, cell.Box);
                        break;
                    case ForecastCellKind.Sky:
                        _sky ??= Family.Glyph(_glyph, cell.Box.Width, ColourRole.TextPrimary);
                        (_sky.Glyph, _sky.FontSize) = (_glyph, cell.Box.Width);
                        Put(_sky, cell.Box);
                        break;
                    case ForecastCellKind.Mark:
                        _mark ??= AnswerStale.Mark();
                        _mark.FontSize = cell.Box.Width;
                        ToolTipService.SetToolTip(_mark, _old);
                        Put(_mark, cell.Box);
                        break;
                    case ForecastCellKind.Range:
                        _range.Show(cell.Range.To, cell.Range.From);
                        Put(_range, cell.Box);
                        break;
                }
            }
        }
    }
}
