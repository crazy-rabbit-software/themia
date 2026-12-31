using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Core.Settings;

/// <summary>
/// [S-24838] The row of a background image, a widget's ([S-6593]) and a view's ([S-24433]) alike: the picture small and its file's
/// name, and its two buttons, which choose or replace it by Windows' picker and take it away. Nothing opens under it.
/// </summary>
public static class BackgroundImageRow
{
    /// <param name="key">The row's key; its buttons' are under it.</param>
    /// <param name="path">The picture's path; null or empty: see <paramref name="remove"/>.</param>
    /// <param name="unusable">[S-24434] It is chosen and cannot be shown.</param>
    /// <param name="choose">Asks for a picture.</param>
    /// <param name="remove">Takes the picture away. Offered but for an empty <paramref name="path"/>: null stands for several that differ.</param>
    public static SettingsItem Of(string key, string? path, bool unusable, Action choose, Action remove)
    {
        List<SettingsTool> tools = [new(key + "/choose", Glyphs.FolderOpen, Str.Shell_Fill_ImageChoose.Text(), SettingsToolKey.None) { Run = choose }];
        if (path is not "")
        {
            tools.Add(new SettingsTool(key + "/remove", Glyphs.Delete, Str.Shell_Fill_ImageRemove.Text(), SettingsToolKey.Delete) { Run = remove });
        }

        return new SettingsItem(key, Str.Shell_Fill_Image.Text(), Glyphs.Photo, tools)
        {
            Value = string.IsNullOrEmpty(path) ? null : BackgroundImage.Name(path),
            PictureFile = unusable || string.IsNullOrEmpty(path) ? null : path,
            Caption = unusable ? Str.Shell_Fill_ImageUnusable.Text() : null,
        };
    }
}
