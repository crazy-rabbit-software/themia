using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>[S-11850] [S-2050] The alarm's sample: at the sample moment, a weekday alarm at 6:45, set.</summary>
internal sealed partial class AlarmView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        HoldSample(on: true, now => new AlarmStatus(AlarmPhase.Set, AlarmSchedule.Next(_config.Plan, now, TimeZoneInfo.Local)));
        return Task.CompletedTask;
    }

    /// <summary>The sample's weekday alarm (switched <paramref name="on"/> or off) at the sample moment or <paramref name="at"/> that day, doing what <paramref name="status"/> says.</summary>
    internal void HoldSample(bool on, Func<DateTime, AlarmStatus> status, bool repeats = true, TimeOnly? at = null)
    {
        _config = new AlarmConfig { Head = _config.Head, Time = "06:45", Days = repeats ? ["mon", "tue", "wed", "thu", "fri"] : null, On = on, Label = "Wake up" };

        var now = (at is { } time ? SampleDay.At(SampleDay.Today, time, TimeZoneInfo.Local) : SampleDay.Now).UtcDateTime;
        _clock = () => now;
        _previewStatus = status(now);
        Lay();
    }
}
