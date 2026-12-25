using Themia.Core.Widgets;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>[S-11850] [S-1917] [S-21697] The bin's sample: the sample day's, never this PC's.</summary>
internal sealed partial class RecycleBinView : IWidgetSample
{
    public Task ShowSampleAsync() => ShowBin(BinSample.State);

    /// <summary>Show <paramref name="bin"/> in place of the host's (null: not counted yet).</summary>
    internal Task ShowBin(RecycleBinState? bin)
    {
        _held = (bin, true);
        Render();
        return Task.CompletedTask;
    }
}
