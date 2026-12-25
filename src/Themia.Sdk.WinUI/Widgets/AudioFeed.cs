using Microsoft.UI.Dispatching;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>
/// One audio widget's connection to the host's Core Audio (<see cref="IAudioOutputs"/>): what it wants, the snapshots that come
/// back, and the writes it sends — the part the mixer and the volume tile share.
/// <para>
/// [S-1233] A preview card (a debug render) never writes: its sliders and buttons are inert, so
/// rendering one can never move the machine's real volume.
/// </para>
/// </summary>
public sealed class AudioFeed(IAudioOutputs audio, Action<AudioSnapshot> onSnapshot) : IDisposable
{
    private IAudioSubscription? _subscription;
    private AudioWant? _want;
    private bool _picking;

    /// <summary>[S-23844] The mutes asked for that no snapshot has confirmed, by row.</summary>
    private readonly Dictionary<string, Muting> _mutes = new(StringComparer.Ordinal);
    private readonly DispatcherQueue? _queue = DispatcherQueue.GetForCurrentThread();
    private AudioSnapshot? _last;
    private bool _fresh;

    /// <summary>Set from the surface before the first <see cref="Want"/>: a preview never writes.</summary>
    public bool Preview { get; set; }

    /// <summary>Start, or change what is asked for. Cheap when nothing changed.</summary>
    public void Want(AudioWant want)
    {
        if (_want == want)
        {
            return;
        }

        _want = want;

        if (_subscription is null)
        {
            _subscription = audio.Subscribe(want, Take);
        }
        else
        {
            _subscription.Want(want);
        }
    }

    /// <summary>[S-446] Queue a level for a row of this widget's device; nothing in a preview.</summary>
    public void SetLevel(string key, double level)
    {
        if (!Preview && _want is { } want)
        {
            audio.SetLevel(want.DeviceId, key, level);
        }
    }

    /// <summary>
    /// [S-447] [S-23844] Queue a mute for a row of this widget's device; nothing in a preview. The row shows it from now on
    /// (<see cref="Muted"/>), so a click right after turns this one round instead of asking for it again.
    /// </summary>
    public void SetMute(string key, bool muted)
    {
        if (Preview || _want is not { } want)
        {
            return;
        }

        if (!_mutes.TryGetValue(key, out var muting))
        {
            _mutes[key] = muting = new Muting(key, !muted, on => audio.SetMute(want.DeviceId, key, on), Again);
        }

        _ = muting.Switch.SetAsync(muted);
    }

    /// <summary>[S-23844] Whether the row <paramref name="key"/> shows muted where the snapshot says <paramref name="read"/>.</summary>
    public bool Muted(string key, bool read)
    {
        if (!_mutes.TryGetValue(key, out var muting))
        {
            return read;
        }

        muting.Read = read;
        if (_fresh)
        {
            muting.Switch.Noticed();
        }

        return muting.Switch.Wanted ?? read;
    }

    private void Take(AudioSnapshot snapshot)
    {
        _last = snapshot;
        _fresh = true;
        try
        {
            onSnapshot(snapshot);
        }
        finally
        {
            _fresh = false;
        }

        foreach (var (key, muting) in _mutes.Where(m => m.Value.Switch.Wanted is null).ToList())
        {
            muting.Switch.Dispose();
            _mutes.Remove(key);
        }
    }

    /// <summary>A mute was asked for or given up on: the last snapshot once more. From any thread.</summary>
    private void Again() => _queue?.TryEnqueue(() =>
    {
        if (_subscription is not null && _last is { } last)
        {
            onSnapshot(last);
        }
    });

    /// <summary>One row's mute on its way.</summary>
    private sealed class Muting
    {
        private volatile bool _read;

        public Muting(string key, bool read, Action<bool> set, Action changed)
        {
            _read = read;
            Switch = new SwitchDriver(
                $"mute of {key}",
                on =>
                {
                    // Queued with the worker; the snapshots say when it is so.
                    set(on);
                    return Task.FromResult(true);
                },
                () => _read,
                changed);
        }

        public SwitchDriver Switch { get; }

        public bool Read
        {
            set => _read = value;
        }
    }

    /// <summary>
    /// [S-1614]..[S-1617] A pick in this widget's device picker: make the device Windows' default
    /// output (the widget then follows the default), or bind the widget to it when Windows refuses.
    /// Null when nothing changes — always in a preview, and while an earlier pick is still being
    /// answered (one at a time: a second click on a slow switch must not race the first).
    /// </summary>
    /// <param name="picked">The picked device, or null for "Follow the default output".</param>
    /// <param name="boundId">The widget's configured device id.</param>
    /// <param name="boundName">The widget's remembered device name.</param>
    /// <param name="defaultId">Windows' default output as the last snapshot saw it.</param>
    public async Task<DevicePickResult?> PickAsync(AudioDevice? picked, string? boundId, string? boundName, string? defaultId)
    {
        if (_picking)
        {
            return null;
        }

        _picking = true;

        try
        {
            return await AudioDefaultRules.PickAsync(Preview, picked, boundId, boundName, defaultId, audio.DefaultOutput);
        }
        finally
        {
            _picking = false;
        }
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        _subscription = null;
        _want = null;
        foreach (var muting in _mutes.Values)
        {
            muting.Switch.Dispose();
        }

        _mutes.Clear();
    }
}
