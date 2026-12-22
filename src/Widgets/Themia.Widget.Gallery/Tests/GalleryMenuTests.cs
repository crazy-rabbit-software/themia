using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Gallery.Tests;

/// <summary>[S-778] The Gallery's options on its page: what the layout draws under Style, the source's own lines, the paths checked as typed.</summary>
public sealed class GalleryMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(GalleryConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        GalleryMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S778_the_slideshow_offers_the_slide_time_and_the_picture_size_under_style_a_mosaic_neither()
    {
        Assert.Equal(
            [GalleryStr.WidgetsB_Settings_Gallery_Slide_Label.Text(), GalleryStr.WidgetsB_Settings_Gallery_Fit_Label.Text()],
            Build(new GalleryConfig { Style = GalleryStyle.Slideshow }).StyleLines.Select(l => l.Text));
        Assert.Empty(Build(new GalleryConfig { Style = GalleryStyle.Mosaic }).StyleLines);
    }

    [Fact]
    public void S11207_S20190_the_grid_offers_no_rows_no_columns_and_no_cell_size()
        => Assert.Equal(
            [GalleryStr.WidgetsB_Settings_Gallery_Fit_Label.Text()],
            Build(new GalleryConfig { Style = GalleryStyle.Grid }).StyleLines.Select(l => l.Text));

    [Fact]
    public void S778_a_folder_source_shows_the_folders_lines_after_appearance()
    {
        var lines = Build(new GalleryConfig { Source = GallerySource.Folder });

        Assert.Equal(
            [
                GalleryStr.Gallery_SourceLabel.Text(),
                GalleryStr.Gallery_FolderLabel.Text(),
                GalleryStr.Gallery_RecursiveLabel.Text(),
                GalleryStr.WidgetsB_Settings_Gallery_Count_Label.Text(),
                GalleryStr.WidgetsB_Settings_Gallery_Shuffle_Label.Text(),
                Str.Folder_OpenInExplorer.Text(),
            ],
            lines.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));
    }

    [Fact]
    public void S778_the_source_and_its_path_then_which_pictures_then_explorer_each_behind_a_divider()
        => Assert.Equal(
            [
                "-",
                GalleryStr.Gallery_SourceLabel.Text(),
                GalleryStr.Gallery_FolderLabel.Text(),
                "-",
                GalleryStr.Gallery_RecursiveLabel.Text(),
                GalleryStr.WidgetsB_Settings_Gallery_Count_Label.Text(),
                GalleryStr.WidgetsB_Settings_Gallery_Shuffle_Label.Text(),
                "-",
                Str.Folder_OpenInExplorer.Text(),
            ],
            Build(new GalleryConfig { Source = GallerySource.Folder }).Lines.Select(l => l.IsSeparator ? "-" : l.Text));

    private static List<SettingsLine> Own(WidgetMenuLines lines) => [.. lines.Lines.Where(l => !l.IsSeparator)];

    [Fact]
    public void S778_a_picture_shows_its_turn_and_outline_and_the_outline_its_colour_and_width()
    {
        var plain = Build(new GalleryConfig { Source = GallerySource.File, Outline = false }).Lines.Select(l => l.Text).ToList();
        Assert.Contains(GalleryStr.Gallery_ImageLabel.Text(), plain);
        Assert.Contains(GalleryStr.WidgetsB_Settings_Gallery_Rotation_Label.Text(), plain);
        Assert.DoesNotContain(GalleryStr.WidgetsB_Settings_Gallery_OutlineWidth_Label.Text(), plain);

        var outlined = Build(new GalleryConfig { Source = GallerySource.File, Outline = true }).Lines;
        Assert.NotNull(outlined.Single(l => l.Text == GalleryStr.WidgetsB_Settings_Gallery_OutlineColour_Label.Text()).Colour);
        Assert.Contains(outlined, l => l.Text == GalleryStr.WidgetsB_Settings_Gallery_OutlineWidth_Label.Text());
    }

    [Fact]
    public void S778_the_photo_of_the_day_has_no_path_and_no_count()
        => Assert.Equal([GalleryStr.Gallery_SourceLabel.Text()], Build(new GalleryConfig { Source = GallerySource.Bing }).Lines.Where(l => !l.IsSeparator).Select(l => l.Text));

    [Fact]
    public void S778_S20374_a_typed_path_is_refused_with_the_reason_and_a_picture_must_be_one()
    {
        var folder = Typed.Ask(Own(Build(new GalleryConfig { Source = GallerySource.Folder }))[1]);
        Assert.Equal(FolderFormatting.PathMessage(FolderPathProblem.NotRooted), folder.Refuse(@"Pictures\Trips"));
        Assert.Null(folder.Refuse(@"D:\Photos"));

        var picture = Typed.Ask(Own(Build(new GalleryConfig { Source = GallerySource.File }))[1]);
        Assert.Null(picture.Refuse(" "));
        Assert.Equal(GalleryStr.WidgetsB_Settings_Gallery_NotAPicture.Text(), picture.Refuse(@"D:\Photos\notes.txt"));
        Assert.Null(picture.Refuse(@"D:\Photos\cat.png"));
    }

    [Fact]
    public void S778_S20374_the_folder_is_one_row_typed_or_browsed_stored_once()
    {
        var config = new GalleryConfig { Source = GallerySource.Folder };
        var folder = Assert.IsType<SettingsAsk>(Own(Build(config))[1]);
        Assert.Equal(GalleryStr.WidgetsB_Settings_Gallery_NoFolder.Text(), folder.Placeholder);
        Assert.True(folder.SetsUp);
        Assert.NotNull(folder.Browse);

        Typed.Ask(folder).Done(@" D:\Photos ");
        Assert.Equal((@"D:\Photos", 1), (config.Path, _saves));
    }

    [Fact]
    public void S778_S20376_the_slide_time_is_a_length_and_the_turn_and_the_outline_sliders()
    {
        var config = new GalleryConfig { Style = GalleryStyle.Slideshow, SlideshowSeconds = 10 };
        var slide = Assert.IsType<SettingsDuration>(Build(config).StyleLines[0]);
        Assert.Equal((GalleryConfig.MinSlideSeconds, GalleryConfig.MaxSlideSeconds, 1, DurationUnit.Seconds), (slide.Min, slide.Max, slide.Step, slide.Unit));
        slide.Set(45);
        Assert.Equal((45, 1), (config.SlideshowSeconds, _saves));

        var picture = Build(new GalleryConfig { Source = GallerySource.File, Outline = true }).Lines;
        Assert.All(new[] { GalleryStr.WidgetsB_Settings_Gallery_Rotation_Label, GalleryStr.WidgetsB_Settings_Gallery_OutlineWidth_Label },
            name => Assert.False(Assert.IsType<SettingsSlider>(picture.Single(l => l.Text == name.Text())).Free));
    }
}
