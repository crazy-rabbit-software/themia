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
    public void S2013_a_click_opens_task_manager()
        => Assert.Equal(System.IO.Path.Combine(System.Environment.SystemDirectory, "Taskmgr.exe"), MemoryKinds.All.Select(kind => kind.Opens!.Target(kind.Create())!.Value).Distinct().Single());
}
