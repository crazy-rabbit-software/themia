using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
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
using Themia.Widget.RainNextHour;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21200] Will I get wet if I go now, on the answer frame (<see cref="AnswerView"/>): the nowcast and, for what follows it, the held days
/// (<see cref="RainSay"/> says it, <see cref="RainBars"/> lays the bars). The sentence is read again from the held nowcast every minute, so
/// "in 30 min" counts down between fetches. Without days nothing is said of them.
/// </summary>
internal sealed partial class RainNextHourView : AnswerView
{
    private readonly SkyFeed<RainInterest, RainNowcast> _feed;
    private readonly SkyFeed<WeatherInterest, CurrentWeather> _days;
    private RainNextHourConfig _config = new();
    private RainSky? _sky;

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    public RainNextHourView(IWidgetHost host)
        : base(host, () => RainNextHourStr.Rain_Title.Text())
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Rain, host.Weather.Show),
            () => _config.Interest(),
            Render);
        _days = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        Face.Graph = Draw;
        Face.RowMark = Small;
        Face.TileFoot = Small;
    }

    /// <summary>[S-21187] Its bar says the window, never what it is about.</summary>
    protected override IReadOnlyList<string> Subject => [RainNextHourStr.Rain_Word.Text()];

    /// <inheritdoc />
    public override CardOpen? Opens => RainNextHourModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-730] "Refresh": the network now.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = (RainNextHourConfig)config;

        // [S-5121] The sentence counts down with the clock; a minute is the finest it changes.
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        _days.Attach(ticker, _config.TickInterval);
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (RainNextHourConfig)config;
        _days.Reload();
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
        _days.Detach();
    }

    private void Refresh()
    {
        _days.Refresh();
        _feed.Refresh();
    }

    private void Render()
    {
        if (_feed.Held is not { Value: { } cast } held)
        {
            _sky = null;
            ShowNothing(_feed.Status, Glyphs.Rain, Refresh);
            return;
        }

        var locale = Strings.Current;
        var now = _pinned ?? DateTimeOffset.Now;
        var zone = TimeZoneInfo.Local;
        _sky = new RainSky(
            RainRules.Outlook(cast, now),
            _days.Held?.Value?.Days ?? [],
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime),
            zone,
            locale);
        var stale = OnlineParts.Problems(held).Count > 0 ? AnswerSay.From(locale, TimeOnly.FromDateTime(held.At.LocalDateTime)) : null;
        var sheet = RainSay.Sheet(_sky, stale);
        Show(sheet, RainSay.Tooltip(sheet));
    }

    /// <summary>[S-21203] The quarters on their fixed scale, where moderate rain begins, and the times.</summary>
    private void Draw(AnswerGraph graph)
    {
        if (_sky is not { } sky)
        {
            return;
        }

        var plot = RainBars.Of(sky, graph.Width, graph.Height, graph.Foot);
        if (plot.Moderate is { } line)
        {
            graph.Rule(line);
        }

        foreach (var bar in plot.Bars)
        {
            graph.Bar(bar.Left, bar.Width, bar.Height, bar.Dry ? ColourRole.TextDisabled : ColourRole.Accent);
        }

        if (plot.Moderate is { } moderate)
        {
            // The word stands where the bars are low: at the right end while it rains now.
            var right = sky.Outlook.Headline is RainHeadline.StopsIn or RainHeadline.Continues;
            graph.Words(
                RainNextHourStr.Rain_Moderate.Text(sky.Locale),
                right ? graph.Width - graph.Inset : graph.Inset,
                moderate - AnswerType.Caption.LineHeight,
                anchor: right ? AnswerAnchor.End : AnswerAnchor.Start);
        }

        graph.Axis(plot.Labels);
    }

    /// <summary>The same quarters small, at a row's end and a tile's foot.</summary>
    private Canvas Small(double width, double height)
    {
        var sheet = new Canvas { Width = width, Height = height, FlowDirection = FlowDirection.LeftToRight, IsHitTestVisible = false };
        foreach (var bar in _sky is { } sky ? RainBars.Small(sky.Outlook, width, height) : [])
        {
            var radius = Math.Min(FamilyShape.Stroke, FamilyShape.Round(bar.Width, bar.Height));
            var mark = new Rectangle { Width = bar.Width, Height = bar.Height, RadiusX = radius, RadiusY = radius, Fill = Family.Brush(bar.Dry ? ColourRole.TextDisabled : ColourRole.Accent) };
            Canvas.SetLeft(mark, bar.Left);
            Canvas.SetTop(mark, height - bar.Height);
            sheet.Children.Add(mark);
        }

        return sheet;
    }
}
