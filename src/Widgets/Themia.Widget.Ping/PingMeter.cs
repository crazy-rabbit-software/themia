using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Ping;

namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-1170] One host's round-trip time as the meters' facts: is the connection up, and is it quick.
/// <para>
/// [S-2508] The probes are the hub's prober for this host, shared with every other ping widget aimed at it: one probe out at a time,
/// and a late answer from a host the user has since changed belongs to the old host's prober, never this card.
/// </para>
/// </summary>
internal sealed partial class PingMeter : MeterSource
{
    private SeriesInterest? _series;
    private string _host = string.Empty;

    public override WidgetId Kind => new("ping");

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => PingModule.Opens;

    /// <summary>[S-18906] The host it asks in the card's title, "Ping (1.1.1.1)" (WR-77).</summary>
    public override string? Thing => _host;

    /// <summary>A point is the answer's latency; a probe not answered is a gap.</summary>
    public override double SpanValue(SeriesPoint point, int index) => point.Answer ?? double.NaN;

    public override MeterWord Figure(double value) => double.IsFinite(value) ? Written(Formatting.Latency(value)) : new MeterWord("--");

    /// <summary>
    /// A latency held at three digits and its unit: an answer of 9 ms and one of 1.2 s are laid alike. Where no unit stands it is in
    /// milliseconds, so seconds keep theirs ("1.2s"): the slowest answer never reads as the quickest.
    /// </summary>
    private static MeterWord Written(string latency)
    {
        var (word, milliseconds) = (MeterWord.Of(latency), MeterWord.Of(Formatting.Latency(888)).Unit);
        return word with { Held = "888", HeldUnit = milliseconds, Least = word.Unit.Length > 0 && word.Unit != milliseconds ? word.Value + word.Unit.Trim() : null };
    }

    /// <summary>[S-11912] "--" for a probe not answered.</summary>
    public override string? ValueAt(SeriesPoint point) => point.Answer is { } ms && double.IsFinite(ms) ? Formatting.Latency(ms) : "--";

    public override MeterPressure PressureOf(MeterReading reading) => PingStats.Pressure(StatusOf(reading));

    /// <summary>[S-1174] Refresh: probe now, unless one is already out, which is the answer coming.</summary>
    public override IReadOnlyList<WidgetAction> ContextActions(IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return [new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), host.SampleNow)];
    }

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(config);
        _host = config is IPingHost ping ? PingHosts.Effective(ping) : string.Empty;
        _series = Series(config);
    }

    public override MeterFacts Say(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return Answered(told);
    }

    /// <summary>[S-21386] No answer is a state of its own, the graph and the rows still there; before the first probe is back nothing is.</summary>
    public override MeterFacts SayMissing(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return StatusOf(told.Reading) == PingStatus.Offline
            ? Answered(told)
            : base.SayMissing(told) with { ShortTitles = Brief(told.Locale), Contexts = [Strings.Get(told.Locale, Str.Readings_Waiting)] };
    }

    /// <summary>[S-21386] The facts of the newest answer or of none, what its span did and what the probes say.</summary>
    /// <param name="missed">The parts of the span asked in vain ([S-21387]).</param>
    internal static MeterFacts Say(Locale locale, string title, MeterReading reading, MeterSpan span, PingHour hour, IReadOnlyList<bool> missed, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(span);
        ArgumentNullException.ThrowIfNull(hour);
        var silent = StatusOf(reading) == PingStatus.Offline;
        var facts = new MeterFacts(title, silent ? new MeterWord("--") : Written(reading.Primary))
        {
            ShortTitles = Brief(locale),
            Rows = PingWords.Rows(locale, hour),
        };

        // Beside "--" the line says what it is before for how long.
        var offline = PingStr.Ping_Offline.Text(locale);
        facts = silent
            ? facts with { Role = ColourRole.Critical, State = offline, Lead = [new MeterWord(offline)], Contexts = PingWords.Silent(locale, hour), SmallContexts = [PingWords.Silent(locale, hour)[0], offline] }
            : facts with { Contexts = PingWords.Context(locale, hour), SmallContexts = PingWords.Loss(locale, hour) is { } lost ? [lost] : [] };
        if (span.HasReadings || missed.Contains(true))
        {
            facts = facts with { Plot = new MeterPlot(span) { Floor = 1, Missed = missed } };
        }

        if (!span.HasReadings)
        {
            return facts;
        }

        var slowest = PingWords.Slowest(locale, span.Highest);
        return facts with
        {
            Asides = MeterWords.During(locale, span, slowest),
            LegendEnds = MeterWords.LegendEnds(locale, span, slowest, now),
        };
    }

    /// <summary>"Ping" where the host has no room.</summary>
    private static IReadOnlyList<string> Brief(Locale locale) => [PingStr.Widget_Ping_Label.Text(locale)];

    /// <summary>[S-21381] The facts over every probe held: a mean over parts of the span no longer says the losses, the jitter and a silence.</summary>
    private MeterFacts Answered(MeterTold told)
    {
        var (points, added) = told.Held;
        var period = SystemCadence.PeriodSeconds(SystemSource.Ping);
        var hour = PingHour.Read(points, MeterTiming.Points(told.Span.Seconds, period), TimeSpan.FromSeconds(period));
        return Say(told.Locale, ReadingTitle, told.Reading, told.Span, hour, told.Span.Missed(points, added), told.Now);
    }

    /// <summary>
    /// [S-1170] Online when the last probe was answered; Offline when it was not (an unanswered probe still carries its baseline
    /// fraction, [S-1172]); Checking before the first one is back.
    /// </summary>
    internal static PingStatus StatusOf(MeterReading reading)
        => reading.Available ? PingStatus.Online
            : reading.Fraction is not null ? PingStatus.Offline
            : PingStatus.Checking;
}
