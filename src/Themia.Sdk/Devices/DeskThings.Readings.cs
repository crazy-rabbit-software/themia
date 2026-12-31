using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Devices;

/// <summary>[S-24065] The readings of this PC a desktop icon can stand for, in the order Add icon offers them. Its name in camel case is the thing's id.</summary>
public enum DeskReading
{
    Cpu = 0,
    Memory = 1,

    /// <summary>A graphics adapter's load; <see cref="DeskThing.Which"/> its position, none: the first.</summary>
    Gpu = 2,

    /// <summary>What comes in and goes out; <see cref="DeskThing.Which"/> an adapter's id, none: all together.</summary>
    Network = 3,

    Battery = 4,
    CpuTemperature = 5,

    /// <summary>As <see cref="Gpu"/>, its temperature.</summary>
    GpuTemperature = 6,

    /// <summary>The time a host takes to answer; <see cref="DeskThing.Which"/> the host, none: the default one.</summary>
    Ping = 7,
}

/// <summary>[S-24065] Which readings this PC has that not every PC has, as they were last asked for once; none while not known.</summary>
public sealed record DeskReadingFacts(bool Battery = false, bool CpuTemperature = false, bool GpuTemperature = false)
{
    public static DeskReadingFacts None { get; } = new();

    /// <summary>What one read of each source says there is.</summary>
    public static DeskReadingFacts Of(BatteryPower? battery, CpuFigures? cpu, GpuSnapshot? gpu)
        => new(battery is { HasBattery: true }, cpu?.Temperature is not null, gpu?.Details.Any(d => d.Sensors.Celsius is not null) == true);
}

/// <summary>[S-24065] What the hub last read for a reading: the one source it is of, and its last minute where it has a history.</summary>
/// <param name="Read">Whether the source was read yet; the others are null then.</param>
public sealed record DeskReadingRead(bool Read)
{
    /// <summary>Nothing read yet.</summary>
    public static DeskReadingRead None { get; } = new(false);

    public MeterReading? Cpu { get; init; }

    public MemorySnapshot? Memory { get; init; }

    public GpuSnapshot? Gpu { get; init; }

    public ThroughputSample? Network { get; init; }

    public BatteryPower? Battery { get; init; }

    public CpuFigures? Processor { get; init; }

    public PingOutcome? Ping { get; init; }

    /// <summary>The history of its series, oldest first.</summary>
    public IReadOnlyList<SeriesPoint> Points { get; init; } = [];

    /// <summary>How many points the series ever had.</summary>
    public long Added { get; init; }
}

/// <summary>[S-24065]..[S-24067] A reading of this PC as a desktop icon: its load, its charge, its temperature, what it moves, how fast a host answers.</summary>
public static partial class DeskThings
{
    private static readonly Dictionary<string, DeskReading> ReadingIds = Enum.GetValues<DeskReading>().ToDictionary(ReadingId, StringComparer.Ordinal);

    /// <summary>The id a reading's thing has.</summary>
    public static string ReadingId(DeskReading reading)
    {
        var name = reading.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    /// <summary>The reading <paramref name="id"/> is, or null for none of them.</summary>
    public static DeskReading? ReadingOf(string id) => ReadingIds.TryGetValue(id, out var reading) ? reading : null;

    /// <summary>[S-24065] The reading as a thing, of <paramref name="which"/> host or adapter where it has one.</summary>
    public static DeskThing Of(Locale locale, DeskReading reading, string? which = null)
    {
        var thing = new DeskThing { Kind = DeskThingKind.Reading, Id = ReadingId(reading), Which = UsableTarget(reading, which) };
        thing.Name = DeviceRules.DisplayName(ReadingName(locale, thing));
        return thing;
    }

    /// <summary>[S-24065] What the icon is called: the reading's own name, a chosen host's for the ping.</summary>
    public static string ReadingName(Locale locale, DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return ReadingOf(thing.Id) is not { } reading ? string.Empty
            : reading == DeskReading.Ping && thing.Which is { Length: > 0 } host ? host
            : ReadingName(locale, reading);
    }

    /// <summary>The reading's own name.</summary>
    public static string ReadingName(Locale locale, DeskReading reading) => Strings.Get(locale, reading switch
    {
        DeskReading.Cpu => Str.Desktop_Reading_Cpu,
        DeskReading.Memory => Str.Desktop_Reading_Memory,
        DeskReading.Gpu => Str.Desktop_Reading_Gpu,
        DeskReading.Network => Str.Desktop_Reading_Network,
        DeskReading.Battery => Str.Desktop_Reading_Battery,
        DeskReading.CpuTemperature => Str.Desktop_Reading_CpuTemperature,
        DeskReading.GpuTemperature => Str.Desktop_Reading_GpuTemperature,
        DeskReading.Ping => Str.Desktop_Reading_Ping,
        _ => throw new ArgumentOutOfRangeException(nameof(reading), reading, "no such reading"),
    });

    /// <summary>What stands for a reading where no figure does: a list's row, a rolled-up fence.</summary>
    public static string ReadingGlyph(DeskReading reading) => reading switch
    {
        DeskReading.Cpu => Glyphs.Cpu,
        DeskReading.Memory => Glyphs.Memory,
        DeskReading.Gpu => Glyphs.Gpu,
        DeskReading.Network => Glyphs.Network,
        DeskReading.Battery => Glyphs.Battery,
        DeskReading.CpuTemperature or DeskReading.GpuTemperature => Glyphs.Thermometer,
        DeskReading.Ping => Glyphs.Ping,
        _ => throw new ArgumentOutOfRangeException(nameof(reading), reading, "no such reading"),
    };

    /// <summary>[S-24066] <paramref name="which"/> where <paramref name="reading"/> has more than one of it and it can be one; null: the reading's own choice.</summary>
    public static string? UsableTarget(DeskReading reading, string? which)
    {
        var value = which?.Trim() ?? string.Empty;
        if (value.Length is 0 or > DeskThing.MaxId || value.Any(char.IsControl))
        {
            return null;
        }

        return reading switch
        {
            DeskReading.Ping => HostAddress.IsPlausible(value) && value != HostAddress.DefaultPingHost ? value : null,
            DeskReading.Network => value,
            DeskReading.Gpu or DeskReading.GpuTemperature => Adapter(value) is > 0 and var index ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : null,
            _ => null,
        };
    }

    /// <summary>The position of the graphics adapter <paramref name="which"/> says; the first where it says none.</summary>
    public static int Adapter(string? which)
        => int.TryParse(which, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var index) ? index : 0;

    /// <summary>The host the ping's icon asks.</summary>
    public static string PingHost(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Which is { Length: > 0 } host ? host : HostAddress.DefaultPingHost;
    }

    /// <summary>[S-24066] What the hub reads for a reading's icon: the same feed and series its widget has, so both cost one read.</summary>
    public static SystemInterests ReadingWants(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return ReadingOf(thing.Id) switch
        {
            DeskReading.Cpu => SystemInterests.Chart(SystemSource.Cpu),
            DeskReading.Memory => SystemInterests.Read(SystemSource.Memory),
            DeskReading.Gpu => GpuInterests.Of(Adapter(thing.Which)),
            DeskReading.Network => SystemInterests.Chart(SystemSource.Network, thing.Which ?? string.Empty),
            DeskReading.Battery => SystemInterests.Read(SystemSource.Battery),
            DeskReading.CpuTemperature => SystemInterests.Read(SystemSource.Processor),
            DeskReading.GpuTemperature => SystemInterests.Read(SystemSource.Gpu),
            DeskReading.Ping => SystemInterests.Chart(FeedKey.Create(SystemSource.Ping, PingHost(thing))),
            _ => SystemInterests.None,
        };
    }

    /// <summary>[S-24067] What a double-click opens: what the reading's widget opens.</summary>
    public static string ReadingPlace(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return ReadingOf(thing.Id) switch
        {
            DeskReading.Network or DeskReading.Ping => NetworkPage,
            DeskReading.Battery => BatteryPage,
            null => string.Empty,
            _ => CardOpen.TaskManager?.Value ?? string.Empty,
        };
    }

    /// <summary>Windows' battery page.</summary>
    public const string BatteryPage = "ms-settings:batterysaver";

    /// <summary>[S-24065] The readings Add icon offers: those every PC has, and of the others those this one reports.</summary>
    public static IReadOnlyList<DeskThing> Readings(Locale locale, DeskReadingFacts has)
    {
        ArgumentNullException.ThrowIfNull(has);
        return [.. Enum.GetValues<DeskReading>().Where(r => r switch
        {
            DeskReading.Battery => has.Battery,
            DeskReading.CpuTemperature => has.CpuTemperature,
            DeskReading.GpuTemperature => has.GpuTemperature,
            _ => true,
        }).Select(r => Of(locale, r))];
    }

    /// <summary>[S-24066] The face of a reading from what the hub last read.</summary>
    public static DeskThingFace Reading(Locale locale, DeskThing thing, DeskReadingRead read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        if (ReadingOf(thing.Id) is not { } reading)
        {
            return new(DeskThingState.Waiting, string.Empty, new DeskThingPicture(Glyphs.Cpu), [], []);
        }

        var name = ReadingName(locale, thing);
        var picture = new DeskThingPicture(ReadingGlyph(reading));
        if (!read.Read)
        {
            return new(DeskThingState.Reading, name, picture, [], []);
        }

        var said = new Said(locale, thing, name, picture);
        return reading switch
        {
            DeskReading.Cpu => read.Cpu is { Available: true, Fraction: { } load } ? said.Load(load, read) : said.Unread(),
            DeskReading.Memory => read.Memory is { } memory && MemoryFigures.UsedFraction(memory) is { } used ? said.Memory(memory, used) : said.Unread(),
            DeskReading.Gpu => said.Gpu(read),
            DeskReading.Network => said.Network(read),
            DeskReading.Battery => said.Battery(read.Battery),
            DeskReading.CpuTemperature => read.Processor?.Temperature is { } heat ? said.Heat(heat.Celsius, FactLevels.CpuTemperature(locale, heat.Celsius), null) : said.Gone(Str.Desktop_Reading_NotReported),
            DeskReading.GpuTemperature => said.GpuHeat(read.Gpu),
            DeskReading.Ping => said.Ping(read),
            _ => throw new InvalidOperationException($"no face for {reading}"),
        };
    }

    /// <summary>The words and the tile of one reading.</summary>
    private readonly record struct Said(Locale Locale, DeskThing Thing, string Name, DeskThingPicture Picture)
    {
        public DeskThingFace Unread() => DeskThings.Unread(Thing, Picture, Strings.Get(Locale, Str.Desktop_Thing_Tip_Unread)) with { Name = Name };

        /// <summary>Not on this PC, or not told: why, then "No data".</summary>
        public DeskThingFace Gone(Str why) => new(DeskThingState.Away, Name, Picture, Wordings(Strings.Get(Locale, why), Strings.Get(Locale, Str.Desktop_Thing_NoData)), [Strings.Get(Locale, why)]);

        /// <summary>A load over its newest updates ([S-24120]), its figure on it.</summary>
        public DeskThingFace Load(double share, DeskReadingRead read, string? adapter = null)
        {
            var (figure, whole) = (Formatting.Percent(Locale, share), Formatting.Percent(Locale, 1));
            var tip = Say(Locale, Str.Desktop_Thing_Tip_Used, "percent", figure);
            var role = Role(share);
            return new(DeskThingState.Here, Name, Picture, [new(figure, whole)], adapter is null ? [tip] : [adapter, tip],
                Shows: new GraphTile(Picture.Glyph, LoadCourse(read.Points, read.Added, role)) { Number = TileNumber.Of(figure, whole), Reading = true });
        }

        public DeskThingFace Memory(MemorySnapshot memory, double used)
        {
            var (figure, whole) = (Formatting.Percent(Locale, used), Formatting.Percent(Locale, 1));
            var role = Role(used);
            return new(DeskThingState.Here, Name, Picture, [new(figure, whole)],
                [Strings.Format(Locale, Str.Desktop_Reading_Tip_InUse, ("used", Formatting.Bytes(Locale, MemoryFigures.Used(memory))), ("total", Formatting.Bytes(Locale, memory.Total)))],
                Alarm: role == ColourRole.Critical,
                Shows: new LevelTile(Picture.Glyph, used, role) { Number = TileNumber.Of(figure, whole), Reading = true });
        }

        public DeskThingFace Gpu(DeskReadingRead read)
        {
            var at = DeskThings.Adapter(Thing.Which);
            return read.Gpu is not { } gpu ? Unread()
                : at >= gpu.Readings.Count ? Gone(gpu.Readings.Count == 0 ? Str.Details_Gpu_NoAdapter : Str.Details_Gpu_AdapterMissing)

                // [S-430] The first read has no rate yet.
                : !gpu.Readings[at].HasLoad ? new(DeskThingState.Reading, Name, Picture, [], [])
                : Load(Math.Clamp(gpu.Readings[at].Utilization / 100, 0, 1), read, gpu.Readings[at].Name is { Length: > 0 } called ? GpuRules.ShortName(called) : null);
        }

        public DeskThingFace GpuHeat(GpuSnapshot? gpu)
        {
            var at = DeskThings.Adapter(Thing.Which);
            return gpu is null ? Unread()
                : gpu.Adapters.Count == 0 ? Gone(Str.Details_Gpu_NoAdapter)
                : at < gpu.Details.Count && gpu.Details[at].Sensors is { Celsius: { } celsius } sensors
                    ? Heat(celsius, FactLevels.GpuTemperature(Locale, celsius, sensors.Limits?.Warm, sensors.Limits?.Hot), GpuRules.ShortName(gpu.Details[at].Name))
                : Gone(Str.Desktop_Reading_NotReported);
        }

        /// <summary>A temperature filling the tile as a thermometer does, up to the 100 °C a chip never passes; its level's own colour and word.</summary>
        public DeskThingFace Heat(double celsius, FactLevel level, string? of)
        {
            var (figure, most) = (CpuDetailRules.Celsius(Locale, celsius), CpuDetailRules.Celsius(Locale, 100));
            string[] tip = [level.Word is { } word ? Strings.Format(Locale, Str.Facts_With, ("fact", figure), ("more", word)) : figure];
            return new(DeskThingState.Here, Name, Picture, [new(figure, most)], of is { Length: > 0 } ? [of, .. tip] : tip,
                Alarm: level.Colour == ColourRole.Critical,
                Shows: new LevelTile(Picture.Glyph, Math.Clamp(celsius / 100, 0, 1), level.Colour ?? ColourRole.Accent)
                {
                    Number = new(LocaleFormat.Number(Locale, celsius, 0), "°", LocaleFormat.Number(Locale, 100, 0)),
                    Reading = true,
                });
        }

        public DeskThingFace Network(DeskReadingRead read)
        {
            if (read.Network is not { } sample)
            {
                return Unread();
            }

            if (NetworkAdapterRules.Narrow(sample, Thing.Which) is not { Interfaces.Count: > 0 } mine)
            {
                return NotOn(Locale, Name, Picture, Str.Details_Disk_NotConnected);
            }

            return new(DeskThingState.Here, Name, Picture, Rates(Locale, mine.Down, mine.Up), Thing.Which is null ? [] : [mine.Interfaces[0].Name],
                Shows: new GraphTile(Picture.Glyph, DeskThingTile.Course(read.Points, read.Added)));
        }

        public DeskThingFace Battery(BatteryPower? read)
        {
            if (read is not { } power)
            {
                return Unread();
            }

            if (!power.HasBattery)
            {
                return Gone(Str.WidgetsB_Battery_None);
            }

            if (power.Percent is not { } percent)
            {
                return Unread();
            }

            var (figure, whole) = (LocaleFormat.Percent(Locale, percent), LocaleFormat.Percent(Locale, 100));
            var low = !power.OnMains && DeviceRules.IsLowBattery(percent);
            var key = power.Charging ? Str.Desktop_Thing_Tip_BatteryCharging : low ? Str.Desktop_Thing_Tip_BatteryLow : Str.Desktop_Thing_Tip_Battery;
            return new(DeskThingState.Here, Name, Picture, [new(figure, whole, Bolt: power.Charging)], [Say(Locale, key, "percent", figure)],
                Alarm: low,
                Shows: new LevelTile(Picture.Glyph, percent / 100.0, power.OnMains ? ColourRole.Accent : MeterPlan.Role(MeterPressures.For(PressureScale.Charge, percent / 100.0), absent: false))
                {
                    Number = TileNumber.Of(figure, whole),
                    Reading = true,
                    Mark = power.Charging ? Glyphs.ChargingBolt : null,
                });
        }

        public DeskThingFace Ping(DeskReadingRead read)
        {
            var host = Say(Locale, Str.Desktop_Reading_Tip_Host, "host", PingHost(Thing));
            if (read.Ping is not { } answer || answer.Reading is { Available: false, Fraction: null })
            {
                return new(DeskThingState.Reading, Name, Picture, [], [host]);
            }

            if (answer.Reading is not { Available: true, Value: { } milliseconds })
            {
                var why = PingStats.StatusText(Locale, PingStatus.Offline);
                return new(DeskThingState.Away, Name, Picture, [new(why)], [host, why]);
            }

            var (figure, most) = (Formatting.Latency(Locale, milliseconds), Formatting.Latency(Locale, 999));
            return new(DeskThingState.Here, Name, Picture, [new(figure, most.Length > figure.Length ? most : figure)], [host, Say(Locale, Str.Desktop_Reading_Tip_Latency, "latency", figure)],
                Shows: new GraphTile(Picture.Glyph, PingCourse(read.Points, read.Added)) { Number = TileNumber.Of(figure, most.Length > figure.Length ? most : figure), Reading = true });
        }

        /// <summary>A load's colour, by the meters' one rule: the accent, Caution from 70 %, Critical from 90 %.</summary>
        private static ColourRole Role(double share) => MeterPlan.Role(MeterPressures.For(PressureScale.Usage, share), absent: false);
    }

    /// <summary>A load's newest updates, a share of the whole, in its colour now.</summary>
    private static ItemGraph LoadCourse(IReadOnlyList<SeriesPoint> points, long added, ColourRole role)
        => new([.. points.Select(p => p.First)], Role: role, Slots: DeskThingTile.GraphSlots, Added: added) { Flush = true };

    /// <summary>A host's last answers, a column a probe; one not answered leaves its column out.</summary>
    private static ItemGraph PingCourse(IReadOnlyList<SeriesPoint> points, long added)
        => new([.. points.Skip(Math.Max(0, points.Count - PingSlots)).Select(p => p.Answer ?? double.NaN)], High: 1, Scale: ItemGraphScale.Peak, Slots: PingSlots, Added: added, Type: ChartType.Bars) { Flush = true };

    /// <summary>The most columns of a ping: a minute of them at its usual five seconds.</summary>
    private const int PingSlots = 12;

    /// <summary>[S-24066] What is on the page's own icons: a made-up PC's figures, so opening Add icon starts no reading and no probe.</summary>
    public static DeskReadingRead SampleRead(DeskReading reading)
    {
        SeriesPoint[] Wave(Func<double, double> at) => [.. Enumerable.Range(0, 60).Select(t => new SeriesPoint(at(t)))];
        var read = new DeskReadingRead(true) { Added = 60 };
        return reading switch
        {
            DeskReading.Cpu => read with { Cpu = new(0.38, "38%", true), Points = Wave(t => Math.Clamp(0.36 + (0.16 * Math.Sin(t * 0.21)) + (0.1 * Math.Sin(t * 0.83)), 0.05, 0.95)) },
            DeskReading.Memory => read with { Memory = new(16UL << 30, 6UL << 30) },
            DeskReading.Gpu => read with { Gpu = SampleGpu, Points = Wave(t => Math.Clamp(0.2 + (0.14 * Math.Sin((t + 9) * 0.16)) + (0.06 * Math.Sin(t * 1.1)), 0.02, 0.95)) },
            DeskReading.Network => read with
            {
                Network = new(3_600_000, 250_000, [new InterfaceRate("sample-adapter", "Ethernet", 3_600_000, 250_000, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 1_000_000_000)], 0, 0),
                Points = [.. Enumerable.Range(0, 60).Select(t => 3_600_000 * Math.Max(0.04, Math.Sin(t * 0.17) * (0.8 + (0.2 * Math.Sin(t * 1.9))))).Select(down => new SeriesPoint(down, 40_000 + (down * 0.12)))],
            },
            DeskReading.Battery => read with { Battery = new(true, 78, OnMains: false, Charging: false, TimeSpan.FromMinutes(190)) },
            DeskReading.CpuTemperature => read with { Processor = new(Temperature: new CpuTemperature(58, CpuTemperatureSource.CoreTemp)) },
            DeskReading.GpuTemperature => read with { Gpu = SampleGpu },
            DeskReading.Ping => read with { Ping = new(new(0.08, "24 ms", true, Value: 24), null), Points = [.. Wave(t => 22 + (6 * Math.Sin(t * 0.9)) + (t % 17 == 0 ? 26 : 0))[..12]], Added = 12 },
            _ => throw new ArgumentOutOfRangeException(nameof(reading), reading, "no such reading"),
        };
    }

    private static GpuSnapshot SampleGpu { get; } = new([new(0, "Graphics", string.Empty, 8UL << 30, 0)], [new("Graphics", 24)], HasLoad: true)
    {
        Details = [new("Graphics", 24, null, 8UL << 30, null, 0, new GpuSensors(52, null, null, null))],
    };
}
