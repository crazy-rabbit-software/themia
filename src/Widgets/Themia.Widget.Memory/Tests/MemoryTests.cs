using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Memory.Tests;

/// <summary>[S-1130] The memory reading's facts, its size and what it reads.</summary>
public sealed class MemoryTests
{
    private const ulong Gb = 1UL << 30;

    private static MeterSpan Track(IReadOnlyList<double> values)
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([.. values], values.Count);
        return track.Read();
    }

    private static MeterFacts Say(MeterSpan span, MemorySnapshot? memory, PerformanceFigures? counts)
        => MemoryMeter.Say(Locale.En, new MeterReading(0.52, "52%", true), span, memory, counts, [], DateTimeOffset.Now);

    [Fact]
    public void S1130_it_leads_with_what_is_free_and_says_the_share_once_at_the_end()
    {
        var facts = Say(MeterSpan.Empty, new MemorySnapshot(32 * Gb, 15 * Gb), null);
        Assert.Equal([new MeterWord("15", " GB free", Held: "888")], facts.Lead);
        Assert.Equal([new MeterWord("15", " GB", Held: "888")], facts.ShortLead);
        Assert.Equal(["free, 52% used", "free"], facts.ShortLeadContexts.Select(c => c.Text));
        Assert.Equal(("52", "%", true), (facts.Figure.Value, facts.Figure.Unit, facts.FigureAtEnd));
        Assert.Equal(["of 32 GB"], facts.Contexts.Select(c => c.Text));
        Assert.Equal("52% of 32 GB used", facts.BesideContexts![0].Text);
        Assert.Equal(["15 GB free"], facts.SmallContexts.Select(c => c.Text));
    }

    [Fact]
    public void S1130_without_the_snapshot_the_share_leads()
    {
        var facts = Say(MeterSpan.Empty, new MemorySnapshot(0, 0), null);
        Assert.Null(facts.Lead);
        Assert.False(facts.FigureAtEnd);
        Assert.Empty(facts.Contexts);
    }

    [Fact]
    public void S1130_a_peak_now_is_the_highest_and_an_older_one_a_figure()
    {
        double[] rising = [.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.22 * i / 3600))];
        Assert.Equal("Highest in the last hour", Say(Track(rising), null, null).Asides[0].Text);
        Assert.Equal(["Highest now", "Highest now"], Say(Track(rising), null, null).LegendEnds.Select(e => e.Text));
        Assert.StartsWith("Peak 52% in the last hour", Say(Track([.. rising.Reverse()]), null, null).Asides[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S1130_the_committed_memory_stands_first_with_its_bar()
    {
        var counts = new PerformanceFigures(21 * Gb, 37 * Gb, 32 * Gb, 15 * Gb, 10 * Gb, 0, 0, 0, 0, 0);
        var facts = Say(Track([0.5, 0.5]), new MemorySnapshot(32 * Gb, 15 * Gb), counts);
        Assert.Equal(1, facts.RowsFirst);
        Assert.Equal([("Committed", "21 of 37 GB"), ("Cached, freed when needed", "10 GB"), ("Average", "50%")], facts.Rows.Select(r => (r.Fact.Name, r.Fact.Values[0].Text)));
        Assert.Equal(21 / 37.0, facts.Rows[0].Fact.Share!.Value, 6);
    }

    [Fact]
    public void S1130_it_is_one_design_under_a_title_bar_and_reads_windows_counts()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("memory")).Sizing(new MemoryConfig());
        Assert.Empty(sizing.Problems());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.False(WidgetStyles.Offers(new WidgetId("memory")));
        Assert.Contains(FeedKey.Create(SystemSource.Performance), SystemInterests.For(new MemoryConfig(), @"C:\").Feeds);
    }
}
