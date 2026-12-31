using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Gallery;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-778] The Gallery's options, all on its page ([S-3719]): under Style what the
/// layout draws (the slide time, the picture size); then Appearance ([S-3723]), the source and only
/// the lines it uses ([S-6074]: a folder's, a picture file's, none of either for the photo of the
/// day). It has no settings page.
/// <para>
/// The folder and the picture are trust boundaries: a typed path goes on to the filesystem, so it is
/// checked by <see cref="FolderPath"/> as it is typed and refused with the reason, never corrected
/// into a working one. An empty one means "nothing chosen", which the widget says out loud: a photo
/// frame showing pictures nobody pointed it at is a different kind of mistake from a file list
/// showing the wrong folder.
/// </para>
/// </summary>
internal static class GalleryMenu
{
    public static void Lines(WidgetMenuLines menu, GalleryConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        if (config.Offers(GallerySetting.SlideSeconds))
        {
            menu.StyleLines.Add(menu.Duration(Glyphs.Timer, GalleryStr.WidgetsB_Settings_Gallery_Slide_Label.Text(), config.EffectiveSlideshowSeconds,
                GalleryConfig.MinSlideSeconds, GalleryConfig.MaxSlideSeconds, 1, DurationUnit.Seconds, value => config.SlideshowSeconds = value));
        }

        if (config.Offers(GallerySetting.Fit))
        {
            menu.StyleLines.Add(menu.Choice(Glyphs.Scale, GalleryStr.WidgetsB_Settings_Gallery_Fit_Label.Text(),
                [(GalleryFit.Fill, GalleryStr.WidgetsB_Settings_Gallery_Fill.Text()), (GalleryFit.Fit, GalleryStr.WidgetsB_Settings_Gallery_FitChoice.Text())],
                config.Fit, value => config.Fit = value, glyphs: fit => fit == GalleryFit.Fill ? Glyphs.FullScreen : Glyphs.Fit));
        }

        // [S-20190] How many pictures stand at once and how large is the card's: no line sets it.
        var lines = menu.Lines;

        // [S-778] After the look, each group behind a divider: where the pictures come from (the
        // source and its folder or picture); which pictures (a folder's) or how the one is drawn (a
        // picture file's); the way out to Explorer. [S-760] The source first: every other line depends on it.
        lines.Add(SettingsLine.Separator);
        lines.Add(menu.Choice(GalleryModule.Glyph, GalleryStr.Gallery_SourceLabel.Text(),
            [(GallerySource.Folder, GalleryStr.WidgetsB_Settings_Gallery_SourceFolder.Text()), (GallerySource.File, GalleryStr.WidgetsB_Settings_Gallery_SourceFile.Text()), (GallerySource.Bing, GalleryStr.WidgetsB_Settings_Gallery_SourceBing.Text())],
            config.Source, value => config.Source = value, glyphs: from => from switch { GallerySource.Folder => Glyphs.Folder, GallerySource.File => Glyphs.Photo, _ => Glyphs.Globe }));

        if (config.Offers(GallerySetting.Folder))
        {
            lines.Add(WidgetMenuLines.SetsUp(PathLine(menu, config, picture: false)));
        }

        if (config.Offers(GallerySetting.File))
        {
            lines.Add(WidgetMenuLines.SetsUp(PathLine(menu, config, picture: true)));
        }

        lines.Add(SettingsLine.Separator);
        if (config.Offers(GallerySetting.Recursive))
        {
            lines.Add(menu.Toggle(Glyphs.FolderOpen, GalleryStr.Gallery_RecursiveLabel.Text(), config.Recursive, on => config.Recursive = on));
        }

        if (config.Offers(GallerySetting.Count))
        {
            lines.Add(menu.Number(Glyphs.Count, GalleryStr.WidgetsB_Settings_Gallery_Count_Label.Text(), config.EffectiveMaxImages,
                1, GalleryConfig.MaxImageCount, 1, KitMenuLines.Items, value => config.MaxImages = value));
        }

        if (config.Offers(GallerySetting.Shuffle))
        {
            lines.Add(menu.Toggle(Glyphs.Shuffle, GalleryStr.WidgetsB_Settings_Gallery_Shuffle_Label.Text(), config.Shuffle, on => config.Shuffle = on));
        }

        // [S-774] Turned by any angle, the whole picture still inside the widget.
        if (config.Offers(GallerySetting.Rotation))
        {
            lines.Add(menu.Slider(Glyphs.Rotate, GalleryStr.WidgetsB_Settings_Gallery_Rotation_Label.Text(), config.EffectiveRotation,
                -180, 180, 1, value => Whole(value) + "°", value => config.Rotation = value));
        }

        // [S-775] The outline along the picture's own shape, its colour and its width.
        if (config.Offers(GallerySetting.Outline))
        {
            lines.Add(menu.Toggle(GalleryModule.Glyph, GalleryStr.WidgetsB_Settings_Gallery_Outline_Label.Text(), config.Outline, on => config.Outline = on));
        }

        if (config.Offers(GallerySetting.OutlineColor))
        {
            lines.Add(menu.Colour(ColourUse.Outline, GalleryStr.WidgetsB_Settings_Gallery_OutlineColour_Label.Text(), config.EffectiveOutlineColor,
                value => config.OutlineColor = value, ColorPresets.Surfaces, defaultText: null));
        }

        if (config.Offers(GallerySetting.OutlineWidth))
        {
            lines.Add(menu.Slider(Glyphs.Scale, GalleryStr.WidgetsB_Settings_Gallery_OutlineWidth_Label.Text(), config.EffectiveOutlineWidth,
                StickerRules.MinOutline, StickerRules.MaxOutline, 1, value => Whole(value) + " px", value => config.OutlineWidth = value));
        }

        // The widget will not move, rename or delete anything, so this is the way out to the place that will.
        if (config.Offers(GallerySetting.OpenFolder))
        {
            var folder = FolderPath.Validate(config.Path);
            lines.Add(SettingsLine.Separator);
            lines.Add(new SettingsCommand(Str.Folder_OpenInExplorer.Text(), Str.Folder_OpenInExplorer.Text(), Glyphs.Open, () => _ = SettingsHost.Launcher.Open(folder.Path)) { Disabled = !folder.IsValid, Why = folder.IsValid ? null : Str.SettingsPages_Why_FolderFirst.Text() });
        }
    }

    /// <summary>
    /// [S-778] [S-20374] The folder or the picture, typed or picked in its one row; the box says "No folder chosen" while empty.
    /// [S-761] The picker offers only what the widget draws, and a typed name that is no picture is refused: it would only come
    /// back from the widget as "not a picture this app can show".
    /// </summary>
    private static SettingsLine PathLine(WidgetMenuLines menu, GalleryConfig config, bool picture) => picture
        ? FolderBrowse.File(menu, Glyphs.File, GalleryStr.Gallery_ImageLabel.Text(), [.. ImageFiles.Extensions], config.FilePath, path => config.FilePath = path,
            GalleryStr.WidgetsB_Settings_Gallery_NoPicture.Text(), path => ImageFiles.IsImage(path) ? null : GalleryStr.WidgetsB_Settings_Gallery_NotAPicture.Text())
        : FolderBrowse.Folder(menu, Glyphs.Folder, GalleryStr.Gallery_FolderLabel.Text(), config.Path, path => config.Path = path,
            GalleryStr.WidgetsB_Settings_Gallery_NoFolder.Text());

    private static string Whole(int value) => LocaleFormat.Number(value, 0);
}
