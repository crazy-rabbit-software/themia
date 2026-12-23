using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>[S-11850] [S-1917] [S-21697] The bin's sample: the sample day's, never this PC's.</summary>
internal sealed partial class RecycleBinView : IWidgetSample
{
    public Task ShowSampleAsync() => ShowBin(BinSample.State, BinSample.Items());

    /// <summary>Show <paramref name="bin"/> and <paramref name="items"/> in place of the host's (null: not known yet).</summary>
    internal Task ShowBin(RecycleBinState? bin, IReadOnlyList<RecycleBinItem>? items)
    {
        _held = (bin, items, SampleDay.Now);
        Render();
        return Task.CompletedTask;
    }
}
