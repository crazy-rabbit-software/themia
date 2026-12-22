using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Core.Model;

/// <summary>
/// [S-20252] Recent files: every file list's settings (<see cref="FileListConfig"/>) over Windows' own Recent Items, with base
/// settings of its own: the newest opened first, in the Dense row (its name over its folder), the extensions shown. Which files
/// is Windows' to say, so it stores nothing of its own.
/// </summary>
public sealed class RecentFilesConfig : FileListConfig
{
    public RecentFilesConfig()
    {
        Sort = FolderSort.Modified;
        Descending = true;
        ShowExtensions = true;
    }

    /// <summary>[S-20253] A file may be taken off the list; the file itself is never touched from here.</summary>
    [JsonIgnore]
    public override FileListUse Use => FileListUse.Remove;

    /// <summary>[S-17470] The two-line row at 40, as a new one always had.</summary>
    protected override ItemDensity NewDensity => ItemDensity.Dense;

    protected override IReadOnlyList<FolderColumn> NewColumns => FolderColumns.ScatteredDefaults;

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<FolderColumn> OfferedColumns => FolderColumns.Scattered;

    /// <inheritdoc />
    [JsonIgnore]
    public override bool DatesOpening => true;

    public override WidgetConfig Clone() => CopyTo(new RecentFilesConfig());
}
