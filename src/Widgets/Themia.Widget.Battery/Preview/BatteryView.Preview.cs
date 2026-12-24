using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.Widget.Battery;

/// <summary>
/// Debug renders only (Preview/, [S-11850]): a made-up battery, never this PC's: the sample (on battery), charging (its time to full from the
/// pack), low (Critical), the last 5 %, a whole charge with 23h 59m ahead (the widest figures), without an estimate, held on mains, twelve minutes and three seconds after a start, not read yet, and none (a desktop, [S-1940]).
/// </summary>
internal sealed partial class BatteryView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "charging", "low", "last", "widest", "unestimated", "held", "filling", "started", "waiting", "unavailable"];

    public Task ShowPreviewStateAsync(string state)
    {
        var pack = new BatteryPack(false, 57_000, 52_000, 33_280, 18_000, 12_400, 210, 31, "Li-ion", "Sample", 1);
        switch (state)
        {
            case "charging":
                Hold(new BatteryPower(true, 64, true, true, null), pack, 0.29, 3600);
                break;
            case "low":
                Hold(new BatteryPower(true, 12, false, false, TimeSpan.FromMinutes(25)), null, 0.38, 3600);
                break;
            case "last":
                Hold(new BatteryPower(true, 5, false, false, TimeSpan.FromMinutes(9)), pack with { RemainingCapacity = 2_600, Rate = -17_000 }, 0.31, 3600);
                break;
            case "widest":
                Hold(new BatteryPower(true, 100, false, false, new TimeSpan(23, 59, 0)), pack with { RemainingCapacity = 52_000, Rate = -2_100 }, 1, 3600);
                break;
            case "unestimated":
                Hold(new BatteryPower(true, 78, false, false, null), null, 0.91, 3600);
                break;
            case "held":
                Hold(new BatteryPower(true, 80, true, false, null), pack with { RemainingCapacity = 41_600, Rate = 0 }, 0.8, 3600);
                break;
            case "filling":
                Hold(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), null, 0.81, 720);
                break;
            case "started":
                Hold(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), null, 0.78, 3);
                break;
            case "waiting":
                Hold(null, null, 0, 0, read: false);
                break;
            case "unavailable":
                Hold(new BatteryPower(false, null, true, false, null), null, 0, 0);
                break;
            default:
                return ShowSampleAsync();
        }

        return Task.CompletedTask;
    }
}
