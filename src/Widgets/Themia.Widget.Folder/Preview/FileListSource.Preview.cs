using Themia.Core.Files;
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
}

/// <summary><c>sample</c> is the recent files' sample; <c>empty</c> none.</summary>
internal sealed partial class RecentSource
{
    public override IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty"];

    public override void ShowPreviewState(string state)
    {
        if (state == "sample")
        {
            ShowSample();
            return;
        }

        ShowFiles(SampleDay.Now, []);
    }
}

/// <summary><c>sample</c> is the query's sample; <c>empty</c> no match; <c>capped</c> a search that ended at its bound; <c>missing</c> one whose folder is not there.</summary>
internal sealed partial class FileQuerySource
{
    public override IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "capped", "missing"];

    public override void ShowPreviewState(string state) => ShowResult(state switch
    {
        "empty" => new FileQueryResult([], 12, 0, 0, false),
        "capped" => new FileQueryResult(SampleEntries(), FileQueryLimits.Default.Folders, 0, 0, true),
        "missing" => new FileQueryResult([], 0, 0, 1, false),
        _ => new FileQueryResult(SampleEntries(), 12, 0, 0, false),
    });
}
