using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-22210] The words a file list hands the lists' one small face.</summary>
public sealed class FileFacesTests
{
    private static readonly FileFacts Deck = new("18m", "4.6 MB", "Onboarding", "Documents › Onboarding", "10:24 AM");

    private static ListFace Of(FileListConfig config, bool scattered, FileFacts? facts = null)
        => FileFaces.Of(config, "Onboarding flow v3", facts ?? Deck, scattered, strong: false, ["Budget 2027"]);

    [Fact]
    public void S22210_a_list_of_files_has_no_count_to_say_over_its_first_file()
        => Assert.Null(Of(new FolderConfig(), scattered: false).Answer);

    [Fact]
    public void S22210_the_first_file_says_what_the_list_says_of_it_in_its_item_size()
    {
        var dense = Of(new RecentFilesConfig(), scattered: true).First!;
        Assert.Equal(("Onboarding flow v3", "18m", "Onboarding", ItemRows.Slim), (dense.Name, dense.End!.Text, dense.Second!.Text, dense.EndFrom));

        var compact = Of(new RecentFilesConfig { Density = ItemDensity.Compact }, scattered: true).First!;
        Assert.Equal(("18m", ItemRows.Narrow), (compact.End!.Text, compact.EndFrom));
        Assert.Null(compact.Second);

        var folder = Of(new FolderConfig { Density = ItemDensity.Dense }, scattered: false, new FileFacts("Dec 22", "24 KB")).First!;
        Assert.Equal("Dec 22", folder.End!.Text);
        Assert.Null(folder.Second);
    }

    [Fact]
    public void S22210_a_grid_names_its_files_alone_and_a_hidden_date_is_not_said()
    {
        var grid = Of(new FolderConfig { Style = FolderStyle.Grid }, scattered: false).First!;
        Assert.Null(grid.End);
        Assert.Null(grid.Second);
        Assert.Null(Of(new FolderConfig(), scattered: false, new FileFacts(string.Empty, "24 KB")).First!.End);
        Assert.Equal(["Budget 2027"], Of(new FolderConfig(), scattered: false).Others);
    }

    /// <summary>Half a letter's size each, a strong one a little more: what matters is the rule, not the font.</summary>
    private static readonly ItemMeasure Measure = new(
        (text, step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.54 : 0.5)),
        step => step.LineHeight * 0.75);

    /// <summary>What a list or a table of <paramref name="config"/> says in a card, by the texts it draws: of its first file, and which others it names whole.</summary>
    private static IEnumerable<string> Says(FileListConfig config, bool scattered, FileFacts facts, double width, double height)
    {
        const string name = "Onboarding flow v3";
        IEnumerable<string> texts;
        int more;
        if (!FolderForms.IsSmall(config, width, height, ItemGrid.Default()) && config.Style == FolderStyle.Grid)
        {
            // Every cell its file's name, or in the Icon only style none.
            var cells = FolderLayout.Plan(new WidgetArea(width, height - FamilySpace.Inset), config, 20, true, false, false);
            var tall = height - FolderLayout.Over(ItemGrid.Default(), cells.ColumnHeader, cells.Breadcrumb, cells.Place);
            texts = cells.Grid!.Value.Named ? [name] : [];
            more = cells.Grid.Value.Named ? (cells.Grid.Value.Columns * (int)((tall + 0.001) / cells.Grid.Value.Height)) - 1 : 0;
        }
        else if (!FolderForms.IsSmall(config, width, height, ItemGrid.Default()))
        {
            var density = config.Drawn();
            var grid = ItemGrid.Default();
            var plan = FolderLayout.Plan(new WidgetArea(width, height - FamilySpace.Inset), config, 20, true, false, false);
            var columns = FileItems.Columns(width, scattered, density);
            var item = new Item("x", name, new ItemLead("g", Key: "x"), End: FileItems.End(facts, scattered, density));
            var row = ItemLayout.RowNatural(density);
            texts = ItemRows.Lay(item, FileItems.Lines(facts, scattered, density, width / columns), density, width / columns, row, Measure).Pieces.Select(p => p.Words.Text);
            more = (columns * (int)((height - FolderLayout.Over(grid, plan.ColumnHeader, plan.Breadcrumb, plan.Place)) / row)) - 1;
        }
        else
        {
            var pieces = ListFaces.Lay(FileFaces.Of(config, name, facts, scattered, strong: false, [.. Enumerable.Range(0, 12).Select(i => $"Budget 20{i}")]), width, FolderForms.FaceTall(width, height, ItemGrid.Default()), Measure);
            texts = pieces.Where(p => p.At != ListFaceAt.Other).Select(p => p.Words?.Text).OfType<string>();
            more = pieces.Count(p => p.At == ListFaceAt.Other);
        }

        return texts.SelectMany(t => t.Split(" · ")).Select(t => t == name ? "its name" : t == facts.Time ? "its time" : t == facts.Folder || t == facts.Path ? "its folder"
            : t == facts.Size ? "its size" : t == facts.Clock ? "its clock" : t).Concat(Enumerable.Range(0, Math.Max(0, more)).Select(i => $"file {i}"));
    }

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below, HeadPlace.Top)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below, HeadPlace.Top)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below, HeadPlace.Hidden)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside, HeadPlace.Top)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside, HeadPlace.Hidden)]
    public void S22212_a_grid_names_its_first_file_at_every_height(DesktopIconSize size, DesktopIconLayout layout, HeadPlace place)
    {
        var config = new FolderConfig { Style = FolderStyle.Grid, IconSize = size, IconLayout = layout };
        config.Head.Place = place;
        var lost = new List<string>();
        for (var width = 80.0; width <= 800; width += 10)
        {
            for (var height = 60.0; height <= 160; height += 10)
            {
                var here = Says(config, false, new FileFacts("Dec 22", "24 KB"), width, height).ToHashSet();
                if (!here.Contains("its name"))
                {
                    lost.Add($"{width}x{height} names no file");
                }

                foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                {
                    // Between two cards with cells the cells may grow to the user's own size, so fewer stand ([S-20857]).
                    var grown = size != DesktopIconSize.Small && !FolderForms.IsSmall(config, width, height, ItemGrid.Default());
                    var gone = here.Except(Says(config, false, new FileFacts("Dec 22", "24 KB"), w, h)).Where(f => !grown || f == "its name").ToList();
                    if (gone.Count > 0)
                    {
                        lost.Add($"{width}x{height} to {w}x{h} loses {string.Join(", ", gone)}");
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}: {string.Join("; ", lost.Take(12))}");
    }

    [Fact]
    public void S22212_a_cell_with_its_name_or_the_small_face_never_icons_alone_but_where_they_are_asked_for()
    {
        var grid = ItemGrid.Default();
        var config = new FolderConfig { Style = FolderStyle.Grid };
        Assert.True(FolderForms.IsSmall(config, 300, 110, grid));
        Assert.False(FolderForms.IsSmall(config, 300, 120, grid));
        Assert.Equal(90, FolderForms.FaceTall(300, 110, grid));
        Assert.Equal(80, FolderForms.FaceTall(300, 80, grid));

        config.IconLayout = DesktopIconLayout.IconOnly;
        Assert.False(FolderForms.IsSmall(config, 300, 100, grid));
        var plan = FolderLayout.Plan(new WidgetArea(300, 100 - FamilySpace.Inset), config, 20, true, false, false);
        Assert.False(plan.Grid!.Value.Named);
        Assert.True(plan.Grid.Value.Height <= 70);
    }

    /// <summary>Before, a grid whose whole cells divide back to a hair more than themselves gave the same height over and over: Themia stood still for good.</summary>
    [Fact]
    public async Task S22212_the_small_face_finds_its_height_on_every_displays_grid()
    {
        var found = Task.Run(() =>
        {
            foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2, 2.25, 3 })
            {
                foreach (var content in new[] { 0.75, 0.9, 1, 1.1, 1.25, 1.5, 2 })
                {
                    for (var pixels = Math.Floor(8 * scale); pixels <= Math.Ceiling(12 * scale); pixels++)
                    {
                        var grid = new ItemGrid(pixels / scale / content, scale);
                        for (var height = 60.0; height <= 400; height += 3.7)
                        {
                            Assert.False(HeadForms.IsList(300, FolderForms.FaceTall(300, height, grid)), $"{height} on {grid}");
                        }
                    }
                }
            }
        });
        await found.WaitAsync(TimeSpan.FromSeconds(20));
    }

    [Theory]
    [InlineData(ItemDensity.Compact)]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22210_a_card_that_contains_another_says_all_of_it_across_the_small_forms_and_the_list(ItemDensity density)
    {
        BoxWalk.Contain($"recent files {density}", (w, h) => Says(new RecentFilesConfig { Density = density }, true, Deck with { Hold = KitText.CompactWidest(Locale.En), SizeHold = FileItems.Sizes(Locale.En, false, 1000) }, w, h));
        BoxWalk.Contain($"a folder {density}", (w, h) => Says(new FolderConfig { Density = density }, false, new FileFacts("Dec 22", "24 KB") { Hold = FileTimes.Dates(Locale.En), SizeHold = FileItems.Sizes(Locale.En, true, 1000) }, w, h));
    }
}
