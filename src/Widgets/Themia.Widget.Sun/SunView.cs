using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Sun;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21250] The sun where the observer is, computed offline: how long it stays light (at night, until it is light again) in the
/// weather group's frame, over the sun's real path of the day. What it says is <see cref="SunSky"/> and <see cref="SunWords"/>,
/// where it stands <see cref="AnswerPlan"/>; this view draws the path.
/// </summary>
internal sealed partial class SunView : AnswerView
{
    private SunConfig _config = new();
    private SunSky? _sky;
    private SunWords? _words;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public SunView(IWidgetHost host)
        : base(host, static () => SunStr.WidgetsC_Sun_Label.Text())
    {
        Face.Graph = Draw;
        Face.TileFoot = Foot;
    }

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        // [S-1110] The texts follow the app's language. A static event: Stop unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _subscription ??= ticker.Subscribe(((SunConfig)config).TickInterval, () =>
        {
            _now = DateTimeOffset.Now;
            Refresh();
        });
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (SunConfig)config;
        Refresh();
    }

    protected override void Stop()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    private void OnLanguage(Locale locale) => ApplyConfig(_config);

    private void Refresh()
    {
        _sky = SunSky.Of(_now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local);
        _words = SunWords.Of(Strings.Current, _sky, TimeZoneInfo.Local);
        Show(SunCard.Sheet(_words, _sky.Pass is not null), string.Join('\n', new[] { _words.Answer[0], _words.LineWithTime.Count > 0 ? _words.LineWithTime[0] : string.Empty }.Where(line => line.Length > 0)));
    }

    /// <summary>[S-21252] The path over the axis: its two ends in words, the noon with its time where there is room.</summary>
    private void Draw(AnswerGraph graph)
    {
        if (_sky is not { Pass: { } pass } sky || _words is not { } words)
        {
            return;
        }

        Path(graph, sky, pass);
        var noon = pass.ShareOf(sky.Noon.At) * graph.Width;
        graph.Axis(
        [
            new AnswerLabel(graph.Inset, SunWords.Name(Strings.Current, SunEventKind.Sunrise), AnswerAnchor.Start, Held: true),
            new AnswerLabel(graph.Width - graph.Inset, SunWords.Name(Strings.Current, SunEventKind.Sunset), AnswerAnchor.End, Held: true),
            .. graph.Width >= SunCard.NoonFrom ? (AnswerLabel[])[new AnswerLabel(noon, words.Noon)] : [],
        ]);
    }

    /// <summary>[S-21252] A tile's path on the card's foot, with no axis: a graph whose axis would stand under it.</summary>
    private FrameworkElement Foot(double width, double height)
    {
        var graph = new AnswerGraph(width, height + AnswerAxis.Band, 0, Face.Measured);
        if (_sky is { Pass: { } pass } sky)
        {
            Path(graph, sky, pass);
        }

        return graph;
    }

    /// <summary>[S-21252] What has passed of the day in the accent over its wash, a dot at now, the rest quiet; before the day all of it is.</summary>
    private void Path(AnswerGraph graph, SunSky sky, SkySpan pass)
    {
        var now = sky.Light ? Math.Clamp(pass.ShareOf(sky.Now), 0, 1) : 0;
        graph.Line(Points(graph, pass, now, 1), ColourRole.TextTertiary);
        if (!sky.Light)
        {
            return;
        }

        var passed = Points(graph, pass, 0, now);
        graph.Wash(passed, ColourRole.Accent);
        graph.Line(passed, ColourRole.Accent);
        graph.Dot(passed[^1].X, passed[^1].Y, ColourRole.Accent);
    }

    private ChartPoint[] Points(AnswerGraph graph, SkySpan pass, double from, double to)
    {
        var room = SkyTrack.Rise(graph.Width, graph.Foot - FamilySpace.S2);
        return [.. SkyTrack.Points(pass, at => SunSky.Altitude(at, _config.EffectiveLatitude, _config.EffectiveLongitude), SunSky.Horizon, from, to)
            .Select(p => new ChartPoint(p.X * graph.Width, graph.Foot - (p.Y * room)))];
    }
}
