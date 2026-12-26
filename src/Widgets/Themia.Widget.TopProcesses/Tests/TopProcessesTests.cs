using Themia.Sdk.Bases.Head;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>
/// [S-9700] [S-9701] [S-9702] [S-9703] [S-9704] The top processes on the item base: the feed it reads, its config, its styles and
/// sizing, a process as an item, the list's state and which items offer End task.
/// </summary>
public sealed class TopProcessesTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("topProcesses"));

    [Fact]
    public void S9700_S22183_it_reads_the_process_snapshot_with_the_whole_it_ranks_a_share_of_and_charts_nothing()
    {
        var wants = SystemInterests.For(new TopProcessesConfig(), @"C:\");

        Assert.Equal(new HashSet<FeedKey> { FeedKey.Create(SystemSource.Processes), FeedKey.Create(SystemSource.Cpu) }, wants.Feeds.ToHashSet());
        Assert.Empty(wants.Series);
        Assert.Equal(
            new HashSet<FeedKey> { FeedKey.Create(SystemSource.Processes), FeedKey.Create(SystemSource.Memory) },
            SystemInterests.For(new TopProcessesConfig { SortBy = ProcessSort.Memory }, @"C:\").Feeds.ToHashSet());
    }

    [Fact]
    public void S9700_S9701_it_ranks_by_processor_groups_shows_seven_in_a_table_and_a_clone_keeps_everything()
    {
        var config = new TopProcessesConfig();
        Assert.Equal((ProcessSort.Cpu, 7, true, ItemStyle.Table, ItemDensity.Dense), (config.SortBy, ((IKitRows)config).Rows, config.GroupByName, config.Style, config.Density));
        Assert.Empty(config.Repair());

        var set = new TopProcessesConfig { SortBy = ProcessSort.Memory, GroupByName = false, Style = ItemStyle.Grid, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, ColumnTitles = false, HiddenParts = [ItemPart.Bar], PartOrder = [ItemPart.End, ItemPart.Title] };
        var copy = Assert.IsType<TopProcessesConfig>(set.Clone());
        Assert.Equal((set.SortBy, set.GroupByName, set.Style, set.ColumnTitles), (copy.SortBy, copy.GroupByName, copy.Style, copy.ColumnTitles));
        Assert.Equal((set.Density, set.IconLayout, set.IconSize), (copy.Density, copy.IconLayout, copy.IconSize));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: true), copy.Cells());
        Assert.Equal(set.HiddenParts, copy.HiddenParts);
        Assert.Equal(set.PartOrder, copy.PartOrder);
        Assert.NotSame(set.HiddenParts, copy.HiddenParts);
    }

    [Fact]
    public void S24472_a_new_one_is_a_table_and_a_stored_list_stays_a_list()
    {
        Assert.Equal(ItemStyle.Table, Assert.IsType<TopProcessesConfig>(Kind.CreateDefault()).Style);

        // The style is written whatever it is, so what the file says is what was chosen, or the list every one was before.
        var list = WidgetInstance.Create(Kind.Id, new FracRect(0, 0, 0.1, 0.1));
        list.Config = new TopProcessesConfig { Style = ItemStyle.List };
        var said = System.Text.Json.JsonSerializer.Serialize(list, Themia.Core.Storage.StateJson.Options);
        Assert.Contains("\"style\"", said, StringComparison.OrdinalIgnoreCase);
        var read = System.Text.Json.JsonSerializer.Deserialize<WidgetInstance>(said, Themia.Core.Storage.StateJson.Options)!;
        Assert.Equal(ItemStyle.List, ((TopProcessesConfig)read.Config).Style);
    }

    [Fact]
    public void S9701_S19974_an_unknown_sort_and_density_are_repaired_loudly()
    {
        var config = new TopProcessesConfig { Density = (ItemDensity)9, SortBy = (ProcessSort)7 };

        Assert.Equal(2, config.Repair().Count);
        Assert.Equal(ItemDensity.Dense, config.Density);
        Assert.Equal(ProcessSort.Cpu, config.SortBy);
    }

    [Fact]
    public void S9701_S19974_it_offers_the_kinds_of_list_the_density_a_lists_alone()
    {
        var config = new TopProcessesConfig { Style = ItemStyle.List };
        IStyled styled = config;

        Assert.Equal([ItemStyle.Table, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid], styled.Styles.Select(s => (ItemStyle)s.Value));
        Assert.True(((IListDensity)config).OffersDensity);

        // [S-22180] No Regular: a stored one stays in the file and draws Dense.
        Assert.Equal([ItemDensity.Compact, ItemDensity.Dense], ((IListDensity)config).Densities);
        config.Density = ItemDensity.Regular;
        Assert.Empty(config.Repair());
        Assert.Equal((ItemDensity.Regular, ItemStyle.DenseList), (config.Density, ((IItemList)config).Arrangement));
        config.Style = ItemStyle.Grid;
        Assert.False(((IListDensity)config).OffersDensity);
    }

    [Fact]
    public void S9701_S19974_a_new_card_stands_seven_programs_five_in_the_kinds_of_icons_of_list()
    {
        foreach (var style in ItemStyles.Kinds.Select(s => (ItemStyle)s.Value))
        {
            var processes = Kind.SizingOf(new TopProcessesConfig { Style = style });
            Assert.Empty(processes.Problems());
        }

        Assert.Equal((300.0, HeadLayout.NaturalBand + 280), Natural(ItemStyle.List));
        Assert.Equal((320.0, HeadLayout.NaturalBand + 240), Natural(ItemStyle.Table));
        Assert.Equal((240.0, HeadLayout.NaturalBand + 200), Natural(ItemStyle.Grid));
        Assert.Equal((400.0, HeadLayout.NaturalBand + 100), Natural(ItemStyle.RowList));
        static (double, double) Natural(ItemStyle style)
        {
            var natural = Kind.SizingOf(new TopProcessesConfig { Style = style }).Natural;
            return (natural.Width, natural.Height);
        }
    }
}
