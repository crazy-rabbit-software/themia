using Themia.Core.Files;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>[S-20250] Debug renders only ([S-1917], [S-2056]): the states of a list that is no folder, its source's to show.</summary>
internal abstract partial class FileListSource
{
    /// <summary>What <c>--state</c> takes for this source.</summary>
    public virtual IReadOnlyList<string> PreviewStates => [];

    public virtual void ShowPreviewState(string state)
    {
    }

    /// <summary>[S-22208] The state of a list that is being read, or could not be.</summary>
    protected static FolderListingStatus? PreviewStatus(string state) => state switch
    {
        "loading" => FolderListingStatus.Loading,
        "failed" => FolderListingStatus.Failed,
        _ => null,
    };
}

/// <summary><c>sample</c> is the recent files' sample; <c>empty</c> none; <c>loading</c>, <c>failed</c>.</summary>
internal sealed partial class RecentSource
{
    public override IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "loading", "failed"];

    public override void ShowPreviewState(string state)
    {
        if (state == "sample")
        {
            ShowSample();
            return;
        }

        if (PreviewStatus(state) is { } status)
        {
            _snapshot = FolderSnapshot.Of(status);
            RaiseChanged();
            return;
        }

        ShowFiles(SampleDay.Now, []);
    }
}

/// <summary><c>sample</c> is the apps' sample; <c>empty</c> none; <c>loading</c>.</summary>
internal sealed partial class AppsSource
{
    public override IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "loading"];

    public override void ShowPreviewState(string state)
    {
        if (state == "sample")
        {
            ShowSample();
            return;
        }

        _snapshot = FolderSnapshot.Of(PreviewStatus(state) ?? FolderListingStatus.Empty);
        RaiseChanged();
    }
}

/// <summary><c>sample</c> is the query's sample; <c>empty</c> no match; <c>capped</c> a search that ended at its bound; <c>missing</c> one whose folder is not there, <c>some</c> one of whose folders is not; <c>searching</c> one that found nothing yet, <c>found</c> one that found some and goes on; <c>loading</c>, <c>failed</c>.</summary>
internal sealed partial class FileQuerySource
{
    public override IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "capped", "missing", "some", "searching", "found", "loading", "failed"];

    public override void ShowPreviewState(string state)
    {
        if (PreviewStatus(state) is { } status)
        {
            _held = SampleDay.Now.ToLocalTime();
            _snapshot = FolderSnapshot.Of(status);
            RaiseChanged();
            RaiseNoted();
            return;
        }

        // [S-24243] A search on its way: nothing found yet, or some.
        if (state is "searching" or "found")
        {
            _held = SampleDay.Now.ToLocalTime();
            _snapshot = FolderSnapshot.Of(FolderListingStatus.Loading);
            Turn(true);
            Going(new FileQuerySoFar(state == "found" ? SampleEntries() : [], 1204));
            RaiseNoted();
            return;
        }

        ShowResult(state switch
        {
            "empty" => new FileQueryResult([], 12, 0, [], false),
            "capped" => new FileQueryResult(SampleEntries(), FileQueryLimits.Default.Folders, 0, [], true),
            "missing" => new FileQueryResult([], 0, 0, [@"C:\Archive"], false),
            "some" => new FileQueryResult(SampleEntries(), 12, 0, [@"C:\Archive"], false),
            _ => new FileQueryResult(SampleEntries(), 12, 0, [], false),
        });
    }
}
