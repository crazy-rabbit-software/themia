using Themia.App.Widgets;

namespace Themia.Widget.ScreenTime;

/// <summary>[S-11850] [S-17410] The widget's sample: its face's (a month of the sample day's usage, never this PC's).</summary>
internal sealed partial class ScreenTimeFaces : IWidgetSample
{
    public Task ShowSampleAsync() => _face is IWidgetSample sample ? sample.ShowSampleAsync() : Task.CompletedTask;
}
