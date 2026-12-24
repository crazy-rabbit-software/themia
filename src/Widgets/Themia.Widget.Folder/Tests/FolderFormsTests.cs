using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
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
    [InlineData(110, 200)]
    [InlineData(160, 100)]
    [InlineData(300, 270)]
    [InlineData(800, 800)]
    public void S20842_a_list_stands_whole_at_every_size_of_a_list(double width, double height)
        => Assert.Equal(FolderForm.Whole, Fit(new FolderConfig(), width, height));

    /// <summary>The boxes a list stands in, every 10.</summary>
    private static IEnumerable<(double Width, double Height)> Boxes(double tallest)
        => from w in Enumerable.Range(2, 79) from h in Enumerable.Range(2, (int)(tallest / 10) - 1) where HeadForms.IsList(w * 10, h * 10) select (w * 10.0, h * 10.0);

    [Fact]
    public void S11203_a_new_table_is_wide_enough_for_its_names()
    {
        Assert.Equal(410, FolderLayout.Sizing(new FolderConfig { Style = FolderStyle.Details }).Natural.Width);
        Assert.Equal(480, FolderLayout.Sizing(new RecentFilesConfig { Style = FolderStyle.Details }).Natural.Width);
    }

    [Theory]
    [InlineData(ItemDensity.Dense, 590, 1)]
    [InlineData(ItemDensity.Dense, 600, 2)]
    [InlineData(ItemDensity.Compact, 790, 1)]
    [InlineData(ItemDensity.Compact, 800, 2)]
    public void S22200_a_wide_list_stands_in_columns(ItemDensity density, double width, int lanes)
        => Assert.Equal(lanes, FolderLayout.Plan(new WidgetArea(width, 300), new FolderConfig { Density = density }, 8, true, false, false).Lanes);

    [Fact]
    public void S20842_the_titles_go_before_the_path_and_the_path_before_the_files()
    {
        var config = new FolderConfig { Style = FolderStyle.Details, HiddenParts = [] };
        Assert.Equal(FolderForm.Whole, Fit(config, 400, 150));
        Assert.Equal(FolderForm.Pathed, Fit(config, 400, 120));
        Assert.Equal(FolderForm.Titled, Fit(config, 400, 110));

        var titled = Plan(config, 400, 110);
        Assert.False(titled.Breadcrumb || titled.ColumnHeader);
        Assert.Equal(HeadPlace.Top, titled.Place);
    }

    [Fact]
    public void S20842_a_file_stands_without_the_lists_name_only_where_the_user_hid_the_title_bar()
    {
        var bare = new FolderConfig();
        bare.Head.Place = HeadPlace.Hidden;
        Assert.Equal(FolderForm.Items, Fit(bare, 160, 100));
        Assert.Equal(HeadPlace.Hidden, Plan(bare, 160, 100).Place);
    }

    [Fact]
    public void S20842_a_grid_without_room_for_a_named_cell_shows_its_icons_under_the_title()
    {
        var config = new FolderConfig { Style = FolderStyle.Grid };
        Assert.Equal(FolderForm.TitledMarks, Fit(config, 200, 110));
        Assert.Equal(FolderForm.Whole, Fit(config, 240, 130));
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S20842_every_form_holds_one_whole_item_in_the_card_it_is_chosen_for(FolderStyle style)
    {
        foreach (var path in new[] { false, true })
        {
            var config = new FolderConfig { Style = style, HiddenParts = path ? [] : [FolderPart.Path] };
            foreach (var (width, height) in Boxes(400))
            {
                var plan = Plan(config, width, height);
                var area = new WidgetArea(width, height - FamilySpace.Inset);
                var room = FolderLayout.ItemsHeight(area, plan.ColumnHeader, plan.Breadcrumb, rows: true, plan.Place);
                var item = plan.Grid?.Height ?? FolderLayout.ItemPitch(config, Grid);
                Assert.True(room >= item - 0.001, $"{width}x{height} {plan.Form}: {room} < {item}");
                if (plan.Grid is { } grid)
                {
                    Assert.True(grid.Left(grid.Columns) <= width + 0.001, $"{width}x{height} {plan.Form}");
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
        var marks = FolderForms.IsMarks(plan.Form);
        var area = new WidgetArea(width, height - FamilySpace.Inset);
        var room = FolderLayout.ItemsHeight(area, plan.ColumnHeader, plan.Breadcrumb, rows: true, plan.Place);
        var rows = (int)Math.Floor((room + 0.001) / (plan.Grid?.Height ?? FolderLayout.ItemPitch(config, Grid)));
        var files = rows * (plan.Grid?.Columns ?? 1);
        var name = plan.Form <= FolderForm.TitledMarks;
        return ([name ? 1 : 0, plan.Breadcrumb ? 1 : 0, plan.ColumnHeader ? 1 : 0, plan.Columns.Count, plan.Modified && !marks ? 1 : 0, 1, marks ? 0 : 1],
            marks ? 0 : files, files);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S20842_a_larger_card_never_shows_less(FolderStyle style)
    {
        foreach (var hidden in new List<FolderPart>[] { [], [FolderPart.Path] })
        {
            var config = new FolderConfig { Style = style, HiddenParts = hidden };
            foreach (var (width, height) in Boxes(800))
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
    public void S20843_a_narrow_table_loses_its_columns_and_the_name_stays()
    {
        var config = new FolderConfig { Style = FolderStyle.Details };
        Assert.Equal([FolderColumn.Cloud, FolderColumn.Size, FolderColumn.Modified], Plan(config, 400, 200).Columns);
        Assert.Equal([FolderColumn.Modified], Plan(config, 300, 200).Columns);
        Assert.Empty(Plan(config, 200, 200).Columns);
        Assert.Equal(FolderForm.Whole, Plan(config, 200, 200).Form);

        var recent = new RecentFilesConfig { Style = FolderStyle.Details };
        Assert.Equal([FolderColumn.Folder, FolderColumn.Modified], Plan(recent, 400, 200).Columns);
        Assert.Equal([FolderColumn.Folder, FolderColumn.Size, FolderColumn.Modified], Plan(recent, 560, 200).Columns);
        Assert.Equal(FolderColumns.All.Union(FolderColumns.Scattered).Order(), FolderColumns.Matters.Order());
    }

    [Fact]
    public void S22206_a_column_stands_whole_or_not_at_all_and_one_with_nothing_to_say_never()
    {
        IReadOnlyList<FolderColumn> chosen = FolderColumns.All;
        static double Needs(FolderColumn column) => column switch { FolderColumn.Type => 175, FolderColumn.Git => 0, _ => FolderColumns.Width(column) };
        IReadOnlyList<ItemColumn> before = [];
        for (var inner = 90.0; inner <= 780; inner += 10)
        {
            var columns = FolderColumns.Lay(chosen, inner, 300, Needs);
            Assert.DoesNotContain(columns, c => c.Cell >= 0 && chosen[c.Cell] == FolderColumn.Git);
            Assert.All(columns.Where(c => c.Cell >= 0), c => Assert.Equal(Needs(chosen[c.Cell]), c.Width));
            Assert.True(before.All(b => columns.Any(c => (c.Part, c.Cell) == (b.Part, b.Cell))), $"{inner}: a column of the narrower row is gone");
            before = columns;
        }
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
}
