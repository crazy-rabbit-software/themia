using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>[S-9700] [S-9701] The top processes' options on its page: Rank by, Group by app, the gap, then every list's Layout tab.</summary>
public sealed class TopProcessesMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(TopProcessesConfig config)
    {
        var menu = new WidgetMenuLines(() => _saves++);
        TopProcessesMenu.Lines(menu, config);
        return menu;
    }

    [Fact]
    public void S9701_S19974_sort_grouping_and_the_gap_on_content_every_lists_lines_on_layout()
    {
        var menu = Build(new TopProcessesConfig());

        Assert.Equal(
            [TopProcessesStr.Details_Settings_Processes_Sort_Label.Text(), TopProcessesStr.Details_Settings_Processes_Group_Label.Text(), Str.Items_Gap.Text()],
            menu.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], menu.StyleLines.Select(l => l.Text));

        // The density is a List's alone.
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Build(new TopProcessesConfig { Style = ItemStyle.Grid }).StyleLines.Select(l => l.Text));
    }

    [Fact]
    public void S9700_each_line_sets_its_option_and_stores_once()
    {
        var config = new TopProcessesConfig();

        Build(config).Lines[0].Children![1].Action!();
        Assert.Equal(ProcessSort.Memory, config.SortBy);

        Build(config).Lines[1].Action!();
        Assert.False(config.GroupByName);
        Assert.Equal(2, _saves);

        Build(config).Lines[0].Children![1].Action!();
        Assert.Equal(2, _saves);
    }
}
