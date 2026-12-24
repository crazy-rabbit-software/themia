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
    /// <summary>The widest a pool or a program is said: "1,000 MB".</summary>
    internal const ulong Pooled = 1000UL << 20;

    /// <summary>The record of the fact <paramref name="key"/>.</summary>
    /// <param name="locale">The language.</param>
    /// <param name="key">The kind's key (<see cref="MemoryKinds"/>).</param>
    /// <param name="read">The figures and the page files.</param>
    /// <param name="available">The available share over the last hour, 0..1; null: not asked for, or not read yet.</param>
    /// <param name="users">The programs that use the most memory; null: not asked for, or not read yet.</param>
    public static FactCard Of(Locale locale, string key, PerformanceSnapshot read, MeterSpan? available = null, FactCauses? users = null)
    {
        var card = Read(locale, key, read, available, users);
        return card.Off is not null ? card : FactHolds.With(card, [.. Widest(read).Select(r => Read(locale, key, r, null, null))]);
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

    private static FactCard Read(Locale locale, string key, PerformanceSnapshot read, MeterSpan? available, FactCauses? users)
    {
        var kind = MemoryKinds.Of(key);
        if (read.Figures is not { PhysicalTotal: > 0 } figures)
        {
            return Unread(locale, key, Strings.Get(locale, Str.Facts_Reading));
        }

        return key switch
        {
            "available" => Available(locale, kind, figures) with { Awaits = FactAwaits.Causes | FactAwaits.Graph, Graph = History(locale, available, figures.PhysicalTotal), Causes = users },
            "committed" => Committed(locale, kind, figures, read.Pagefile) is { Off: null } card ? card with { Awaits = FactAwaits.Causes, Causes = users } : NotReported(locale, key),
            "cached" => Cached(locale, kind, figures),
            "pagedPool" => Pool(locale, kind, figures.KernelPaged, MemoryFactsStr.MemoryFacts_CanPage.Text(locale), PoolRow(locale, "nonPagedPool", figures.KernelNonpaged), figures),
            "nonPagedPool" => Pool(locale, kind, figures.KernelNonpaged, new FactWords(MemoryFactsStr.MemoryFacts_StaysInMemory.Text(locale), MemoryFactsStr.MemoryFacts_StaysInMemoryShort.Text(locale)), PoolRow(locale, "pagedPool", figures.KernelPaged), figures),
            "pageFile" => PageFile(locale, kind, figures, read.Pagefile),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no memory fact"),
        };
    }

    /// <summary>[S-22251] The card without a reading, <paramref name="reasons"/> why.</summary>
    public static FactCard Unread(Locale locale, string key, params IReadOnlyList<FactWords> reasons)
    {
        var kind = MemoryKinds.Of(key);
        return FactCard.Unread(kind.Class, Names(locale, kind), Tags(locale, key), reasons);
    }

    private static FactCard NotReported(Locale locale, string key) => Unread(locale, key, MemoryFactsStr.MemoryFacts_NotReported.Text(locale));

    private static FactCard Card(Locale locale, MetricKind kind, IReadOnlyList<FactFigure> figures)
        => new(kind.Class, Names(locale, kind), figures) { Tags = Tags(locale, kind.Key) };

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

    /// <summary>A share of a whole: its figure, its limit and its rail.</summary>
    private static FactCard Part(Locale locale, MetricKind kind, double part, double whole, string said)
    {
        var figures = FactBytes.Figures(locale, part, whole);
        return Card(locale, kind, figures) with
        {
            // Without its unit it is in the whole's, as its neighbours are: "0.31" beside "15".
            Dot = FactFigure.Of(figures[0].Parts[0].Number) with { StandIn = true },
            Limit = FactBytes.Limit(locale, whole),
            SmallPicture = new FactRail(part / whole),
            Picture = new FactRail(part / whole, said),
        };
    }

    /// <summary>The level of what is <paramref name="used"/>, the worst with a shorter word for a small card.</summary>
    private static FactLevel? Level(Locale locale, double used, MemoryFactsStr worst)
        => FactLevels.Memory(locale, used) is { Colour: ColourRole.Critical } level ? level with { Short = worst.Text(locale) } : FactLevels.Memory(locale, used);

    private static FactCard Available(Locale locale, MetricKind kind, PerformanceFigures f)
    {
        var (free, total) = (Free(f), f.PhysicalTotal);
        return Part(locale, kind, free, total, MemoryFactsStr.MemoryFacts_Free.Format(locale, ("amount", Share(locale, free, total)))) with
        {
            Level = Level(locale, (double)(total - free) / total, MemoryFactsStr.MemoryFacts_Low),
            Context = [MemoryFactsStr.MemoryFacts_InUse.Format(locale, ("amount", FactBytes.Amount(locale, total - free, total)))],
            Rows = Rows(CachedRow(locale, f), CommittedRow(locale, f)),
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
        return Part(locale, kind, used, limit, Used(locale, share)) with
        {
            Level = Level(locale, share, MemoryFactsStr.MemoryFacts_Full),

            // Without a page file the limit is the memory alone.
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_BelowLimit.Format(locale, ("amount", rest)), left),
                pagefile is { Total: 0 } ? NoPageFile(locale) : new FactWords(MemoryFactsStr.MemoryFacts_Promised.Text(locale), MemoryFactsStr.MemoryFacts_PromisedShort.Text(locale))],
            Rows = Rows(InUseRow(locale, f), PageFileRow(locale, pagefile)),
        };
    }

    private static FactCard Cached(Locale locale, MetricKind kind, PerformanceFigures f)
    {
        var (cached, total) = (Math.Min(f.SystemCache, f.PhysicalTotal), f.PhysicalTotal);
        return Part(locale, kind, cached, total, MemoryFactsStr.MemoryFacts_OfMemory.Format(locale, ("percent", Share(locale, cached, total)))) with
        {
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_Freed.Text(locale), MemoryFactsStr.MemoryFacts_FreedShort.Text(locale), MemoryFactsStr.MemoryFacts_Reusable.Text(locale))],
            Rows = Rows(AvailableRow(locale, f), InUseRow(locale, f)),
        };
    }

    private static FactCard PageFile(Locale locale, MetricKind kind, PerformanceFigures f, PagefileUsage? pagefile)
    {
        if (pagefile is not { } file)
        {
            return NotReported(locale, kind.Key);
        }

        var rows = Rows(CommittedRow(locale, f), InUseRow(locale, f));
        if (file.Total == 0)
        {
            return Card(locale, kind, [FactFigure.Of(Strings.Get(locale, Str.Details_None))]) with
            {
                Kind = FigureKind.Text,
                Glyph = kind.Glyph,
                Context = [MemoryFactsStr.MemoryFacts_NoPageFile.Text(locale)],
                Rows = rows,
            };
        }

        var used = Math.Min(file.Used, file.Total);
        var free = MemoryFactsStr.MemoryFacts_Free.Format(locale, ("amount", FactBytes.Amount(locale, file.Total - used, file.Total)));
        return Part(locale, kind, used, file.Total, Used(locale, (double)used / file.Total)) with
        {
            Context = [free, new FactWords(MemoryFactsStr.MemoryFacts_OnDisk.Text(locale), MemoryFactsStr.MemoryFacts_OnDiskShort.Text(locale))],
            Line = [new FactWords(MemoryFactsStr.MemoryFacts_OnDisk.Text(locale), MemoryFactsStr.MemoryFacts_OnDiskShort.Text(locale)), free],
            Rows = rows,
        };
    }

    private static string Used(Locale locale, double share) => MemoryFactsStr.MemoryFacts_Used.Format(locale, ("percent", Formatting.Percent(locale, share)));

    private static FactWords NoPageFile(Locale locale) => new(MemoryFactsStr.MemoryFacts_NoPageFile.Text(locale), MemoryFactsStr.MemoryFacts_NoPageFileShort.Text(locale));

    private static FactCard Pool(Locale locale, MetricKind kind, ulong bytes, FactWords rule, FactLine other, PerformanceFigures f)
        => Card(locale, kind, [FactFigure.Read(Formatting.Bytes(locale, bytes))]) with
        {
            Context = [new FactWords(MemoryFactsStr.MemoryFacts_Kernel.Text(locale), MemoryFactsStr.MemoryFacts_KernelShort.Text(locale)), rule],
            Rows = Rows(other, InUseRow(locale, f)),
        };

    // ---- the neighbours -----------------------------------------------------------------------------------

    /// <summary>Each is a fact of its own: it stands though its figure happens to read like the card's.</summary>
    private static IReadOnlyList<FactLine> Rows(params ReadOnlySpan<FactLine?> rows) => [.. rows.ToArray().OfType<FactLine>().Select(row => row with { Keeps = true })];

    private static ulong Free(PerformanceFigures f) => Math.Min(f.PhysicalAvailable, f.PhysicalTotal);

    /// <summary>"48%".</summary>
    private static string Share(Locale locale, double part, double total) => Formatting.Percent(locale, part / total);

    private static FactLine InUseRow(Locale locale, PerformanceFigures f)
        => FactBytes.Line(locale, Strings.Get(locale, Str.Details_Memory_InUse), f.PhysicalTotal - Free(f), f.PhysicalTotal);

    private static FactLine AvailableRow(Locale locale, PerformanceFigures f) => FactLine.Of(Strings.Get(locale, Str.Details_Memory_Available), FactBytes.Amount(locale, Free(f), f.PhysicalTotal));

    private static FactLine CachedRow(Locale locale, PerformanceFigures f)
        => FactLine.Of(Strings.Get(locale, Str.Details_Memory_Cached), FactBytes.Amount(locale, Math.Min(f.SystemCache, f.PhysicalTotal), f.PhysicalTotal));

    private static FactLine? CommittedRow(Locale locale, PerformanceFigures f)
        => f.CommitLimit == 0 ? null : FactBytes.Line(locale, Strings.Get(locale, Str.Details_Memory_Committed), Math.Min(f.CommitTotal, f.CommitLimit), f.CommitLimit);

    private static FactLine? PageFileRow(Locale locale, PagefileUsage? pagefile)
        => pagefile is { Total: > 0 } file ? FactBytes.Line(locale, Strings.Get(locale, Str.Details_Memory_PageFile), Math.Min(file.Used, file.Total), file.Total) : null;

    private static FactLine PoolRow(Locale locale, string key, ulong bytes)
        => FactLine.Of(MemoryKinds.Of(key).Label.Text(locale), Formatting.Bytes(locale, bytes));

    /// <summary>[S-22252] What was available over the last hour, to all the memory there is, its lowest in words.</summary>
    private static FactHistory? History(Locale locale, MeterSpan? span, ulong total)
        => FactHistories.Of(span, Strings.Get(locale, Str.Details_Memory_Available), 1, value => FactBytes.Amount(locale, value * total, total)) is not { } hour ? null
            : hour with { Marked = false, Peak = new FactWords(Lowest(locale, span!.Lowest * total, total)) { Held = [Lowest(locale, FactBytes.WidestAlone(total), total)] } };

    private static string Lowest(Locale locale, double bytes, ulong total)
        => Strings.Format(locale, Str.Facts_Lowest, ("value", FactBytes.Amount(locale, bytes, total)));
}
