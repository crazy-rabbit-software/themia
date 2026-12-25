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
    /// <summary>The record of the fact <paramref name="key"/>.</summary>
    /// <param name="locale">The language.</param>
    /// <param name="key">The kind's key (<see cref="GpuKinds"/>).</param>
    /// <param name="detail">The adapter's read.</param>
    /// <param name="several">Whether the PC has more than one adapter: every card then says whose fact it is.</param>
    public static FactCard Of(Locale locale, string key, GpuDetail detail, bool several = false)
    {
        ArgumentNullException.ThrowIfNull(detail);
        var card = Read(locale, key, detail, several);
        return card.Off is not null ? card : FactHolds.With(card, [.. Widest(detail).Select(d => Read(locale, key, d, several))]);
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

    private static FactCard Read(Locale locale, string key, GpuDetail detail, bool several)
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
        return card.Off is null && several && key != "dedicated" ? card with { Context = [.. card.Context, Adapter(detail)] } : card;
    }

    /// <summary>[S-22243] The card without a reading: <paramref name="reasons"/> why, the first the plainest.</summary>
    public static FactCard Unread(Locale locale, string key, params IReadOnlyList<FactWords> reasons)
    {
        var kind = GpuKinds.Of(key);
        return FactCard.Unread(Names(locale, kind), Tags(locale, key), reasons);
    }

    /// <summary>[S-22243] The card on a PC without a graphics adapter.</summary>
    public static FactCard NoAdapter(Locale locale, string key)
        => Unread(locale, key, new FactWords(GpuFactsStr.Details_Gpu_None.Text(locale), GpuFactsStr.GpuFacts_NoAdapterShort.Text(locale)));

    private static FactCard NotReported(Locale locale, MetricKind kind, GpuDetail detail)
        => Unread(locale, kind.Key, GpuFactsStr.GpuFacts_NotReported.Text(locale), Adapter(detail));

    private static FactCard Card(Locale locale, MetricKind kind, IReadOnlyList<FactFigure> figures)
        => new(Names(locale, kind), figures) { Tags = Tags(locale, kind.Key) };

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

            // Whose memory it is comes first where there are several, last where there is one.
            Context = several ? [adapter, free] : [free, adapter],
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
            Context = [Free(locale, used, total), integrated
                ? new FactWords(GpuFactsStr.GpuFacts_OnlyShared.Text(locale), GpuFactsStr.GpuFacts_NoneOfItsOwn.Text(locale), GpuFactsStr.GpuFacts_Integrated.Text(locale))
                : new FactWords(GpuFactsStr.GpuFacts_PartOfPc.Text(locale), GpuFactsStr.GpuFacts_PartOfPcShort.Text(locale))],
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
        return Card(locale, kind, [FactFigure.Read(CpuDetailRules.Celsius(locale, celsius))]) with
        {
            Level = FactLevels.GpuTemperature(locale, celsius, warm, hot),
            Context = Pieces(LoadPiece(locale, detail), FanPiece(locale, detail)),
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
            Note = LoadNote(locale, detail),
            Context = Pieces(TemperaturePiece(locale, detail)),
        };
    }

    private static FactCard Clock(Locale locale, MetricKind kind, GpuDetail detail)
        => detail.Sensors.CoreMhz is not { } mhz ? NotReported(locale, kind, detail) : Speed(locale, kind, mhz) with
        {
            Note = LoadNote(locale, detail),
            Context = Pieces(TemperaturePiece(locale, detail)),
        };

    private static FactCard MemoryClock(Locale locale, MetricKind kind, GpuDetail detail)
        => detail.Sensors.MemoryMhz is not { } mhz ? NotReported(locale, kind, detail) : Speed(locale, kind, mhz) with
        {
            Context = Pieces(MemoryPiece(locale, detail), LoadPiece(locale, detail)),
        };

    /// <summary>A clock: "1,605 MHz", in a small card "1.6 GHz".</summary>
    private static FactCard Speed(Locale locale, MetricKind kind, double mhz)
    {
        return Card(locale, kind, [FactFigure.Read(GpuDetailRules.Megahertz(locale, mhz))]) with
        {
            ShortFigure = Strings.Format(locale, Str.Details_Units_Gigahertz, ("value", LocaleFormat.Number(locale, mhz / 1000, 1))),
        };
    }

    // ---- the neighbours, as pieces -------------------------------------------------------------------------

    private static IReadOnlyList<FactWords> Pieces(params ReadOnlySpan<FactWords?> pieces) => [.. pieces.ToArray().OfType<FactWords>()];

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

    private static string Free(Locale locale, ulong used, ulong total) => GpuFactsStr.GpuFacts_Free.Format(locale, ("amount", FactBytes.Amount(locale, total - used, total)));
}
