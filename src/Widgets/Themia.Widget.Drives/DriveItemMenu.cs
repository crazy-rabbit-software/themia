using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Drives;

/// <summary>[S-16657] A drive item's menu: Open in Explorer, Eject for a removable drive, [S-21767] Show as desktop icon. The widget's Refresh is the bar's ([S-23693]).</summary>
internal static class DriveItemMenu
{
    /// <param name="drive">The item's drive; null for the face with nothing to show (no menu of its own: the card's opens).</param>
    public static IReadOnlyList<ItemMenuEntry> Of(DriveEntry? drive, Action open, Action eject, Action show)
    {
        var entries = new List<ItemMenuEntry>();
        if (drive is not null)
        {
            entries.Add(new ItemMenuEntry(Glyphs.Folder, Str.WidgetsB_Disk_OpenInExplorer.Format(("drive", drive.Letter)), open, Section: MenuSection.Open));
            if (DriveRules.IsRemovable(drive))
            {
                entries.Add(new ItemMenuEntry(Glyphs.Usb, Str.Drives_Eject.Text(), eject));
            }

            entries.Add(DeskThingLines.Show(show));
        }

        return entries;
    }
}
