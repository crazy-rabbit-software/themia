using Themia.App.Widgets;
using Themia.Core.Widgets;

namespace Themia.Widget.Battery;

/// <summary>[S-11850] The Battery widget's sample: a made-up laptop's battery an hour into its way down, never this PC's.</summary>
internal sealed partial class BatteryView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        Hold(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), new BatteryPack(false, 70_000, 66_500, 51_900, -14_100, 11_900, 212, 31, "Li-ion", "Sample", 1), 0.91, 3600);
        return Task.CompletedTask;
    }

    /// <summary>Show a battery in place of the hub's, its charge gone evenly from <paramref name="from"/> to what it is now over <paramref name="seconds"/>.</summary>
    private void Hold(BatteryPower? power, BatteryPack? pack, double from, int seconds, bool read = true)
    {
        _series?.Dispose();
        _series = null;
        _pack.Release();
        _power.Release();
        _track = null;
        var to = (power?.Percent ?? 0) / 100.0;
        _held = (read, power, pack, [.. Enumerable.Range(0, seconds).Select(i => Math.Round(from + ((to - from) * i / Math.Max(1, seconds - 1)), 2))],
            new DateTimeOffset(DateTime.Today.AddHours(10).AddMinutes(42)));
        Show();
    }
}
