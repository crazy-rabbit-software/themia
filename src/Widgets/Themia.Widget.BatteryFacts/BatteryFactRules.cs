using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Str = Themia.Core.Localization.Str;

namespace Themia.Widget.BatteryFacts;

/// <summary>[S-22282] What the battery's feeds hold now, as the family's records are made from it.</summary>
/// <param name="Now">When it was read: the moment a time left counts from.</param>
/// <param name="Zone">The clock's zone: a battery's end is said as this PC's clock will show it.</param>
internal sealed record BatteryRead(DateTimeOffset Now, TimeZoneInfo Zone)
{
    /// <summary>Whether the charge has been read; before that every kind says "Reading…".</summary>
    public bool Said { get; init; }

    /// <summary>The charge; null: Windows does not answer.</summary>
    public BatteryPower? Power { get; init; }

    /// <summary>Whether the pack has been asked and has answered.</summary>
    public bool PackSaid { get; init; }

    /// <summary>What the pack says of itself; null: nothing.</summary>
    public BatteryPack? Pack { get; init; }

    /// <summary>The charge over the last hour; null: the card has no room for a graph, so it was not asked for.</summary>
    public MeterSpan? Hour { get; init; }
}

/// <summary>
/// [S-22282]..[S-22290] What each battery fact says: the read as its kind's record (<see cref="FactCard"/>). Where it stands is the card's.
/// A fact the battery does not give is left out, never made up. Pure.
/// </summary>
internal static class BatteryFactRules
{
    /// <summary>[S-22284] The temperature's scale: under any battery at rest, over any that still runs.</summary>
    public const double Coldest = 10, Hottest = 65;

    /// <summary>[S-22283] An estimate past two days is noise, not a time (as the pack's own, <see cref="BatteryDetailRules"/>).</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromHours(48);

    /// <summary><paramref name="kind"/>'s record of <paramref name="read"/>.</summary>
    public static FactCard Of(Locale locale, MetricKind kind, BatteryRead read)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(read);
        var says = new Says(locale, kind, read);
        return !read.Said ? says.Off(Strings.Get(locale, Str.Facts_Reading))
            : read.Power is not { } power ? says.Off(Strings.Get(locale, Str.Shell_Meter_Unavailable))
            : !power.HasBattery ? says.Off(Strings.Get(locale, Str.WidgetsB_Battery_None))
            : says.Card(power);
    }

    private sealed class Says(Locale locale, MetricKind kind, BatteryRead read)
    {
        private BatteryPower _power;

        /// <summary>The record without a reading: <paramref name="reasons"/> why.</summary>
        public FactCard Off(params IReadOnlyList<FactWords> reasons) => FactCard.Unread(kind.Class, Names, Tags, reasons);

        public FactCard Card(BatteryPower power)
        {
            _power = power;
            return kind.Key switch
            {
                "time" => Time(),
                "status" => Status(),
                "rate" => Rate(),
                "temperature" => Temperature(),
                "health" => Health(),
                "fullCapacity" => Capacity(),
                "cycles" => Cycles(),
                "designCapacity" => WhenNew(),
                "voltage" => Voltage(),
                "chemistry" => Type(),
                "manufacturer" => Maker(),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind.Key, "no battery fact"),
            };
        }

        // ---- its names ------------------------------------------------------------------------------------

        private string T(BatteryFactsStr id) => id.Text(locale);

        private string T(BatteryFactsStr id, string name, string value) => id.Format(locale, (name, value));

        private IReadOnlyList<string> Names => kind.Key switch
        {
            "time" => [T(BatteryFactsStr.BatteryFacts_Name_TimeLeft), T(BatteryFactsStr.BatteryFacts_Name_Left)],
            "status" => [T(BatteryFactsStr.BatteryFacts_Name_State), T(BatteryFactsStr.BatteryFacts_Name_Battery)],
            "rate" => [T(BatteryFactsStr.BatteryFacts_Name_Drain)],
            "temperature" => [T(BatteryFactsStr.BatteryFacts_Name_Temperature), T(BatteryFactsStr.BatteryFacts_Name_TemperatureShort)],
            "health" => [T(BatteryFactsStr.BatteryFacts_Name_Health)],
            "fullCapacity" => [T(BatteryFactsStr.BatteryFacts_Name_Capacity), T(BatteryFactsStr.BatteryFacts_Name_CapacityShort)],
            "cycles" => [T(BatteryFactsStr.BatteryFacts_Name_Cycles)],
            "designCapacity" => [T(BatteryFactsStr.BatteryFacts_Name_New), T(BatteryFactsStr.BatteryFacts_Name_NewShort)],
            "voltage" => [T(BatteryFactsStr.BatteryFacts_Name_Voltage), T(BatteryFactsStr.BatteryFacts_Name_VoltageShort)],
            "chemistry" => [T(BatteryFactsStr.BatteryFacts_Name_Type)],
            _ => [T(BatteryFactsStr.BatteryFacts_Name_Maker)],
        };

        private IReadOnlyList<string> Tags => kind.Key switch
        {
            "rate" => [T(BatteryFactsStr.BatteryFacts_Tag_Drain)],
            "health" => [T(BatteryFactsStr.BatteryFacts_Tag_Health)],
            "cycles" => [T(BatteryFactsStr.BatteryFacts_Tag_Cycles)],
            "designCapacity" => [T(BatteryFactsStr.BatteryFacts_Tag_New)],
            "voltage" => [T(BatteryFactsStr.BatteryFacts_Name_VoltageShort)],
            _ => [T(BatteryFactsStr.BatteryFacts_Name_Battery)],
        };

        private FactCard Of(params IReadOnlyList<FactFigure> figures) => new(kind.Class, Names, figures) { Tags = Tags };

        // ---- what the battery does ------------------------------------------------------------------------

        private bool Draining => _power is { OnMains: false, Charging: false };

        private bool Full => _power is { OnMains: true, Charging: false, Percent: >= 99 };

        /// <summary>The time to empty, or while it charges to full; null: nobody gives one.</summary>
        private TimeSpan? Ahead => _power.Charging ? Told(read.Pack is { } pack ? BatteryDetailRules.TimeToFull(pack) : null)
            : Draining ? Told(_power.Remaining) ?? Told(read.Pack is { } drained ? BatteryDetailRules.TimeToEmpty(drained) : null)
            : null;

        private static TimeSpan? Told(TimeSpan? estimate) => estimate is { } time && time > TimeSpan.Zero && time <= Longest ? time : null;

        private string? Percent => _power.Percent is { } percent ? LocaleFormat.Percent(locale, percent) : null;

        /// <summary>The clock at the end of <paramref name="ahead"/>; from a day on with its weekday, as the time alone would mean today.</summary>
        private string Clock(TimeSpan ahead)
        {
            var then = TimeZoneInfo.ConvertTime(read.Now + ahead, read.Zone);
            var time = LocaleFormat.Time(locale, TimeOnly.FromDateTime(then.DateTime));
            return ahead < TimeSpan.FromDays(1) ? time : $"{LocaleFormat.WeekdayName(locale, then.DayOfWeek, NameWidth.Short)} {time}";
        }

        /// <summary>Low while it runs the PC, by the one table.</summary>
        private FactLevel? Level => _power.Percent is { } percent ? FactLevels.Charge(locale, percent / 100.0, Draining) : null;

        private BatteryPack? Measured => read.Pack is { Relative: false } pack ? pack : null;

        private double? Share => read.Pack is { } pack ? BatteryDetailRules.Health(pack) : null;

        private string? HealthText => Share is { } share ? LocaleFormat.Percent(locale, Math.Round(Math.Min(share, 1.5) * 100)) : null;

        private string Watts(int milliwatts) => BatteryDetailRules.Watts(locale, milliwatts);

        private string WattHours(uint milliwattHours) => BatteryDetailRules.WattHours(locale, milliwattHours);

        /// <summary>A figure in a unit, whole: what a small card says of one with a decimal.</summary>
        private string Whole(Str unit, double value) => Strings.Format(locale, unit, ("value", LocaleFormat.Number(locale, value, 0)));

        private FactFigure Bare(double value) => FactFigure.Of(LocaleFormat.Number(locale, value, 0));

        /// <summary>"66.5 of 70.0 Wh": what it holds of what it held new, both with the whole's decimals.</summary>
        private (string Part, string Whole)? Kept => Measured is { FullCapacity: { } full, DesignCapacity: { } design }
            ? (LocaleFormat.Number(locale, full / 1000.0, design >= 100_000 ? 0 : 1), WattHours(design))
            : null;

        private string PartOf((string Part, string Whole) kept) => Strings.Format(locale, Str.Readings_Of, ("used", kept.Part), ("total", kept.Whole));

        /// <summary>The same as a figure: the part its number, the words and the whole its unit; a language that names the whole first has that before it.</summary>
        private FactFigure FigureOf((string Part, string Whole) kept)
        {
            var text = PartOf(kept);
            var at = text.IndexOf(kept.Part, StringComparison.Ordinal);
            var number = new FigurePart(kept.Part, text[(at + kept.Part.Length)..]);
            return new FactFigure(at > 0 ? [new FigurePart(string.Empty, text[..at]), number] : [number]) { Limited = true };
        }

        // ---- the widest each value can be, whose room the card keeps ([S-21976]) ------------------------------

        private string All => LocaleFormat.Percent(locale, 100);

        /// <summary>Two figures before the point: what a laptop draws and takes.</summary>
        private string MostWatts => Watts(88_800);

        /// <summary>A battery that lasts ten hours or more is as wide as it is.</summary>
        private TimeSpan MostAhead => HeldTime.LengthUnder(locale, TimeSpan.FromHours(10));

        /// <summary>The widest clock <see cref="Clock"/> writes for <paramref name="ahead"/>: with a weekday only from a day on.</summary>
        private string MostClock(TimeSpan ahead)
            => ahead < TimeSpan.FromDays(1) ? HeldTime.Clock(locale) : $"{HeldTime.Weekday(locale, NameWidth.Short)} {HeldTime.Clock(locale)}";

        /// <summary>A phrase of <paramref name="now"/> with the room of the same phrase of <paramref name="most"/>.</summary>
        private static FactWords Phrase(string now, string most, params IReadOnlyList<Func<string, string>> ways)
            => new([.. ways.Select(w => w(now))]) { Held = [new FactWords([.. ways.Select(w => w(most))])] };

        private static FactFigure Figure(string now, string most) => FactFigure.Read(now) with { Held = [FactFigure.Read(most)] };

        // ---- pieces, each null where the battery does not say it --------------------------------------------

        private FactWords? Charged => Percent is { } percent ? Phrase(percent, All, p => T(BatteryFactsStr.BatteryFacts_Said_Charged, "percent", p), p => p) : null;

        private FactWords? Power => Measured?.Rate is { } rate and not 0
            ? Phrase(Watts(rate), MostWatts, w => T(rate > 0 ? BatteryFactsStr.BatteryFacts_Said_Taking : BatteryFactsStr.BatteryFacts_Said_Drawing, "watts", w), w => w)
            : null;

        /// <summary>"until 2:23 PM", while it charges "full at 11:34 AM".</summary>
        private FactWords? Until => Ahead is not { } ahead ? null
            : Phrase(Clock(ahead), MostClock(ahead), t => _power.Charging ? T(BatteryFactsStr.BatteryFacts_Said_FullAt, "time", t) : Strings.Format(locale, Str.Facts_Until, ("time", t)));

        /// <summary>"3h 41m left", while it charges "full in 52m".</summary>
        private FactWords? Left => Ahead is { } ahead
            ? Phrase(
                Formatting.Duration(locale, ahead),
                Formatting.Duration(locale, MostAhead),
                d => T(_power.Charging ? BatteryFactsStr.BatteryFacts_Said_FullIn : BatteryFactsStr.BatteryFacts_Said_Left, "duration", d))
            : null;

        private FactWords? CyclesSaid => read.Pack?.Cycles is { } cycles ? new(T(BatteryFactsStr.BatteryFacts_Said_Cycles, "count", LocaleFormat.Integer(locale, cycles))) : null;

        private FactWords? HealthSaid => HealthText is { } health ? Phrase(health, All, p => T(BatteryFactsStr.BatteryFacts_Said_Health, "percent", p)) : null;

        private FactWords? NewSaid => Measured?.DesignCapacity is { } design ? new(T(BatteryFactsStr.BatteryFacts_Said_New, "capacity", WattHours(design))) : null;

        private static IReadOnlyList<FactWords> Said(params ReadOnlySpan<FactWords?> pieces)
        {
            var said = new List<FactWords>(pieces.Length);
            foreach (var piece in pieces)
            {
                if (piece is not null)
                {
                    said.Add(piece);
                }
            }

            return said;
        }

        // ---- partner facts ----------------------------------------------------------------------------------

        private IReadOnlyList<FactLine> Rows(params ReadOnlySpan<string> facts)
        {
            var rows = new List<FactLine>(facts.Length);
            foreach (var fact in facts)
            {
                if (Row(fact) is { } row)
                {
                    rows.Add(row);
                }
            }

            return rows;
        }

        private FactLine? Row(string fact)
        {
            FactLine? Line(BatteryFactsStr name, string? value, string? most, params ReadOnlySpan<BatteryFactsStr> shorter)
            {
                if (value is null)
                {
                    return null;
                }

                var names = new List<string>(shorter.Length);
                foreach (var way in shorter)
                {
                    names.Add(T(way));
                }

                return FactLine.Of(T(name), value, names) with { Held = most };
            }

            return fact switch
            {
                "power" => Measured?.Rate is { } rate and not 0
                    ? rate > 0
                        ? Line(BatteryFactsStr.BatteryFacts_Row_Taken, Watts(rate), MostWatts, BatteryFactsStr.BatteryFacts_Row_TakenShort)
                        : Line(BatteryFactsStr.BatteryFacts_Row_Drawn, Watts(rate), MostWatts, BatteryFactsStr.BatteryFacts_Row_DrawnShort)
                    : null,
                "energy" => Line(BatteryFactsStr.BatteryFacts_Row_Energy, Measured?.RemainingCapacity is { } left ? WattHours(left) : null, Measured?.FullCapacity is { } whole ? WattHours(whole) : null, BatteryFactsStr.BatteryFacts_Row_EnergyShort),
                "charge" => Line(BatteryFactsStr.BatteryFacts_Row_Charge, Percent, All),
                "health" => Line(BatteryFactsStr.BatteryFacts_Tag_Health, HealthText, All),
                "full" => Line(BatteryFactsStr.BatteryFacts_Row_Full, Measured?.FullCapacity is { } full ? WattHours(full) : null, null, BatteryFactsStr.BatteryFacts_Row_FullShort),
                "new" => Line(BatteryFactsStr.BatteryFacts_Row_New, Measured?.DesignCapacity is { } design ? WattHours(design) : null, null, BatteryFactsStr.BatteryFacts_Row_NewShort),
                "cycles" => Line(BatteryFactsStr.BatteryFacts_Row_Cycles, read.Pack?.Cycles is { } cycles ? LocaleFormat.Integer(locale, cycles) : null, null, BatteryFactsStr.BatteryFacts_Row_CyclesShort),
                "temperature" => Line(BatteryFactsStr.BatteryFacts_Name_Temperature, read.Pack?.TemperatureCelsius is { } celsius ? CpuDetailRules.Celsius(locale, celsius) : null, CpuDetailRules.Celsius(locale, Hottest), BatteryFactsStr.BatteryFacts_Name_TemperatureShort),
                "type" => Line(BatteryFactsStr.BatteryFacts_Row_Type, read.Pack?.Chemistry, null),
                "maker" => Line(BatteryFactsStr.BatteryFacts_Row_Maker, read.Pack?.Manufacturer, null),
                _ => throw new ArgumentOutOfRangeException(nameof(fact), fact, "no partner fact"),
            };
        }

        /// <summary>The kind's fact is not in what the pack says; before the pack has answered it is still being read.</summary>
        private FactCard Missing(FactWords? why = null)
            => read.PackSaid ? Off([why ?? T(BatteryFactsStr.BatteryFacts_Off_NotReported), .. Said(Charged)]) : Off(Strings.Get(locale, Str.Facts_Reading));

        // ---- the graph --------------------------------------------------------------------------------------

        /// <summary>
        /// [S-22283] The charge's hour behind and, where there is an estimate, the straight way to empty or to full: time runs evenly over both.
        /// Null before the hour's first reading.
        /// </summary>
        private FactHistory? Graph => Course is { } course && Ahead is { } ahead
            ? course with { Peak = Phrase(Clock(ahead), MostClock(ahead), t => T(_power.Charging ? BatteryFactsStr.BatteryFacts_Graph_FullAt : BatteryFactsStr.BatteryFacts_Graph_EmptyAt, "time", t)) }
            : Course;

        /// <summary>The graph without its end in words, for a card whose lines say when that is.</summary>
        private FactHistory? Course
        {
            get
            {
                if (read.Hour is not { HasReadings: true } hour || ChargeCourse.Plot(_power.Percent / 100.0, Ahead, _power.Charging, hour) is not { } plot)
                {
                    return null;
                }

                return new FactHistory(plot, FactHistories.Label(locale, T(BatteryFactsStr.BatteryFacts_Row_Charge), hour)) { Marked = false };
            }
        }

        /// <summary>[S-21977] The hour is asked for only where a card has room for it; without a charge there never is one.</summary>
        private FactAwaits Awaits => _power.Percent is null ? FactAwaits.None : FactAwaits.Graph;

        // ---- the kinds --------------------------------------------------------------------------------------

        private FactCard Time()
        {
            if (Ahead is { } ahead)
            {
                var most = MostAhead;
                var card = Of(Figure(Formatting.Duration(locale, ahead), Formatting.Duration(locale, most)));
                return card with
                {
                    Names = _power.Charging ? [T(BatteryFactsStr.BatteryFacts_Name_FullIn), Strings.Get(locale, Str.Details_Battery_FullIn)] : card.Names,

                    // Under an hour the figure is as short as they are; whole hours are said without the minutes ("1h", not "1:00h").
                    ShortFigures = ahead >= TimeSpan.FromHours(1) ? [Figure(ahead.Minutes == 0 ? ShortSpan.One(locale, ahead) : ShortSpan.Two(locale, ahead), ShortSpan.Two(locale, most))] : [],
                    Dot = FactFigure.Read(ShortSpan.One(locale, ahead)),
                    Note = _power.Charging ? Phrase(Clock(ahead), MostClock(ahead), t => T(BatteryFactsStr.BatteryFacts_Said_At, "time", t)) : Until,
                    Level = Level,
                    Context = Said(Charged, Power),
                    Stack = Said(Charged, Until, Power),
                    Rows = Rows("power", "energy", "health"),
                    Graph = Course,
                    Awaits = Awaits,
                };
            }

            if (Draining)
            {
                // Windows takes a minute or two for its first estimate after the plug is out.
                return Off([new(T(BatteryFactsStr.BatteryFacts_Off_NoEstimate), T(BatteryFactsStr.BatteryFacts_Off_NoEstimateShort)), .. Said(Charged)]);
            }

            // Plugged in there is no time left to say, and never a "--": what it does is the answer.
            return Doing() with { Names = [T(BatteryFactsStr.BatteryFacts_Name_Battery)], Rows = Rows("power", "energy", "health"), Graph = Graph, Awaits = Awaits };
        }

        /// <summary>What the battery does, as a word with the charge beside it; a card too small for both says the charge.</summary>
        private FactCard Doing()
        {
            var word = _power.Charging ? Strings.Get(locale, Str.Details_Battery_Charging)
                : Draining ? Strings.Get(locale, Str.Details_Battery_OnBattery)
                : T(BatteryFactsStr.BatteryFacts_PluggedIn);
            FactFigure Beside(string share) => FactFigure.Of(word, " " + share);
            return Of(Percent is { } beside ? Beside(beside) with { Held = [Beside(All)] } : FactFigure.Of(word)) with
            {
                Kind = FigureKind.Text,
                ShortFigures = Percent is { } percent ? [Figure(percent, All)] : [],
                Dot = _power.Percent is { } charge ? Bare(charge) : null,
                Glyph = Glyphs.Battery,
                // At 100% the figure has said that it is full.
                Note = Left ?? (_power is { OnMains: true, Charging: false } && !Full ? new FactWords(T(BatteryFactsStr.BatteryFacts_Said_NotCharging)) : null),
                Level = Level,
                Context = Said(Power),
            };
        }

        private FactCard Status() => Doing() with { Rows = Rows("power", "energy", "health"), Graph = Graph, Awaits = Awaits };

        private FactCard Rate()
        {
            if (Measured?.Rate is { } rate and not 0)
            {
                var watts = Math.Abs((long)rate) / 1000.0;
                var card = Of(Figure(Watts(rate), MostWatts)) with
                {
                    ShortFigures = [Figure(Whole(Str.Details_Units_Watts, watts), Whole(Str.Details_Units_Watts, 88))],
                    Dot = Bare(watts) with { Held = [Bare(88)] },
                    Note = Left,
                    Context = Said(Charged, Until),
                    Rows = Rows("energy", "charge", "health", "cycles"),
                    Graph = Course,
                    Awaits = Awaits,
                };
                return rate < 0 ? card : card with { Names = [T(BatteryFactsStr.BatteryFacts_Name_Charging)], Tags = [T(BatteryFactsStr.BatteryFacts_Tag_Charge)] };
            }

            // Plugged in and not charging it gives and takes nothing.
            return _power is { OnMains: true, Charging: false }
                ? Of(FactFigure.Read(Whole(Str.Details_Units_Watts, 0))) with
                {
                    Note = T(BatteryFactsStr.BatteryFacts_Said_PluggedIn),
                    Context = Said(Charged),
                    Rows = Rows("energy", "charge", "health", "cycles"),
                    Graph = Graph,
                    Awaits = Awaits,
                }
                : Missing();
        }

        private FactCard Temperature()
        {
            if (read.Pack?.TemperatureCelsius is not { } celsius)
            {
                return Missing(new FactWords(T(BatteryFactsStr.BatteryFacts_Off_NoSensor), T(BatteryFactsStr.BatteryFacts_Off_NoSensorShort)));
            }

            string Degrees(double value) => LocaleFormat.Number(locale, value, 0);
            var level = FactLevels.BatteryTemperature(locale, celsius);
            var scale = new FactScale(
                Coldest,
                Hottest,
                celsius,
                CpuDetailRules.Celsius(locale, Coldest),
                new FactStop(FactLevels.BatteryWarm, T(BatteryFactsStr.BatteryFacts_Scale_Warm, "value", Degrees(FactLevels.BatteryWarm))),
                new FactStop(FactLevels.BatteryHot, T(BatteryFactsStr.BatteryFacts_Scale_Hot, "value", Degrees(FactLevels.BatteryHot))));
            return Of(Figure(CpuDetailRules.Celsius(locale, celsius), CpuDetailRules.Celsius(locale, Hottest))) with
            {
                Note = level.Word!,
                Level = level,
                SmallPicture = scale,
                Picture = scale,
                Context = Said(Power, Charged),
                Rows = Rows("power", "health", "cycles"),
            };
        }

        private FactCard Health()
        {
            if (Share is not { } share || HealthText is not { } text)
            {
                return Missing();
            }

            // The capacity it still has is a label under the large rail, so a small card says it in a wording that holds there too.
            var whenFull = Measured?.FullCapacity is { } full ? T(BatteryFactsStr.BatteryFacts_Said_WhenFull, "capacity", WattHours(full)) : null;
            var level = FactLevels.Health(locale, share);
            return Of(Figure(text, All)) with
            {
                Level = level,

                // Beside a figure the two capacities have no room; the count has.
                Tile = Said(level.Said, CyclesSaid),
                SmallPicture = new FactRail(share),
                Picture = new FactRail(share, whenFull is null ? null : (FactWords)whenFull, NewSaid),
                Context = Said(Kept is { } kept && whenFull is not null ? new FactWords(PartOf(kept), whenFull) : null, CyclesSaid),
                ContextTall = Said(CyclesSaid),
                GaugeNames = [T(BatteryFactsStr.BatteryFacts_Name_Health), T(BatteryFactsStr.BatteryFacts_Tag_Health)],
                Rows = Rows("full", "new", "cycles", "temperature"),
            };
        }

        private FactCard Capacity()
        {
            if (Measured?.FullCapacity is not { } full)
            {
                return Missing();
            }

            var alone = FactFigure.Read(WattHours(full));
            var card = Of(alone) with
            {
                ShortFigures = [FactFigure.Read(Whole(Str.Details_Units_WattHours, full / 1000.0))],
                Dot = Bare(full / 1000.0),
                Context = Said(CyclesSaid),
                Rows = Rows("cycles", "energy"),
            };
            if (Kept is not { } kept || Share is not { } share || HealthText is not { } health || Measured?.DesignCapacity is not { } design)
            {
                return card;
            }

            var ofNew = T(BatteryFactsStr.BatteryFacts_Said_OfNew, "percent", health);
            return card with
            {
                Figures = [FigureOf(kept), alone],
                Limit = new FactWords(T(BatteryFactsStr.BatteryFacts_Said_Of, "whole", kept.Whole)) { AsIs = true },
                SmallPicture = new FactRail(share),
                Picture = new FactRail(share, ofNew, design > full ? (FactWords)T(BatteryFactsStr.BatteryFacts_Said_Lost, "capacity", WattHours(design - full)) : null),
                Context = Said(ofNew, CyclesSaid),
                ContextTall = Said(CyclesSaid),
            };
        }

        private FactCard Cycles() => read.Pack?.Cycles is not { } cycles
            ? Missing()
            : Of(FactFigure.Of(LocaleFormat.Integer(locale, cycles))) with
            {
                Note = HealthSaid,
                Context = Said(Holds(BatteryFactsStr.BatteryFacts_Said_Holds)),
                Rows = Rows("health", "temperature"),
            };

        /// <summary>"holds 66.5 of 70.0 Wh", then what it holds alone.</summary>
        private FactWords? Holds(BatteryFactsStr sentence) => Measured?.FullCapacity is not { } full ? null
            : Kept is { } kept
                ? new(T(sentence, "capacity", PartOf(kept)), T(sentence, "capacity", WattHours(full)))
                : new(T(sentence, "capacity", WattHours(full)));

        private FactCard WhenNew() => Measured?.DesignCapacity is not { } design
            ? Missing()
            : Of(FactFigure.Read(WattHours(design))) with
            {
                ShortFigures = [FactFigure.Read(Whole(Str.Details_Units_WattHours, design / 1000.0))],
                Dot = Bare(design / 1000.0),
                Context = Said(
                    Measured?.FullCapacity is { } full
                        ? new FactWords(T(BatteryFactsStr.BatteryFacts_Said_NowHolds, "capacity", WattHours(full)), T(BatteryFactsStr.BatteryFacts_Said_Now, "capacity", WattHours(full)))
                        : null,
                    HealthSaid),
                Rows = Rows("full", "health", "cycles"),
            };

        private FactCard Voltage()
        {
            if (read.Pack?.VoltageMillivolts is not { } millivolts)
            {
                return Missing();
            }

            var volts = millivolts / 1000.0;
            return Of(Figure(BatteryDetailRules.Volts(locale, millivolts), BatteryDetailRules.Volts(locale, 10_000))) with
            {
                ShortFigures =
                [
                    FactFigure.Read(Strings.Format(locale, Str.Details_Units_Volts, ("value", LocaleFormat.Number(locale, volts, 1)))),
                    FactFigure.Read(Whole(Str.Details_Units_Volts, volts)),
                ],
                Dot = Bare(volts),
                Context = Said(
                    Percent is { } percent
                        ? Phrase(percent, All, p => T(BatteryFactsStr.BatteryFacts_Said_AtCharge, "percent", p), p => T(BatteryFactsStr.BatteryFacts_Said_AtPercent, "percent", p))
                        : null,
                    Power),
                Rows = Rows("charge", "power", "temperature"),
            };
        }

        private FactCard Type() => read.Pack?.Chemistry is not { } type
            ? Missing()
            : Of(FactFigure.Of(type)) with
            {
                Kind = FigureKind.Text,
                Glyph = Glyphs.Battery,
                Context = Said(
                    read.Pack?.Manufacturer is { } maker
                        ? new FactWords(T(BatteryFactsStr.BatteryFacts_Said_MadeBy, "maker", maker), T(BatteryFactsStr.BatteryFacts_Said_By, "maker", maker))
                        : null,
                    NewSaid),
                Rows = Rows("maker", "new", "cycles"),
            };

        private FactCard Maker() => read.Pack?.Manufacturer is not { } maker
            ? Missing()
            : Of(FactFigure.Of(maker)) with
            {
                Kind = FigureKind.Text,
                Glyph = Glyphs.Battery,
                Context = Said(read.Pack?.Chemistry is { } type ? new FactWords(type) { AsIs = true } : null, NewSaid),
                Rows = Rows("type", "new", "cycles"),
            };
    }
}
