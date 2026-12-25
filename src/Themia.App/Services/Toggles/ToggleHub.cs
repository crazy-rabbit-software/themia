using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Services.Toggles;

/// <summary>
/// [S-3907] One source per toggle for the whole app, counted by its widgets: the first widget of a
/// toggle starts it, the last one to go stops it, and two Wi-Fi widgets on two displays read one radio.
/// A change reaches each widget on its own thread.
/// </summary>
internal static class ToggleHub
{
    private const string Scope = "toggles";

    private static readonly Lock Gate = new();
    private static readonly Dictionary<QuickToggle, Entry> Entries = [];

    /// <summary>
    /// Follow <paramref name="toggle"/>; <paramref name="changed"/> is called on the calling thread's
    /// dispatcher whenever its reading moves. Dispose the lease to stop.
    /// </summary>
    public static ToggleLease Acquire(QuickToggle toggle, Action changed)
    {
        var queue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("acquire a toggle from a thread with a dispatcher");

        Entry entry;
        bool start;
        ToggleLease lease;

        lock (Gate)
        {
            start = !Entries.TryGetValue(toggle, out var found);
            entry = found ?? new Entry(toggle, Create(toggle));
            if (start)
            {
                Entries[toggle] = entry;
            }

            lease = new ToggleLease(entry, queue, changed);
            entry.Leases.Add(lease);
        }

        if (start)
        {
            try
            {
                entry.Source.Start();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"{toggle} could not start following Windows", ex);
            }
        }

        return lease;
    }

    private static ToggleSource Create(QuickToggle toggle) => toggle switch
    {
        QuickToggle.Wifi => new RadioToggleSource(global::Windows.Devices.Radios.RadioKind.WiFi),
        QuickToggle.Bluetooth => new RadioToggleSource(global::Windows.Devices.Radios.RadioKind.Bluetooth),
        QuickToggle.AirplaneMode => new AirplaneToggleSource(),
        QuickToggle.EnergySaver => new EnergySaverToggleSource(),
        QuickToggle.NightLight => new NightLightToggleSource(),
        QuickToggle.RotationLock => new RotationToggleSource(),
        QuickToggle.DoNotDisturb => new DoNotDisturbToggleSource(),
        QuickToggle.Sound => new SoundToggleSource(),
        QuickToggle.Microphone => new MicrophoneToggleSource(),
        QuickToggle.SpatialSound => new SpatialToggleSource(),
        QuickToggle.MonoAudio => new SettingToggleSource(SettingPlace.MonoAudio),
        QuickToggle.ColorFilters => new SettingToggleSource(SettingPlace.ColorFilters),
        QuickToggle.GameMode => new SettingToggleSource(SettingPlace.GameMode),

        // No fall-back: this decides what a click switches, so a new toggle without an arm fails loudly.
        _ => throw new ArgumentOutOfRangeException(nameof(toggle), toggle, "no source for this toggle"),
    };

    internal static void Release(ToggleLease lease)
    {
        var entry = lease.Entry;
        bool last;

        lock (Gate)
        {
            if (!entry.Leases.Remove(lease))
            {
                return;
            }

            last = entry.Leases.Count == 0;
            if (last)
            {
                Entries.Remove(entry.Toggle);
            }
        }

        if (last)
        {
            entry.Source.Changed -= entry.OnRead;
            entry.Switch.Dispose();
            entry.Source.Dispose();
        }
    }

    internal sealed class Entry
    {
        public Entry(QuickToggle toggle, ToggleSource source)
        {
            Toggle = toggle;
            Source = source;
            Switch = new SwitchDriver(
                toggle.ToString(),
                source.SetAsync,
                () => source.Reading is { CanSwitch: true, On: var on } ? on : null,
                OnChanged,
                source.RefreshAsync);
            Source.Changed += OnRead;
        }

        public QuickToggle Toggle { get; }

        public ToggleSource Source { get; }

        /// <summary>[S-23840] The clicks of every widget showing it, and of the focus session: one wish for the one setting.</summary>
        public SwitchDriver Switch { get; }

        /// <summary>What is shown: the wish while it is on its way, unless Windows says the setting cannot be switched at all.</summary>
        public ToggleReading Reading => QuickToggleRules.Shown(Source.Reading, Switch.Wanted);

        /// <summary>Guarded by the hub's lock.</summary>
        public List<ToggleLease> Leases { get; } = [];

        /// <summary>The source read something else.</summary>
        public void OnRead()
        {
            Switch.Noticed();
            OnChanged();
        }

        /// <summary>From any thread: hand the change to every widget, each on its own thread.</summary>
        public void OnChanged()
        {
            ToggleLease[] leases;
            lock (Gate)
            {
                leases = [.. Leases];
            }

            foreach (var lease in leases)
            {
                lease.Post();
            }
        }
    }
}

/// <summary>[S-6913] The toggles a widget asks for (<see cref="IWidgetHost.Toggles"/>): the hub's.</summary>
internal sealed class HostToggles : IQuickToggles
{
    public static HostToggles Instance { get; } = new();

    public IToggleSource Acquire(QuickToggle toggle, Action changed) => ToggleHub.Acquire(toggle, changed);
}

/// <summary>One widget's hold on a toggle's source.</summary>
internal sealed class ToggleLease : IToggleSource
{
    private readonly DispatcherQueue _queue;
    private readonly Action _changed;
    private volatile bool _disposed;

    internal ToggleLease(ToggleHub.Entry entry, DispatcherQueue queue, Action changed)
    {
        Entry = entry;
        _queue = queue;
        _changed = changed;
    }

    internal ToggleHub.Entry Entry { get; }

    public ToggleReading Reading => Entry.Reading;

    public bool Refused => Entry.Switch.Refused;

    public void Press()
    {
        if (Entry.Source.Reading.TakesClicks)
        {
            Entry.Switch.Press();
        }
    }

    /// <summary>Switch it <paramref name="on"/> (the focus session's hold); completes once it is so, or is not to be. Never throws.</summary>
    public Task<bool> SetAsync(bool on) => Entry.Switch.SetAsync(on);

    public void Refresh() => _ = Entry.Source.RefreshAsync();

    internal void Post()
    {
        if (_disposed)
        {
            return;
        }

        _ = _queue.TryEnqueue(() =>
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _changed();
            }
            catch (Exception ex)
            {
                Log.Error("toggles", "a toggle widget could not take a change", ex);
            }
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ToggleHub.Release(this);
    }
}
