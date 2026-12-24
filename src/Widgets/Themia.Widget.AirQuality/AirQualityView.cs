using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.AirQuality;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21230] [S-21238] The air at a place: what it is like, how long that holds and what follows (<see cref="AirOutlook"/>), in the
/// weather group's one card (<see cref="AnswerView"/>, <see cref="AirSheet"/>). Two answers: the reading, and the place's air hours,
/// which the sentence, the peak, the days and the curve come from; without them the card says the reading alone.
/// </summary>
internal sealed partial class AirQualityView : AnswerView
{
    /// <summary>How strong the wash under the quiet line is, of the family's: as the weather beside it.</summary>
    private const double Faint = 0.375;

    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private readonly SkyFeed<AirHoursInterest, AirHours> _hours;
    private AirQualityConfig _config = new();
    private AirOutlook? _air;
    private bool _old;

    /// <summary>The moment the coming hours are counted from: now, or the sample moment in a picture.</summary>
    private Func<DateTimeOffset> _clock = () => DateTimeOffset.Now;

    public AirQualityView(IWidgetHost host)
        : base(host, static () => AirQualityStr.Online_Air_Label.Text())
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Air, host.Weather.Show),
            () => _config.Interest(),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.AirHours, host.Weather.Show),
            () => _config.HoursInterest(OnlineCadence.Air(UpdateCadence.Current)),
            Render);
        Face.Graph = Draw;
        Face.MarkLine = Marks;
        Face.TileFoot = Foot;
    }

    /// <summary>[S-21187] What a card with nothing to say is about: "Air quality", "Air".</summary>
    protected override IReadOnlyList<string> Subject => [AirQualityStr.Online_Air_Label.Text(), AirQualityStr.Online_Air_Short.Text()];

    /// <summary>[S-730] Refresh: the network now, both answers.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        _hours.Attach(ticker, TimeSpan.FromMinutes(1));
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = Own(config);
        _hours.Reload();
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
        _hours.Detach();
    }

    private static AirQualityConfig Own(WidgetConfig config) => config as AirQualityConfig ?? new AirQualityConfig();

    private void Refresh()
    {
        _feed.Refresh();
        _hours.Refresh();
    }

    private void Render()
    {
        var scale = AirQualityRules.Resolve(_config.Scale, _config.Latitude, _config.Longitude);
        if (_feed.Held is not { Value: { } reading } held || AirQualityRules.Index(reading, scale) is not { } index)
        {
            // [S-6734] An answer without this index is one with nothing in it.
            _air = null;
            ShowNothing(_feed.Held is null ? _feed.Status : FetchStatus.Empty, AirQualityModule.Glyph, Refresh);
            return;
        }

        _air = AirOutlook.Of(scale, index, _hours.Held?.Value, _clock(), TimeZoneInfo.Local);
        var problems = OnlineParts.Problems(held);
        var stale = problems.Count > 0 ? AnswerSay.From(Strings.Current, TimeOnly.FromDateTime(held.At.ToLocalTime().DateTime)) : null;
        _old = stale is not null;
        var name = AirQualityStr.Online_Air_Label.Text();
        var said = AirText.Reading(AirText.Band(scale, _air.Band), AirText.Index(index));
        Show(AirSheet.Of(_air, reading, stale), string.Join('\n', [name, said, AirText.IndexName(scale), .. problems]));
    }

    // ---- what only the air draws ------------------------------------------------------------------------

    /// <summary>[S-21236] The coming hours: the quiet curve over its wash, a dot at now, the hairline where the fine bands end with the word for what begins there, a tick at each midnight named.</summary>
    private void Draw(AnswerGraph graph)
    {
        if (_air is not { } air || AirCurve.Of(air.Scale, air.Hours, graph.Width, graph.Foot) is not { } curve)
        {
            return;
        }

        var word = AirText.Short(air.Scale, AirBand.Third);
        var named = curve.WordAt(graph.Inset, Face.Measured(word, AnswerType.Caption));
        if (named is not null)
        {
            graph.Rule(curve.Limit);
        }

        // The wash runs on to the card's edge beside the dot: a strip left bare there read as a seam.
        graph.Wash([new(0, curve.Now.Y), .. curve.Line], AirCurve.Course, Faint);
        foreach (var stretch in curve.Stretches)
        {
            graph.Line(stretch.Spots, stretch.Role);
        }

        graph.Dot(curve.Now.X, curve.Now.Y, ColourRole.Accent);

        if (named is { } at)
        {
            graph.Words(word, at.Side == AnswerAnchor.Start ? 0 : graph.Width, at.Top, ColourRole.TextTertiary, at.Side);
        }

        var (labels, ticks) = curve.Axis(AnswerSay.Now(Strings.Current), day => LocaleFormat.WeekdayName(Strings.Current, day, NameWidth.Short), Face.Measured, graph.Inset);
        foreach (var x in ticks)
        {
            graph.Tick(x);
        }

        graph.Axis(labels);
    }

    /// <summary>[S-21237] The six bands, the current one lit.</summary>
    private Canvas Marks(double width, double height)
    {
        var marks = new Canvas { Width = width, Height = height, FlowDirection = FlowDirection.LeftToRight };
        if (_air is { } air)
        {
            foreach (var (x, wide, lit) in AirMarks.Of(air.Band, width))
            {
                var radius = FamilyShape.Round(wide, AirMarks.Height);
                var mark = new Rectangle { Width = wide, Height = AirMarks.Height, RadiusX = radius, RadiusY = radius, Fill = Family.Brush(lit ?? ColourRole.Track) };
                Canvas.SetLeft(mark, x);
                Canvas.SetTop(mark, (height - AirMarks.Height) / 2);
                marks.Children.Add(mark);
            }
        }

        return marks;
    }

    /// <summary>[S-21237] A tile's foot: the index at the left, its band's marks at the right.</summary>
    private Grid Foot(double width, double height)
    {
        var foot = new Grid { Width = width, Height = height };
        if (_air is { } air)
        {
            foot.Children.Add(AnswerWords.Of(AirText.Index(air.Index), AnswerType.CaptionStrong, AirSheet.IndexRole(_old)));
            var marks = Marks(AirSheet.TileMarks, height);
            marks.HorizontalAlignment = HorizontalAlignment.Right;
            foot.Children.Add(marks);
        }

        return foot;
    }
}
