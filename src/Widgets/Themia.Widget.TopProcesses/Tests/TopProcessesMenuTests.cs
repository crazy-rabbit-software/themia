using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>[S-9700] [S-9701] The top processes' options on its page: Rank by, Group by app, then the item list's; no density.</summary>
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
    public void S9701_sort_and_grouping_lead_then_the_item_lists_lines_and_no_density_line()
    {
        var texts = Build(new TopProcessesConfig()).Lines.Select(l => l.Text).ToList();

        Assert.Equal(
            [TopProcessesStr.Details_Settings_Processes_Sort_Label.Text(), TopProcessesStr.Details_Settings_Processes_Group_Label.Text(), Str.Items_Parts.Text()],
            texts.Take(3));
        Assert.Contains(Str.Kit_Rows.Text(), texts);
        Assert.DoesNotContain(Str.Kit_Density.Text(), texts);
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
