using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.MemoryFacts;

/// <summary>[S-22250] What each memory fact says on the one card: its record from one read of the memory figures. Pure.</summary>
internal static class MemoryCards
{
    /// <summary>The widest a pool is said: "1,000 MB".</summary>
    private const ulong Pooled = 1000UL << 20;

    /// <summary>The record of the fact <paramref name="key"/>.</summary>
    /// <param name="locale">The language.</param>
    /// <param name="key">The kind's key (<see cref="MemoryKinds"/>).</param>
    /// <param name="read">The figures and the page files.</param>
    /// <param name="available">The available share over the last hour, 0..1; null: not asked for, or not read yet.</param>
    public static FactCard Of(Locale locale, string key, PerformanceSnapshot read, MeterSpan? available = null)
    {
        var card = Read(locale, key, read, available);
        return card.Off is not null ? card : FactHolds.With(card, [.. Widest(read).Select(r => Read(locale, key, r, null))]);
    }

    /// <summary>[S-22254] The widest reads of the same memory: no part of its cards comes, goes or changes its step because a value has a digit more.</summary>
    private static IEnumerable<PerformanceSnapshot> Widest(PerformanceSnapshot read)
    {
        var f = read.Figures!.Value;
        PerformanceSnapshot At(Func<ulong, ulong> part) => new(
            f with
            {
                PhysicalAvailable = part(f.PhysicalTotal),
                CommitTotal = part(f.CommitLimit),
                SystemCache = part(f.PhysicalTotal),
                KernelPaged = Pooled,
                KernelNonpaged = Pooled,
            },
            read.Pagefile is { } file ? file with { Used = part(file.Total) } : null);
        yield return At(whole => Math.Min(whole, FactBytes.WidestAlone(whole)));
        yield return At(whole => whole - Math.Min(whole, FactBytes.WidestAlone(whole)));
        yield return At(whole => whole);
    }

    private static FactCard Read(Locale locale, string key, PerformanceSnapshot read, MeterSpan? available)
    {
        var kind = MemoryKinds.Of(key);
        if (read.Figures is not { PhysicalTotal: > 0 } figures)
        {
            return Unread(locale, key, Strings.Get(locale, Str.Facts_Reading));
        }

        return key switch
        {
            "available" => Available(locale, kind, figures) with { Graph = FactHistory.Of(available, 1) },
            "committed" => Committed(locale, kind, figures, read.Pagefile) ,
            "cached" => Cached(locale, kind, figures),
            "pagedPool" => Pool(locale, kind, figures.KernelPaged, MemoryFactsStr.MemoryFacts_CanPage.Text(locale)),
            "nonPagedPool" => Pool(locale, kind, figures.KernelNonpaged, new FactWords(MemoryFactsStr.MemoryFacts_StaysInMemory.Text(locale), MemoryFactsStr.MemoryFacts_StaysInMemoryShort.Text(locale))),
            "pageFile" => PageFile(locale, kind, read.Pagefile),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no memory fact"),
        };
    }

    /// <summary>[S-22251] The card without a reading, <paramref name="reasons"/> why.</summary>
    public static FactCard Unread(Locale locale, string key, params IReadOnlyList<FactWords> reasons)
    {
        var kind = MemoryKinds.Of(key);
        return FactCard.Unread(Names(locale, kind), Tags(locale, key), reasons);
    }

    private static FactCard NotReported(Locale locale, string key) => Unread(locale, key, MemoryFactsStr.MemoryFacts_NotReported.Text(locale));

    private static FactCard Card(Locale locale, MetricKind kind, IReadOnlyList<FactFigure> figures)
        => new(Names(locale, kind), figures) { Tags = Tags(locale, kind.Key) };

    private static IReadOnlyList<string> Names(Locale locale, MetricKind kind) => kind.Key switch
    {
        "available" or "committed" or "cached" => [kind.Label.Text(locale), kind.Name.Text(locale)],
        "nonPagedPool" => [kind.Label.Text(locale), MemoryFactsStr.MemoryFacts_Tag_NonPagedPool.Text(locale)],
        _ => [kind.Label.Text(locale)],
    };

    private static IReadOnlyList<string> Tags(Locale locale, string key) => key switch
    {
        "available" => [MemoryFactsStr.MemoryFacts_Tag_Available.Text(locale)],
        "committed" => [Strings.Get(locale, Str.Details_Memory_Committed), MemoryFactsStr.MemoryFacts_Tag_Committed.Text(locale)],
        "cached" => [MemoryFactsStr.MemoryFacts_Tag_Cached.Text(locale)],
        "pagedPool" => [MemoryFactsStr.MemoryFacts_Tag_PagedPool.Text(locale)],
        "nonPagedPool" => [MemoryFactsStr.MemoryFacts_Tag_NonPagedPool.Text(locale)],
        _ => [MemoryFactsStr.MemoryFacts_Tag_PageFile.Text(locale)],
    };

    // ---- the kinds ----------------------------------------------------------------------------------------

    /// <summary>A part of a whole: its figure and its limit.</summary>
    private static FactCard Part(Locale locale, MetricKind kind, double part, double whole)
        => Card(locale, kind, FactBytes.Figures(locale, part, whole)) with { Limit = FactBytes.Limit(locale, whole) };

    /// <summary>The level of what is <paramref name="used"/>, the worst with a shorter word for a small card.</summary>
    private static FactLevel? Level(Locale locale, double used, MemoryFactsStr worst)
        => FactLevels.Memory(locale, used) is { Colour: ColourRole.Critical } level ? level with { Short = worst.Text(locale) } : FactLevels.Memory(locale, used);

    private static FactCard Available(Locale locale, MetricKind kind, PerformanceFigures f)
    {
        var (free, total) = (Free(f), f.PhysicalTotal);
        return Part(locale, kind, free, total) with
        {
            Level = Level(locale, (double)(total - free) / total, MemoryFactsStr.MemoryFacts_Low),
            Context = [MemoryFactsStr.MemoryFacts_InUse.Format(locale, ("amount", FactBytes.Amount(locale, total - free, total)))],
        };
    }

    private static FactCard Committed(Locale locale, MetricKind kind, PerformanceFigures f, PagefileUsage? pagefile)
    {
        if (f.CommitLimit == 0)
        {
            return NotReported(locale, kind.Key);
        }

        var (used, limit) = (Math.Min(f.CommitTotal, f.CommitLimit), f.CommitLimit);
        var share = (double)used / limit;
        var rest = FactBytes.Amount(locale, limit - used, limit);
        var left = MemoryFactsStr.MemoryFacts_Left.Format(locale, ("amount", rest));
        return Part(locale, kind, used, limit) with
        {
            Level = Level(locale, share, MemoryFactsStr.MemoryFacts_Full),

            // Without a page file the limit is the memory alone.
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_BelowLimit.Format(locale, ("amount", rest)), left),
                pagefile is { Total: 0 } ? NoPageFile(locale) : new FactWords(MemoryFactsStr.MemoryFacts_Promised.Text(locale), MemoryFactsStr.MemoryFacts_PromisedShort.Text(locale))],
        };
    }

    private static FactCard Cached(Locale locale, MetricKind kind, PerformanceFigures f)
    {
        var (cached, total) = (Math.Min(f.SystemCache, f.PhysicalTotal), f.PhysicalTotal);
        return Part(locale, kind, cached, total) with
        {
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_Freed.Text(locale), MemoryFactsStr.MemoryFacts_FreedShort.Text(locale), MemoryFactsStr.MemoryFacts_Reusable.Text(locale))],
        };
    }

    private static FactCard PageFile(Locale locale, MetricKind kind, PagefileUsage? pagefile)
    {
        if (pagefile is not { } file)
        {
            return NotReported(locale, kind.Key);
        }

        if (file.Total == 0)
        {
            return Card(locale, kind, [FactFigure.Of(Strings.Get(locale, Str.Details_None))]) with
            {
                Context = [MemoryFactsStr.MemoryFacts_NoPageFile.Text(locale)],
            };
        }

        var used = Math.Min(file.Used, file.Total);
        var free = MemoryFactsStr.MemoryFacts_Free.Format(locale, ("amount", FactBytes.Amount(locale, file.Total - used, file.Total)));
        var onDisk = new FactWords(MemoryFactsStr.MemoryFacts_OnDisk.Text(locale), MemoryFactsStr.MemoryFacts_OnDiskShort.Text(locale));
        return Part(locale, kind, used, file.Total) with
        {
            Context = [free, onDisk],
            Line = onDisk,
        };
    }

    private static FactWords NoPageFile(Locale locale) => new(MemoryFactsStr.MemoryFacts_NoPageFile.Text(locale), MemoryFactsStr.MemoryFacts_NoPageFileShort.Text(locale));

    private static FactCard Pool(Locale locale, MetricKind kind, ulong bytes, FactWords rule)
        => Card(locale, kind, [FactFigure.Read(Formatting.Bytes(locale, bytes))]) with
        {
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_Kernel.Text(locale), MemoryFactsStr.MemoryFacts_KernelShort.Text(locale)), rule],
        };

    private static ulong Free(PerformanceFigures f) => Math.Min(f.PhysicalAvailable, f.PhysicalTotal);
}
