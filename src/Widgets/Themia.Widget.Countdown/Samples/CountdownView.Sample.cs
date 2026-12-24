using Themia.Core.Model;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2050] The countdown's sample: a launch three days after the sample day at 16:00, set two
/// days before it.
/// </summary>
internal sealed partial class CountdownView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        Hold(now => (SampleDay.At(SampleDay.Today.AddDays(3), new TimeOnly(16, 0), TimeZoneInfo.Local), now.AddDays(-2)));
        return Task.CompletedTask;
    }

    /// <summary>A countdown to the target and from the moment <paramref name="span"/> gives, at the sample moment.</summary>
    internal void Hold(Func<DateTimeOffset, (DateTimeOffset Target, DateTimeOffset Set)> span)
    {
        var now = SampleDay.Now;
        _clock = () => now;
        var (target, set) = span(now);
        _config = new CountdownConfig { Head = _config.Head, Label = "Launch", Format = _config.Format };
        _config.Retarget(target, set);
        Rebuild();
    }
}
