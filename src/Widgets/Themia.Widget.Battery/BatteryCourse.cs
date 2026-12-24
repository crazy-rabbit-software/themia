using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Widget.Battery;

/// <summary>[S-21442] What the charge did over the held part of the span: whole percent points, used or gained.</summary>
public readonly record struct BatteryChange(int Percent, bool Gained);

/// <summary>[S-21442] What the battery's hour behind says; its graph is <see cref="ChargeCourse"/>'s. Pure.</summary>
public static class BatteryCourse
{
    /// <summary>
    /// [S-21442] What was used (or, while charging, gained) over what is held of the span; null with under a minute held, with no change, and
    /// where the charge went the other way (just unplugged after a charge), which "used" would misstate.
    /// </summary>
    public static BatteryChange? Change(MeterSpan span, bool charging)
    {
        ArgumentNullException.ThrowIfNull(span);
        if (!span.HasReadings || span.Filled < TimeSpan.FromMinutes(1))
        {
            return null;
        }

        var moved = Whole(span.Now) - Whole(span.Means.First(double.IsFinite));
        var by = charging ? moved : -moved;
        return by > 0 ? new(by, charging) : null;
    }

    private static int Whole(double charge) => (int)Math.Round(charge * 100, MidpointRounding.AwayFromZero);
}
