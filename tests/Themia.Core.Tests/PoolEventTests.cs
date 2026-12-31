using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24820] An event of a Windows object of the pool's apartment is let go on the pool.</summary>
public sealed class PoolEventTests
{
    /// <summary>The notifications widget taken off the desktop: its last lease is disposed on the UI thread, a single-threaded apartment.</summary>
    [Fact]
    public async Task S24820_issue_221_a_handler_let_go_on_the_ui_thread_is_removed_on_the_pool()
    {
        var removed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var held = PoolEvent.Hear(
            static () => { },
            () => removed.SetResult(Thread.CurrentThread.IsThreadPoolThread),
            static _ => { });

        var ui = new Thread(held.Dispose);
        ui.Start();
        ui.Join();

        Assert.True(await removed.Task);
    }

    [Fact]
    public async Task S24820_a_handler_is_removed_once_and_a_refusal_is_told()
    {
        var removals = 0;
        var refused = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var held = PoolEvent.Hear(
            static () => { },
            () =>
            {
                Interlocked.Increment(ref removals);
                throw new InvalidOperationException("gone");
            },
            refused.SetResult);

        held.Dispose();
        held.Dispose();

        Assert.Equal("gone", (await refused.Task).Message);
        Assert.Equal(1, Volatile.Read(ref removals));
    }

    [Fact]
    public void S24820_a_refused_subscription_holds_nothing()
        => Assert.Throws<InvalidOperationException>(() => PoolEvent.Hear(static () => throw new InvalidOperationException(), static () => Assert.Fail("never subscribed"), static _ => { }));
}
