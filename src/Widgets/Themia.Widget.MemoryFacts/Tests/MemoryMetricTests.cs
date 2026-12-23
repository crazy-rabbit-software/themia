using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.MemoryFacts.Tests;

/// <summary>[S-2408] [S-14630] The memory's facts, a single metric each: the feed, the fact a kind reads.</summary>
public sealed class MemoryMetricTests
{
    [Fact]
    public void S14630_each_reads_the_performance_figures_and_charts_nothing()
    {
        var wants = SystemInterests.For(new MemoryAvailableConfig(), @"C:\");
        Assert.Equal([FeedKey.Create(SystemSource.Performance)], wants.Feeds);
        Assert.Empty(wants.Series);
    }

    [Fact]
    public void S14630_committed_is_of_its_limit()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        var figures = new PerformanceFigures(10 * Gb, 40 * Gb, 32 * Gb, 20 * Gb, 4 * Gb, Gb, Gb / 2, 1000, 200, 3000);
        var sheet = MemoryDetailRules.Sheet(Locale.En, figures, new PagefileUsage(0, 0));

        Assert.Contains("/", MetricRules.Plain(MemoryKinds.Of("committed"), sheet).Figures[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S2013_a_click_opens_task_manager()
        => Assert.Equal(System.IO.Path.Combine(System.Environment.SystemDirectory, "Taskmgr.exe"), MemoryKinds.All.Select(kind => kind.Opens!.Target(kind.Create())!.Value).Distinct().Single());
}
