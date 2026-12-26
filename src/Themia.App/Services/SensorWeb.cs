using Themia.App.Services.Web;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-24329] The processor temperature LibreHardwareMonitor offers on this PC (<see cref="CpuSensorWeb"/>), for a PC where
/// neither Core Temp nor HWiNFO has one. <see cref="Read"/> never waits: it returns the last answer while that is fresh and
/// starts at most one request for the next, on the processor source's own due tick ([S-2501]). Only this computer is asked.
/// </summary>
internal static class SensorWeb
{
    private const string Scope = "cpu";

    private static readonly Lock _gate = new();
    private static CancellationTokenSource? _run;
    private static bool _asking;
    private static string? _sensor;
    private static double? _celsius;
    private static long _readAt;
    private static long _notBefore;

    /// <summary>The last reading, or null; asks for the next one.</summary>
    public static double? Read()
    {
        lock (_gate)
        {
            var now = Environment.TickCount64;
            if (!_asking && now >= _notBefore)
            {
                _asking = true;
                _run ??= new CancellationTokenSource();
                _ = AskAsync(_run, _sensor);
            }

            return now - _readAt <= CpuSensorWeb.Fresh.TotalMilliseconds ? _celsius : null;
        }
    }

    /// <summary>The last widget that shows it is gone: a request under way is dropped with what was read.</summary>
    public static void Release()
    {
        lock (_gate)
        {
            _run?.Cancel();
            _run = null;
            _asking = false;
            _sensor = null;
            _celsius = null;
            _notBefore = 0;
        }
    }

    private static async Task AskAsync(CancellationTokenSource run, string? sensor)
    {
        double? celsius = null;

        try
        {
            if (sensor is null)
            {
                var all = await WebFetch.GetAsync(CpuSensorWeb.All, "application/json", run.Token, NetReach.ThisMachine).ConfigureAwait(false);
                sensor = all.Status == FetchStatus.Ok ? CpuSensorWeb.Find(all.Body) : null;
            }

            if (sensor is not null)
            {
                var one = await WebFetch.GetAsync(CpuSensorWeb.Of(sensor), "application/json", run.Token, NetReach.ThisMachine).ConfigureAwait(false);
                celsius = one.Status == FetchStatus.Ok ? CpuSensorWeb.Celsius(one.Body) : null;
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: Release dropped the request; nobody waits for its answer.
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "LibreHardwareMonitor could not be asked for the temperature", ex);
        }

        lock (_gate)
        {
            if (!ReferenceEquals(run, _run))
            {
                return;
            }

            // No reading: the sensor is looked for again, later (the program was closed, or its hardware list changed).
            _asking = false;
            _sensor = celsius is null ? null : sensor;
            _celsius = celsius;
            _readAt = Environment.TickCount64;
            _notBefore = celsius is null ? _readAt + (long)CpuSensorWeb.Retry.TotalMilliseconds : 0;
        }
    }
}
