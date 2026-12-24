using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.WeatherNow;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21190] What it is like out, and what is coming, on the answer frame (<see cref="AnswerView"/>): the reading and the coming days from one
/// answer, the coming hours from the weather graphs' (<see cref="WeatherNowSheet"/> says it, <see cref="WeatherNowHours"/> lays the graph). A card
/// whose hours are not held stands without its graph and names the day instead.
/// </summary>
internal sealed partial class WeatherNowView : AnswerView
{
    /// <summary>How often it reads the clock again: a wet hour begins, "now" moves on.</summary>
    private static readonly TimeSpan Often = TimeSpan.FromMinutes(5);

    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private readonly SkyFeed<HoursInterest, WeatherHours> _hours;
    private WeatherNowConfig _config = new();
    private NowSky? _sky;

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    public WeatherNowView(IWidgetHost host)
        : base(host, () => WeatherNowStr.WeatherNow_Title.Text())
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Hours, host.Weather.Show),
            () => _config.HoursInterest(_config.TickInterval),
            Render);
        Face.Picture = Sky;
        Face.Graph = Draw;
    }

    /// <inheritdoc />
    public override CardOpen? Opens => WeatherNowModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-730] "Refresh": the network now, past both the back-off and the cache.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _feed.Attach(ticker, Often);
        _hours.Attach(ticker, _config.TickInterval);
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _hours.Reload();
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
        _hours.Detach();
    }

    private void Refresh()
    {
        _hours.Refresh();
        _feed.Refresh();
    }

    private void Render()
    {
        if (_feed.Held is not { Value: { } reading } held)
        {
            _sky = null;
            ShowNothing(_feed.Status, Glyphs.Weather, Refresh);
            return;
        }

        var locale = Strings.Current;
        _sky = new NowSky(reading, _hours.Held?.Value, _feed.Want?.Unit ?? RegionFormat.Current.Temperature, _pinned ?? DateTimeOffset.Now, TimeZoneInfo.Local, locale);
        var stale = OnlineParts.Problems(held).Count > 0 ? AnswerSay.From(locale, TimeOnly.FromDateTime(held.At.LocalDateTime)) : null;
        var sheet = WeatherNowSheet.Of(_sky, stale);
        Show(sheet, WeatherNowSheet.Tooltip(sheet));
    }

    private FrameworkElement Sky(double size)
    {
        var night = _sky is { } sky && WeatherGlyph.IsNight(sky.Day(0), TimeOnly.FromDateTime(sky.Local));
        return Family.Glyph(WeatherGlyph.Of(WeatherReport.Look(_sky?.Reading.Code), night), size, ColourRole.TextPrimary);
    }

    /// <summary>[S-21194] The hours: the temperature quiet, only water in the accent.</summary>
    private void Draw(AnswerGraph graph)
    {
        if (_sky is not { } sky)
        {
            return;
        }

        var plot = WeatherNowHours.Of(sky, graph.Width, graph.Foot, graph.Tall, words => graph.Wide(words));
        graph.Wash(plot.Line, ColourRole.TextSecondary, Faint);
        foreach (var bar in plot.Rain)
        {
            graph.Bar(bar.Left, bar.Width, bar.Height, ColourRole.Accent);
        }

        graph.Line(plot.Line, ColourRole.TextSecondary);
        foreach (var figure in plot.Figures)
        {
            graph.Words(figure.Words, figure.X, figure.Top, ColourRole.TextPrimary);
        }

        graph.Axis(plot.Labels);
    }

    /// <summary>The wash under the temperature, of the family's: it is no amount, only the ground of the line.</summary>
    private const double Faint = 0.375;
}
