using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Widget.WeatherForecast;

/// <summary>
/// [S-21211] The days as a list draws them: laid by <see cref="ForecastPlan.Lay"/>, the last cut by the card's foot under the lists' fade
/// (WR-4), scrolled by whole lines (the wheel, the touchpad, the keys).
/// </summary>
internal sealed partial class ForecastDaysView : Panel
{
    private readonly List<ForecastDayView> _days = [];
    private ForecastWeek? _week;
    private ForecastPlan? _plan;
    private ForecastWidths? _widths;
    private AnswerMeasure? _measure;
    private IReadOnlyList<ForecastPlace> _places = [];
    private bool _bare;
    private int _first;
    private int _carry;
    private int _cursor = -1;

    public ForecastDaysView()
    {
        Background = Family.Brush(ColourRole.Clear);
        AddHandler(PointerWheelChangedEvent, new PointerEventHandler(OnWheel), true);
    }

    /// <summary>A day drawn: its place on the view's links.</summary>
    public Action<FrameworkElement, DateOnly>? Linked { get; set; }

    /// <summary>The keyboard cursor moved onto a day (null: it let go).</summary>
    public Action<DateOnly?>? Pointed { get; set; }

    /// <summary>[S-20054] The boxes shown, in this panel's DIPs, for a grid on no card, whose cells stand on cards of their own.</summary>
    public IReadOnlyList<DipRect> Boxes => _plan is not { } plan ? [] : [.. _places.Select(p => new DipRect(p.X, p.Y, p.Width, Math.Min(p.Height, plan.Height - p.Y)))];

    /// <summary>Show the days of <paramref name="week"/> by <paramref name="plan"/>.</summary>
    public void Show(ForecastWeek week, ForecastPlan plan, ForecastWidths widths, bool bare, AnswerMeasure measure)
    {
        if (_plan?.Form != plan.Form)
        {
            (_first, _carry) = (0, 0);
        }

        (_week, _plan, _widths, _bare, _measure) = (week, plan, widths, bare, measure);
        while (_days.Count < week.Days.Count)
        {
            var day = new ForecastDayView();
            _days.Add(day);
            Children.Add(day);
        }

        while (_days.Count > week.Days.Count)
        {
            Children.Remove(_days[^1]);
            _days.RemoveAt(_days.Count - 1);
        }

        for (var i = 0; i < _days.Count; i++)
        {
            _days[i].Show(plan.Form, week, week.Days[i], plan.ItemWidth, plan.ItemHeight, bare, widths, measure);
            Linked?.Invoke(_days[i], week.Days[i].Day);
        }

        Move(_cursor >= week.Days.Count || _cursor < plan.From ? -1 : _cursor);
        Place();
    }

    /// <summary>The boxes from the first line on, which a shorter list or a taller card moves back.</summary>
    private void Place()
    {
        if (_plan is not { } plan)
        {
            return;
        }

        _first = Math.Clamp(_first, 0, plan.LastFirst(_days.Count));
        _places = plan.Lay(_days.Count, _first);
        InvalidateMeasure();
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var place in _places)
        {
            _days[place.Index].Measure(new Size(place.Width, place.Height));
        }

        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var shown = new HashSet<int>();
        if (_plan is { } plan)
        {
            var more = plan.More(_days.Count, _first);
            foreach (var place in _places)
            {
                shown.Add(place.Index);
                var day = _days[place.Index];
                day.Visibility = Visibility.Visible;
                day.Arrange(new Rect(place.X, place.Y, place.Width, place.Height));

                // [S-1281] The rows near the foot fade while more are below, as every list's.
                day.Opacity = place.Y > 0 ? ListFade.Opacity(place.Y, place.Bottom, plan.Height, more) : 1;
                day.Follows(plan.Form is not (ForecastForm.Grid or ForecastForm.Stack) && place.Y > 0);
            }
        }

        for (var i = 0; i < _days.Count; i++)
        {
            if (!shown.Contains(i))
            {
                _days[i].Visibility = Visibility.Collapsed;
            }
        }

        Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
        return finalSize;
    }

    // ---- scrolling and the keys -------------------------------------------------------------------------

    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_plan is not { } plan || plan.LastFirst(_days.Count) == 0)
        {
            return;
        }

        var properties = args.GetCurrentPoint(this).Properties;
        var delta = properties.IsHorizontalMouseWheel ? -properties.MouseWheelDelta : properties.MouseWheelDelta;
        (_first, _carry) = ItemScroll.Wheel(_first, _carry, delta, plan.Lines(_days.Count), plan.Step, plan.Height + plan.Gap);
        Place();
        args.Handled = true;
    }

    /// <summary>The arrows walk the days, Page Up and Down a page, Home and End to the ends, Escape lets go.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_plan is not { } plan || _days.Count <= plan.From)
        {
            return false;
        }

        // Side by side in lines a step down is a line; down columns a step across is a column.
        var (down, across) = plan.Down > 0 ? (1, plan.Down) : (plan.Across, 1);
        var page = Math.Max(1, ItemScroll.Page(plan.Step, plan.Height + plan.Gap)) * down;
        int? next = key switch
        {
            WidgetKey.Down => _cursor + down,
            WidgetKey.Up => _cursor - down,
            WidgetKey.Right => _cursor + across,
            WidgetKey.Left => _cursor - across,
            WidgetKey.PageDown => _cursor + page,
            WidgetKey.PageUp => _cursor - page,
            WidgetKey.Home => plan.From,
            WidgetKey.End => _days.Count - 1,
            _ => null,
        };
        if (next is { } to)
        {
            Move(_cursor < 0 && key != WidgetKey.End ? plan.From : Math.Clamp(to, plan.From, _days.Count - 1));
            Reveal(plan);
            return true;
        }

        if (key == WidgetKey.Escape)
        {
            Move(-1);
        }

        return false;
    }

    private void Reveal(ForecastPlan plan)
    {
        if (plan.LastFirst(_days.Count) == 0)
        {
            return;
        }

        var line = (_cursor - plan.From) / plan.Across;
        var page = ItemScroll.Page(plan.Step, plan.Height + plan.Gap);
        (_first, _carry) = (line < _first ? line : line >= _first + page ? line - page + 1 : _first, 0);
        Place();
    }

    private void Move(int cursor)
    {
        if (cursor == _cursor)
        {
            return;
        }

        if (_cursor >= 0 && _cursor < _days.Count)
        {
            ItemFill.Paint(_days[_cursor], ItemRole.Row);
        }

        _cursor = cursor;
        if (cursor >= 0)
        {
            ItemFill.Paint(_days[cursor], ItemRole.Row, ItemState.Selected);
        }

        Pointed?.Invoke(cursor >= 0 ? _week!.Days[cursor].Day : null);
    }
}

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

    public void Show(ForecastForm form, ForecastWeek week, ForecastDay day, double width, double height, bool bare, ForecastWidths widths, AnswerMeasure measure)
    {
        var cells = ForecastRow.Of(form, week, day, width, height, bare, widths, measure);
        _text = cells.Count > 0 ? cells[0].Box.X : 0;

        // The cells stand in the whole box; the padding tells the lists' own marks (the pill of a selected day, the divider) where the text is.
        var side = form == ForecastForm.Stack ? ForecastRow.StackSide(bare) : form == ForecastForm.Grid ? FamilySpace.Inset : Themia.Sdk.Cards.CardForms.Side(bare);
        Padding = new Thickness(side, 0, side, 0);
        _parts.Margin = new Thickness(-side, 0, -side, 0);
        _parts.Show(cells, WeatherGlyph.Of(WeatherReport.Look(day.Code)));
        ToolTipService.SetToolTip(this, ForecastSheet.Describe(day, week.Locale));
    }

    /// <summary>Whether another row stands over it: the design's divider.</summary>
    public void Follows(bool follows) => Divide(follows, _text);

    private sealed partial class Parts : PlacedPanel
    {
        private readonly List<TextBlock> _words = [];
        private readonly ChartBar _range = new();
        private FontIcon? _sky;
        private string _glyph = string.Empty;
        private IReadOnlyList<ForecastCell> _cells = [];

        public Parts() => _range.Role(ColourRole.TextTertiary);

        public void Show(IReadOnlyList<ForecastCell> cells, string glyph)
        {
            (_cells, _glyph) = (cells, glyph);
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
                    case ForecastCellKind.Range:
                        _range.Show(cell.Range.To, cell.Range.From);
                        Put(_range, cell.Box);
                        break;
                }
            }
        }
    }
}
