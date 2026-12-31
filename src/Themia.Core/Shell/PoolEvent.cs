namespace Themia.Core.Shell;

/// <summary>
/// [S-24820] A subscription to an event of a Windows object that belongs to the thread pool's apartment, held until it is
/// disposed. Made on the pool, it is taken back on the pool, whichever thread lets it go: an object of Windows' that is not
/// agile (<c>UserNotificationListener</c>) ends the process, past any catch, when a handler is removed from the UI thread's
/// apartment.
/// </summary>
public sealed class PoolEvent : IDisposable
{
    private readonly Action<Exception> _refused;
    private Action? _remove;

    private PoolEvent(Action remove, Action<Exception> refused) => (_remove, _refused) = (remove, refused);

    /// <summary>
    /// Subscribe with <paramref name="add"/>, here and now; call it on the pool. What it throws is the caller's: nothing is
    /// held then. <paramref name="refused"/> hears, on the pool, that Windows would not take the handler back.
    /// </summary>
    public static PoolEvent Hear(Action add, Action remove, Action<Exception> refused)
    {
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(refused);

        add();
        return new PoolEvent(remove, refused);
    }

    /// <summary>Hear it no more, from any thread. Once; a second call does nothing.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _remove, null) is not { } remove)
        {
            return;
        }

        _ = Task.Run(() => // ignore: it hands on all it throws
        {
            try
            {
                remove();
            }
            catch (Exception ex)
            {
                _refused(ex);
            }
        });
    }
}
