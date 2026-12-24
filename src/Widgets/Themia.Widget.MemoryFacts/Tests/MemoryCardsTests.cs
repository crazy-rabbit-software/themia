using System.Text.RegularExpressions;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.MemoryFacts.Tests;

/// <summary>[S-22250]..[S-22253] What each memory fact says: its record at every edge, held by the one card in every box.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class MemoryCardsTests
{
    private const ulong Gb = 1UL << 30, Mb = 1UL << 20;

    private static PerformanceSnapshot Read(double freeGb = 15.4, double commitGb = 21.4, double limitGb = 36.5, ulong totalGb = 32, PagefileUsage? file = null)
        => new(
            new PerformanceFigures((ulong)(commitGb * Gb), (ulong)(limitGb * Gb), totalGb * Gb, (ulong)(freeGb * Gb), (ulong)(9.8 * Gb), 912 * Mb, 448 * Mb, 1000, 200, 3000),
            file ?? new PagefileUsage((ulong)(4.5 * Gb), 318 * Mb));

    private static MeterSpan Hour(int points = 3600)
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([.. Enumerable.Range(0, points).Select(i => 0.44 + (0.1 * i / points))], points);
        return track.Read();
    }

    private static FactCauses Users(int count = 5) => new("Using the most memory", [.. Enumerable.Range(1, count).Select(i => FactLine.Of($"Program {i}", $"{700 - i} MB"))]);

    private static FactCard Card(string key, PerformanceSnapshot? read = null, MeterSpan? available = null, FactCauses? users = null) => MemoryCards.Of(Locale.En, key, read ?? Read(), available, users);

    private static string[] Said(IEnumerable<FactWords> words) => [.. words.Select(w => w.ToString())];

    private static string[] Rows(FactCard card) => [.. card.Rows.Select(r => $"{r.Row.Name}: {r.Row.Values[0].Text}")];

    private static (string? Left, string? Right) Ends(FactCard card) => Assert.IsType<FactRail>(card.Picture) is var rail ? (rail.Left?.ToString(), rail.Right?.ToString()) : default;

    public static TheoryData<string> Keys() => [.. MemoryKinds.All.Select(k => k.Key)];

    [Fact]
    public void S22250_the_sample_s_records()
    {
        var available = Card("available");
        Assert.Equal(["15 of 32 GB", "15 GB"], available.Figures.Select(f => f.Text));
        Assert.Equal(["17 GB in use"], Said(available.Context));
        Assert.Equal(("48% free", null), Ends(available));
        Assert.Equal(["Cached: 9.8 GB", "Committed: 21 of 37 GB"], Rows(available));

        var committed = Card("committed");
        Assert.Equal("21 of 37 GB", committed.Figures[0].Text);
        Assert.Equal(["15 GB below the limit|15 GB left", "promised to programs|for programs"], Said(committed.Context));
        Assert.Equal(("59% used", null), Ends(committed));
        Assert.Equal(["In use: 17 of 32 GB", "Page file: 0.31 of 4.5 GB"], Rows(committed));

        var cached = Card("cached");
        Assert.Equal(("9.8 of 32 GB", "31% of memory"), (cached.Figures[0].Text, Ends(cached).Left));
        Assert.Equal(["Available: 15 GB", "In use: 17 of 32 GB"], Rows(cached));

        var file = Card("pageFile");
        Assert.Equal(("0.31 of 4.5 GB", "318 MB"), (file.Figures[0].Text, file.Figures[1].Text));
        Assert.Equal("0.31", file.Dot!.Text);
        Assert.Equal(["memory moved to disk|on disk", "4.2 GB free"], Said(file.Line!));
        Assert.Equal(("7% used", null), Ends(file));

        var pool = Card("pagedPool");
        Assert.Equal((FactClass.Constant, "912 MB"), (pool.Class, pool.Figures[0].Text));
        Assert.Equal(["Windows and drivers|for drivers", "can go to disk"], Said(pool.Context));
        Assert.Equal(["Non-paged pool: 448 MB", "In use: 17 of 32 GB"], Rows(pool));
        Assert.Equal((IReadOnlyList<string>)["Non-paged"], Card("nonPagedPool").Tags);
        Assert.Equal("448 MB", Card("nonPagedPool").Figures[0].Text);
        Assert.Equal(["Windows and drivers|for drivers", "stays in memory|in memory"], Said(Card("nonPagedPool").Context));
    }

    [Theory]
    [InlineData(69, null, null)]
    [InlineData(70, "Tight", ColourRole.Caution)]
    [InlineData(90, "Nearly full", ColourRole.Critical)]
    public void S22250_what_is_used_is_judged_by_the_one_table_and_the_rail_fills_with_the_figure(int used, string? word, ColourRole? colour)
    {
        var read = Read(freeGb: 100 - used, totalGb: 100, commitGb: used, limitGb: 100);
        foreach (var key in new[] { "available", "committed" })
        {
            var card = Card(key, read);
            Assert.Equal((word, colour, colour != ColourRole.Critical ? null : key == "available" ? "Low" : "Full"), (card.Level?.Word, card.Level?.Colour, card.Level?.Short));
            Assert.Equal((key == "available" ? 100 - used : used) / 100.0, Assert.IsType<FactRail>(card.Picture).To, 3);
        }

        Assert.All(new[] { "cached", "pageFile", "pagedPool", "nonPagedPool" }, key => Assert.Null(Card(key, read).Level));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22251_before_the_first_read_it_is_being_read(string key)
    {
        var card = MemoryCards.Of(Locale.En, key, default);
        Assert.Equal(("--", "Reading…"), (card.Figures[0].Text, card.Off!.Single().ToString()));
        FactPlans.Hold(card);
    }

    [Fact]
    public void S22251_no_page_file_is_none_and_one_not_read_says_so()
    {
        var none = Read(file: new PagefileUsage(0, 0));
        var card = Card("pageFile", none);
        Assert.Equal(("None", FigureKind.Text), (card.Figures[0].Text, card.Kind));
        Assert.Equal(MemoryKinds.Of("pageFile").Glyph, card.Glyph);
        Assert.Equal(["Windows keeps no page file"], Said(card.Context));
        Assert.Null(card.Picture);
        FactPlans.Hold(card);
        Assert.Equal("Windows keeps no page file|no page file", Said(Card("committed", none).Context)[^1]);
        Assert.Equal(["In use: 17 of 32 GB"], Rows(Card("committed", none)));

        var unread = none with { Pagefile = null };
        Assert.Equal("Not reported", Card("pageFile", unread).Off!.Single().ToString());
        Assert.Equal("Not reported", Card("committed", Read(limitGb: 0), users: Users()).Off!.Single().ToString());
        Assert.Null(Card("committed", Read(limitGb: 0), users: Users()).Causes);
    }

    [Theory]
    [InlineData("available", FactAwaits.Causes | FactAwaits.Graph)]
    [InlineData("committed", FactAwaits.Causes)]
    [InlineData("cached", FactAwaits.None)]
    [InlineData("pagedPool", FactAwaits.None)]
    public void S22252_the_head_and_the_picture_stay_when_the_hour_and_the_programs_come(string key, FactAwaits awaits)
    {
        var (waiting, read) = (Card(key), Card(key, available: Hour(), users: Users(5)));
        Assert.Equal(awaits, waiting.Awaits);
        foreach (var (width, height) in new[] { (300.0, 200.0), (400.0, 300.0), (600.0, 300.0), (160.0, 260.0) })
        {
            var rest = FactPlans.Of(read, width, height).Parts.Where(p => p.Spot is not (FactSpot.Graph or FactSpot.Causes or FactSpot.Rows)).Select(p => (p.Spot, p.Box));
            Assert.Equal(rest, FactPlans.Of(waiting, width, height).Parts.Where(p => p.Spot != FactSpot.Rows).Select(p => (p.Spot, p.Box)));
        }
    }

    [Fact]
    public void S22252_only_what_is_available_has_a_graph_and_it_names_its_lowest()
    {
        Assert.Null(Card("available").Graph);
        Assert.Null(Card("available", available: MeterSpan.Empty).Graph);
        var graph = Assert.IsType<FactHistory>(Card("available", available: Hour()).Graph);
        Assert.False(graph.Other || graph.Marked);
        Assert.Equal((1.0, "Available, last hour", "Lowest 14 GB"), (graph.Plot.Top!.Value, graph.Label, graph.Peak!.ToString()));
        Assert.Equal("Available, last 12m", Assert.IsType<FactHistory>(Card("available", available: Hour(720)).Graph).Label);
        Assert.All(new[] { "committed", "cached", "pageFile" }, key => Assert.Null(Card(key, available: Hour()).Graph));
    }

    [Fact]
    public void S22252_what_is_available_and_what_is_committed_name_their_users()
    {
        Assert.NotNull(Card("available", users: Users()).Causes);
        Assert.NotNull(Card("committed", users: Users()).Causes);
        Assert.Null(Card("cached", users: Users()).Causes);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22253_every_record_holds_in_every_box(string key)
    {
        FactPlans.Hold(Card(key, available: Hour(), users: Users()));
        FactPlans.Hold(Card(key, Read(freeGb: 0.4, commitGb: 1420, limitGb: 1536, totalGb: 1024), Hour(60), Users(2)));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22254_no_card_follows_the_width_of_its_values(string key)
    {
        static string Plain(string text) => Regex.Replace(text, @"\d[\d.,]*( [KMGT]B)?|^[KMGT]B$", "#");
        PerformanceSnapshot At(double free, double commit, double cache, ulong pool, double file) => Read(freeGb: free, commitGb: commit) is var read
            ? read with
            {
                Figures = read.Figures!.Value with { SystemCache = (ulong)(cache * Gb), KernelPaged = pool * Mb, KernelNonpaged = pool * Mb },
                Pagefile = new PagefileUsage((ulong)(4.5 * Gb), (ulong)(file * Gb)),
            }
            : default;
        FactPlans.Same(Card(key, At(9.9, 0.5, 0.2, 8, 0.1), Hour()), Card(key, At(31.4, 25, 31, 1000, 4.4), Hour()), Plain);
    }

    [Fact]
    public void S22253_every_figure_is_the_formatter_s_in_another_language_too()
    {
        var locale = Locale.De;
        Assert.Equal(Formatting.Bytes(locale, 912.0 * Mb), MemoryCards.Of(locale, "pagedPool", Read()).Figures[0].Text);
        Assert.Contains(Formatting.Percent(locale, 9.8 / 32), Ends(MemoryCards.Of(locale, "cached", Read())).Left, StringComparison.Ordinal);
        Assert.Contains(Formatting.BytesOf(locale, 9.8 * Gb, 32.0 * Gb).Part, MemoryCards.Of(locale, "cached", Read()).Figures[0].Text, StringComparison.Ordinal);
    }
}
