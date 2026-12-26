using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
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
    private string? _old;
    private int _marked = -1;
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
    public void Show(ForecastWeek week, ForecastPlan plan, ForecastWidths widths, bool bare, AnswerMeasure measure, string? old)
    {
        if (_plan?.Form != plan.Form)
        {
            (_first, _carry) = (0, 0);
        }

        (_week, _plan, _widths, _bare, _measure, _old) = (week, plan, widths, bare, measure, old);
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

        _first = Math.Clamp(_first, 0, plan.LastFirst(_days.Count));
        _marked = plan.MarkedDay(_days.Count, _first);
        for (var i = 0; i < _days.Count; i++)
        {
            Draw(i);
            if (Linked is not null)
            {
                Linked?.Invoke(_days[i], week.Days[i].Day);
            }
        }

        Move(_cursor >= week.Days.Count || !plan.Lists ? -1 : _cursor);
        Place();
    }

    private void Draw(int i) => _days[i].Show(_plan!, _week!, _week!.Days[i], _bare, _widths!, _measure!, _old, marked: i == _marked);

    /// <summary>The boxes from the first line on, which a shorter list or a taller card moves back.</summary>
    private void Place()
    {
        if (_plan is not { } plan)
        {
            return;
        }

        _first = Math.Clamp(_first, 0, plan.LastFirst(_days.Count));
        _places = plan.Lay(_days.Count, _first);

        // [S-21218] The mark stays in the top line while the days scroll under it.
        if (plan.MarkedDay(_days.Count, _first) is var marked && marked != _marked)
        {
            var before = _marked;
            _marked = marked;
            foreach (var day in new[] { before, marked }.Where(d => d >= 0 && d < _days.Count))
            {
                Draw(day);
            }
        }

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
                LinkShade.Own(day, place.Y > 0 ? ListFade.Opacity(place.Y, place.Bottom, plan.Height, more) : ListFade.Cut(place.Bottom, plan.Height));
                day.Follows(plan.Form != ForecastForm.Grid && place.Y > 0);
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
        if (_plan is not { Lists: true } plan || _days.Count == 0)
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
            WidgetKey.Home => 0,
            WidgetKey.End => _days.Count - 1,
            _ => null,
        };
        if (next is { } to)
        {
            Move(_cursor < 0 && key != WidgetKey.End ? 0 : Math.Clamp(to, 0, _days.Count - 1));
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

        var line = _cursor / plan.Across;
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
