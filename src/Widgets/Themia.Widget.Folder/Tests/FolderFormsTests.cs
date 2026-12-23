using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-20842] [S-20843] How a file list gives way in a small card: what stands over the files, their names, the list.</summary>
public sealed class FolderFormsTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    public static TheoryData<FolderStyle> Styles => [.. Enum.GetValues<FolderStyle>()];

    private static FolderForm Fit(FileListConfig config, double width, double height) => FolderForms.Fit(config, width, height, Grid);

    private static FolderPlan Plan(FileListConfig config, double width, double height)
        => FolderLayout.Plan(new WidgetArea(width, height - FamilySpace.Inset), config, 20, true, false, false);

    [Theory]
    [InlineData(20, 20, FolderForm.Alone)]
    [InlineData(600, 20, FolderForm.Alone)]
    [InlineData(100, 30, FolderForm.Items)]
    [InlineData(60, 60, FolderForm.Alone)]
    [InlineData(160, 60, FolderForm.Whole)]
    [InlineData(110, 100, FolderForm.Whole)]
    [InlineData(20, 80, FolderForm.Alone)]
    [InlineData(30, 400, FolderForm.Marks)]
    [InlineData(60, 160, FolderForm.Marks)]
    [InlineData(300, 270, FolderForm.Whole)]
    [InlineData(800, 800, FolderForm.Whole)]
    public void S20842_a_list_gives_up_its_head_its_names_and_itself_in_order(double width, double height, FolderForm form)
        => Assert.Equal(form, Fit(new FolderConfig(), width, height));

    [Fact]
    public void S20842_the_path_and_the_titles_go_before_the_head()
    {
        var config = new FolderConfig { Style = FolderStyle.Details, HiddenParts = [] };
        Assert.Equal(FolderForm.Whole, Fit(config, 400, 120));
        Assert.Equal(FolderForm.Titled, Fit(config, 400, 110));
        Assert.Equal(FolderForm.Items, Fit(config, 400, 50));

        var titled = Plan(config, 400, 110);
        Assert.False(titled.Breadcrumb || titled.ColumnHeader);
        Assert.Equal(HeadPlace.Top, titled.Place);
        Assert.Equal(HeadPlace.Hidden, Plan(config, 400, 50).Place);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S20842_every_form_holds_one_whole_item_in_the_card_it_is_chosen_for(FolderStyle style)
    {
        foreach (var path in new[] { false, true })
        {
            var config = new FolderConfig { Style = style, HiddenParts = path ? [] : [FolderPart.Path] };
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 400; height += 10)
                {
                    var plan = Plan(config, width, height);
                    var area = new WidgetArea(width, height - FamilySpace.Inset);
                    var room = FolderLayout.ItemsHeight(area, plan.ColumnHeader, plan.Breadcrumb, rows: true, plan.Place);
                    if (plan.Form == FolderForm.Alone)
                    {
                        continue;
                    }

                    var item = plan.Grid?.Height ?? FolderLayout.ItemPitch(config, Grid);
                    Assert.True(room >= item - 0.001, $"{width}x{height} {plan.Form}: {room} < {item}");
                    if (plan.Grid is { } grid)
                    {
                        Assert.True(grid.Left(grid.Columns) <= width + 0.001, $"{width}x{height} {plan.Form}");
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S20842_a_larger_card_never_says_less(FolderStyle style)
    {
        var config = new FolderConfig { Style = style, HiddenParts = [] };
        for (var width = 20.0; width <= 800; width += 10)
        {
            for (var height = 20.0; height <= 400; height += 10)
            {
                var here = Plan(config, width, height);
                foreach (var larger in new[] { Plan(config, width + 10, height), Plan(config, width, height + 10) })
                {
                    Assert.True(larger.Form <= here.Form, $"{width}x{height}: {here.Form} then {larger.Form}");
                    Assert.True(larger.Columns.Count >= here.Columns.Count || larger.Grid is not null, $"{width}x{height}");
                }
            }
        }
    }

    [Fact]
    public void S20842_a_new_card_is_the_whole_list_in_every_style_and_kind()
    {
        foreach (var style in Enum.GetValues<FolderStyle>())
        {
            foreach (var config in new FileListConfig[] { new FolderConfig { Style = style }, new RecentFilesConfig { Style = style }, new FileQueryConfig { Style = style } })
            {
                var natural = FolderLayout.Sizing(config).Natural;
                var plan = Plan(config, natural.Width, natural.Height);
                Assert.Equal(FolderForm.Whole, plan.Form);
                Assert.Equal(config.DetailColumns, plan.Columns);
                Assert.Equal(config.DrawsDate, plan.Modified);
            }
        }
    }

    [Fact]
    public void S20843_a_narrow_table_loses_the_date_the_size_and_the_type_and_the_name_stays()
    {
        var config = new FolderConfig { Style = FolderStyle.Details };
        Assert.Equal([FolderColumn.Size, FolderColumn.Modified, FolderColumn.Type], Plan(config, 500, 200).Columns);
        Assert.Equal([FolderColumn.Size, FolderColumn.Type], Plan(config, 400, 200).Columns);
        Assert.Equal([FolderColumn.Type], Plan(config, 300, 200).Columns);
        Assert.Empty(Plan(config, 200, 200).Columns);
        Assert.Equal(FolderForm.Whole, Plan(config, 200, 200).Form);
        Assert.Equal(Enum.GetValues<FolderColumn>().Order(), FolderColumns.Leaves.Order());
    }

    [Fact]
    public void S20843_a_narrow_list_loses_its_date_before_its_names_are_cut()
    {
        Assert.True(Plan(new FolderConfig(), 280, 200).Modified);
        Assert.False(Plan(new FolderConfig(), 270, 200).Modified);
    }
}
