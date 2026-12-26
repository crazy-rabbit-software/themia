using Themia.App.Services.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;

namespace Themia.App.Services.Devices;

/// <summary>[S-24065] Which readings this PC has that not every PC has (a battery, a temperature), for Add icon to offer.</summary>
internal interface IReadingFacts
{
    /// <summary>What was last found; none before the first answer.</summary>
    DeskReadingFacts Last { get; }

    /// <summary>Ask; <paramref name="onChanged"/> runs on the UI thread where the answer is another. Dispose to let go.</summary>
    IDisposable Ask(Action onChanged);
}

/// <summary>
/// [S-24065] Asks the hub once a time Add icon is opened: each source is let go of at its first answer, so the page keeps no second-by-second
/// reading going that no widget has. UI thread only.
/// </summary>
internal sealed class ReadingFactsOnce(Func<ISystemFeeds?> hub) : IReadingFacts
{
    public static ReadingFactsOnce Shared { get; } = new(() => AppServices.System);

    public DeskReadingFacts Last { get; private set; } = DeskReadingFacts.None;

    public IDisposable Ask(Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var asked = new Asked(this, onChanged);
        if (hub() is { } feeds)
        {
            asked.From(feeds);
        }

        return asked;
    }

    private sealed class Asked(ReadingFactsOnce facts, Action onChanged) : IDisposable
    {
        private readonly WatchSlot<BatteryPower?> _battery = new();
        private readonly WatchSlot<CpuFigures> _cpu = new();
        private readonly WatchSlot<GpuSnapshot> _gpu = new();

        public void From(ISystemFeeds feeds)
        {
            Take(_battery, feeds, Sources.Battery, power => facts.Last with { Battery = DeskReadingFacts.Of(power, null, null).Battery });
            Take(_cpu, feeds, Sources.Processor, cpu => facts.Last with { CpuTemperature = DeskReadingFacts.Of(null, cpu, null).CpuTemperature });
            Take(_gpu, feeds, Sources.Gpu, gpu => facts.Last with { GpuTemperature = DeskReadingFacts.Of(null, null, gpu).GpuTemperature });
        }

        private void Take<T>(WatchSlot<T> slot, ISystemFeeds feeds, SourceId<T> source, Func<T, DeskReadingFacts> read)
        {
            void Read(T value, bool say)
            {
                slot.Release();
                var now = read(value);
                if (now != facts.Last)
                {
                    facts.Last = now;
                    if (say)
                    {
                        onChanged();
                    }
                }
            }

            slot.Hold(feeds, source, value => Read(value, say: true));
            if (slot.HasValue)
            {
                Read(slot.Value, say: false);
            }
        }

        public void Dispose()
        {
            _battery.Release();
            _cpu.Release();
            _gpu.Release();
        }
    }
}
