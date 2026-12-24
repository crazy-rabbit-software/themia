using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20265] A query as a file list's source: the host searches and follows the folders (<see cref="IFolders.Find"/>, root
/// [S-20264]); this holds what it found and says where that is not all ([S-20268]).
/// </summary>
internal sealed partial class FileQuerySource(IWidgetHost host) : FileListSource(host)
{
    /// <summary>The widget's part of the host's cadence: what is known to have changed is read again at it, nothing else is.</summary>
    private static readonly TimeSpan Cadence = TimeSpan.FromSeconds(30);

    private readonly Ticker.Slot _tick = new();
    private FileQueryConfig _config = new();
    private FileQuery? _query;
    private IFileQuery? _search;
    private FileQueryResult? _found;
    private FolderSnapshot _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);
    private bool _applied;
    private bool _busy;

    /// <summary>[S-11850] The sample's clock while the sample's files stand in place of a search, or null.</summary>
    private DateTimeOffset? _held;

    public override FolderSnapshot Snapshot => _snapshot;

    /// <summary>[S-22203] What it looks for in words, as a folder is titled with its name; the kind's name until it is set up.</summary>
    public override string Title => Patterns is { Length: > 0 } looked ? QueryTitle.Of(looked) : FolderStr.FileQuery_Label.Text();

    /// <summary>The names looked for, the sample's while its files stand; empty until it is set up.</summary>
    private string Patterns => _held is not null ? "*.pptx" : _config.HasPattern ? _config.Patterns : string.Empty;

    public override CardOpen? Opens => FileQueryModule.Opens(_query);

    public override DateTimeOffset Now => _held ?? DateTimeOffset.Now;

    public override string Nothing => (_found is { Capped: true } ? FolderStr.FileQuery_Nothing_Capped : FolderStr.FileQuery_Nothing).Text();

    protected override string Reason(FolderListingStatus status)
        => status == FolderListingStatus.Failed ? FolderStr.FileQuery_Failed.Text()
            : status == FolderListingStatus.NotFound && _found is { Missing: [var one] } ? FolderStr.Folder_NotFound.Format(("folder", FolderPath.DisplayName(one)))
            : base.Reason(status);

    /// <summary>[S-22204] How many files in how many folders.</summary>
    public override string Phrase(IReadOnlyList<FolderEntry> listed) => FilePhrases.Found(Count(listed.Count), Folders(listed));

    /// <summary>[S-22485] How many files it found.</summary>
    public override ItemFact? PhraseFigure(ItemFact? phrase) => HeadPhrase.Count(phrase);

    /// <summary>The folders the files are in, by name; two of one name are two.</summary>
    private List<string> Folders(IReadOnlyList<FolderEntry> listed) => [.. listed.Select(e => (Path: PathOf(e), Name: FolderOf(e))).Distinct().Select(f => f.Name)];

    /// <summary>Below the folder over each it looks in, so that one is named.</summary>
    protected override IEnumerable<string> Tops => _query?.Roots.Select(FilePaths.Over) ?? [];

    /// <summary>How many files, with a plus where the search stopped at its bound.</summary>
    private string Count(int total) => LocaleFormat.Integer(total) + (_found is { Capped: true } ? "+" : string.Empty);

    /// <summary>[S-20268] What the list lacks, said in its last row: a folder that is not there, files past the search's bound.</summary>
    private string LastRow => string.Join(" · ", new[]
    {
        _found switch
        {
            { Missing: [var one] } => FolderStr.FileQuery_Missing_One.Format(("folder", FolderPath.DisplayName(one))),
            { Missing.Count: > 1 and var several } => FolderStr.FileQuery_Missing.Plural(several),
            _ => string.Empty,
        },
        _found is { Capped: true } ? FolderStr.FileQuery_Capped.Text() : string.Empty,
    }.Where(t => t.Length > 0));

    public override (string Text, string Tip, Action? Open)? More(int more)
        => LastRow is { Length: > 0 } lacks ? (lacks, (_found is { Capped: true } ? FolderStr.FileQuery_Capped_Tip : FolderStr.FileQuery_Missing_Tip).Text(), null)
            : more > 0 ? (FolderStr.FileQuery_More.Plural(more), string.Empty, null)
            : null;

    public override bool Apply(FileListConfig config)
    {
        _config = config as FileQueryConfig ?? new FileQueryConfig();
        var query = _config.Query;
        if (_applied && query?.Key == _query?.Key)
        {
            return false;
        }

        _applied = true;
        _query = query;
        LetGo();
        _snapshot = FolderSnapshot.Of(query is null ? FolderListingStatus.Empty : FolderListingStatus.Loading);
        return true;
    }

    public override bool Run(Ticker? ticker)
    {
        // A debug render and the gallery search nothing: their picture must not carry the user's file names.
        var opens = !Preview && _search is null && _query is not null;
        if (opens)
        {
            _search = Host.Folders.Find(_query!, Read);

            // One already answered for another widget has nothing new to say.
            Read();
        }

        _tick.Set(ticker, Cadence, Tick);
        return opens;
    }

    public override void Refresh() => _search?.Refresh();

    public override void Detach()
    {
        LetGo();
        _tick.Dispose();
    }

    private void LetGo()
    {
        _search?.Dispose();
        _search = null;
        _found = null;
        Turn(false);
    }

    private void Tick()
    {
        _search?.Tick();
        if (IsNewDay())
        {
            RaiseChanged();
        }
        else
        {
            RaiseAged();
        }
    }

    /// <summary>A search started or ended. One that starts as it is asked for says so before it is held.</summary>
    private void Read()
    {
        if (_search is not { } search)
        {
            return;
        }

        Turn(search.Busy);
        if (search.Current is { } found)
        {
            Hold(found);
        }
        else if (search.Failed && _snapshot.Status != FolderListingStatus.Failed)
        {
            _snapshot = FolderSnapshot.Of(FolderListingStatus.Failed);
            RaiseChanged();
        }
    }

    private void Hold(FileQueryResult found)
    {
        if (ReferenceEquals(found, _found))
        {
            return;
        }

        var before = LastRow;
        _found = found;
        var next = new FolderSnapshot(StatusOf(found), found.Files);
        var same = next.Status == _snapshot.Status && FolderRules.SameContent(next.Entries, _snapshot.Entries);
        _snapshot = next;
        if (!same || before != LastRow)
        {
            RaiseChanged();
        }
    }

    /// <summary>[S-20268] What a search with no file in it says: that nothing matches, or why it could not look.</summary>
    internal static FolderListingStatus StatusOf(FileQueryResult found) => found switch
    {
        { Files.Count: > 0 } => FolderListingStatus.Ok,
        { FoldersRead: > 0 } => FolderListingStatus.Empty,
        { Unreadable: > 0 } => FolderListingStatus.AccessDenied,
        _ => FolderListingStatus.NotFound,
    };

    private void Turn(bool busy)
    {
        if (_busy != busy)
        {
            _busy = busy;
            RaiseBusy(busy);
        }
    }
}
