using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Widgets.Meters;

/// <summary>What a meter's source may ask of its widget's <see cref="MeterFeed"/>.</summary>
public interface IMeterFeed
{
    /// <summary>[S-1167] [S-2510] Read now rather than at the next tick (a Refresh command).</summary>
    void SampleNow();

    /// <summary>[S-24835] What a metric on the card is read from came in, after the reading it stands under: say the card again.</summary>
    void MetricsRead();

    /// <summary>
    /// [S-433] [S-1940] The thing measured is not there (no adapter at the chosen place), with why, or is
    /// back (null): the meter is drawn absent, the reason on hover, and its series ignored meanwhile.
    /// </summary>
    void SetAbsent(string? reason);
}

/// <summary>
/// [S-1762] [S-17862] One meter kind's reading, non-visual: which series it shows, how a reading is coloured, written and
/// mapped to the item base's items. Its widget's own view watches it through a <see cref="MeterFeed"/> and fills the bases
/// (the item base's items, their graph, the gauge base); nothing here lays anything out. Each kind lives in its own
/// project (<c>&lt;Kind&gt;Meter.cs</c>).
/// <para>
/// [S-2500] A source reads nothing: the readings and their history come from the system hub's series
/// (<see cref="Series"/>), which every meter of the same series shares.
/// </para>
/// </summary>
public abstract class MeterSource
{
    protected const string Scope = "meter";

    public abstract WidgetId Kind { get; }

    /// <summary>[S-1124] What the top of the chart stands for.</summary>
    public virtual ChartScale Scale => ChartScale.Share;

    /// <summary>[S-6751] Whether the series counts bytes (a rate of them): a Detailed chart's grid steps are then counted in binary units.</summary>
    public virtual bool CountsBytes => false;

#if DEBUG
    /// <summary>
    /// [S-1940] Debug renders: the reading <c>--state unavailable</c> shows where the measured thing can be
    /// missing from the machine (a battery), or null for a kind that is always there.
    /// </summary>
    public virtual MeterReading? AbsentReading => null;

    /// <summary>[S-1917] Debug renders: a share is made up ("caution", "critical"), after the source let its watches go; what else the kind says of it is to agree with it.</summary>
    public virtual void MakeUp(double share)
    {
    }

    /// <summary>
    /// [S-1917] Debug renders: states a kind makes up whole, by name: the reading and the points before it, the newest last
    /// (the first samples of a start, a rate at its widest); none by default.
    /// </summary>
    public virtual IReadOnlyDictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)> Made
        => new Dictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)>();
#endif

    /// <summary>What the meter shows before its series has a reading (a probe still out).</summary>
    public virtual MeterReading Waiting => new(null, "--", false);

    /// <summary>[S-1123] The colour a reading deserves. Never applied to the reading's own text.</summary>
    public virtual MeterPressure PressureOf(MeterReading reading) => MeterPressure.Normal;

    /// <summary>
    /// [S-18662] The gauge's segments: the same thresholds as <see cref="PressureOf"/> (<see cref="MeterPressures.Sections"/>),
    /// so the gauge's arc takes the colour the item's bar has; none (the plain track, the arc in the kind's own role) by default.
    /// </summary>
    public virtual IReadOnlyList<GaugeSegment> Sections => [];

    /// <summary>[S-2001] What a click on the card opens for this config (Task Manager, a Settings page); null for nothing.</summary>
    public virtual CardOpen? Opens(WidgetConfig config) => null;

    /// <summary>
    /// [S-2504] [S-2513] The hub series this config shows: the one the state asks the hub for, so
    /// the history is there from app start. A different one is a different history.
    /// </summary>
    public SeriesInterest Series(WidgetConfig config) => SystemInterests.For(config, SystemDrive.Root).Series[0];

    /// <summary>Take a new config (it is already the right kind): a title, a drive.</summary>
    public virtual void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
    }

    /// <summary>
    /// [S-2504] Watch what the kind needs besides its series (the GPU's adapters, for its name and
    /// whether it is there), with the meter's series; never calls back from inside this call. Let go in
    /// <see cref="Unwatch"/>.
    /// </summary>
    public virtual void Watch(ISystemFeeds hub, IMeterFeed host)
    {
    }

    /// <summary>Let go of what <see cref="Watch"/> held. Safe twice.</summary>
    public virtual void Unwatch()
    {
    }

    /// <summary>[S-24068] What a desktop icon of this config stands for ("Show as desktop icon" in the card's menu); null: no icon has it.</summary>
    public virtual DeskThing? Icon(WidgetConfig config) => null;

    /// <summary>[S-1167] Commands for the card's right-click menu (Refresh, Open in Explorer); read each time it opens.</summary>
    public virtual IReadOnlyList<WidgetAction> ContextActions(IMeterFeed host) => [];

    /// <summary>
    /// [S-11910] [S-11906] The view-links topic of a moment pointed at on a history chart, named by the kind
    /// that takes part (<c>LinkTopics.HoveredInstant</c>), or null for none: a history atom publishes the moment under the pointer and marks the moment pointed at elsewhere; a reading
    /// atom shows its value at a moment pointed at on a chart of its own subject ([S-11912]).
    /// </summary>
    public virtual LinkTopic<InstantLink>? Instant => null;

    /// <summary>
    /// [S-11953] [S-11906] The view-links topic of a drive pointed at, named by the kind that is about one drive
    /// (<c>LinkTopics.HoveredDrive</c>), or null for none: the card publishes its drive (<see cref="DriveOf"/>) while
    /// the pointer is on it.
    /// </summary>
    public virtual LinkTopic<DriveLink>? Drive => null;

    /// <summary>[S-11952] The drive this config is about, or null (every drive together, a kind about no drive).</summary>
    public virtual DriveLink? DriveOf(WidgetConfig config) => null;

    /// <summary>
    /// [S-11912] One point of the series as the reading writes it ("32%", "1.2 MB/s"), for a reading standing
    /// at a moment of its history; null when the point says nothing (the kind's own reading then stays).
    /// </summary>
    public virtual string? ValueAt(SeriesPoint point)
        => Scale.FollowsWindow || !double.IsFinite(point.First) ? null : Formatting.Percent(Math.Clamp(point.First, 0, 1));

    /// <summary>
    /// [S-17721] What one point of the series is to the reading: its first value by default (a load, a rate); a kind
    /// that reads another of the point's values takes that (an upload the second, a total both together). Not finite is a gap.
    /// </summary>
    public virtual double GraphValue(SeriesPoint point) => point.First;

    /// <summary>[S-20964] How many spans the kind says something of, all out of its one hub series: one, or a direction each (read and write).</summary>
    public virtual int SpanCount => 1;

    /// <summary>[S-20957] A value under it is the thing at rest.</summary>
    public virtual double AtRest => CountsBytes ? MeterWords.AtRest : 0;

    /// <summary>[S-20964] A point's value in span <paramref name="index"/> (a disk's read is its first value without its second); not finite is a gap.</summary>
    public virtual double SpanValue(SeriesPoint point, int index) => GraphValue(point);

    /// <summary>[S-20964] A value of its series as a figure: a rate, a share; what it stands at at a moment pointed at.</summary>
    public virtual MeterWord Figure(double value) => CountsBytes ? MeterWords.RateFigure(value) : MeterWord.Of(Formatting.Percent(Math.Clamp(value, 0, 1)));

    /// <summary>[S-20964] Its name, then its shorter wordings.</summary>
    public virtual IReadOnlyList<string> Titles => [ReadingTitle];

    /// <summary>[S-20964] What was read, as facts. The feed adds the figure's colour, and the title, legend and tooltip where they are left out.</summary>
    public virtual MeterFacts Say(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return new MeterFacts(Titles[0], MeterWord.Of(told.Reading.Primary));
    }

    /// <summary>[S-24835] One of the metrics its config offers (<see cref="MeterConfig.Offered"/>), as that metric's own widget says it; null: nothing is read yet.</summary>
    public virtual FactCard? Metric(MeterTold told, string key) => null;

    /// <summary>[S-20964] The facts without a reading: "--" and why, or that it is being read.</summary>
    public virtual MeterFacts SayMissing(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return new MeterFacts(Titles[0], new MeterWord("--")) { Contexts = [told.Reading.Reason ?? Str.Readings_Waiting.Text()], Bare = true };
    }

    /// <summary>
    /// [S-18900] The reading's name: the kind's own label.
    /// </summary>
    public virtual string ReadingName => ModuleCatalog.Of(Kind).Label.Text();

    /// <summary>
    /// [S-18900] The one thing the reading is about where its kind reads one chosen thing among several (the disk's drive "C:",
    /// a chosen network adapter, a ping's host, a GPU where the PC has more than one); null where there is only one such thing.
    /// </summary>
    public virtual string? Thing => null;

    /// <summary>[S-18900] The item's title and the gauge's name line (WR-77): <see cref="ReadingName"/>, <see cref="Thing"/> in brackets after it.</summary>
    public string ReadingTitle => ReadingTexts.Title(ReadingName, Thing);
}
