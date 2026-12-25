using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the bin's sample (<see cref="ShowSampleAsync"/>); <c>empty</c> an empty one;
/// <c>counting</c> before the first answer; <c>unlimited</c> one whose allowed size is not known; <c>one</c> a single item; <c>high</c>
/// and <c>full</c> near what Windows allows it.
/// </summary>
internal sealed partial class RecycleBinView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "counting", "unlimited", "one", "high", "full"];

    public Task ShowPreviewStateAsync(string state) => state switch
    {
        "sample" => ShowSampleAsync(),
        "empty" => ShowBin(new RecycleBinState(0, 0, BinSample.Allowed)),
        "counting" => ShowBin(null),
        "unlimited" => ShowBin(BinSample.State with { Allowed = null }),
        "one" => ShowBin(new RecycleBinState(1, 5L << 20, BinSample.Allowed)),
        "high" => ShowBin(new RecycleBinState(812, 4L << 30, BinSample.Allowed)),
        "full" => ShowBin(new RecycleBinState(9_999, 1023L << 20, 1024L << 20)),
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "not one of the bin's preview states"),
    };
}
