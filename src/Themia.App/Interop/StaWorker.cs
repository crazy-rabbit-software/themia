using System.Collections.Concurrent;

namespace Themia.App.Interop;

/// <summary>
/// [S-24769] One thread in a single-threaded apartment that runs shell calls one after another. The shell's handlers are made for such
/// a thread: asked on a pool thread (multithreaded), the handler of internet shortcuts (<c>.url</c>: what Steam and the like put
/// on the desktop) cannot be made there, and the shell answers with the blank page instead of an error. The thread
/// starts with the first call and lives as long as the process; it is a background thread, so it never keeps that alive.
/// </summary>
internal sealed class StaWorker(string name)
{
    private readonly BlockingCollection<Action> _queue = [];
    private readonly Lock _starting = new();
    private bool _started;

    /// <summary>Run <paramref name="work"/> on the thread after what was asked before it; what it throws reaches the caller.</summary>
    public Task<T> RunAsync<T>(Func<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Start();
        _queue.Add(() =>
        {
            try
            {
                done.SetResult(work());
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        });
        return done.Task;
    }

    private void Start()
    {
        lock (_starting)
        {
            if (_started)
            {
                return;
            }

            var thread = new Thread(() =>
            {
                // A blocked single-threaded apartment still answers COM: .NET's wait pumps its messages.
                foreach (var work in _queue.GetConsumingEnumerable())
                {
                    work();
                }
            })
            {
                IsBackground = true,
                Name = name,
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            _started = true;
        }
    }
}
