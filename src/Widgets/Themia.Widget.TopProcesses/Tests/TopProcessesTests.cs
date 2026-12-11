using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>
/// [S-9700] [S-9701] [S-9702] [S-9703] [S-9704] The top processes on the item base: the feed it reads, its config, its styles and
/// sizing, a process as an item, the list's state and which items offer End task.
/// </summary>
public sealed class TopProcessesTests
{
    private const long Mb = 1024 * 1024;

    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("topProcesses"));

    private static ProcessSample P(string name, double cpu, long memory, int pid, long created = 1, int count = 1)
        => new(name, cpu, memory, count, new ProcessIdentity(pid, created));

    private static readonly ProcessSample[] Read =
    [
        P("chrome", 0.10, 300 * Mb, 20, 5), P("Chrome", 0.20, 100 * Mb, 21, 6), P("code", 0.25, 600 * Mb, 30), P("svchost", 0.05, 0, 40),
    ];

    [Fact]
    public void S9700_it_reads_the_process_snapshot_and_charts_nothing()
    {
        var wants = SystemInterests.For(new TopProcessesConfig(), @"C:\");

        Assert.Equal([FeedKey.Create(SystemSource.Processes)], wants.Feeds);
        Assert.Empty(wants.Series);
    }

    [Fact]
    public void S9700_S9701_it_ranks_by_processor_groups_shows_five_in_the_list_and_a_clone_keeps_everything()
    {
        var config = new TopProcessesConfig();
        Assert.Equal((ProcessSort.Cpu, 5, true, ItemStyle.List), (config.SortBy, config.Rows, config.GroupByName, config.Style));
        Assert.Empty(config.Repair());

        var set = new TopProcessesConfig { SortBy = ProcessSort.Memory, Rows = 10, GroupByName = false, Gap = 1, Style = ItemStyle.Table, ColumnTitles = false, HiddenParts = [ItemPart.Bar], PartOrder = [ItemPart.End, ItemPart.Title] };
        var copy = Assert.IsType<TopProcessesConfig>(set.Clone());
        Assert.Equal((set.SortBy, set.Rows, set.GroupByName, set.Gap, set.Style, set.ColumnTitles), (copy.SortBy, copy.Rows, copy.GroupByName, copy.Gap, copy.Style, copy.ColumnTitles));
        Assert.Equal(set.HiddenParts, copy.HiddenParts);
        Assert.Equal(set.PartOrder, copy.PartOrder);
        Assert.NotSame(set.HiddenParts, copy.HiddenParts);
    }

    [Fact]
    public void S9701_an_unknown_sort_and_rows_out_of_range_are_repaired_loudly()
    {
        var config = new TopProcessesConfig { Rows = 400, SortBy = (ProcessSort)7 };

        Assert.Equal(2, config.Repair().Count);
        Assert.Equal(20, config.Rows);
        Assert.Equal(ProcessSort.Cpu, config.SortBy);
    }

    [Fact]
    public void S9701_it_offers_the_item_bases_styles_and_no_density()
    {
        IStyled styled = new TopProcessesConfig();

        Assert.Equal(ItemStyles.All.Select(s => s.Value), styled.Styles.Select(s => s.Value));
        Assert.IsNotAssignableFrom<IListDensity>(new TopProcessesConfig());
    }

    [Fact]
    public void S9701_its_sizing_is_the_drive_lists_in_every_arrangement_with_its_rows()
    {
        var drives = ModuleCatalog.Of(new WidgetId("drives"));
        foreach (var style in ItemStyles.All.Select(s => (ItemStyle)s.Value))
        {
            var processes = Kind.SizingOf(new TopProcessesConfig { Style = style, Rows = 4 });
            var disks = drives.SizingOf(new DrivesConfig { Style = style, Rows = 4 });
            Assert.Empty(processes.Problems());
            Assert.Equal(disks.Natural, processes.Natural);
            Assert.Equal(disks.Min, processes.Min);
        }
    }

    [Fact]
    public void S9701_its_tiles_widest_value_is_the_ranked_figures()
    {
        ITileValue cpu = new TopProcessesConfig();
        ITileValue memory = new TopProcessesConfig { SortBy = ProcessSort.Memory };

        Assert.Equal(TileValues.Percent(Locale.En), cpu.TileWidest(Locale.En));
        Assert.Equal(TileValues.Size(Locale.En), memory.TileWidest(Locale.En));
    }

    [Fact]
    public void S9702_by_processor_an_item_is_its_icon_name_memory_under_it_and_its_share_at_the_end_with_its_bar()
    {
        var ranked = ProcessTable.Rank(Read, ProcessSort.Cpu, group: true);
        var items = TopProcessesRules.Items(Locale.En, ranked, ProcessSort.Cpu, grouped: true, s => s.Name == "code" ? @"C:\VS\Code.exe" : null);

        Assert.Equal(["chrome", "code", "svchost"], items.Select(i => i.Item.Id));
        var chrome = items[0].Item;
        Assert.Equal(("chrome (2)", "400 MB"), (chrome.Title, chrome.Subtitle));
        Assert.Equal((ItemEndKind.Reading, "30", "%"), (chrome.End!.Kind, chrome.End.Value, chrome.End.Unit));
        Assert.Equal(0.3, chrome.Bar!.To, 6);
        Assert.Equal((Glyphs.Program, null), (chrome.Lead!.Glyph, chrome.Lead.Key));
        Assert.Equal(@"C:\VS\Code.exe", items[1].Item.Lead!.Key);
    }

    [Fact]
    public void S9702_by_memory_the_figures_swap_and_the_bar_is_the_share_of_the_memory_listed()
    {
        var ranked = ProcessTable.Rank(Read, ProcessSort.Memory, group: true);
        var items = TopProcessesRules.Items(Locale.En, ranked, ProcessSort.Memory, grouped: true);

        Assert.Equal(["code", "chrome", "svchost"], items.Select(i => i.Item.Id));
        var code = items[0].Item;
        Assert.Equal("25%", code.Subtitle);
        Assert.Equal(("600", " MB"), (code.End!.Value, code.End.Unit));
        Assert.Equal(0.6, code.Bar!.To, 6);
        Assert.Equal(0, items[2].Item.Bar!.To);
    }

    [Fact]
    public void S9702_S11965_ungrouped_each_process_is_an_item_of_its_own_and_no_app_grouped_an_item_is_its_app()
    {
        var single = TopProcessesRules.Items(Locale.En, ProcessTable.Rank(Read, ProcessSort.Cpu, group: false), ProcessSort.Cpu, grouped: false, _ => @"C:\chrome.exe");
        Assert.Equal(4, single.Count);
        Assert.Contains("Chrome#21", single.Select(i => i.Item.Id));
        Assert.All(single, i => Assert.Null(i.App));
        Assert.Equal("chrome", single.Single(i => i.Item.Id == "chrome#20").Item.Title);

        var grouped = TopProcessesRules.Items(Locale.En, ProcessTable.Rank(Read, ProcessSort.Cpu, group: true), ProcessSort.Cpu, grouped: true, s => s.Name == "code" ? @"C:\VS\Code.exe" : null);
        Assert.Equal(["chrome", "code", "svchost"], grouped.Select(i => i.App));
    }

    [Fact]
    public void S9703_windows_not_listing_the_processes_is_the_problem_message_unless_a_read_is_shown()
    {
        var state = TopProcessesRules.Unavailable(Locale.En, held: false);

        Assert.NotNull(state);
        Assert.Equal(StatusKind.Problem, state.Kind);
        Assert.Equal(TopProcessesStr.Details_Processes_Unavailable.Text(Locale.En), state.Sentence);
        Assert.Null(TopProcessesRules.Unavailable(Locale.En, held: true));
    }

    [Fact]
    public void S9704_end_task_is_offered_for_processes_the_read_has_never_for_themias_own()
    {
        Assert.True(TopProcessesRules.Ends(ProcessTable.Members(Read, "chrome", grouped: true), ownPid: 99));
        Assert.False(TopProcessesRules.Ends(ProcessTable.Members(Read, "chrome", grouped: true), ownPid: 21));
        Assert.False(TopProcessesRules.Ends(ProcessTable.Members(Read, "notepad", grouped: true), ownPid: 99));
    }
}
