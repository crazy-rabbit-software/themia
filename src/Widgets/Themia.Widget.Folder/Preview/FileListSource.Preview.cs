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
