using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.CpuFacts.Tests;

/// <summary>[S-14610] The processor's facts, a single metric each: the feeds, the fact a kind reads and its click.</summary>
public sealed class CpuMetricTests
{
    [Fact]
    public void S14610_each_reads_the_counts_and_the_processor_and_charts_nothing()
    {
        var wants = SystemInterests.For(new CpuSpeedConfig(), @"C:\");

        Assert.Equal([FeedKey.Create(SystemSource.Performance), FeedKey.Create(SystemSource.Processor)], wants.Feeds);
        Assert.Empty(wants.Series);
    }

    [Fact]
    public void S14610_a_kind_reads_its_fact_of_the_sheet_and_one_not_read_is_a_dash()
    {
        var sheet = CpuDetailRules.Sheet(Locale.En, new CpuFigures(Mhz: 3400, Cores: 8));

        Assert.Equal("3.40 GHz", MetricRules.Plain(CpuKinds.Of("speed"), sheet).Figures[0].Text);
        Assert.Equal("8", MetricRules.Plain(CpuKinds.Of("cores"), sheet).Figures[0].Text);
        Assert.NotNull(MetricRules.Plain(CpuKinds.Of("threads"), sheet).Off);
    }

    [Fact]
    public void S2011_a_click_opens_task_manager()
        => Assert.Equal(System.IO.Path.Combine(System.Environment.SystemDirectory, "Taskmgr.exe"), CpuKinds.All.Select(kind => kind.Opens!.Target(kind.Create())!.Value).Distinct().Single());

    [Fact]
    public void S14610_its_menu_has_no_line_of_its_own()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new CpuSpeedModule()).MenuLines(menu, new CpuSpeedConfig());
        Assert.Empty(menu.Lines);
    }
}
