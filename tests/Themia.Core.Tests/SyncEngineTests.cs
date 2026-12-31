using Themia.Core.Accounts;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2691] The one sync engine the host's syncs run on: its table, schedule, runs, tick and cancellation.</summary>
public sealed class SyncEngineTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 21, 9, 0, 0, TimeSpan.Zero);

    /// <summary>A run the test waits for fails loudly after this, never hangs the suite.</summary>
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(10);

    private DateTimeOffset _now = Start;
    private readonly List<(string Key, bool Asked)> _runs = [];
    private readonly Dictionary<string, Queue<Func<CancellationToken, Task<SyncRun>>>> _answers = new(StringComparer.Ordinal);
    private int _subscribed;
    private int _unsubscribed;

    private sealed class Item(string key, TimeSpan interval) : SyncEntry(key, interval)
    {
        public bool Signed { get; set; } = true;
    }

    private SyncEngine<Item> Engine(Func<Item, bool>? alsoDue = null)
        => new(new SyncEntries<Item>("test"), Fetch, () => _now, Subscribe, i => i.Signed) { AlsoDue = alsoDue };

    private Task<SyncRun> Fetch(Item entry, bool asked, CancellationToken cancellation)
    {
        _runs.Add((entry.Key, asked));
        return _answers.TryGetValue(entry.Key, out var queue) && queue.Count > 0 ? queue.Dequeue()(cancellation) : Task.FromResult(SyncRun.Ok);
    }

    private void Answer(string key, Func<CancellationToken, Task<SyncRun>> answer)
    {
        if (!_answers.TryGetValue(key, out var queue))
        {
            queue = new Queue<Func<CancellationToken, Task<SyncRun>>>();
            _answers[key] = queue;
        }

        queue.Enqueue(answer);
    }

    private IDisposable Subscribe(TimeSpan every, Action tick)
    {
        Assert.Equal(TimeSpan.FromMinutes(1), every);
        _subscribed++;
        return new Unsubscribe(() => _unsubscribed++);
    }

    private sealed class Unsubscribe(Action done) : IDisposable
    {
        public void Dispose() => done();
    }

    private static Item Make(string key) => new(key, TimeSpan.FromMinutes(5));

    [Fact]
    public void S2691_a_wanted_entry_runs_when_due_and_then_waits_its_interval()
    {
        using var engine = Engine();
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));

        Assert.Equal([("a", false)], _runs);
        var entry = engine.Entries.Find("a")!;
        Assert.Equal(FetchStatus.Ok, entry.Schedule.Status);
        Assert.Equal(Start + TimeSpan.FromMinutes(5), entry.Schedule.NextAttempt);

        _now = Start + TimeSpan.FromMinutes(4);
        engine.Poll();
        Assert.Single(_runs);

        _now = Start + TimeSpan.FromMinutes(5);
        engine.Poll();
        Assert.Equal(2, _runs.Count);
    }

    [Fact]
    public void S24880_the_state_and_sync_now_are_of_the_picked_entries_a_widget_reads()
    {
        using var engine = Engine();
        Answer("b", _ => Task.FromResult(new SyncRun(FetchStatus.Forbidden)));
        engine.Reconcile(() =>
        {
            engine.Entries.Want("a", () => Make("a"));
            engine.Entries.Want("b", () => Make("b"));
        });
        engine.Entries.Hold("c", () => Make("c"));
        engine.Entries.Find("b")!.Schedule.Interval = TimeSpan.FromMinutes(2);

        Assert.Equal(new AccountSync(TimeSpan.FromMinutes(5), false, FetchStatus.Ok), engine.State(e => e.Key == "a"));
        Assert.Equal(new AccountSync(TimeSpan.FromMinutes(2), false, FetchStatus.Forbidden), engine.State(_ => true));
        Assert.Equal(AccountSync.None, engine.State(e => e.Key == "c"));

        _runs.Clear();
        engine.ForceWanted(e => e.Key != "b");
        Assert.Equal([("a", true)], _runs);
    }

    [Fact]
    public void S2691_a_failure_backs_off_never_before_the_providers_own_time()
    {
        using var engine = Engine();
        var until = Start + TimeSpan.FromHours(2);
        Answer("a", _ => Task.FromResult(new SyncRun(FetchStatus.RateLimited, "429", until)));
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));

        var entry = engine.Entries.Find("a")!;
        Assert.Equal(FetchStatus.RateLimited, entry.Schedule.Status);
        Assert.Equal(until, entry.Schedule.NextAttempt);
    }

    [Fact]
    public void S2691_a_success_that_spent_the_budget_waits_for_its_end()
    {
        using var engine = Engine();
        var until = Start + TimeSpan.FromMinutes(40);
        Answer("a", _ => Task.FromResult(new SyncRun(FetchStatus.Ok, RetryAt: until)));
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));

        Assert.Equal(until, engine.Entries.Find("a")!.Schedule.NextAttempt);
    }

    [Fact]
    public void S2691_an_account_failure_is_the_runs_outcome_and_a_bug_backs_off()
    {
        using var engine = Engine();
        Answer("a", _ => throw new AccountException(AccountError.Forbidden, "no grant"));
        Answer("b", _ => throw new InvalidOperationException("a mapper bug"));
        engine.Reconcile(() =>
        {
            engine.Entries.Want("a", () => Make("a"));
            engine.Entries.Want("b", () => Make("b"));
        });

        Assert.Equal(FetchStatus.Forbidden, engine.Entries.Find("a")!.Schedule.Status);
        Assert.Equal(FetchStatus.BadResponse, engine.Entries.Find("b")!.Schedule.Status);
        Assert.True(engine.Entries.Find("b")!.Schedule.NextAttempt > Start);
    }

    [Fact]
    public async Task S2691_a_reconcile_lets_go_of_what_no_widget_reads_but_a_run_out_lands_first()
    {
        using var engine = Engine();
        var slow = new TaskCompletionSource<SyncRun>();
        Answer("b", _ => slow.Task);
        engine.Reconcile(() =>
        {
            engine.Entries.Want("a", () => Make("a"));
            engine.Entries.Want("b", () => Make("b"));
        });

        var flight = engine.Entries.Find("b")!.Flight!;
        var gone = engine.Reconcile(() => { });

        Assert.Equal(["a"], gone.Select(e => e.Key));
        Assert.NotNull(engine.Entries.Find("b"));

        slow.SetResult(SyncRun.Ok);
        await flight.WaitAsync(Guard);
        Assert.Equal(FetchStatus.Ok, engine.Entries.Find("b")!.Schedule.Status);
        Assert.Single(engine.Reconcile(() => { }));
    }

    [Fact]
    public void S2691_a_reconcile_that_keeps_its_entries_runs_only_the_wanted()
    {
        using var engine = Engine();
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")), drop: false);
        engine.Entries.Hold("held", () => Make("held"));

        _now = Start + TimeSpan.FromHours(1);
        engine.Reconcile(() => { }, drop: false);

        Assert.Equal(["a"], _runs.Select(r => r.Key));
        Assert.Equal(2, engine.Entries.Count);
    }

    [Fact]
    public void S2691_an_entry_its_account_cannot_use_is_not_asked()
    {
        using var engine = Engine();
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")).Signed = false);

        Assert.Empty(_runs);
    }

    [Fact]
    public void S2691_the_users_refresh_goes_now_and_is_marked_asked()
    {
        using var engine = Engine();
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));

        engine.Force([engine.Entries.Find("a")!]);

        Assert.Equal([("a", false), ("a", true)], _runs);
        Assert.False(engine.Entries.Find("a")!.Asked);
    }

    [Fact]
    public async Task S2691_a_refresh_while_a_run_is_out_runs_once_more_after_it()
    {
        using var engine = Engine();
        var slow = new TaskCompletionSource<SyncRun>();
        Answer("a", _ => slow.Task);
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        var entry = engine.Entries.Find("a")!;
        var flight = entry.Flight!;

        engine.Force([entry]);
        engine.Force([entry]);
        Assert.Single(_runs);

        slow.SetResult(SyncRun.Ok);
        await flight.WaitAsync(Guard);

        Assert.Equal([("a", false), ("a", true)], _runs);
    }

    [Fact]
    public void S2691_a_run_is_single_flight()
    {
        using var engine = Engine();
        var slow = new TaskCompletionSource<SyncRun>();
        Answer("a", _ => slow.Task);
        var entry = engine.Entries.Hold("a", () => Make("a"));

        var first = engine.RunAsync(entry);
        var second = engine.RunAsync(entry);

        Assert.Same(first, second);
        Assert.Single(_runs);
        slow.SetResult(SyncRun.Ok);
    }

    [Fact]
    public async Task S2691_dispose_cancels_the_run_in_flight_and_drops_its_outcome()
    {
        var engine = Engine();
        var handed = CancellationToken.None;

        // A fetch that never ends on its own and never looks at its token: the run must end anyway.
        Answer("a", cancellation =>
        {
            handed = cancellation;
            return new TaskCompletionSource<SyncRun>().Task;
        });
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        var entry = engine.Entries.Find("a")!;
        var flight = entry.Flight!;
        var raised = 0;
        engine.Changed += _ => raised++;

        engine.Dispose();

        // Ended inside Dispose itself: no thread, timer or fetch had to move for it.
        Assert.True(flight.IsCompletedSuccessfully);
        await flight;

        Assert.True(handed.IsCancellationRequested);
        Assert.True(engine.Cancellation.IsCancellationRequested);
        Assert.Equal(FetchStatus.Loading, entry.Schedule.Status);
        Assert.False(entry.Schedule.Busy);
        Assert.Null(entry.Flight);
        Assert.Equal(0, raised);
        Assert.Equal(1, _unsubscribed);
    }

    [Fact]
    public async Task S2691_a_fetch_that_hears_its_token_ends_its_run_on_dispose()
    {
        var engine = Engine();
        Answer("a", cancellation =>
        {
            var gate = new TaskCompletionSource<SyncRun>();
            cancellation.Register(() => gate.TrySetCanceled(cancellation));
            return gate.Task;
        });
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        var entry = engine.Entries.Find("a")!;
        var flight = entry.Flight!;

        engine.Dispose();

        Assert.True(flight.IsCompletedSuccessfully);
        Assert.False(entry.Schedule.Busy);
        Assert.Equal(FetchStatus.Loading, entry.Schedule.Status);
    }

    [Fact]
    public void S2691_the_tick_runs_while_the_table_holds_anything()
    {
        using var engine = Engine();
        engine.Reconcile(() => { });
        Assert.Equal(0, _subscribed);

        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        Assert.Equal(1, _subscribed);

        engine.Reconcile(() => { });
        Assert.Equal(1, _unsubscribed);
    }

    [Fact]
    public void S2609_the_network_back_ends_only_the_waits_about_the_network()
    {
        using var engine = Engine();
        Answer("net", _ => Task.FromResult(new SyncRun(FetchStatus.Offline)));
        Answer("slow", _ => Task.FromResult(new SyncRun(FetchStatus.RateLimited)));
        engine.Reconcile(() =>
        {
            engine.Entries.Want("net", () => Make("net"));
            engine.Entries.Want("slow", () => Make("slow"));
        });

        engine.Wake();

        Assert.Equal(["net", "slow", "net"], _runs.Select(r => r.Key));
    }

    [Fact]
    public void S2691_more_wanted_than_held_runs_whatever_the_schedule_says()
    {
        var more = false;
        using var engine = Engine(alsoDue: e => more);
        var polled = 0;
        engine.Polled += () => polled++;
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));

        more = true;
        engine.Poll();

        Assert.Equal(2, _runs.Count);
        Assert.Equal(2, polled);
    }

    [Fact]
    public async Task S2691_an_entry_let_go_mid_run_is_abandoned_without_an_outcome()
    {
        using var engine = Engine();
        using var gone = new CancellationTokenSource();
        Answer("a", _ =>
        {
            var gate = new TaskCompletionSource<SyncRun>();
            gone.Token.Register(() => gate.TrySetCanceled(gone.Token));
            return gate.Task;
        });
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        var entry = engine.Entries.Find("a")!;
        var flight = entry.Flight!;

        engine.Entries.Remove("a");
        await gone.CancelAsync();
        await flight.WaitAsync(Guard);

        Assert.Equal(FetchStatus.Loading, entry.Schedule.Status);
        Assert.False(entry.Schedule.Busy);
    }

    // ---- [S-23824] one Refresh of every widget ------------------------------------------------------

    private static IReadOnlyList<(string Widget, Task Done)> Round(params (string Widget, Action Refresh)[] widgets)
        => RefreshRound.Run(widgets, (widget, ex) => Assert.Fail($"{widget}: {ex}"));

    private SyncEngine<Item> Synced(params string[] keys)
    {
        var engine = Engine();
        engine.Reconcile(() =>
        {
            foreach (var key in keys)
            {
                engine.Entries.Want(key, () => Make(key));
            }
        });
        _runs.Clear();
        _now = Start + TimeSpan.FromMinutes(1);
        return engine;
    }

    [Fact]
    public async Task S23824_a_source_two_widgets_read_is_asked_once_and_both_wait_for_it()
    {
        using var engine = Synced("a", "b");
        var out_ = new TaskCompletionSource<SyncRun>();
        Answer("a", _ => out_.Task);

        var round = Round(
            ("one", () => engine.Force([engine.Entries.Find("a")!])),
            ("two", () => engine.Force([engine.Entries.Find("a")!, engine.Entries.Find("b")!])),
            ("three", () => engine.Force([engine.Entries.Find("b")!])));

        Assert.Equal([("a", true), ("b", true)], _runs);
        Assert.Equal([false, false, true], round.Select(w => w.Done.IsCompleted));

        out_.SetResult(SyncRun.Ok);
        await Task.WhenAll(round.Select(w => w.Done)).WaitAsync(Guard);
        Assert.Equal(2, _runs.Count); // no second run of "a" follows the first
    }

    [Fact]
    public void S23824_a_source_in_trouble_goes_first_its_back_off_over()
    {
        using var engine = Engine();
        Answer("b", _ => Task.FromResult(new SyncRun(FetchStatus.Unreachable, "down")));
        engine.Reconcile(() =>
        {
            engine.Entries.Want("a", () => Make("a"));
            engine.Entries.Want("b", () => Make("b"));
        });
        _runs.Clear();
        _now = Start + RefreshRound.JustNow;

        Round(("one", () => engine.Force([engine.Entries.Find("a")!])), ("two", () => engine.Force([engine.Entries.Find("b")!])));

        Assert.Equal([("b", true), ("a", true)], _runs);
    }

    [Fact]
    public void S23824_a_source_that_answered_seconds_ago_is_left_unless_it_is_in_trouble()
    {
        using var engine = Engine();
        Answer("b", _ => Task.FromResult(new SyncRun(FetchStatus.BadResponse, "500")));
        engine.Reconcile(() =>
        {
            engine.Entries.Want("a", () => Make("a"));
            engine.Entries.Want("b", () => Make("b"));
        });
        _runs.Clear();
        _now = Start + TimeSpan.FromSeconds(3);

        Round(("one", () => engine.Force([engine.Entries.Find("a")!, engine.Entries.Find("b")!])));

        Assert.Equal([("b", true)], _runs);
    }

    [Fact]
    public void S23824_a_service_that_said_slow_down_is_not_asked()
    {
        using var engine = Engine();
        Answer("a", _ => Task.FromResult(new SyncRun(FetchStatus.RateLimited, "429", Start + TimeSpan.FromHours(1))));
        engine.Reconcile(() => engine.Entries.Want("a", () => Make("a")));
        _runs.Clear();
        _now = Start + TimeSpan.FromMinutes(5);

        Round(("one", () => engine.Force([engine.Entries.Find("a")!])));

        Assert.Empty(_runs);
    }

    [Fact]
    public void S23824_a_widget_that_throws_stops_no_other_and_the_round_is_over()
    {
        using var engine = Synced("a");
        var failed = new List<string>();

        RefreshRound.Run<string>([("bad", () => throw new InvalidOperationException("boom")), ("good", () => engine.Force([engine.Entries.Find("a")!]))], (widget, _) => failed.Add(widget));

        Assert.Equal(["bad"], failed);
        Assert.Equal([("a", true)], _runs);
        var source = new object();
        Assert.True(RefreshRound.Asks(source));
        Assert.True(RefreshRound.Asks(source)); // outside a round every ask goes through
    }
}
