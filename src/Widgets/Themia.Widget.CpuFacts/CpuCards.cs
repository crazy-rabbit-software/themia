using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.CpuFacts;

/// <summary>What a processor's card is made of: one read of its figures, and what its box let it ask for besides.</summary>
/// <param name="Figures">The processor's figures with the counts of the same tick.</param>
/// <param name="Now">When they were read.</param>
/// <param name="Load">The load's last hour; null: not asked for.</param>
/// <param name="Programs">What uses the processor most, the busiest first; none: not asked for, or not read yet.</param>
internal sealed record CpuRead(CpuFigures Figures, DateTimeOffset Now, MeterSpan? Load, IReadOnlyList<FactProgram> Programs);

/// <summary>
/// [S-21975] The processor's nine facts as cards: for each its names, its figure, what stands in its context, its picture, its partner facts
/// and its causes. What of it stands in a box is the card's. Pure.
/// </summary>
internal static class CpuCards
{
    public static FactCard Of(string key, CpuRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var says = new Says(read);
        return key switch
        {
            "temperature" => Temperature(read, says),
            "speed" => Speed(read, says),
            "uptime" => Uptime(read),
            "baseSpeed" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_CpuBaseSpeed_Label.Text(), Str.Details_Cpu_BaseSpeed.Text()], CpuFactsStr.CpuFacts_Card_TagBase,
                Gigahertz(read.Figures.BaseMhz)) with
            {
                ShortFigures = Short(read.Figures.BaseMhz),
                Dot = Tenths(read.Figures.BaseMhz),
                Context = Known(says.SpeedNow, says.Chip),
                Rows = Known(says.SpeedRow, says.CoresRow, says.LogicalRow),
            },
            "cores" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_Card_Cores.Text()], CpuFactsStr.CpuFacts_Card_TagCores, Count(read.Figures.Cores)) with
            {
                Context = Known(says.Logical, says.Chip),
                Rows = Known(says.LogicalRow, says.BaseRow, says.SpeedRow, says.ChipRow),
            },
            "logical" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_CpuLogical_Label.Text(), CpuFactsStr.CpuFacts_Card_LogicalCpus.Text()], CpuFactsStr.CpuFacts_Card_TagLogical, Count(read.Figures.Logical)) with
            {
                Context = Known(says.OnCores, says.Chip),
                Rows = Known(says.CoresRow, says.BaseRow, says.SpeedRow, says.ChipRow),
            },
            "processes" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_CpuProcesses_Label.Text()], CpuFactsStr.CpuFacts_CpuProcesses_Label, Count(read.Figures.Processes, room: 1000)) with
            {
                Tile = Known(says.Threads),
                Awaits = FactAwaits.Causes,
                Context = Known(says.Busiest, says.Threads),
                Rows = Known(says.ThreadsRow, says.LoadRow),
                Causes = says.Causes(first: true),
            },
            "threads" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_CpuThreads_Label.Text()], CpuFactsStr.CpuFacts_Card_TagThreads, Count(read.Figures.Threads, room: 10_000)) with
            {
                Tile = Known(says.Each(read.Figures.Threads)),
                Dot = Thousands(read.Figures.Threads),
                Context = Known(says.InProcesses, says.Each(read.Figures.Threads)),
                Rows = Known(says.ProcessesRow, says.HandlesRow, says.LoadRow),
            },
            "handles" => Constant(CpuKinds.Of(key), [CpuFactsStr.CpuFacts_Card_Handles.Text(), CpuFactsStr.CpuFacts_CpuHandles_Label.Text()], CpuFactsStr.CpuFacts_Card_TagHandles, Count(read.Figures.Handles)) with
            {
                ShortFigures = Known(Thousands(read.Figures.Handles)),
                Dot = Thousands(read.Figures.Handles),
                Tile = Known(says.Each(read.Figures.Handles)),
                Context = Known(says.InProcesses, says.Each(read.Figures.Handles)),
                Rows = Known(says.ProcessesRow, says.ThreadsRow, says.LoadRow),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "not a fact of the processor"),
        };
    }

    private static FactCard Temperature(CpuRead read, Says says)
    {
        string[] names = [CpuFactsStr.CpuFacts_CpuTemperature_Label.Text(), CpuFactsStr.CpuFacts_Card_Temp.Text()];
        string[] tags = [CpuFactsStr.CpuFacts_Card_TagCpu.Text()];
        if (read.Figures.Temperature is not { } heat)
        {
            return FactCard.Unread(FactClass.Live, names, tags, new FactWords(CpuFactsStr.CpuFacts_Card_NotReported.Text()), new FactWords(CpuFactsStr.CpuFacts_Card_NoSensor.Text()));
        }

        var locale = Strings.Current;
        var scale = new FactScale(20, 110, heat.Celsius, CpuDetailRules.Celsius(locale, 20),
            new FactStop(FactLevels.CpuWarm, CpuFactsStr.CpuFacts_Card_Warm.Format(("degrees", LocaleFormat.Integer(locale, (long)FactLevels.CpuWarm)))),
            new FactStop(FactLevels.CpuHot, CpuFactsStr.CpuFacts_Card_Hot.Format(("degrees", LocaleFormat.Integer(locale, (long)FactLevels.CpuHot)))));
        return new FactCard(FactClass.Live, names, [FactFigure.Read(CpuDetailRules.Celsius(locale, heat.Celsius)) with { Held = [FactFigure.Read(CpuDetailRules.Celsius(locale, 100))] }])
        {
            Tags = tags,
            ShortFigures = [Degrees(heat.Celsius) with { Held = [Degrees(100)] }],
            Dot = FactFigure.Of(LocaleFormat.Integer(locale, (long)Math.Round(heat.Celsius))) with { Held = [FactFigure.Of("100")] },
            Awaits = FactAwaits.Causes | FactAwaits.Graph,
            Level = FactLevels.CpuTemperature(locale, heat.Celsius),
            Context = Known(says.Load, new FactWords((heat.Source switch
            {
                CpuTemperatureSource.CoreTemp => CpuFactsStr.CpuFacts_Card_CoreTemp,
                CpuTemperatureSource.HwInfo => CpuFactsStr.CpuFacts_Card_Hwinfo,
                _ => CpuFactsStr.CpuFacts_Card_BoardSensor,
            }).Text())),
            SmallPicture = scale,
            Picture = scale,
            Rows = Known(says.LoadRow, says.SpeedRow),
            Causes = says.Causes(),
            Graph = says.LoadGraph(),
        };

        FactFigure Degrees(double celsius) => FactFigure.Of(LocaleFormat.Integer(locale, (long)Math.Round(celsius)), "°");
    }

    private static FactCard Speed(CpuRead read, Says says)
    {
        string[] names = [CpuFactsStr.CpuFacts_CpuSpeed_Label.Text()];
        string[] tags = [CpuFactsStr.CpuFacts_Card_TagCpu.Text()];
        if (read.Figures.Mhz is not { } speed)
        {
            return FactCard.Unread(FactClass.Live, names, tags, new FactWords(CpuFactsStr.CpuFacts_Card_NotReported.Text()));
        }

        return new FactCard(FactClass.Live, names, [Gigahertz(speed)!])
        {
            Tags = tags,
            ShortFigures = Short(speed),
            Dot = Tenths(speed),
            Awaits = FactAwaits.Causes | FactAwaits.Graph,
            Level = read.Figures.BaseMhz is { } rated ? FactLevels.Speed(Strings.Current, speed, rated) : null,
            Context = Known(says.Base, says.Load),
            Rows = Known(says.LoadRow, says.HeatRow, says.BaseRow),
            Causes = says.Causes(),
            Graph = says.LoadGraph(),
        };
    }

    private static FactCard Uptime(CpuRead read)
    {
        string[] names = [CpuFactsStr.CpuFacts_Card_UpTime.Text()];
        string[] tags = [CpuFactsStr.CpuFacts_Card_TagUp.Text()];
        if (read.Figures.Uptime is not { } up)
        {
            return FactCard.Unread(FactClass.Live, names, tags, new FactWords(CpuFactsStr.CpuFacts_Card_NotReported.Text()));
        }

        var locale = Strings.Current;
        var restart = (read.Now - up).ToLocalTime().DateTime;

        // Any day of a week, late in the evening: the widest a restart is written.
        DateTime[] days = [.. Enumerable.Range(0, 7).Select(d => new DateTime(2025, 12, 22 + d, 22, 58, 0))];

        // The moment never stands without what it is of.
        FactWords[] since = [Since(restart, up < TimeSpan.FromDays(7), [.. days.Select(d => Since(d, week: true))])];
        var figure = FactFigure.Read(Long(up)) with { Held = [FactFigure.Read(Long(new TimeSpan(9, 23, 0, 0)))] };
        return new FactCard(FactClass.Live, names, [figure])
        {
            Tags = tags,
            Dot = new FactFigure(figure.Parts[0] with { Unit = figure.Parts[0].Unit.TrimEnd() }),
            Context = since,
            Line = [new FactWords([.. since[0].Ways.Where((_, i) => i > 0)]) { Held = [.. since[0].Held.Select(h => new FactWords(h.Ways[1], h.Ways[2]))] }],

            // The week's rail from the first visible part of a day until it is full: then it says nothing any more.
            Picture = up < TimeSpan.FromHours(3) || up >= TimeSpan.FromDays(7) ? null : new FactRail(1, LocaleFormat.Relative(locale, RelativeUnit.Day, -7), LocaleFormat.Relative(locale, TimeSpan.Zero), Math.Clamp(1 - (up / TimeSpan.FromDays(7)), 0, 1)),
        };

        // Always two units, so the hours do not come and go ("3d 0h"); under an hour its minutes, no seconds that tick.
        string Long(TimeSpan span) => span < TimeSpan.FromHours(1) ? Formatting.Duration(locale, span) : Formatting.Duration(locale, span, 2, zeros: true);

        string Time(DateTime at) => LocaleFormat.Time(locale, at);

        // Within the week its weekday names the day; before it only the date does.
        string Near(DateTime at, bool week) => week
            ? Strings.Format(locale, Str.WidgetsC_Stocks_WeekdayTime, ("weekday", LocaleFormat.WeekdayName(locale, at.DayOfWeek, NameWidth.Short)), ("time", Time(at)))
            : LocaleFormat.Date(locale, at, DateStyle.MonthDayShort);
        FactWords Since(DateTime at, bool week, params IReadOnlyList<FactWords> held)
        {
            var whole = Strings.Format(locale, Str.Links_DayAndTime, ("day", LocaleFormat.Date(locale, at, DateStyle.WeekdayMonthDayShort)), ("time", Time(at)));
            string At(string when) => CpuFactsStr.CpuFacts_Card_LastRestartAt.Format(("when", when));
            return new FactWords(At(whole), At(Near(at, week)), CpuFactsStr.CpuFacts_Card_Since.Format(("when", Near(at, week)))) { Held = held };
        }
    }

    /// <summary>A count or a rated speed; not reported where Windows does not say it.</summary>
    private static FactCard Constant(Themia.Sdk.MetricKind kind, IReadOnlyList<string> names, CpuFactsStr tag, FactFigure? figure)
        => figure is null
            ? FactCard.Unread(kind.Class, names, [tag.Text()], new FactWords(CpuFactsStr.CpuFacts_Card_NotReported.Text()))
            : new FactCard(kind.Class, names, [figure]) { Tags = [tag.Text()] };

    /// <summary>A count with the room of <paramref name="room"/>, so a card does not turn between 999 and 1,000 processes.</summary>
    private static FactFigure? Count(long? value, long room = 0)
    {
        if (value is not (>= 0 and var count))
        {
            return null;
        }

        var figure = FactFigure.Of(LocaleFormat.Integer(Strings.Current, count));
        return count < room ? figure with { Held = [FactFigure.Of(LocaleFormat.Integer(Strings.Current, room))] } : figure;
    }

    private static FactFigure? Gigahertz(double? megahertz) => megahertz is > 0 and var known ? FactFigure.Read(CpuDetailRules.Gigahertz(Strings.Current, known)) : null;

    /// <summary>"3.4 GHz": one decimal, for a small card.</summary>
    private static IReadOnlyList<FactFigure> Short(double? megahertz)
        => megahertz is > 0 and var known
            ? [FactFigure.Read(Strings.Format(Strings.Current, Str.Details_Units_Gigahertz, ("value", LocaleFormat.Number(Strings.Current, known / 1000, 1))))]
            : [];

    /// <summary>"3.4", for the least card.</summary>
    private static FactFigure? Tenths(double? megahertz)
        => megahertz is > 0 and var known ? FactFigure.Of(LocaleFormat.Number(Strings.Current, known / 1000, 1)) : null;

    /// <summary>"98k" for 98,412: a count of thousands, for a small card; null under a thousand.</summary>
    private static FactFigure? Thousands(long? value)
        => value is >= 1000 and var many ? FactFigure.Read(CpuFactsStr.CpuFacts_Card_Thousands.Format(("count", LocaleFormat.Integer(Strings.Current, many / 1000)))) : null;

    private static IReadOnlyList<T> Known<T>(params IEnumerable<T?> values)
        where T : class
        => [.. values.OfType<T>()];

    /// <summary>What the cards say of each other's facts: a phrase for a context, a row for the partners; null where Windows does not say it.</summary>
    private sealed class Says(CpuRead read)
    {
        private readonly CpuFigures _figures = read.Figures;
        private readonly Locale _locale = Strings.Current;

        private string? Percent => _figures.Load is { } load ? Formatting.Percent(_locale, load) : null;

        private string All => Formatting.Percent(_locale, 1);

        public FactWords? Load => Percent is { } share ? LoadIs(share, LoadIs(All)) : null;

        private static FactWords LoadIs(string share, params IReadOnlyList<FactWords> held)
            => new(CpuFactsStr.CpuFacts_Card_LoadIs.Format(("percent", share)), CpuFactsStr.CpuFacts_Card_LoadIsShort.Format(("percent", share))) { Held = held };

        public FactWords? Base => Gigahertz(_figures.BaseMhz) is { } rated
            ? new FactWords(CpuFactsStr.CpuFacts_Card_BaseLong.Format(("speed", rated.Text)), CpuFactsStr.CpuFacts_Card_BaseShort.Format(("number", rated.Parts[0].Number)))
            : null;

        public FactWords? SpeedNow => Gigahertz(_figures.Mhz) is { } speed ? new FactWords(CpuFactsStr.CpuFacts_Card_Now.Format(("speed", speed.Text)), CpuFactsStr.CpuFacts_Card_Now.Format(("speed", speed.Parts[0].Number))) : null;

        public FactWords? Chip => _figures.Name is { Length: > 0 } name ? new FactWords(name) { AsIs = true } : null;

        public FactWords? Logical => Count(_figures.Logical) is { } count
            ? new FactWords(CpuFactsStr.CpuFacts_Card_LogicalOf.Format(("count", count.Text)), CpuFactsStr.CpuFacts_Card_LogicalOfShort.Format(("count", count.Text)))
            : null;

        public FactWords? OnCores => Count(_figures.Cores) is { } count ? new FactWords(CpuFactsStr.CpuFacts_Card_OnCores.Format(("count", count.Text))) : null;

        public FactWords? InProcesses => Count(_figures.Processes) is { } count ? new FactWords(CpuFactsStr.CpuFacts_Card_InProcesses.Format(("count", count.Text))) : null;

        public FactWords? Threads => Count(_figures.Threads) is { } count ? new FactWords(CpuFactsStr.CpuFacts_Card_ThreadsIs.Format(("count", count.Text))) : null;

        public FactWords? Each(long? of)
            => of is { } all && _figures.Processes is > 0 and var processes
                ? Each(LocaleFormat.Integer(_locale, (long)Math.Round((double)all / processes)))
                : null;

        private static FactWords Each(string count)
            => new(CpuFactsStr.CpuFacts_Card_EachProcess.Format(("count", count)));

        public FactWords? Busiest
        {
            get
            {
                if (read.Programs is not [var first, ..])
                {
                    return null;
                }

                return Whole(Formatting.Percent(_locale, first.Sample.Cpu), Whole(All));

                FactWords Whole(string share, params IReadOnlyList<FactWords> held)
                    => new([.. new[] { first.Name, first.Short ?? first.Name }.Distinct().Select(name => CpuFactsStr.CpuFacts_Card_Busiest.Format(("program", name), ("percent", share)))]) { Held = held };
            }
        }

        public FactLine? LoadRow => _figures.Load is { } load ? FactLine.Percent(CpuFactsStr.CpuFacts_Card_Load.Text(), load) with { Held = All } : null;

        public FactLine? HeatRow => _figures.Temperature is { } heat
            ? FactLine.Of(CpuFactsStr.CpuFacts_CpuTemperature_Label.Text(), CpuDetailRules.Celsius(_locale, heat.Celsius), CpuFactsStr.CpuFacts_Card_Temp.Text()) with { Held = CpuDetailRules.Celsius(_locale, 100) }
            : null;

        public FactLine? SpeedRow => Row(CpuFactsStr.CpuFacts_CpuSpeed_Label.Text(), Gigahertz(_figures.Mhz));

        public FactLine? BaseRow => Row(Str.Details_Cpu_BaseSpeed.Text(), Gigahertz(_figures.BaseMhz));

        public FactLine? CoresRow => Row(Str.Details_Cpu_Cores.Text(), Count(_figures.Cores));

        public FactLine? LogicalRow => Row(Str.Details_Cpu_Logical.Text(), Count(_figures.Logical));

        public FactLine? ProcessesRow => Row(Str.Details_Cpu_Processes.Text(), Count(_figures.Processes));

        public FactLine? ThreadsRow => Row(Str.Details_Cpu_Threads.Text(), Count(_figures.Threads));

        public FactLine? HandlesRow => Row(Str.Details_Cpu_Handles.Text(), Count(_figures.Handles));

        public FactLine? ChipRow => _figures.Name is { Length: > 0 } name ? FactLine.Of(CpuFactsStr.CpuFacts_Card_Processor.Text(), name) : null;

        public FactCauses? Causes(bool first = false)
            => FactPrograms.Causes(CpuFactsStr.CpuFacts_Card_Using.Text(), read.Programs, s => Formatting.Percent(_locale, s.Cpu), first);

        public FactGraph? LoadGraph()
            => FactHistories.Of(read.Load, CpuFactsStr.CpuFacts_Card_Load.Text(), 1, share => Formatting.Percent(_locale, share)) is { } graph ? graph with { Other = true } : null;

        private static FactLine? Row(string name, FactFigure? value) => value is null ? null : FactLine.Of(name, value.Text);
    }
}
