using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.WeatherForecast;

namespace Themia.App.Widgets;

/// <summary>
/// The next few days, from open-meteo's daily block ([S-6163], [S-16974]): on the item base (<see cref="ItemList"/>) as a table
/// (what Rows was: the sky, the day, the range bar, "low high", aligned on every row), a horizontal list (what Columns was), a grid
/// or a list in its density, every fetched day laid at its one size and scrolled to by whole days ([S-16591], [S-16955]); or as
/// the temperature curve, the forecast's own chart (the Chart block).
/// <para>
/// [S-11145] The days are the card's in every style and at every size; the base and the curve's plan only share the box
/// among them: a bar or a chart longer.
/// </para>
/// <para>
/// The bar on each day is scaled against the whole forecast rather than that day's own range: a
/// week that runs 12° to 14° every day should draw seven short marks in the same place.
/// </para>
/// <para>
/// [S-16440] WR-44, WR-46, WR-47 (owner, 2026-12-10): with no forecast the days are not drawn: the message base says why
/// (<see cref="MessageView"/>) in place of the list, whatever the state (loading and offline quiet), and in place of the curve on a
/// real error; the curve without a forecast for another reason keeps its face, a flat line (WR-48). [S-16441] A forecast kept
/// through a failed refresh keeps its face whole, every day its sky (WR-54): the problem glyph is the kit's status at the
/// content's top end in every style, before the top end day's end in the lists and the grid, at the inset over the curve.
/// </para>
/// </summary>
internal sealed partial class WeatherForecastView : Grid, IWidgetView, IWidgetOpens,
    IWidgetSizeAware, IWidgetContextActions, IWidgetKeys, IWidgetGrounds, IWidgetInset
{
    /// <inheritdoc />
    public CardOpen? Opens => WeatherForecastModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    private const string Scope = "forecast";

    /// <summary>[S-7064] The status's problem glyph ([S-7042]): the one stale rule, no age.</summary>
    private readonly KitStatus _mark;
    private readonly IWidgetHost _host;

    /// <summary>[S-20416] The head and, beside it, the days, the curve or the message; days are not searched.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-20417] The curve's place in the body, empty in every other style.</summary>
    private readonly Grid _plot = new() { Visibility = Visibility.Collapsed };

    /// <summary>[S-16974] The days on the item base, in every style but the curve.</summary>
    private readonly ItemList _list;

    /// <summary>[S-16440] WR-44: without a forecast, the message base in place of the days (or the curve on an error).</summary>
    private readonly MessageView _message = new() { Margin = default };

    // [S-16441] The problem lines a stale forecast's glyph says (none: fresh).
    private IReadOnlyList<string> _problems = [];

    private WeatherForecastConfig _config = new();

    /// <summary>
    /// [S-11171] [S-2663] The forecast the background sync keeps, followed as every sky atom follows its answer: what it
    /// asks for (null without a place), the newest forecast (kept through a failure) or the state to say.
    /// </summary>
    private readonly SkyFeed<WeatherInterest, Forecast> _feed;

    /// <summary>[S-12813] Without a forecast: its days with nothing read, drawn in the style ("--").</summary>
    private IReadOnlyList<ForecastDay>? _unread;
    private WidgetArea _area;

    /// <summary>[S-16440] The box the face is laid in: the view's, less a state's row over it.</summary>
    private WidgetArea _laid;

    /// <summary>[S-16441] The problem lines the kit's status says now.</summary>
    private IReadOnlyList<string> _shownProblems = [];

    /// <summary>What is on screen: the style, its plan and the day the labels were computed for.</summary>
    private (ForecastStyle Style, object Plan, DateOnly Today, bool Precipitation)? _built;
    private bool _detached;

    public WeatherForecastView(IWidgetHost host)
    {
        _host = host;
        _mark = new KitStatus(host);

        // [S-2663] The forecast comes with the reading: its answer is heard under the reading's key too.
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Forecast, host.Weather.Show)
            {
                Hears = (want, key) => key == host.Weather.Key(want) || key == host.Weather.Key(want with { ForecastDays = null }),
            },
            () => WeatherInterests.For(_config),
            Render);
        _days = new LinkLights<DateLink>(_links, LinkTopics.HoveredDate, LinkTopics.SelectedDate);
        _list = new ItemList(host)
        {
            // [S-16939] WR-92: a click on a day the list does not take opens the forecast's source, so a day lights.
            CardOpens = () => Opens is not null,
            PartTitle = part => ForecastItems.PartName(part, Strings.Current),
            Decorate = (item, view) =>
            {
                if (DateOnly.TryParse(item.Id, System.Globalization.CultureInfo.InvariantCulture, out var day))
                {
                    LinkDay(view, day);
                }
            },
            Redrawing = () => _days.Clear(),
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();

        _frame.Head.Searchable = false;
        _frame.Titled(static () => WeatherForecastStr.WidgetsA_Catalog_Forecast_Label.Text());
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.BodySized = Sized;
        _frame.Headline = () => _today;
        _frame.Over(_list);

        // [S-20791] The curve keeps its box for its smallest real form (two days, their names and highs over the lines) and has today alone under it.
        _frame.Least(() => _config.Style == ForecastStyle.Curve ? new HeadItem(CurveWidth, CurveHeight, Own: true) : _list.Room, host);
        _frame.Add(_plot);
        _frame.Add(_message);
        Children.Add(_frame);
        _mark.Place(this);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>
    /// [S-20063] The curve's plot runs from edge to edge under its days' columns, so it has no side padding to take back (its
    /// ends were cut); only the room over the days' names goes, and none under the head ([S-20417]), which stands on the card's
    /// edge itself. Every other style is rows.
    /// </summary>
    public Themia.Sdk.Bases.ContentInset Inset
        => _config.Style != ForecastStyle.Curve ? Themia.Sdk.Bases.ContentInset.Rows
            : _config.Head.Place == HeadPlace.Top || RollUps.IsUp(_config.Head) ? Themia.Sdk.Bases.ContentInset.None
            : Themia.Sdk.Bases.ContentInset.None with { Top = FamilySpace.Inset };

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16640] While they stand apart, every day's box.</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds
        => Listed ? _frame.Grounds(_list.Grounds) : null;

    /// <summary>The days stand on the item base now: neither the curve nor a message in their place.</summary>
    private bool Listed => _list.Visibility == Visibility.Visible;

    /// <summary>[S-16591] A click takes the keyboard where there are days to walk.</summary>
    public bool WantsKeys => Listed && _list.WantsKeys;

    /// <summary>[S-16591] [S-16955] The item base's keys over the days.</summary>
    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && Listed && _list.HandleKey(key);

    /// <summary>
    /// [S-730] The head's own and Refresh. The style is chosen on the selection's page ([S-6007]).
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [.. _frame.Actions, new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : _frame.Actions;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _frame.Attach(_surface);

        // [S-1110] [S-2663] The forecast from the background sync and the texts in the app's language: the feed hears both.
        _feed.Attach(ticker, _config.TickInterval);
        _links.Join(_surface?.Links);

        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        var next = config as WeatherForecastConfig ?? new WeatherForecastConfig();
        _config = next;
        _frame.Show(_config.Head);

        // [S-2663] Always through the sync: it asks nothing for a forecast already held and fresh. Another place is
        // another want, so the forecast in hand goes with it; the precipitation column or the style redraws what is held.
        _feed.Cadence(_config.TickInterval);
        _feed.Reload();
    }

    /// <summary>[S-663] The card's word on how much room the widget has.</summary>
    public void ApplySize(WidgetArea area)
    {
        Sized(_frame.Size(area));
    }

    /// <summary>The slot beside the head.</summary>
    private void Sized(WidgetArea body)
    {
        _area = body;
        Lay();
    }

    /// <summary>The smallest card of the curve worth a title bar over it: two of its columns, and their names, figures and lines.</summary>
    private const double CurveWidth = 96, CurveHeight = 84;

    private Item? _today;

    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var held = _feed.Held;
        var days = held?.Value?.Days;

        // The words changed too, perhaps: the feed draws again for them.
        _frame.Retitle();

        // [S-20793] Too small for a day: today's high under its sky.
        var date = DateOnly.FromDateTime(DateTime.Now);
        _today = days?.FirstOrDefault(d => d.Day >= date) is { } first
            ? HeadlineItem.Of(WeatherReport.DayLabel(Strings.Current, first.Day, date), new ItemLead(LookGlyph(WeatherReport.Look(first.Code))), ItemEnd.Reading(WeatherReport.Degrees(first.High), string.Empty))
            : null;

        // [S-20416] Rolled up, the head shows the next days' skies.
        var skies = ForecastItems.Overview(days, DateOnly.FromDateTime(DateTime.Now)).Select(d => LookGlyph(WeatherReport.Look(d.Code))).ToList();
        _frame.Head.Overview(skies, (i, side) => Family.Glyph(skies[i], side, ColourRole.TextSecondary));

        if (days is null || days.Count == 0)
        {
            // WR-46: a list says every state in the message base; WR-47, WR-48: the curve only a real error. Not set up is the
            // card's Set up message ([S-1862]). Else the style's face stays, the days from today with nothing read ("--").
            _unread = ForecastDefaults.Unread(DateOnly.FromDateTime(DateTime.Now), WeatherForecastConfig.MostDays);
            _problems = [];
            var stated = _config.Arrangement is not null
                ? OnlineParts.State(_feed.Status, Glyphs.Weather, _feed.Refresh)
                : OnlineParts.Fault(_feed.Status, Glyphs.Weather, _feed.Refresh);
            if (stated is not null)
            {
                _message.Show(stated);
                Stand(null);
                _mark.Show([], busy: false);
                ToolTipService.SetToolTip(_plot, null);
                return;
            }

            _message.Hide();
            ToolTipService.SetToolTip(_plot, OnlineParts.Caption(_feed.Status) is { Length: > 0 } why ? why : null);
            _built = null;
            Lay();
            return;
        }

        _unread = null;
        _message.Hide();
        ToolTipService.SetToolTip(_plot, null);
        _problems = OnlineParts.Problems(held);

        // New data always rebuilds; a tick with the same data rebuilds only when the day changed.
        _built = null;
        Lay();
    }

    /// <summary>Pick the style's plan for the current area, and rebuild only if it changed.</summary>
    private void Lay()
    {
        if (_detached || (_feed.Held?.Value?.Days is { Count: > 0 } held ? held : _unread) is not { Count: > 0 } days || !_area.IsMeasured)
        {
            return;
        }

        var style = _config.Style;
        var arrangement = _config.Arrangement;
        var area = _area;

        // [S-16441] WR-54: a stale forecast's lines on the kit's status at the top end, in every style; the face stays whole.
        var problems = _problems;
        _shownProblems = problems;
        _mark.Show(problems, busy: false);

        // One clock reading for the whole build, so a forecast drawn across midnight cannot label two different days "Today".
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (arrangement is { } items)
        {
            ShowItems(days, today, items, area);
            return;
        }

        object plan = ForecastCurve.Plan(area, _config);

        var key = (style, plan, today, _config.DrawsPrecipitation);

        // [S-16439] The same plan in another width still draws anew: the curve's plot runs to the card's right edge.
        if (_built is { } built && built.Style == key.style && Equals(built.Plan, key.plan)
            && built.Today == key.today && built.Precipitation == key.DrawsPrecipitation && _laid.Equals(area))
        {
            return;
        }

        _laid = area;

        ClearPlot();
        Stand(_plot);
        _built = key;

        // [S-20417] The curve reaches the card's edges on either ground, as items that stand apart do: Transparent, the head over it
        // stands edge to edge too, which it reads off its list.
        _list.Arrangement = ItemStyle.List;

        if (((ForecastCurvePlan)plan).Form == ForecastCurveForm.Today)
        {
            Headline(days, today, area);
            return;
        }

        var curve = BuildCurve(days, today, (ForecastCurvePlan)plan);
        _plot.Children.Add(curve);

        // [S-16441] WR-54: the curve's columns reach the card's end; the mark stands before the last day's title, never over it;
        // [S-20294] with a head, in it.
        if (_config.Head.Place == HeadPlace.Hidden)
        {
            KitStatus.Before(curve, problems.Count > 0 ? _lastTitle : null);
        }
    }

    /// <summary>
    /// [S-16974] Every fetched day on the item base in <paramref name="arrangement"/>, its bars on the scale of every day laid
    /// (the ones scrolled to too, so a scroll never redraws them, [S-16591]).
    /// </summary>
    private void ShowItems(IReadOnlyList<ForecastDay> days, DateOnly today, ItemStyle arrangement, WidgetArea area)
    {
        if (!Listed)
        {
            ClearPlot();
            Stand(_list);
        }

        _laid = area;
        _built = null;
        var style = _config.Style;
        var (coldest, warmest) = ForecastItems.Extremes(days);
        var locale = Strings.Current;
        var items = days.Select(day => ForecastItems.Item(day, style, today, coldest, warmest, _config.DrawsPrecipitation, locale)).ToList();
        _list.Arrangement = arrangement;
        _list.Cells = _config.Cells();
        _list.Titles = _config.ColumnTitles;
        _list.Size(area);
        var hidden = ForecastItems.Hidden(style, _config.HiddenParts);
        _list.Show(items, new ItemDraw(hidden, ForecastItems.Shape(style, _config.HiddenParts, _config.DrawsPrecipitation)), ItemOrder.Shown(ForecastItems.Parts, _config));
    }

    /// <summary>The same glyph the current-conditions widget draws for a condition. [S-652]</summary>
    private static string LookGlyph(WeatherLook look) => WeatherGlyph.Of(look);

    /// <summary>What stands in the body: the list, the curve's place, or neither under the message.</summary>
    private void Stand(FrameworkElement? face)
    {
        var listed = Listed;
        _list.Visibility = ReferenceEquals(face, _list) ? Visibility.Visible : Visibility.Collapsed;
        _plot.Visibility = ReferenceEquals(face, _plot) ? Visibility.Visible : Visibility.Collapsed;
        if (listed != Listed)
        {
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>Drop the curve: the next one is built from the plan.</summary>
    private void ClearPlot()
    {
        _plot.Children.Clear();
        _days.Clear();
        _built = null;
    }

    public void Detach()
    {
        _detached = true;
        _frame.Detach();
        _links.Leave();

        ClearPlot();
        _feed.Detach();
    }

}
