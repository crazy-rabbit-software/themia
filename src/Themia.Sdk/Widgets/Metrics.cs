using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-14603] What a single metric draws beside its value (owner, 2026-11-20: "you should also have the option to show
/// trendlines as well or just the trend with arrows"): nothing, or an arrow before the value (up, down or flat against the
/// reading before; the value block's arrow, [S-19405]). Its trend line is a style now, the graph behind or below its item
/// ([S-19400]): an existing look option became the style, never a second setting. A widget's setting, None by default; a
/// stored name this build has not (the removed Line) is read as unknown and repaired loudly on load.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<MetricTrend>))]
public enum MetricTrend
{
    None,
    Arrow,
}

/// <summary>
/// [S-19400] [S-19401] A single metric's style (owner, 2026-12-14, WR-89: "Yes, move them"): its one item in an item base, the
/// thin row by default (it looks like the 30-tall row it was), the row, the tile, the row with its graph behind or below it
/// (a metric with a series only) or the gauge (a metric whose reading is a share or a stated range only,
/// <see cref="MetricKind.Gauge"/>). Default first; an unknown stored name is repaired to it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<MetricStyle>))]
public enum MetricStyle
{
    ThinRow,
    Row,
    Tile,
    GraphBehind,
    GraphBelow,
    Gauge,
}

/// <summary>[S-14603] Which way a metric went since the reading before.</summary>
public enum TrendDirection
{
    Flat,
    Up,
    Down,
}

/// <summary>
/// [S-14603] What history a metric has, so what it can draw: none (a text, a constant or a time), its readings only (the last
/// two the widget saw: an arrow), or a series (the hub's charted series, the service's hours: an arrow and the graph styles).
/// </summary>
public enum MetricHistory
{
    None,
    Readings,
    Series,
}

/// <summary>
/// [S-19401] One metric as drawn: its text with its unit ("1,013 hPa"; <see cref="MetricRules.Default"/> without a
/// reading), the number a trend compares (null for a text: an address, a name), and whether it can be read now (the
/// value drawn unavailable when not).
/// </summary>
public readonly record struct MetricValue(string Text, double? Number = null, bool Available = true)
{
    /// <summary>[S-14602] No reading: "--", unavailable.</summary>
    public static MetricValue Unread { get; } = new(MetricRules.Default, null, false);
}

/// <summary>
/// [S-19401] What one read of a single-metric widget puts on its item: the value, the reading it belongs to (a new stamp is
/// a new reading, so a redraw of the same one is never a move), the direction where the source knows it (this hour against
/// the last), the history a graph style draws, the problems its status glyph says (a stale reading) and why there is no
/// value (the item's subtitle).
/// </summary>
public sealed record MetricShown(MetricValue Value)
{
    /// <summary>[S-14603] Which reading this is: the same stamp twice is one reading drawn again.</summary>
    public long Reading { get; init; }

    /// <summary>[S-14603] Which way it went, where the source knows (this hour against the last); null: against the widget's own last reading.</summary>
    public TrendDirection? Direction { get; init; }

    /// <summary>[S-14603] The metric's history, oldest first, for its graph (null: none; a gap is null).</summary>
    public IReadOnlyList<double?>? Series { get; init; }

    /// <summary>[S-14602] The status glyph's problems (a reading kept through a failed refresh).</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];

    /// <summary>[S-14602] Why there is no value: the item's subtitle under (a thin row: after) its name.</summary>
    public string? Why { get; init; }

    /// <summary>
    /// [S-19844] What the reading says besides its value, where its family has more to say than a figure (the rain's intensity and
    /// chance): the item's subtitle while there is a reading, in the place why stands without one; null: none.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// [S-19846] The title the tile draws in place of <see cref="Name"/> where the read's own is too long for its 110 (the rain's
    /// "Stops in 30 min" for "Rain stops in 30 min"); null: the name. The tile draws no detail ([S-19844]).
    /// </summary>
    public string? TileName { get; init; }

    /// <summary>[S-14604] The reading's own name where its source says it more exactly ("Full in" while charging); null: the kind's.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// [S-19402] Where the reading stands on its gauge's arc, 0..1, where its family knows it better than its number on the
    /// kind's range (a drive's share of its size, the air index's place on its bands); null: by the number.
    /// </summary>
    public double? Share { get; init; }

    /// <summary>
    /// [S-19402] The figure its gauge writes where the value's text says more than the arc's colours do (the air index's and
    /// the UV's band word after their number: the segment says it); null: the value's text.
    /// </summary>
    public string? GaugeValue { get; init; }

    /// <summary>
    /// [S-14711] How many points the graph's span holds (its kind's graph and the config's span, [S-14710]): a history still
    /// filling grows in from the right on that many slots; null for the default (<see cref="MetricRules.LinePoints"/>).
    /// </summary>
    public int? Slots { get; init; }

    /// <summary>[S-14711] How many points the series ever added (the newest's absolute position): a fold stays fixed as points arrive; 0 when unknown.</summary>
    public long Added { get; init; }
}

/// <summary>
/// [S-19402] A single metric's gauge (the gauge base, [S-17860]): the range its reading's number stands on (<see cref="Low"/> at
/// the arc's start, <see cref="High"/> at its end), the coloured segments where its kind has levels (always shown, the value in
/// its segment's colour, [S-18660]) and its widest value. Only a kind whose reading is a share or a stated range has one.
/// </summary>
public sealed record MetricGauge(double Low, double High, ReadoutText Widest)
{
    /// <summary>[S-18660] The arc's segments, as shares 0..1; none for a plain arc.</summary>
    public IReadOnlyList<GaugeSegment> Segments { get; init; } = [];

    /// <summary>
    /// [S-18660] The critical section every gauge shows where its kind has no bad end of its own (WR-37, owner 2026-12-14: "a
    /// critical section like the last 5% or so. same for other metrics"): its last 5 %, the rest plain.
    /// </summary>
    public static IReadOnlyList<GaugeSegment> LastFive { get; } = [new(0, 0.95), new(0.95, 1, ColourRole.Critical)];

    /// <summary>[S-18660] A share that is bad when it runs low (a drive's free space, a battery's health): the usage sections mirrored.</summary>
    public static IReadOnlyList<GaugeSegment> LowEnd { get; } =
        [.. MeterPressures.Sections(PressureScale.Usage).Reverse().Select(s => new GaugeSegment(1 - s.To, 1 - s.From, s.Role))];

    /// <summary>A percentage's gauge: 0..100, its widest "100 %", its last 5 % critical (humidity, cloud cover).</summary>
    public static MetricGauge Percent { get; } = new(0, 100, new("100", "%")) { Segments = LastFive };

    /// <summary>A fraction read as a percentage that is bad at its high end (a ping's loss): 0..1, its last 5 % critical.</summary>
    public static MetricGauge Fraction { get; } = new(0, 1, new("100", "%")) { Segments = LastFive };

    /// <summary>A fraction read as a percentage that is bad at its low end (a battery's health): 0..1, the usage sections mirrored.</summary>
    public static MetricGauge Health { get; } = new(0, 1, new("100", "%")) { Segments = LowEnd };

    /// <summary>
    /// [S-5105] The UV index on 0..12, the WHO levels its segments (<see cref="AirQualityRules.Uv"/>): low plain, moderate and
    /// high Caution (3..8), very high and extreme Critical (8 on).
    /// </summary>
    public static MetricGauge Uv { get; } = new(0, 12, new("12.0"))
    {
        Segments = [new(0, 3 / 12.0), new(3 / 12.0, 8 / 12.0, ColourRole.Caution), new(8 / 12.0, 1, ColourRole.Critical)],
    };

    /// <summary>
    /// [S-5109] The air quality index on its six bands, equal on the arc (its share the family's, <see cref="AirQualityRules.ScalePosition"/>):
    /// the first two plain, the next two Caution, the last two Critical (<see cref="AirQualityRules.Tone(AirBand)"/>).
    /// </summary>
    public static MetricGauge AirIndex { get; } = new(0, 1, new("500"))
    {
        Segments = [new(0, 2 / 6.0), new(2 / 6.0, 4 / 6.0, ColourRole.Caution), new(4 / 6.0, 1, ColourRole.Critical)],
    };

    /// <summary>
    /// A drive's used or free space on its size (its share the family's): <paramref name="used"/>, the usage sections every usage
    /// gauge has (<see cref="MeterPressures.Sections"/>, 70 and 90 %); free, the same sections mirrored (under 30 and 10 % free).
    /// </summary>
    public static MetricGauge Drive(bool used) => new(0, 1, MetricRules.WidestValue)
    {
        Segments = used ? MeterPressures.Sections(PressureScale.Usage) : LowEnd,
    };
}

/// <summary>
/// [S-14706] What a click on a single metric opens (owner, 2026-11-20: "they should open the datasource when clicked /
/// page that shows that metric"), declared on its kind (<see cref="MetricKind.Opens"/>): the target for a card's config
/// (null: nothing now, a place not set) and the card menu's line that opens it ("Open Task Manager", "Open on MSN Weather").
/// </summary>
public sealed record MetricOpen(LocalText Label, Func<WidgetConfig, CardOpen?> Target);

/// <summary>
/// [S-14706] The targets the single metrics' families open, each the one their family's own widgets open ([S-2006],
/// [S-2011], [S-2019], [S-2023], [S-2032]): Task Manager (the processor, the memory, the graphics), Settings' Network &amp;
/// internet (the network, the ping), Settings' Power &amp; battery (the battery), MSN Weather's forecast for the card's
/// place (the weather, the air), the drive in File Explorer (a drive's facts).
/// </summary>
public static class MetricOpens
{
    /// <summary>[S-2011] Task Manager.</summary>
    public static MetricOpen TaskManager { get; } = new(Str.Metric_Open_TaskManager.Local(), _ => CardOpen.TaskManager);

    /// <summary>[S-2019] Settings' Network &amp; internet.</summary>
    public static MetricOpen Network { get; } = new(Str.Metric_Open_Network.Local(), _ => CardOpen.Settings("network-status"));

    /// <summary>[S-2023] Settings' Power &amp; battery.</summary>
    public static MetricOpen Battery { get; } = new(Str.Metric_Open_Battery.Local(), _ => CardOpen.Settings("batterysaver"));

    /// <summary>[S-2006] MSN Weather's forecast for the card's place, in the language's market and the unit shown; no place, nothing.</summary>
    public static MetricOpen Weather { get; } = new(Str.Metric_Open_Weather.Local(),
        config => config is WeatherConfig weather ? WeatherPages.Forecast(weather, RegionFormat.Current.Temperature, Strings.Current) : null);

    /// <summary>[S-2032] The card's drive in File Explorer (the system drive while none is chosen), as the Drive widget opens it.</summary>
    public static MetricOpen Drive { get; } = new(Str.Metric_Open_Drive.Local(),
        config => config is IDriveChoice drive ? CardOpen.Place(DiskRules.Root(drive.Drive) ?? DiskRules.Root(SystemDrive.Root)) : null);
}

/// <summary>[S-14603] A config whose metric can draw an arrow: the setting and what the kind's history allows.</summary>
public interface IMetricTrend
{
    /// <summary>[S-14603] The trend it draws (None, Arrow).</summary>
    MetricTrend Trend { get; set; }

    /// <summary>[S-14603] What history its kind's metric has: which trends are offered.</summary>
    [JsonIgnore]
    MetricHistory History { get; }
}

/// <summary>
/// [S-19400] [S-19401] A single metric's config: its kind and its <see cref="MetricStyle"/>, which is its Style picker
/// (<see cref="IStyled"/>: the kind's styles, <see cref="MetricRules.Styles"/>) and the item base it draws in. Its base is folded
/// into that picker as the stock's is ([S-18686]): <see cref="IItemBase.OffersBase"/> false, so no second line called Style.
/// </summary>
public interface IMetricStyle : IStyled, IItemBase
{
    /// <summary>[S-19400] The style it draws in; the thin row by default.</summary>
    MetricStyle Style { get; set; }

    /// <summary>The kind it is: its glyph, its name, its history and its gauge.</summary>
    [JsonIgnore]
    MetricKind Kind { get; }

    IReadOnlyList<StyleOption> IStyled.Styles => MetricRules.Styles(Kind);

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MetricStyle)value;
    }

    /// <summary>[S-19400] The base its style draws in (a graph keeps the row item; the gauge none: the row's).</summary>
    ItemBase IItemBase.Base
    {
        get => MetricRules.Base(Style) ?? ItemBase.Row;
        set => Style = value switch
        {
            ItemBase.Thin => MetricStyle.ThinRow,
            ItemBase.Tile => MetricStyle.Tile,
            _ => MetricStyle.Row,
        };
    }

    ItemBase? IItemBase.OnBase => MetricRules.Base(Style);

    bool IItemBase.OffersBase => false;

    ReadoutText? ITileValue.TileWidest(Locale locale) => MetricRules.TileWidest(Kind, locale);
}

/// <summary>
/// [S-14602]..[S-14605] [S-19400]..[S-19404] The single-metric widget's rules, pure, one for every one-reading widget (owner,
/// 2026-11-20: "use the same base component for all of them"; 2026-12-14, WR-89: "Yes, move them"): every single metric is one
/// item of the item bases. Its styles (<see cref="Styles"/>), its sizing, its base's own (<see cref="Sizing"/>), and its read
/// mapped to the base's records (<see cref="Item"/>, <see cref="Graph"/>, <see cref="Gauge"/>); the default without a reading,
/// the trends a history allows and the arrow's direction.
/// </summary>
public static class MetricRules
{
    /// <summary>[S-14602] The value without a reading.</summary>
    public const string Default = "--";

    /// <summary>[S-14603] The points a graph draws where its kind's graph states no span: the newest of its history.</summary>
    public const int LinePoints = 24;

    /// <summary>
    /// [S-19401] A metric's item: the readings' item (<see cref="ItemShape.Device"/>: the lead, the title, the subtitle, the value
    /// block) with no bar, its columns its own (the stock's, <c>StockLayout.Shape</c>).
    /// </summary>
    public static ItemShape Shape { get; } = ItemShape.Device with { Bar = false, Even = false };

    /// <summary>[S-19403] [S-18649] The widest value a metric's item states where its kind's gauge names none: three figures and a decimal over a two-letter unit, which a tile holds at its smallest step (WR-51); a wider reading is cut with its ellipsis.</summary>
    public static ReadoutText WidestValue { get; } = new("888.8", "GB");

    /// <summary>
    /// [S-19403] The widest value <paramref name="kind"/> states in <paramref name="locale"/> (the language shown where none is
    /// given): its own as its family writes it (<see cref="MetricKind.Widest"/>), else its gauge's, else <see cref="WidestValue"/>.
    /// </summary>
    public static ReadoutText Widest(MetricKind kind, Locale? locale = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return kind.Widest is { } own ? ReadoutRules.Split(own(locale ?? Strings.Current)) : kind.Gauge?.Widest ?? WidestValue;
    }

    /// <summary>
    /// [S-18649] The tile's widest value, its one value size (WR-51): the kind's own (<see cref="Widest"/>), but a long value's
    /// the one every metric states (<see cref="MetricKind.Long"/>: drawn at the default size and cut, WR-91).
    /// </summary>
    public static ReadoutText TileWidest(MetricKind kind, Locale? locale = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return kind.Long ? WidestValue : Widest(kind, locale);
    }

    /// <summary>
    /// [S-19403] The room <paramref name="kind"/>'s texts take on <paramref name="itemBase"/>'s one line or two, held whole
    /// (WR-10, WR-18): its name (or its longest title, [S-19845]) and, where it has none to show, its longest reason
    /// (<see cref="MetricKind.Reasons"/>), after the name on the thin row's one line (in its type, 8 apart), under it on the row's
    /// (Caption) with its longest detail; estimated in DIPs.
    /// </summary>
    public static double LineWidth(MetricKind kind, ItemBase itemBase, Locale? locale = null, bool reasons = true)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var language = locale ?? Strings.Current;

        // [S-19845] Its name or the longest title a read carries; its reasons, and on the row the longest detail with or without
        // them (a detail is drawn beside a reading; the thin row's one line carries none, [S-19844]).
        var name = kind.Titles(language).Prepend(kind.Name.Text(language)).Select(HeroFit.Ems).Max() * FamilyType.Body.FontSize;
        IEnumerable<string> details = itemBase == ItemBase.Thin ? [] : kind.Details(language);
        var reason = (reasons ? kind.Reasons(language) : []).Concat(details).Select(HeroFit.Ems).DefaultIfEmpty(0).Max();
        return itemBase == ItemBase.Thin
            ? Math.Ceiling(name + (reason > 0 ? FamilySpace.S2 + (reason * FamilyType.Body.FontSize) : 0))
            : Math.Ceiling(Math.Max(name, reason * FamilyType.Caption.FontSize));
    }

    /// <summary>
    /// [S-19400] The styles <paramref name="kind"/> offers, default first: Thin row, Row, Tile (every kind); Graph behind and Graph
    /// below where its history is a series (what offered the trend line, which became them); Gauge where its kind has one.
    /// </summary>
    public static IReadOnlyList<StyleOption> Styles(MetricKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return StylesOf.GetValue(kind, Offer);
    }

    // [S-6001] One list a kind, the same instance every time it is asked (the registry's discovery and the picker agree).
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MetricKind, IReadOnlyList<StyleOption>> StylesOf = [];

    private static IReadOnlyList<StyleOption> Offer(MetricKind kind)
    {
        var styles = new List<StyleOption>
        {
            BaseStyles.Thin(MetricStyle.ThinRow),
            BaseStyles.Row(MetricStyle.Row),
            BaseStyles.Tile(MetricStyle.Tile),
        };
        if (kind.History == MetricHistory.Series)
        {
            styles.Add(StyleOption.Of(MetricStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2));
            styles.Add(StyleOption.Of(MetricStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9));
        }

        if (kind.Gauge is not null)
        {
            styles.Add(BaseStyles.Gauge(MetricStyle.Gauge));
        }

        // [S-19841] Its default first, where it offers it: the picker's first is a new card's style.
        var first = styles.FindIndex(s => s.Value == (int)kind.DefaultStyle);
        if (first > 0)
        {
            var own = styles[first];
            styles.RemoveAt(first);
            styles.Insert(0, own);
        }

        return styles;
    }

    /// <summary>[S-19400] The style drawn: the stored one where its kind offers it, else its default, the picker's first (load repairs it loudly, [S-6004]).</summary>
    public static MetricStyle Effective(IMetricStyle config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var styles = Styles(config.Kind);
        return styles.Any(s => s.Value == (int)config.Style) ? config.Style : (MetricStyle)styles[0].Value;
    }

    /// <summary>[S-19400] The item base <paramref name="style"/> draws in: a graph style the row item's; the gauge none.</summary>
    public static ItemBase? Base(MetricStyle style) => style switch
    {
        MetricStyle.ThinRow => ItemBase.Thin,
        MetricStyle.Tile => ItemBase.Tile,
        MetricStyle.Gauge => null,
        _ => ItemBase.Row,
    };

    /// <summary>[S-19400] Where <paramref name="style"/>'s graph stands: behind the item, under it, or none.</summary>
    public static ItemGraphAt? GraphAt(MetricStyle style) => style switch
    {
        MetricStyle.GraphBehind => ItemGraphAt.Behind,
        MetricStyle.GraphBelow => ItemGraphAt.Under,
        _ => null,
    };

    /// <summary>
    /// [S-19403] The sizing of <paramref name="kind"/> in <paramref name="style"/> drawing <paramref name="trend"/>: its base's own,
    /// as every single item's (<see cref="BaseStyles.Sizing"/>: a thin row 30 and a row 60 tall, 220..520 wide, the tile 110 × 100
    /// scaled as one, the gauge's), its value block as wide as its widest value (the arrow's room in it where it draws one,
    /// [S-19405]), never narrower than its name with its widest value, nor its name and its longest reason with "--" (the two
    /// are never drawn at once), each whole (<see cref="LineWidth"/>, WR-10, WR-18); a graph style the row item's with the
    /// graph's (<see cref="ItemGraphs.Sizing"/>). Nothing of its own.
    /// </summary>
    public static WidgetSizing Sizing(MetricKind kind, MetricStyle style, MetricTrend trend)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var arrow = trend == MetricTrend.Arrow;
        var value = ItemLayout.ValueWidth(Widest(kind) with { Lead = arrow });
        var gauge = Gauge(kind);
        var on = Base(style);
        var line = on is { } itemBase and not ItemBase.Tile
            ? Math.Max(LineWidth(kind, itemBase, reasons: false), LineWidth(kind, itemBase) + ItemLayout.ValueWidth(new ReadoutText(Default) { Lead = arrow }) - value)
            : 0;
        var face = BaseStyles.Sizing(on, Shape, line, value, gauge, whole: line > 0);
        return GraphAt(style) is { } at ? ItemGraphs.Sizing(face, at) : face;
    }

    /// <summary>[S-19402] [S-19407] <paramref name="kind"/>'s gauge at its widest, its name line under the value, the value held.</summary>
    public static GaugeSpec Gauge(MetricKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return new(kind.Gauge?.Widest ?? Widest(kind), Title: true) { Held = true };
    }

    /// <summary>[S-19403] The sizing of <paramref name="config"/>: by its style and the trend it draws.</summary>
    public static WidgetSizing SizingOf(WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config is not IMetricStyle styled)
        {
            throw new ArgumentException($"{config.GetType().Name} is not a single metric", nameof(config));
        }

        var style = Effective(styled);
        return Sizing(styled.Kind, style, config is IMetricTrend trend && style != MetricStyle.Gauge ? Effective(trend) : MetricTrend.None);
    }

    /// <summary>
    /// [S-19401] One read as its item: the kind's glyph its lead, <paramref name="name"/> its title, the value with its unit its
    /// value block (<paramref name="arrow"/> before it: null none, empty its room kept blank). Without a reading the value is
    /// "--" drawn disabled and why its subtitle; the tooltip says the name, the value and why.
    /// </summary>
    public static Item Item(MetricKind kind, MetricShown shown, string name, string? arrow = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(shown);
        var value = shown.Value;
        var split = ReadoutRules.Split(value.Text);
        // [S-19844] Without a reading why it has none, with one its detail where the family says one: the subtitle either way.
        var why = !value.Available
            ? shown.Why is { Length: > 0 } said ? said : string.Empty
            : shown.Detail is { Length: > 0 } detail ? detail : string.Empty;
        var tip = string.Join(" · ", new[] { name, value.Text, why }.Where(s => s.Length > 0));
        return new Item(
            kind.Id,
            name,
            new ItemLead(kind.Glyph, value.Available ? ColourRole.TextPrimary : ColourRole.TextSecondary),
            why,
            ItemEnd.Reading(split.Value, split.Unit) with { Role = value.Available ? ColourRole.TextPrimary : ColourRole.TextDisabled, Arrow = arrow },
            Tooltip: tip);
    }

    /// <summary>
    /// [S-19401] The arrow <paramref name="trend"/> draws before the value: none without the Arrow; the glyph of
    /// <paramref name="direction"/>, or its room kept blank while there is nothing to compare.
    /// </summary>
    public static string? Arrow(MetricTrend trend, TrendDirection? direction)
        => trend != MetricTrend.Arrow ? null : direction is { } d ? ArrowGlyph(d) : string.Empty;

    /// <summary>
    /// [S-19401] [S-14711] A read's history as its item's graph (the graph styles): the newest of its span's
    /// <paramref name="slots"/>, a gap left out, drawn as <paramref name="type"/>; on its own range (a rate's from 0 to its peak,
    /// <see cref="MetricGraph.Peak"/>), in the accent, disabled without a reading.
    /// </summary>
    public static ItemGraph Graph(MetricKind kind, MetricShown shown, ChartType type, int slots)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(shown);
        var values = (shown.Series ?? []).Select(v => v is { } x && double.IsFinite(x) ? x : double.NaN).ToArray();
        var peak = kind.Graph?.Peak ?? false;

        // [S-19843] A series of shares (the rain's quarters) stands on its own peak, at least [S-20745]'s, every slot shown, one at nothing its rest.
        var shares = kind.Graph?.Shares ?? false;
        return new ItemGraph(
            values,
            Low: 0,
            High: shares ? MetricGraph.SharesLeast : 0,
            Scale: shares || peak ? ItemGraphScale.Peak : ItemGraphScale.Values,
            Role: shown.Value.Available ? ColourRole.Accent : ColourRole.TextDisabled,
            Slots: Math.Max(2, slots),
            Added: shown.Added,
            Type: type,
            Rests: shares);
    }

    /// <summary>
    /// [S-19402] A read on its kind's gauge: the arc at its share (the family's, else its number on the gauge's range; none
    /// without a reading), the value with its unit and the kind's glyph and <paramref name="name"/> in it, the gauge's segments.
    /// </summary>
    public static GaugeFill Gauge(MetricKind kind, MetricShown shown, string name)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(shown);
        var gauge = kind.Gauge ?? throw new ArgumentException($"{kind.Id} has no gauge", nameof(kind));
        var value = shown.Value;
        var split = ReadoutRules.Split(value.Available && shown.GaugeValue is { Length: > 0 } figure ? figure : value.Text);

        // The gauge has one name line and no subtitle: without a reading why it has none joins the name there.
        var title = !value.Available && shown.Why is { Length: > 0 } why ? $"{name} · {why}" : name;
        return new GaugeFill(
            Share(gauge, shown),
            split.Value,
            split.Unit,
            kind.Glyph,
            title,
            gauge.Segments,
            ValueRole: value.Available ? null : ColourRole.TextDisabled);
    }

    /// <summary>[S-19402] Where a read stands on <paramref name="gauge"/>: the family's share, else its number on the range, 0..1; null without a reading.</summary>
    public static double? Share(MetricGauge gauge, MetricShown shown)
    {
        ArgumentNullException.ThrowIfNull(gauge);
        ArgumentNullException.ThrowIfNull(shown);
        if (!shown.Value.Available)
        {
            return null;
        }

        if (shown.Share is { } share)
        {
            return double.IsFinite(share) ? Math.Clamp(share, 0, 1) : null;
        }

        return shown.Value.Number is { } n && double.IsFinite(n) && gauge.High > gauge.Low
            ? Math.Clamp((n - gauge.Low) / (gauge.High - gauge.Low), 0, 1)
            : null;
    }

    /// <summary>[S-14603] The trends <paramref name="history"/> allows, in the menu's order: none for a metric without one.</summary>
    public static IReadOnlyList<MetricTrend> Offered(MetricHistory history) => history switch
    {
        MetricHistory.Series or MetricHistory.Readings => [MetricTrend.None, MetricTrend.Arrow],
        _ => [],
    };

    /// <summary>[S-14603] The trend drawn: the one asked when offered; else none.</summary>
    public static MetricTrend Effective(MetricTrend wanted, MetricHistory history)
        => Offered(history).Contains(wanted) ? wanted : MetricTrend.None;

    /// <inheritdoc cref="Effective(MetricTrend, MetricHistory)"/>
    public static MetricTrend Effective(IMetricTrend config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Effective(config.Trend, config.History);
    }

    /// <summary>[S-14603] A stored trend the kind cannot draw (or one this build has not: the removed Line) is the one it can, loudly; null when it holds.</summary>
    public static string? Repair(IMetricTrend config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var effective = Effective(config);
        if (!Enum.IsDefined(config.Trend) || effective != config.Trend)
        {
            var stored = Enum.IsDefined(config.Trend) ? config.Trend.ToString() : "unknown";
            var note = $"{config.GetType().Name}: trend {stored} is not offered; drawing {effective}";
            config.Trend = effective;
            return note;
        }

        return null;
    }

    /// <summary>
    /// [S-14603] Which way the shown figure went from <paramref name="previous"/> to <paramref name="current"/>: flat while
    /// its text is the same (the arrow says what the figure shown did, never a move under its precision), else up or down
    /// by the numbers; null where either has no number (no reading, a text) or no reading came before.
    /// </summary>
    public static TrendDirection? Direction(MetricValue? previous, MetricValue current)
    {
        if (previous is not { Number: { } before } prior || current.Number is not { } now || !double.IsFinite(before) || !double.IsFinite(now))
        {
            return null;
        }

        if (string.Equals(prior.Text, current.Text, StringComparison.Ordinal) || now == before)
        {
            return TrendDirection.Flat;
        }

        return now > before ? TrendDirection.Up : TrendDirection.Down;
    }

    /// <summary>
    /// [S-14603] A metric's trend over a service's hours (the weather's, the air's; "previous hour"): the hour under way
    /// at <paramref name="now"/> (the last that began by then) against the one before, both rounded to
    /// <paramref name="digits"/> as the figure is shown (flat when they read the same), and the line from the hour before
    /// through the hours after it (where it was and where it goes, <paramref name="span"/> of them, [S-14711]: the graph's
    /// window). No hour, or none before the one under way: no direction.
    /// </summary>
    public static (TrendDirection? Direction, IReadOnlyList<double?> Series) Hours<THour>(
        IReadOnlyList<THour> hours, Func<THour, DateTimeOffset> at, Func<THour, double?> value, int digits, DateTimeOffset now, int span = LinePoints)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(at);
        ArgumentNullException.ThrowIfNull(value);
        if (hours.Count == 0)
        {
            return (null, []);
        }

        var current = 0;
        for (var i = 0; i < hours.Count; i++)
        {
            if (at(hours[i]) <= now)
            {
                current = i;
            }
        }

        MetricValue? Rounded(THour hour) => value(hour) is { } v && double.IsFinite(v)
            ? new MetricValue(Math.Round(v, digits).ToString(System.Globalization.CultureInfo.InvariantCulture), Math.Round(v, digits))
            : null;

        var direction = current > 0 && Rounded(hours[current]) is { } latest ? Direction(Rounded(hours[current - 1]), latest) : null;
        var series = hours.Skip(Math.Max(0, current - 1)).Take(Math.Max(2, span)).Select(value).ToList();
        return (direction, series);
    }

    /// <summary>
    /// [S-14604] The fact <paramref name="key"/> of a system sheet as a metric: its value, number and state; a fact this
    /// read has not (Windows does not report it here, or not yet) is "--", unavailable, the metric's row kept. [S-19401] An
    /// unavailable fact is always "--" (WR-53: the face kept with "--"): a word it says in place of a figure ("Checking…")
    /// is why, else the sheet's note.
    /// </summary>
    public static MetricShown Pick(DetailSheet sheet, string key)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        foreach (var fact in sheet.Facts)
        {
            if (string.Equals(fact.Key, key, StringComparison.Ordinal))
            {
                if (fact.Available && !sheet.Absent)
                {
                    return new MetricShown(new MetricValue(fact.Value, fact.Number, true)) { Name = fact.Label };
                }

                var said = !fact.Available && fact.Value is { Length: > 0 } text && text != Default ? text : null;
                return new MetricShown(MetricValue.Unread) { Name = fact.Label, Why = said ?? sheet.Note };
            }
        }

        return new MetricShown(MetricValue.Unread) { Why = sheet.Note };
    }

    /// <summary>[S-14603] The glyph an arrow draws for <paramref name="direction"/> (checked against the font, [S-733]).</summary>
    public static string ArrowGlyph(TrendDirection direction) => direction switch
    {
        TrendDirection.Up => Glyphs.TrendUp,
        TrendDirection.Down => Glyphs.TrendDown,
        _ => Glyphs.TrendFlat,
    };
}

/// <summary>
/// [S-14603] The readings a single-metric widget saw, for an arrow where its source keeps no history: the newest and
/// the one before. A reading drawn again (the same stamp) replaces the newest; a new stamp moves it back.
/// </summary>
public sealed class MetricReadings
{
    private (long Stamp, MetricValue Value)? _latest;

    /// <summary>The reading before the newest; null until two were seen.</summary>
    public MetricValue? Previous { get; private set; }

    /// <summary>Take <paramref name="value"/> as reading <paramref name="stamp"/>.</summary>
    public void Add(long stamp, MetricValue value)
    {
        if (_latest is { } latest && latest.Stamp != stamp)
        {
            Previous = latest.Value;
        }

        _latest = (stamp, value);
    }

    /// <summary>Forget them (another place, drive or host: another metric's readings).</summary>
    public void Clear()
    {
        _latest = null;
        Previous = null;
    }
}
