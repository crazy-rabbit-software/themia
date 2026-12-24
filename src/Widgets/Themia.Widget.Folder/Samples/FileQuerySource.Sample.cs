using Themia.Core.Files;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>[S-20269] The query's sample: every .pptx of the sample day, in three of Robin's folders; no folder of this PC is searched.</summary>
internal sealed partial class FileQuerySource
{
    private static readonly (string Folder, SampleFile File)[] Decks =
    [
        ("Onboarding", new("Onboarding flow v3.pptx", 4_812_544, 0.3)),
        ("Northwind", new("Northwind kickoff.pptx", 2_310_144, 3)),
        ("Documents", new("Quarterly review Q3.pptx", 6_029_312, 21)),
        ("Northwind", new("Rollout plan.pptx", 1_572_864, 26)),
        ("Documents", new("Team offsite Lisbon.pptx", 9_437_184, 24 * 3)),
        ("Onboarding", new("Welcome to the team.pptx", 3_145_728, 24 * 5)),
        ("Documents", new("Brand guidelines.pptx", 12_582_912, 24 * 8)),
        ("Northwind", new("Pricing options.pptx", 917_504, 24 * 12)),
    ];

    /// <summary>The sample's files stand in one folder on the disk; which of Robin's each is in is said here.</summary>
    private Dictionary<string, string> _sampleFolders = [];

    public override string FolderOf(FolderEntry entry) => _sampleFolders.TryGetValue(entry.FullPath, out var folder) ? folder : base.FolderOf(entry);

    /// <summary>Robin's folders stand in the documents.</summary>
    public override string PathOf(FolderEntry entry)
        => _sampleFolders.TryGetValue(entry.FullPath, out var folder) ? folder == "Documents" ? folder : FilePaths.Join("Documents", folder) : base.PathOf(entry);

    public override void ShowSample() => ShowResult(new FileQueryResult(SampleEntries(), 12, 0, [], false));

    /// <summary>[S-2056] Empty files under the temp folder, so the shell draws the type's stock icon.</summary>
    private List<FolderEntry> SampleEntries()
    {
        var folder = SampleFiles.Write("Presentations", [.. Decks.Select(d => d.File)]) ?? @"C:\Users\Robin\Documents";
        _sampleFolders = Decks.ToDictionary(d => System.IO.Path.Combine(folder, d.File.Name), d => d.Folder);
        return [.. Decks.Select(d => new FolderEntry(d.File.Name, System.IO.Path.Combine(folder, d.File.Name), false, d.File.Size, SampleDay.Now.AddHours(-d.File.HoursAgo).ToLocalTime(), false, 0))];
    }

    private void ShowResult(FileQueryResult result)
    {
        _held = SampleDay.Now.ToLocalTime();
        Hold(result);

        // The title is the sample's from here on.
        RaiseNoted();
    }
}
