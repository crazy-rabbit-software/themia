using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services.Toggles;

/// <summary>
/// [S-3907] One quick setting as Windows has it: what it reads, how it hears a change, and how it is
/// switched. One per toggle for the whole app, shared by every widget showing it (<see cref="ToggleHub"/>).
/// <para>
/// <b>Nothing here polls.</b> Each source follows the notification Windows has for its setting (a radio's
/// StateChanged, a registry key's change, a power-setting notification, Core Audio's callbacks) and reads
/// again when it fires. <see cref="RefreshAsync"/> is the one re-read a widget asks for, when the pointer
/// comes onto it, for what Windows announces nowhere (as the hibernate probe does, [S-1914]).
/// </para>
/// <para>
/// <b>Nothing here blocks the UI thread.</b> <see cref="Start"/> is called there and hands every call
/// into Windows to the pool (or the source's own thread); <see cref="Changed"/> comes from any thread.
/// </para>
/// </summary>
internal abstract class ToggleSource : IDisposable
{
    protected const string Scope = "toggles";

    private readonly Lock _gate = new();
    private readonly ReadingOrder _order = new();
    private ToggleReading _reading = ToggleReading.Pending;

    /// <summary>The reading moved. From any thread; the hub carries it to each widget's.</summary>
    public event Action? Changed;

    public ToggleReading Reading
    {
        get
        {
            lock (_gate)
            {
                return _reading;
            }
        }
    }

    protected volatile bool Disposed;

    /// <summary>Begin following; must not block. Called once, on the UI thread.</summary>
    public abstract void Start();

    /// <summary>
    /// Ask Windows to switch it <paramref name="on"/>; true where it took the switch, which it may carry out later: the
    /// readings say when it is so ([S-23840], <see cref="SwitchDriver"/>, the one caller: never two at a time). Never throws.
    /// </summary>
    public abstract Task<bool> SetAsync(bool on);

    /// <summary>Read again, for a setting whose state or availability Windows announces nowhere; completes with the reading. Never blocks.</summary>
    public virtual Task RefreshAsync() => Task.CompletedTask;

    public void Dispose()
    {
        if (Disposed)
        {
            return;
        }

        Disposed = true;

        try
        {
            Stop();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{GetType().Name} could not let go of what it followed", ex);
        }
    }

    /// <summary>Let go of everything followed. Called once.</summary>
    protected abstract void Stop();

    /// <summary>
    /// [S-3920] A ticket for a read about to ask Windows, taken before asking: its reading is then
    /// published with it, and dropped where a read that began later has already been shown.
    /// </summary>
    protected long BeginRead() => _order.Begin();

    /// <summary>Take a reading not asked of Windows just now (a fact found at start); tell the widgets when it moved.</summary>
    protected void Publish(ToggleReading reading) => Publish(reading, BeginRead());

    /// <summary>Take the reading of the read holding <paramref name="read"/> (<see cref="BeginRead"/>); tell the widgets when it moved.</summary>
    protected void Publish(ToggleReading reading, long read)
    {
        bool moved;
        lock (_gate)
        {
            if (!_order.Accept(read))
            {
                return;
            }

            moved = reading != _reading;
            _reading = reading;
        }

        if (moved && !Disposed)
        {
            Raise();
        }
    }

    /// <summary>Run <paramref name="work"/> on the pool; a failure is logged and read as <paramref name="otherwise"/>.</summary>
    protected Task<T> OffThread<T>(string what, Func<T> work, T otherwise) => Task.Run(() =>
    {
        try
        {
            return work();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{GetType().Name}: {what}", ex);
            return otherwise;
        }
    });

    /// <summary>Run <paramref name="work"/> on the pool, logging a failure; for reads that publish themselves.</summary>
    protected Task OffThread(string what, Action work) => Task.Run(() =>
    {
        try
        {
            work();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{GetType().Name}: {what}", ex);
        }
    });

    private void Raise()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            // ignore: a handler throwing must not stop the source; the hub's own handler only posts.
            Log.Error(Scope, $"{GetType().Name}: a change could not be passed on", ex);
        }
    }
}
