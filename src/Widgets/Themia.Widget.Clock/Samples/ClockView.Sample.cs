using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2050] The clock's sample: stopped at 10:42:18 on this PC, so every style and every
/// language is drawn at the same moment (the word style says "twenty to eleven").
/// </summary>
public sealed partial class ClockView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        // The sample moment ([S-2050]) on this PC ([S-24903]), eighteen seconds into the minute
        // so the second hand is off twelve.
        _frozen = ClockFormatter.SampleTime;
        ApplyConfig(_config);
        return Task.CompletedTask;
    }
}
