using Themia.Core.Diagnostics;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-23840] Runs a <see cref="SwitchIntent"/> against the thing it switches: sends what is wanted, one at a time, hears the
/// readings and keeps the time limits (one timer, set only while something is open). One per thing, shared by every control
/// that shows it. Any thread; <c>changed</c> is raised on whichever, never under the lock.
/// </summary>
/// <param name="name">What it switches, for the log.</param>
/// <param name="send">Ask for it on or off; true where it was taken. Its state may follow later.</param>
/// <param name="read">What was last read, null while not known. Quick, and safe from any thread.</param>
/// <param name="changed">What is shown may have changed.</param>
/// <param name="readAgain">Read afresh before a switch counts as not having happened, for what announces no change.</param>
/// <param name="time">The clock; the system's by default.</param>
public sealed class SwitchDriver(string name, Func<bool, Task<bool>> send, Func<bool?> read, Action changed, Func<Task>? readAgain = null, TimeProvider? time = null) : IDisposable
{
    private const string Scope = "switch";

    private readonly Lock _gate = new();
    private readonly SwitchIntent _intent = new();
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly long _start = (time ?? TimeProvider.System).GetTimestamp();
    private readonly List<(bool On, TaskCompletionSource<bool> Done)> _waiting = [];
    private ITimer? _timer;
    private bool _disposed;

    /// <summary>What the person wants while it is not confirmed; null when the reading stands.</summary>
    public bool? Wanted
    {
        get
        {
            lock (_gate)
            {
                return _intent.Wanted;
            }
        }
    }

    /// <summary>The last switch did not happen (<see cref="SwitchIntent.Refused"/>).</summary>
    public bool Refused
    {
        get
        {
            lock (_gate)
            {
                return _intent.Refused;
            }
        }
    }

    /// <summary>One click: the opposite of what is shown.</summary>
    public void Press() => Do(now => _intent.Press(read(), now));

    /// <summary>It is wanted <paramref name="on"/>; completes when that is confirmed (true), refused or overtaken by another wish (false).</summary>
    public Task<bool> SetAsync(bool on)
    {
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (_disposed)
            {
                return Task.FromResult(false);
            }

            _waiting.Add((on, done));
        }

        Do(now => _intent.Want(on, now));
        return done.Task;
    }

    /// <summary>It was read again. The caller shows the reading after this; <c>changed</c> is not raised for it.</summary>
    public void Noticed() => Do(now => _intent.Read(read(), now), tell: false);

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
            Finish(false, false);
        }
    }

    /// <summary>The time since it was made: a clock set back or forward moves no limit.</summary>
    private DateTimeOffset Now => DateTimeOffset.UnixEpoch + _time.GetElapsedTime(_start);

    private void Do(Func<DateTimeOffset, bool?> step, bool tell = true)
    {
        bool? next;
        int sent;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            next = step(Now);
            sent = _intent.Sent;
            After();
        }

        if (tell)
        {
            changed();
        }

        if (next is { } on)
        {
            _ = RunAsync(on, sent);
        }
    }

    /// <summary>Send what is wanted, and what is wanted by the time it is answered, till nothing newer is.</summary>
    private async Task RunAsync(bool on, int sent)
    {
        while (true)
        {
            bool taken;
            try
            {
                taken = await send(on).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"{name} could not be switched", ex);
                taken = false;
            }

            bool? next;
            lock (_gate)
            {
                // Given up on meanwhile, and perhaps sent again since: this answer is nobody's.
                if (_disposed || sent != _intent.Sent)
                {
                    return;
                }

                var was = _intent.Refused;
                next = _intent.Answered(taken, read(), Now);
                sent = _intent.Sent;
                Said(was, on);
                After();
            }

            changed();
            if (next is not { } then)
            {
                return;
            }

            on = then;
        }
    }

    /// <summary>The limit: read afresh where the owner may have changed without saying so, then decide.</summary>
    private async Task LimitAsync()
    {
        try
        {
            if (Wanted is not null && readAgain is not null)
            {
                await readAgain().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{name} could not be read again", ex);
        }

        bool moved;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            var (was, wanted) = (_intent.Refused, _intent.Wanted);
            moved = _intent.Look(read(), Now);
            Said(was, wanted);
            After();
        }

        if (moved)
        {
            changed();
        }
    }

    private void Said(bool wasRefused, bool? on)
    {
        if (!wasRefused && _intent.Refused)
        {
            Log.Warn(Scope, $"{name} was not switched {(on == true ? "on" : "off")}");
        }
    }

    /// <summary>Under the lock: the timer to what is due next, and those who wait told once nothing is open.</summary>
    private void After()
    {
        if (_intent.Due is { } due)
        {
            var left = due - Now;
            left = left < TimeSpan.Zero ? TimeSpan.Zero : left;
            _timer ??= _time.CreateTimer(_ => _ = LimitAsync(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _timer.Change(left, Timeout.InfiniteTimeSpan);
        }
        else
        {
            _timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        if (_waiting.Count > 0 && _intent.Wanted is null)
        {
            Finish(!_intent.Refused, read());
        }
    }

    private void Finish(bool done, bool? now)
    {
        foreach (var (on, waiting) in _waiting)
        {
            _ = waiting.TrySetResult(done && now == on);
        }

        _waiting.Clear();
    }
}
