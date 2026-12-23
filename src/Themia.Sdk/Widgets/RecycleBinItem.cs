namespace Themia.Core.Widgets;

/// <summary>
/// [S-21690] One item in the Recycle Bin as a widget shows it: its name, the folder it was deleted from, its size (a folder's with
/// all it holds, as Windows recorded it when it was deleted) and when.
/// </summary>
/// <param name="Id">The recycled copy's path: what <c>IRecycleBin.RestoreAsync</c> takes and what its icon is asked by. Never shown.</param>
/// <param name="Name">Its file or folder name, extension included.</param>
/// <param name="Folder">The name of the folder it was deleted from ("Downloads"); a drive's root as its letter ("D:").</param>
/// <param name="Size">Its bytes; 0 where the record has none.</param>
public sealed record RecycleBinItem(string Id, string Name, string Folder, long Size, DateTimeOffset DeletedAt, bool IsFolder);

/// <summary>[S-21691] What became of putting one item back.</summary>
public enum RecycleBinRestore
{
    /// <summary>The shell took it back to its folder (a name that is taken there it asks about itself).</summary>
    Done,

    /// <summary>The bin no longer holds it: emptied, or restored elsewhere, since it was listed.</summary>
    Gone,

    /// <summary>The bin holds it and the shell would not put it back.</summary>
    Refused,
}
