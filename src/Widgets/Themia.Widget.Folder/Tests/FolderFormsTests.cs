using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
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
    [InlineData(600, 20, FolderForm.Strip)]
    [InlineData(200, 40, FolderForm.Strip)]
    [InlineData(100, 30, FolderForm.Alone)]
    [InlineData(60, 60, FolderForm.Alone)]
    [InlineData(160, 60, FolderForm.Whole)]
    [InlineData(110, 100, FolderForm.Whole)]
    [InlineData(20, 80, FolderForm.Alone)]
    [InlineData(30, 400, FolderForm.Marks)]
    [InlineData(60, 160, FolderForm.Marks)]
    [InlineData(300, 270, FolderForm.Whole)]
    [InlineData(800, 800, FolderForm.Whole)]
    public void S20842_a_list_gives_up_its_names_its_head_and_itself_in_order(double width, double height, FolderForm form)
        => Assert.Equal(form, Fit(new FolderConfig(), width, height));

    [Fact]
    public void S20842_the_titles_go_before_the_path_and_the_path_before_the_files()
    {
        var config = new FolderConfig { Style = FolderStyle.Details, HiddenParts = [] };
        Assert.Equal(FolderForm.Whole, Fit(config, 400, 150));
        Assert.Equal(FolderForm.Pathed, Fit(config, 400, 120));
        Assert.Equal(FolderForm.Titled, Fit(config, 400, 80));
        Assert.Equal(FolderForm.Strip, Fit(config, 400, 50));

        var titled = Plan(config, 400, 80);
        Assert.False(titled.Breadcrumb || titled.ColumnHeader);
        Assert.Equal(HeadPlace.Top, titled.Place);
        Assert.Equal(HeadPlace.Hidden, Plan(config, 400, 50).Place);
    }

    [Fact]
    public void S20842_a_file_stands_without_the_lists_name_only_where_the_user_hid_the_title_bar()
    {
        Assert.Equal(FolderForm.Alone, Fit(new FolderConfig(), 100, 30));
        var bare = new FolderConfig();
        bare.Head.Place = HeadPlace.Hidden;
        Assert.Equal(FolderForm.Items, Fit(bare, 160, 40));
    }

    [Fact]
    public void S20842_a_grid_without_room_for_two_named_cells_shows_its_icons_under_the_title()
    {
        var config = new FolderConfig { Style = FolderStyle.Grid };
        Assert.Equal(FolderForm.TitledMarks, Fit(config, 100, 90));
        Assert.Equal(FolderForm.TitledMarks, Fit(config, 110, 100));
        Assert.Equal(FolderForm.Whole, Fit(config, 240, 130));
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
                    if (plan.Form is FolderForm.Alone or FolderForm.Strip)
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

    /// <summary>
    /// What a card shows, as numbers that may only grow: each part (the list's name, its path, its column titles, its columns, its
    /// files' pictures and names), the whole files with a name, and, while no part changed, the files in all.
    /// </summary>
    private static (int[] Parts, int Named, int Files) Shown(FileListConfig config, double width, double height)
    {
        var plan = Plan(config, width, height);
        var marks = FolderForms.IsMarks(plan.Form) || plan.Form == FolderForm.Strip;
        var alone = plan.Form == FolderForm.Alone;
        var area = new WidgetArea(width, height - FamilySpace.Inset);
        var room = FolderLayout.ItemsHeight(area, plan.ColumnHeader, plan.Breadcrumb, rows: true, plan.Place);
        var rows = (int)Math.Floor((room + 0.001) / (plan.Grid?.Height ?? FolderLayout.ItemPitch(config, Grid)));
        var files = alone ? 0 : plan.Form == FolderForm.Strip ? MarkForms.Least - 1 : rows * (plan.Grid?.Columns ?? 1);
        var name = plan.Form <= FolderForm.TitledMarks || plan.Form == FolderForm.Strip;
        return ([name ? 1 : 0, plan.Breadcrumb ? 1 : 0, plan.ColumnHeader ? 1 : 0, plan.Columns.Count, plan.Modified && !marks && !alone ? 1 : 0, alone ? 0 : 1, marks || alone ? 0 : 1],
            marks || alone ? 0 : files, files);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S20842_a_larger_card_never_shows_less(FolderStyle style)
    {
        foreach (var hidden in new List<FolderPart>[] { [], [FolderPart.Path] })
        {
            var config = new FolderConfig { Style = style, HiddenParts = hidden };
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 800; height += 10)
                {
                    var here = Shown(config, width, height);
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        var there = Shown(config, w, h);
                        for (var part = 0; part < here.Parts.Length; part++)
                        {
                            Assert.True(there.Parts[part] >= here.Parts[part], $"{width}x{height} to {w}x{h}: part {part}, {Plan(config, width, height).Form} then {Plan(config, w, h).Form}");
                        }

                        Assert.True(there.Named >= here.Named, $"{width}x{height} to {w}x{h}: {here.Named} then {there.Named} names");
                        Assert.True(there.Files >= here.Files || !there.Parts.SequenceEqual(here.Parts), $"{width}x{height} to {w}x{h}: {here.Files} then {there.Files} files");
                    }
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
    public void S20843_a_narrow_table_loses_the_type_the_size_and_the_date_and_the_name_stays()
    {
        var config = new FolderConfig { Style = FolderStyle.Details };
        Assert.Equal([FolderColumn.Size, FolderColumn.Modified, FolderColumn.Type], Plan(config, 500, 200).Columns);
        Assert.Equal([FolderColumn.Size, FolderColumn.Modified], Plan(config, 400, 200).Columns);
        Assert.Equal([FolderColumn.Modified], Plan(config, 300, 200).Columns);
        Assert.Empty(Plan(config, 200, 200).Columns);
        Assert.Equal(FolderForm.Whole, Plan(config, 200, 200).Form);
        Assert.Equal(Enum.GetValues<FolderColumn>().Order(), FolderColumns.Leaves.Order());
    }

    [Fact]
    public void S20843_the_types_are_written_out_or_their_column_is_not_there()
    {
        var config = new FolderConfig { Style = FolderStyle.Details };
        for (var width = 100.0; width <= 800; width += 10)
        {
            foreach (var type in new[] { 0.0, 90, 160, 175.4, 260 })
            {
                var columns = FolderLayout.ColumnsIn(config.DetailColumns, width, type);
                var beside = columns.Sum(c => FolderColumns.Width(c, type) + FolderColumns.Gap);
                Assert.True(columns.Count == 0 || width - (2 * FamilySpace.Inset) - FolderLayout.NameStart - beside >= FolderColumns.NameMinWidth - 0.001, $"{width} {type}");
                Assert.All(columns, c => Assert.True(FolderColumns.Width(c, type) >= (c == FolderColumn.Type ? type : 0)));
            }
        }

        // A new card has room for a type like "Microsoft Excel Worksheet", none for "Microsoft PowerPoint Presentation".
        var natural = FolderLayout.Sizing(config).Natural.Width;
        Assert.Contains(FolderColumn.Type, FolderLayout.ColumnsIn(config.DetailColumns, natural, 170));
        Assert.DoesNotContain(FolderColumn.Type, FolderLayout.ColumnsIn(config.DetailColumns, natural, 215));
        Assert.Equal(FolderColumns.Width(FolderColumn.Size), FolderColumns.Width(FolderColumn.Size, 170));
    }

    [Theory]
    [InlineData(800, 800, DesktopIconSize.Large)]
    [InlineData(300, 330, DesktopIconSize.Large)]
    [InlineData(240, 140, DesktopIconSize.Medium)]
    [InlineData(300, 125, DesktopIconSize.Small)]
    [InlineData(120, 240, DesktopIconSize.Medium)]
    public void S20857_large_items_give_way_to_the_largest_size_with_a_named_row(double width, double height, DesktopIconSize size)
    {
        var plan = Plan(new FolderConfig { Style = FolderStyle.Grid, IconSize = DesktopIconSize.Large }, width, height);
        Assert.Equal(size, plan.Look.Size);
        Assert.True(plan.Grid!.Value.Named);
        Assert.Equal(DesktopCell.Icon(size), plan.Grid.Value.Icon);
    }

    [Fact]
    public void S20857_no_size_is_larger_than_the_folders_own_or_smaller_than_the_card_holds()
    {
        foreach (var own in Enum.GetValues<DesktopIconSize>())
        {
            var config = new FolderConfig { Style = FolderStyle.Grid, IconSize = own };
            for (var width = 100.0; width <= 800; width += 20)
            {
                for (var height = 20.0; height <= 800; height += 20)
                {
                    var (form, size) = FolderForms.Stands(config, width, height, Grid);
                    var (_, wider) = FolderForms.Stands(config, width + 20, height, Grid);
                    Assert.True(DesktopCell.Icon(size) <= DesktopCell.Icon(own));
                    Assert.True(form != FolderForm.Whole || DesktopCell.Icon(wider) >= DesktopCell.Icon(size), $"{own} {width}x{height}");
                }
            }
        }
    }

    [Fact]
    public void S20843_a_narrow_list_loses_its_date_before_its_names_are_cut()
    {
        Assert.True(Plan(new FolderConfig(), 280, 200).Modified);
        Assert.False(Plan(new FolderConfig(), 270, 200).Modified);
    }
}
