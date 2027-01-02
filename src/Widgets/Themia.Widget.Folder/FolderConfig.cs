using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Core.Model;

/// <summary>[S-1320] What opening a folder does: hand it to Explorer, or show it inside the widget.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FolderNavigation>))]
public enum FolderNavigation
{
    Explorer = 0,
    Navigate = 1,
}

/// <summary>
/// [S-1320] [S-4123] The contents of one folder on this machine, as a small file browser, in one of three kinds of list
/// ([S-19961]): every file list's settings (<see cref="FileListConfig"/>), and its own: the folder, how opening one works,
/// hidden items.
/// </summary>
public sealed class FolderConfig : FileListConfig, IShowsFolder
{
    /// <inheritdoc />
    string IShowsFolder.Folder { get => Path; set => Path = value; }

    /// <inheritdoc />
    [JsonIgnore]
    public override FileListUse Use => FileListUse.Place | FileListUse.Edit;

    /// <summary>[S-17330] A file browser's list: one line, the file's icon at 16.</summary>
    protected override ItemDensity NewDensity => ItemDensity.Compact;

    protected override IReadOnlyList<FolderColumn> NewColumns => FolderColumns.Defaults;

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<FolderColumn> OfferedColumns => FolderColumns.All;

    /// <inheritdoc />
    [JsonIgnore]
    public override bool ListsHidden => ShowHidden;

    /// <summary>
    /// The folder to list. Empty means the user's profile folder, so a newly placed widget shows
    /// something real rather than an error.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    public FolderNavigation Navigation { get; set; } = FolderNavigation.Explorer;

    /// <summary>Include items Windows marks hidden or system.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>
    /// The watcher ([S-1333]) is the refresh; this is its backstop for a share whose change
    /// notifications never arrive. Slow on purpose: enumerating a directory is disk work.
    /// </summary>
    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromSeconds(30);

    /// <summary>[S-1320] The path present, then what every file list repairs.</summary>
    public override IReadOnlyList<string> Repair()
    {
        Path ??= string.Empty;
        return base.Repair();
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyTo(new FolderConfig());
        copy.Path = Path;
        copy.Navigation = Navigation;
        copy.ShowHidden = ShowHidden;
        return copy;
    }
}
