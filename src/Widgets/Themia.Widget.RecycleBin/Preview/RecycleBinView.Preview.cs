using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the bin's sample (<see cref="ShowSampleAsync"/>); <c>empty</c> an empty one;
/// <c>counting</c> before the first answer; <c>unlisted</c> counted, its items not listed yet; <c>one</c> a single item; <c>full</c>
/// the widest figures.
/// </summary>
internal sealed partial class RecycleBinView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "counting", "unlisted", "one", "full"];

    public Task ShowPreviewStateAsync(string state) => state switch
    {
        "sample" => ShowSampleAsync(),
        "empty" => ShowBin(new RecycleBinState(0, 0), []),
        "counting" => ShowBin(null, null),
        "unlisted" => ShowBin(BinSample.State, null),
        "one" => ShowBin(new RecycleBinState(1, BinSample.Items()[0].Size), [BinSample.Items()[0]]),
        "full" => ShowBin(new RecycleBinState(9_999, 1023L * 1024 * 1024), BinSample.Items()),
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "not one of the bin's preview states"),
    };
}
