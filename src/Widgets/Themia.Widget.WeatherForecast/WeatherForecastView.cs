using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.WeatherForecast;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21210] [S-21211] The next days: which are good, when does it rain. The lists' title bar with its roll-up and, at its end,
/// the sentence; the body is the days alone, as rows, cells or the curve (<see cref="ForecastPlan"/>); a small card today alone on the frame's own forms.
/// </summary>
internal sealed partial class WeatherForecastView : AnswerView, IWidgetKeys, IWidgetGrounds
{
    /// <summary>How often it looks at the date again: at midnight today is another day.</summary>
    private static readonly TimeSpan Often = TimeSpan.FromMinutes(5);

    private readonly SkyFeed<WeatherInterest, Forecast> _feed;
    private readonly WidgetLinks _links = new();
    private readonly LinkLights<DateLink> _lights;
    private readonly ForecastDaysView _days = new() { Visibility = Visibility.Collapsed };
    private readonly ForecastCurveView _curve = new() { Visibility = Visibility.Collapsed };
    private readonly FrameworkElement _mark = Marked();
    private WeatherForecastConfig _config = new();
    private ForecastWeek? _week;
    private ForecastPlan? _plan;
    private AnswerBox _box;
    private string? _old;

    public WeatherForecastView(IWidgetHost host)
        : base(host, () => WeatherForecastStr.WidgetsA_Catalog_Forecast_Label.Text())
    {
        // [S-2663] The forecast comes with the reading: its answer is heard under the reading's key too.
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Forecast, host.Weather.Show)
            {
                Hears = (want, key) => key == host.Weather.Key(want) || key == host.Weather.Key(want with { ForecastDays = null }),
            },
            () => WeatherInterests.For(_config),
            Render);

        // [S-11924] A day publishes itself under the pointer and lights for the same day pointed at or selected elsewhere.
        _lights = new LinkLights<DateLink>(_links, LinkTopics.HoveredDate, LinkTopics.SelectedDate);
        _days.Linked = Link;
        _days.Pointed = day => _lights.Point(day is { } on ? new DateLink(on) : null);
        _curve.Linked = Link;
        Body.Children.Add(_days);
        Body.Children.Add(_curve);
        Body.Children.Add(_mark);
        Face.Picture = Sky;
        Frame.GroundsChanged += () => GroundsChanged?.Invoke();

        // [S-23521] The curves are drawn as Smooth graphs says.
        Themia.Sdk.WinUI.Kit.GlideLayer.Follow(this, Place);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <inheritdoc />
    public override CardOpen? Opens => WeatherForecastModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>WR-92: a card of days lights the day under the pointer; today alone is the card.</summary>
    protected override bool LightsWhole => _plan is not { Lists: true };

    /// <summary>[S-20054] On no card a grid's cells stand on cards of their own.</summary>
    public IReadOnlyList<DipRect>? Grounds
        => _box.Bare && _plan is { Form: ForecastForm.Grid } plan && _week is not null
            ? Frame.Grounds([.. _days.Boxes.Select(b => b with { Y = b.Y + plan.Top })])
            : null;

    public bool WantsKeys => _days.Visibility == Visibility.Visible;

    public bool HandleKey(WidgetKey key) => !Frame.TakesNoKeys && WantsKeys && _days.HandleKey(key);

    /// <summary>[S-730] "Refresh": the network now, past both the back-off and the cache.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = (WeatherForecastConfig)config;
        _feed.Attach(ticker, Often);
        _links.Join(Surface?.Links);
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (WeatherForecastConfig)config;
        _feed.Reload();
    }

    protected override void Stop()
    {
        _links.Leave();
        _feed.Detach();
    }

    private void Render()
    {
        var held = _feed.Held;
        var week = ForecastWeek.Of(held?.Value?.Days, DateOnly.FromDateTime(DateTime.Now), Strings.Current);
        var skies = ForecastSheet.Overview(week).Select(d => WeatherGlyph.Of(WeatherReport.Look(d.Code))).ToList();
        Frame.Head.Overview(skies, (i, side) => Family.Glyph(skies[i], side, ColourRole.TextSecondary));
        if (held is null || week.Days.Count == 0)
        {
            (_week, _plan, _old) = (null, null, null);
            Frame.Head.Answer([], []);
            Place();
            ShowNothing(_feed.Status, _feed.Refresh);
            return;
        }

        _week = week;
        _old = OnlineParts.Problems(held).Count > 0 ? AnswerSay.From(week.Locale, TimeOnly.FromDateTime(held.At.LocalDateTime)) : null;
        Place();

        // [S-21210] The sentence is the title bar's; the face is today alone, for a card without room for days.
        var says = ForecastSheet.Bar(week);
        Frame.Head.Answer(says, says);
        Show(ForecastSheet.Small(week, _old), ForecastSheet.Tooltip(week, _old));
    }

    protected override void Sized(AnswerBox box)
    {
        base.Sized(box);
        if (box == _box)
        {
            return;
        }

        _box = box;
        if (_week is not null)
        {
            Place();
        }
    }

    /// <summary>What the box holds: the plan, and by it the days, or today alone.</summary>
    private void Place()
    {
        _lights.Clear();
        if (_week is not { } week || !(_box.Width > 0) || !(_box.Height > 0))
        {
            Stand(null);
            return;
        }

        var measure = Face.Measured;
        var widths = ForecastWidths.Of(week, measure);
        var plan = ForecastPlan.Of(_config.Style, _box, week.Days.Count, widths, _box.Bare ? WeatherForecastModule.Apart : 0, _old is not null);
        _plan = plan;
        if (plan.Form == ForecastForm.Curve)
        {
            _curve.Margin = new Thickness(0, plan.Top, 0, 0);
            _curve.Show(week, plan, _box.Width, widths, measure, _old is not null);
        }
        else if (plan.Lists)
        {
            _days.Margin = new Thickness(0, plan.Top, 0, 0);
            _days.Show(week, plan, widths, _box.Bare, measure, _old is not null);
        }

        if (plan.Marks)
        {
            var (x, y) = plan.MarkAt(week.Days.Count, _box.Bare);
            _mark.Margin = new Thickness(x, plan.Top + y, 0, 0);
            ToolTipService.SetToolTip(_mark, _old);
        }

        Stand(plan);
        GroundsChanged?.Invoke();
    }

    /// <summary>Which of the three stand: the face (today, or why there is nothing), the rows or cells, the curve.</summary>
    private void Stand(ForecastPlan? plan)
    {
        Face.Visibility = Shown(plan is not { Blocks: true });
        _days.Visibility = Shown(plan is { Lists: true } and not { Form: ForecastForm.Curve });
        _curve.Visibility = Shown(plan is { Form: ForecastForm.Curve });
        _mark.Visibility = Shown(plan is { Marks: true });

        static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>[S-21186] The old forecast's glyph over the days.</summary>
    private static FrameworkElement Marked()
    {
        var mark = AnswerStale.Mark();
        (mark.HorizontalAlignment, mark.VerticalAlignment, mark.Visibility) = (HorizontalAlignment.Left, VerticalAlignment.Top, Visibility.Collapsed);
        return mark;
    }

    private void Link(FrameworkElement part, DateOnly day) => _lights.Row(part, new DateLink(day));

    private FrameworkElement Sky(double size)
        => Family.Glyph(WeatherGlyph.Of(WeatherReport.Look(_week?.Days[0].Code)), size, ColourRole.TextPrimary);
}
