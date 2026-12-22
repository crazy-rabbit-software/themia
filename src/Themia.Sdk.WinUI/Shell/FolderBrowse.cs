using Themia.Core.Diagnostics;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// The shell's own folder picker behind the selection's page's folder lines (the folder widget's, the
/// gallery's, a shortcut's), so nobody has to type a path they could point at.
/// <para>
/// The picker needs an owner window (<see cref="SettingsHost.OwnPicker"/>).
/// </para>
/// </summary>
public static class FolderBrowse
{
    private const string Scope = "folder-settings";

    /// <summary>
    /// [S-20374] The one row a folder is set by ([S-20126]): its path in the box, typed or picked with Browse, checked the same
    /// either way, since it goes on to a filesystem call. Refused with the reason, never corrected into a working one.
    /// </summary>
    public static SettingsAsk Folder(WidgetMenuLines menu, string? glyph, string text, string current, Action<string> set, string? placeholder = null, bool allowEmpty = true)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(set);
        return menu.Path(glyph, text, current, typed => set(Full(typed)), placeholder, Refusal, chosen => _ = PickAsync(chosen), allowEmpty);
    }

    /// <summary>[S-20374] <see cref="Folder"/> for one file of <paramref name="types"/>; <paramref name="refuse"/> adds the caller's own reason after the path's.</summary>
    public static SettingsAsk File(WidgetMenuLines menu, string? glyph, string text, IReadOnlyList<string> types, string current, Action<string> set, string? placeholder = null, Func<string, string?>? refuse = null)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(set);
        return menu.Path(glyph, text, current, typed => set(Full(typed)), placeholder, typed => string.IsNullOrWhiteSpace(typed) ? null : Refusal(typed) ?? refuse?.Invoke(Full(typed)), chosen => _ = PickFileAsync(types, chosen));
    }

    /// <summary>[S-20374] Why a typed path cannot be used, or null when it can; an empty one is the caller's to mean something by.</summary>
    public static string? Refusal(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed))
        {
            return null;
        }

        var result = FolderPath.Validate(typed);
        return result.IsValid ? null : FolderFormatting.PathMessage(result.Problem);
    }

    /// <summary>The path as it is stored: full, or empty.</summary>
    private static string Full(string? typed) => string.IsNullOrWhiteSpace(typed) ? string.Empty : FolderPath.Validate(typed).Path;

    /// <summary>
    /// [S-3730] The picker on its own: <paramref name="chosen"/> gets the folder picked, and nothing
    /// happens on a cancel. The selection's page's folder line ([S-3730]) and its pickers go through
    /// it, so there is one picker.
    /// </summary>
    public static async Task PickAsync(Action<string> chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);

        try
        {
            var picker = new Windows.Storage.Pickers.FolderPicker();

            // Required: PickSingleFolderAsync throws without at least one filter.
            picker.FileTypeFilter.Add("*");

            SettingsHost.OwnPicker(picker);

            var folder = await picker.PickSingleFolderAsync();

            if (folder is null)
            {
                return; // ignore: the user cancelled the dialog.
            }

            chosen(folder.Path);
        }
        catch (Exception ex)
        {
            // The dialog is a convenience over a line that still works. Losing it must not
            // take the window it was opened from down with it.
            Log.Error(Scope, "the folder picker could not be shown", ex);
        }
    }

    /// <summary>
    /// [S-6593] Windows' file picker for one file of <paramref name="types"/> (".png", ...):
    /// <paramref name="chosen"/> gets its full path, and nothing happens on a cancel. Beside the
    /// folder picker so there is one place that owns and shows Windows' pickers.
    /// </summary>
    public static async Task PickFileAsync(IReadOnlyList<string> types, Action<string> chosen)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(chosen);

        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker
            {
                SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.PicturesLibrary,
                ViewMode = Windows.Storage.Pickers.PickerViewMode.Thumbnail,
            };

            foreach (var type in types)
            {
                picker.FileTypeFilter.Add(type);
            }

            SettingsHost.OwnPicker(picker);

            var file = await picker.PickSingleFileAsync();

            if (file is null)
            {
                return; // ignore: the user cancelled the dialog.
            }

            chosen(file.Path);
        }
        catch (Exception ex)
        {
            // As the folder picker: a convenience over a line that still works.
            Log.Error(Scope, "the file picker could not be shown", ex);
        }
    }
}
