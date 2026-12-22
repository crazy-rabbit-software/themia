using System.Text.Json.Serialization;
using Themia.App.Services.Files;
using Themia.Core.Accounts;
using Themia.Sdk;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Widget.Folder;

namespace Themia.Core.Model;

/// <summary>
/// [S-20265] A query of files: every file list's settings (<see cref="FileListConfig"/>) over the files whose names match, in
/// the folders the user chose. Until it has a folder and a pattern it waits for setup ([S-20266]).
/// </summary>
public sealed class FileQueryConfig : FileListConfig, ISetupRule
{
    public FileQueryConfig()
    {
        Sort = FolderSort.Modified;
        Descending = true;
        ShowExtensions = true;
    }

    /// <summary>The files are the user's own, to rename and delete as in a folder; but the list is no place to put one.</summary>
    [JsonIgnore]
    public override FileListUse Use => FileListUse.Edit;

    /// <summary>The two-line row: the name over the folder it is in, as Recent files'.</summary>
    protected override ItemDensity NewDensity => ItemDensity.Dense;

    protected override IReadOnlyList<FolderColumn> NewColumns => FolderColumns.ScatteredDefaults;

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<FolderColumn> OfferedColumns => FolderColumns.Scattered;

    /// <inheritdoc />
    [JsonIgnore]
    public override bool ListsHidden => ShowHidden;

    /// <summary>The folders looked in, full paths, at most <see cref="FileQuery.MostRoots"/>.</summary>
    public List<string> Folders { get; set; } = [];

    /// <summary>Whether the folders below them are looked in.</summary>
    public bool Subfolders { get; set; } = true;

    /// <summary>[S-20260] The names looked for, as typed: "*.pptx; *.pdf".</summary>
    public string Patterns { get; set; } = string.Empty;

    /// <summary>Find what Windows marks hidden or system, and look in such folders.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>What it asks the host; null while it lacks a folder or a pattern.</summary>
    [JsonIgnore]
    public FileQuery? Query => FileQuery.Create(Folders, Patterns, Subfolders, ShowHidden, Environment.ExpandEnvironmentVariables);

    /// <summary>Whether a folder it can look in is set.</summary>
    [JsonIgnore]
    internal bool HasFolder => FileQuery.Create(Folders, "*", Subfolders, ShowHidden, Environment.ExpandEnvironmentVariables) is not null;

    /// <summary>Whether its patterns can match a name.</summary>
    [JsonIgnore]
    internal bool HasPattern => FilePatterns.Parse(Patterns).Problem == FilePatternProblem.None;

    bool ISetupRule.NeedsSetup(FeatureSet signedIn) => Query is null;

    string? ISetupRule.SetupSentence => (HasFolder, HasPattern) switch
    {
        (false, true) => FolderStr.FileQuery_Setup_Folders.Text(),
        (true, false) => FolderStr.FileQuery_Setup_Files.Text(),
        _ => FolderStr.FileQuery_Setup.Text(),
    };

    /// <summary>What every file list repairs, then its folders: those that can be looked in, each once. A pattern that cannot match stays as typed, for its row to say why.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(base.Repair());
        Patterns ??= string.Empty;
        var kept = new List<string>();
        foreach (var folder in Folders ?? [])
        {
            if (kept.Count < FileQuery.MostRoots
                && FolderPath.Resolve(folder ?? string.Empty, string.Empty, Environment.ExpandEnvironmentVariables).IsValid
                && !kept.Any(k => FileDrops.SamePath(k, folder!)))
            {
                kept.Add(folder!);
            }
        }

        if (Folders is null || kept.Count != Folders.Count)
        {
            // By number: a folder's name is the user's.
            notes.Add($"{Kind}: folders that cannot be looked in: {(Folders?.Count ?? 0) - kept.Count}");
            Folders = kept;
        }

        return notes;
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyTo(new FileQueryConfig());
        copy.Folders = [.. Folders];
        copy.Subfolders = Subfolders;
        copy.Patterns = Patterns;
        copy.ShowHidden = ShowHidden;
        return copy;
    }
}
