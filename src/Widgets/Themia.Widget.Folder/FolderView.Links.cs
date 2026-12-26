using Themia.Core.Links;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11945] [S-11948] The folder's place on the links: a row or a cell is its entry's file or folder
/// (<see cref="LinkKeys.FileLink"/> of its full path). The pointer on it, or the keyboard cursor, points at it
/// (<see cref="LinkTopics.HoveredFile"/>); while another widget points at one of these files the others step back, in place: never
/// rebuilt, never scrolled. What its own pointer and its selection draw is the item's (<see cref="SelectionChrome"/>).
/// </summary>
internal partial class FolderView
{
    private readonly WidgetLinks _links = new();
    private LinkLights? _files;

    private LinkLights Files => _files ??= new LinkLights(_links, LinkTopics.HoveredFile);

    private void LinkItem(ItemVisual visual) => Files.Mark(visual.Root, [LinkTie.It(LinkTopics.HoveredFile, FileOf(visual))]);

    /// <summary>[S-3307] The keyboard cursor publishes its item as the hover; none when the widget lets go of the keys.</summary>
    private void PointCursor()
        => Files.Point(LinkTie.It(LinkTopics.HoveredFile, _active && _selection.Focus is { } focus ? LinkKeys.FileLink(focus) : null));

    private static FileLink? FileOf(ItemVisual visual) => LinkKeys.FileLink(visual.Entry.FullPath);

    // ---- the drive it shows ([S-11954]) ----------------------------------------------------------

    private LinkCard? _driveCard;

    /// <summary>
    /// [S-11954] [S-11965] The card as the drive while the folder on screen is that drive's root: its tool line and its
    /// path publish it, the whole card is marked for it. A folder anywhere under the root is not the drive: it neither
    /// publishes it nor lights for it, so pointing at a drive never lights every folder on it.
    /// </summary>
    private LinkCard DriveCard => _driveCard ??= new LinkCard(_links, this, fills: false, LinkTopics.HoveredDrive);

    /// <summary>
    /// [S-11954] The pointer on the tool line or on the path crumb publishes the drive the folder shows (its root); on
    /// its entries it is the entry's file that is pointed at, not the drive.
    /// </summary>
    private void JoinDriveLinks()
    {
        DriveCard.Publishes(_crumbHost);
        DriveCard.Publishes(Head);
    }

    /// <summary>[S-11954] [S-11965] The drive the folder on screen now is (its root's), else none (a folder under it, a share); a list that is no folder is no drive.</summary>
    private void LinkDrive()
    {
        if (_place is not null)
        {
            DriveCard.Is(LinkTie.It(LinkTopics.HoveredDrive, _place.IsValid ? LinkKeys.DriveRootLink(CurrentPath) : null));
        }
    }
}
