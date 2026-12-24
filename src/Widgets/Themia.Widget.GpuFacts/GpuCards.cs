using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.GpuFacts;

/// <summary>[S-22242] What each GPU fact says on the one card: its record from one read of one adapter. Pure.</summary>
internal static class GpuCards
{
    /// <summary>The temperature's scale, in °C; its end moves up where the driver allows more.</summary>
    private const double ScaleLow = 20, ScaleHigh = 105, OverHot = 15;

    /// <summary>The record of the fact <paramref name="key"/>.</summary>
    /// <param name="locale">The language.</param>
    /// <param name="key">The kind's key (<see cref="GpuKinds"/>).</param>
    /// <param name="detail">The adapter's read.</param>
    /// <param name="several">Whether the PC has more than one adapter: every card then says whose fact it is.</param>
    /// <param name="load">The adapter's load over the last hour, 0..1; null: not asked for, or not read yet.</param>
    public static FactCard Of(Locale locale, string key, GpuDetail detail, bool several = false, MeterSpan? load = null)
    {
        ArgumentNullException.ThrowIfNull(detail);
        var card = Read(locale, key, detail, several, load);
        return card.Off is not null ? card : FactHolds.With(card, [.. Widest(detail).Select(d => Read(locale, key, d, several, null))]);
    }

    /// <summary>[S-22247] The widest reads of the same adapter: no part of its cards comes, goes or changes its step because a value has a digit more.</summary>
    private static IEnumerable<GpuDetail> Widest(GpuDetail detail)
    {
        var wide = detail with
        {
            Load = detail.Load is null ? null : 100,
            Sensors = detail.Sensors with
            {
                Celsius = detail.Sensors.Celsius is null ? null : 100,
                FanRpm = Turning(detail, 8888),
                CoreMhz = detail.Sensors.CoreMhz is null ? null : 8888,
                MemoryMhz = detail.Sensors.MemoryMhz is null ? null : 88888,
            },
        };
        ulong? Used(ulong? used, ulong total, Func<ulong, ulong> of) => used is null || total == 0 ? used : of(total);
        yield return wide with { DedicatedUsed = Used(detail.DedicatedUsed, detail.DedicatedTotal, t => FactBytes.WidestAlone(t)), SharedUsed = Used(detail.SharedUsed, detail.SharedTotal, t => FactBytes.WidestAlone(t)) };
        yield return wide with { DedicatedUsed = Used(detail.DedicatedUsed, detail.DedicatedTotal, t => t - FactBytes.WidestAlone(t)), SharedUsed = Used(detail.SharedUsed, detail.SharedTotal, t => t - FactBytes.WidestAlone(t)) };

        // A fan that turns slowly has three digits.
        yield return wide with
        {
            Sensors = wide.Sensors with { FanRpm = Turning(detail, 888) },
            DedicatedUsed = Used(detail.DedicatedUsed, detail.DedicatedTotal, t => t),
            SharedUsed = Used(detail.SharedUsed, detail.SharedTotal, t => t),
        };
    }

    /// <summary>A fan that turns, at <paramref name="rpm"/>; one that stands is in another state, with no other value to hold a place for.</summary>
    private static double? Turning(GpuDetail detail, double rpm) => detail.Sensors.FanRpm is { } now && Math.Round(now) > 0 ? rpm : detail.Sensors.FanRpm;

    private static FactCard Read(Locale locale, string key, GpuDetail detail, bool several, MeterSpan? load)
    {
        var kind = GpuKinds.Of(key);
        var card = key switch
        {
            "dedicated" => Dedicated(locale, kind, detail, several),
            "shared" => Shared(locale, kind, detail),
            "temperature" => Temperature(locale, kind, detail),
            "fan" => Fan(locale, kind, detail),
            "clock" => Clock(locale, kind, detail),
            "memoryClock" => MemoryClock(locale, kind, detail),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no GPU fact"),
        };
        if (card.Off is not null)
        {
            return card;
        }

        var adapter = Adapter(detail);
        IReadOnlyList<FactWords> With(IReadOnlyList<FactWords> pieces) => several && key != "dedicated" ? [.. pieces, adapter] : pieces;
        return card with
        {
            Context = With(card.Context),
            ContextTall = card.ContextTall is { } tall ? With(tall) : null,
            Awaits = Loads(key) ? FactAwaits.OtherGraph : FactAwaits.None,
            Graph = Loads(key) && FactHistories.Of(load, GpuFactsStr.GpuFacts_Row_Load.Text(locale), 1, value => Formatting.Percent(locale, value)) is { } hour
                ? hour with { Other = true, Peak = new FactWords(hour.Peak!.Ways) { Held = [Strings.Format(locale, Str.Facts_Peak, ("value", Formatting.Percent(locale, 1)))] } }
                : null,
        };
    }

    /// <summary>[S-22244] Whether the adapter's load stands under the fact <paramref name="key"/>: what moves with it.</summary>
    public static bool Loads(string key) => key is "temperature" or "fan" or "clock";

    /// <summary>[S-22243] The card without a reading: <paramref name="reasons"/> why, the first the plainest.</summary>
    public static FactCard Unread(Locale locale, string key, params IReadOnlyList<FactWords> reasons)
    {
        var kind = GpuKinds.Of(key);
        return FactCard.Unread(kind.Class, Names(locale, kind), Tags(locale, key), reasons);
    }

    /// <summary>[S-22243] The card on a PC without a graphics adapter.</summary>
    public static FactCard NoAdapter(Locale locale, string key)
        => Unread(locale, key, new FactWords(GpuFactsStr.Details_Gpu_None.Text(locale), GpuFactsStr.GpuFacts_NoAdapterShort.Text(locale)));

    private static FactCard NotReported(Locale locale, MetricKind kind, GpuDetail detail)
        => Unread(locale, kind.Key, GpuFactsStr.GpuFacts_NotReported.Text(locale), Adapter(detail));

    private static FactCard Card(Locale locale, MetricKind kind, IReadOnlyList<FactFigure> figures)
        => new(kind.Class, Names(locale, kind), figures) { Tags = Tags(locale, kind.Key) };

    private static IReadOnlyList<string> Names(Locale locale, MetricKind kind)
    {
        var name = kind.Label.Text(locale);
        return kind.Key switch
        {
            "shared" => [name, GpuFactsStr.GpuFacts_Short_Shared.Text(locale)],
            "temperature" => [name, GpuFactsStr.GpuFacts_Short_Temperature.Text(locale)],
            "memoryClock" => [name, GpuFactsStr.GpuFacts_Short_MemoryClock.Text(locale)],
            _ => [name],
        };
    }

    private static IReadOnlyList<string> Tags(Locale locale, string key) => [(key switch
    {
        "dedicated" => GpuFactsStr.GpuFacts_Tag_Dedicated,
        "shared" => GpuFactsStr.GpuFacts_Tag_Shared,
        "fan" => GpuFactsStr.GpuFacts_Tag_Fan,
        "memoryClock" => GpuFactsStr.GpuFacts_Tag_MemoryClock,
        _ => GpuFactsStr.GpuFacts_Tag_Gpu,
    }).Text(locale)];

    // ---- the kinds ----------------------------------------------------------------------------------------

    private static FactCard Dedicated(Locale locale, MetricKind kind, GpuDetail detail, bool several)
    {
        if (detail.DedicatedTotal == 0)
        {
            // [S-22243] An integrated adapter: it works in the PC's memory, which the shared memory's card shows.
            return Unread(locale, kind.Key,
                new FactWords(GpuFactsStr.GpuFacts_NoneOfItsOwn.Text(locale), GpuFactsStr.GpuFacts_Integrated.Text(locale)),
                new FactWords(GpuFactsStr.GpuFacts_UsesPcMemory.Text(locale), GpuFactsStr.GpuFacts_UsesPcMemoryShort.Text(locale)));
        }

        if (detail.DedicatedUsed is not { } read)
        {
            return NotReported(locale, kind, detail);
        }

        var (used, total) = (Math.Min(read, detail.DedicatedTotal), detail.DedicatedTotal);
        var share = (double)used / total;
        var free = Free(locale, used, total);
        var adapter = Adapter(detail);
        return Card(locale, kind, FactBytes.Figures(locale, used, total)) with
        {
            Limit = FactBytes.Limit(locale, total),
            Level = FactLevels.Memory(locale, share) is { Colour: ColourRole.Critical } level ? level with { Short = GpuFactsStr.GpuFacts_Full.Text(locale) } : FactLevels.Memory(locale, share),
            SmallPicture = new FactRail(share),
            Picture = new FactRail(share, Used(locale, share)),

            // Whose memory it is comes first where there are several, last where there is one.
            Context = several ? [adapter, free] : [free, adapter],
            Rows = Rows(LoadRow(locale, detail), TemperatureRow(locale, detail), SharedRow(locale, detail)),
        };
    }

    private static FactCard Shared(Locale locale, MetricKind kind, GpuDetail detail)
    {
        if (detail.SharedUsed is not { } read || detail.SharedTotal == 0)
        {
            return NotReported(locale, kind, detail);
        }

        var (used, total) = (Math.Min(read, detail.SharedTotal), detail.SharedTotal);
        var share = (double)used / total;
        var card = Card(locale, kind, FactBytes.Figures(locale, used, total));
        var integrated = detail.DedicatedTotal == 0;
        return card with
        {
            Names = integrated ? [GpuFactsStr.GpuFacts_SharedOnly.Text(locale), .. card.Names.Skip(1)] : card.Names,
            Limit = FactBytes.Limit(locale, total),
            Dot = FactFigure.Of(card.Figures[0].Parts[0].Number) with { StandIn = true },
            SmallPicture = new FactRail(share),
            Picture = new FactRail(share, Used(locale, share)),
            Context = [Free(locale, used, total), integrated
                ? new FactWords(GpuFactsStr.GpuFacts_OnlyShared.Text(locale), GpuFactsStr.GpuFacts_NoneOfItsOwn.Text(locale), GpuFactsStr.GpuFacts_Integrated.Text(locale))
                : new FactWords(GpuFactsStr.GpuFacts_PartOfPc.Text(locale), GpuFactsStr.GpuFacts_PartOfPcShort.Text(locale))],
            Rows = Rows(MemoryRow(locale, detail), LoadRow(locale, detail)),
        };
    }

    private static FactCard Temperature(Locale locale, MetricKind kind, GpuDetail detail)
    {
        if (detail.Sensors.Celsius is not { } celsius)
        {
            return NotReported(locale, kind, detail);
        }

        // [S-22241] The driver's own limits where it names them; the table's until then.
        var (warm, hot) = detail.Sensors.Limits ?? (FactLevels.GpuWarm, FactLevels.GpuHot);
        FactStop Stop(double at, LocalText text) => new(at, text.Format(locale, ("value", LocaleFormat.Number(locale, at, 0))));
        var scale = new FactScale(ScaleLow, Math.Max(ScaleHigh, hot + OverHot), celsius, CpuDetailRules.Celsius(locale, ScaleLow),
            Stop(warm, GpuFactsStr.GpuFacts_WarmAt.Local()), Stop(hot, GpuFactsStr.GpuFacts_HotAt.Local()));
        return Card(locale, kind, [FactFigure.Read(CpuDetailRules.Celsius(locale, celsius))]) with
        {
            Level = FactLevels.GpuTemperature(locale, celsius, warm, hot),
            SmallPicture = scale,
            Picture = scale,
            Context = Pieces(LoadPiece(locale, detail), FanPiece(locale, detail)),
            Rows = Rows(ClockRow(locale, detail), MemoryRow(locale, detail)),
        };
    }

    private static FactCard Fan(Locale locale, MetricKind kind, GpuDetail detail)
    {
        if (detail.Sensors.FanRpm is not { } rpm)
        {
            return NotReported(locale, kind, detail);
        }

        var stands = Math.Round(rpm) <= 0;
        var card = Card(locale, kind, [stands ? FactFigure.Of(GpuFactsStr.GpuFacts_FanOff.Text(locale)) : FactFigure.Read(Rpm(locale, rpm))]);
        return card with
        {
            Kind = stands ? FigureKind.Text : FigureKind.Number,
            // Off is said in letters wherever it fits.
            Glyph = stands ? null : kind.Glyph,
            Note = LoadNote(locale, detail),
            Context = Pieces(TemperaturePiece(locale, detail)),
            Rows = Rows(LoadRow(locale, detail), ClockRow(locale, detail), MemoryRow(locale, detail)),
        };
    }

    private static FactCard Clock(Locale locale, MetricKind kind, GpuDetail detail)
        => detail.Sensors.CoreMhz is not { } mhz ? NotReported(locale, kind, detail) : Speed(locale, kind, mhz) with
        {
            Note = LoadNote(locale, detail),
            Context = Pieces(TemperaturePiece(locale, detail)),
            Rows = Rows(LoadRow(locale, detail), MemoryClockRow(locale, detail), FanRow(locale, detail)),
        };

    private static FactCard MemoryClock(Locale locale, MetricKind kind, GpuDetail detail)
        => detail.Sensors.MemoryMhz is not { } mhz ? NotReported(locale, kind, detail) : Speed(locale, kind, mhz) with
        {
            Context = Pieces(MemoryPiece(locale, detail), LoadPiece(locale, detail)),
            Rows = Rows(ClockRow(locale, detail), MemoryRow(locale, detail), LoadRow(locale, detail)),
        };

    /// <summary>A clock: "1,605 MHz", in a small card "1.6 GHz", in the least "1.6".</summary>
    private static FactCard Speed(Locale locale, MetricKind kind, double mhz)
    {
        var ghz = LocaleFormat.Number(locale, mhz / 1000, 1);
        return Card(locale, kind, [FactFigure.Read(GpuDetailRules.Megahertz(locale, mhz))]) with
        {
            ShortFigures = [FactFigure.Read(Strings.Format(locale, Str.Details_Units_Gigahertz, ("value", ghz)))],
            Dot = FactFigure.Of(ghz),
        };
    }

    // ---- the neighbours, as pieces and as rows ------------------------------------------------------------

    private static IReadOnlyList<FactWords> Pieces(params ReadOnlySpan<FactWords?> pieces) => [.. pieces.ToArray().OfType<FactWords>()];

    private static IReadOnlyList<FactLine> Rows(params ReadOnlySpan<FactLine?> rows) => [.. rows.ToArray().OfType<FactLine>()];

    /// <summary>"RTX 4070 Laptop GPU", in little room its model alone: "RTX 4070".</summary>
    private static FactWords Adapter(GpuDetail detail)
    {
        var name = GpuRules.ShortName(detail.Name);
        var end = new[] { " Laptop", " Max-Q", " Workstation", " Graphics" }.Select(tail => name.IndexOf(tail, StringComparison.OrdinalIgnoreCase)).Where(at => at > 0).DefaultIfEmpty(name.Length).Min();
        return new FactWords(name, end < name.Length ? name[..end] : string.Empty);
    }

    private static string? Share(Locale locale, GpuDetail detail) => detail.Load is { } load && double.IsFinite(load) ? Formatting.Percent(locale, load / 100) : null;

    private static string Rpm(Locale locale, double rpm) => Strings.Format(locale, Str.Details_Units_Rpm, ("value", LocaleFormat.Integer(locale, (long)Math.Round(rpm))));

    private static FactWords? LoadPiece(Locale locale, GpuDetail detail)
        => Share(locale, detail) is { } load ? new FactWords(GpuFactsStr.GpuFacts_Load.Format(locale, ("percent", load)), GpuFactsStr.GpuFacts_LoadShort.Format(locale, ("percent", load))) : null;

    /// <summary>"load 14%": the one reason under a fan or a clock.</summary>
    private static FactWords? LoadNote(Locale locale, GpuDetail detail) => Share(locale, detail) is { } load ? (FactWords)GpuFactsStr.GpuFacts_LoadShort.Format(locale, ("percent", load)) : null;

    private static FactWords? TemperaturePiece(Locale locale, GpuDetail detail)
        => detail.Sensors.Celsius is { } c && CpuDetailRules.Celsius(locale, c) is var read
            ? new FactWords(GpuFactsStr.GpuFacts_At.Format(locale, ("temperature", read)), GpuFactsStr.GpuFacts_AtShort.Format(locale, ("temperature", read)))
            : null;

    private static FactWords? FanPiece(Locale locale, GpuDetail detail)
        => detail.Sensors.FanRpm is not { } rpm ? null
            : Math.Round(rpm) <= 0 ? (FactWords)GpuFactsStr.GpuFacts_FanIsOff.Text(locale)
            : GpuFactsStr.GpuFacts_FanAt.Format(locale, ("speed", Rpm(locale, rpm)));

    private static FactWords? MemoryPiece(Locale locale, GpuDetail detail)
        => detail is not { DedicatedUsed: { } used, DedicatedTotal: > 0 and var total } ? null
            : new FactWords(
                GpuFactsStr.GpuFacts_Used.Format(locale, ("amount", FactBytes.Of(locale, Math.Min(used, total), total))),
                GpuFactsStr.GpuFacts_Used.Format(locale, ("amount", FactBytes.Amount(locale, Math.Min(used, total), total))));

    private static string Used(Locale locale, double share) => GpuFactsStr.GpuFacts_Used.Format(locale, ("amount", Formatting.Percent(locale, share)));

    private static string Free(Locale locale, ulong used, ulong total) => GpuFactsStr.GpuFacts_Free.Format(locale, ("amount", FactBytes.Amount(locale, total - used, total)));

    private static FactLine? LoadRow(Locale locale, GpuDetail detail)
        => Share(locale, detail) is { } load ? FactLine.Of(GpuFactsStr.GpuFacts_Row_Load.Text(locale), load, Strings.Get(locale, Str.Details_Gpu_Load)) : null;

    private static FactLine? TemperatureRow(Locale locale, GpuDetail detail)
        => detail.Sensors.Celsius is { } c ? FactLine.Of(GpuFactsStr.GpuFacts_GpuTemperature_Label.Text(locale), CpuDetailRules.Celsius(locale, c), Strings.Get(locale, Str.Details_Gpu_Temperature)) : null;

    private static FactLine? FanRow(Locale locale, GpuDetail detail)
        => detail.Sensors.FanRpm is { } rpm ? FactLine.Of(Strings.Get(locale, Str.Details_Gpu_Fan), Math.Round(rpm) <= 0 ? GpuFactsStr.GpuFacts_FanOff.Text(locale) : Rpm(locale, rpm)) : null;

    private static FactLine? ClockRow(Locale locale, GpuDetail detail)
        => detail.Sensors.CoreMhz is { } mhz ? FactLine.Of(Strings.Get(locale, Str.Details_Gpu_Clock), GpuDetailRules.Megahertz(locale, mhz), GpuFactsStr.GpuFacts_Row_Clock.Text(locale)) : null;

    private static FactLine? MemoryClockRow(Locale locale, GpuDetail detail)
        => detail.Sensors.MemoryMhz is { } mhz ? FactLine.Of(Strings.Get(locale, Str.Details_Gpu_MemoryClock), GpuDetailRules.Megahertz(locale, mhz), GpuFactsStr.GpuFacts_Short_MemoryClock.Text(locale)) : null;

    private static FactLine? MemoryRow(Locale locale, GpuDetail detail)
        => detail is { DedicatedUsed: { } used, DedicatedTotal: > 0 and var total }
            ? FactBytes.Line(locale, GpuFactsStr.GpuFacts_GpuDedicatedMemory_Label.Text(locale), Math.Min(used, total), total)
            : null;

    private static FactLine? SharedRow(Locale locale, GpuDetail detail)
        => detail is { SharedUsed: { } used, SharedTotal: > 0 and var total }
            ? FactBytes.Line(locale, Strings.Get(locale, Str.Details_Gpu_Shared), Math.Min(used, total), total, GpuFactsStr.GpuFacts_Tag_Shared.Text(locale))
            : null;
}
