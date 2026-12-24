using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only ([S-2050]): at the sample moment, a weekday alarm at 6:45 set (the sample, <see cref="ShowSampleAsync"/>), ringing, snoozed, switched off, or ringing once.</summary>
internal sealed partial class AlarmView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "ringing", "snoozed", "off", "once"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "ringing":
                HoldSample(on: true, _ => new AlarmStatus(AlarmPhase.Ringing), at: new TimeOnly(6, 45));
                break;
            case "snoozed":
                HoldSample(on: true, now => new AlarmStatus(AlarmPhase.Snoozed, Until: now.AddMinutes(8)), at: new TimeOnly(6, 47));
                break;
            case "off":
                HoldSample(on: false, _ => new AlarmStatus(AlarmPhase.Off));
                break;
            case "once":
                HoldSample(on: true, now => new AlarmStatus(AlarmPhase.Set, AlarmSchedule.Next(_config.Plan, now, TimeZoneInfo.Local)), repeats: false);
                break;
            default:
                return ShowSampleAsync();
        }

        return Task.CompletedTask;
    }
}
