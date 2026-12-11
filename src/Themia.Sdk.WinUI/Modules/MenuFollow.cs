using Themia.Core.Diagnostics;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-3746] [S-16664] [S-17624] A menu line that lists what the host read last (the paired Bluetooth devices, the batteries)
/// follows the host's reads while its menu is shown: when a read offers other options than the line was built with (the first
/// read came after the page was built, a device paired or gone), the menu is told it is out of date
/// (<see cref="WidgetMenuLines.Outdate"/>) and the host builds it again, once. A read that offers the same changes nothing,
/// so building again never loops. The menu is held weakly: one the page let go of is forgotten at the next read.
/// </summary>
public static class MenuFollow
{
    private const string Scope = "menu-follow";

    /// <param name="menu">The menu whose line lists <paramref name="shown"/>.</param>
    /// <param name="watch">The host's reads (<c>BluetoothList.Watch</c>, <c>DeviceBatteryList.Watch</c>).</param>
    /// <param name="shown">The options the line was built with.</param>
    /// <param name="offered">The options the line would list now, from the host's last read.</param>
    public static void Follow<T>(WidgetMenuLines menu, Func<Action, IDisposable> watch, IReadOnlyList<T> shown, Func<IReadOnlyList<T>> offered)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(watch);
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(offered);

        var target = new WeakReference<WidgetMenuLines>(menu);
        var follower = new Follower();
        follower.Watch = watch(() =>
        {
            if (follower.Done)
            {
                return;
            }

            try
            {
                if (!target.TryGetTarget(out var held))
                {
                    follower.Stop();
                }
                else if (!offered().SequenceEqual(shown))
                {
                    follower.Stop();
                    held.Outdate();
                }
            }
            catch (Exception ex)
            {
                follower.Stop();
                Log.Error(Scope, "could not follow the host's reads for a menu", ex);
            }
        });
    }

    private sealed class Follower
    {
        public IDisposable? Watch { get; set; }

        public bool Done { get; private set; }

        public void Stop()
        {
            Done = true;
            Watch?.Dispose();
            Watch = null;
        }
    }
}
