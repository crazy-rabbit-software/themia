using Themia.Core.Shell;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-23840] One click, one change: the wish of an on/off control over a state that follows late, not at all, or is somebody
/// else's to change meanwhile. A stand-in thing is switched; nothing here touches the machine.
/// </summary>
public class SwitchIntentTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset At(double seconds) => T0 + TimeSpan.FromSeconds(seconds);

    [Fact]
    public void S23840_a_click_shows_the_opposite_at_once_and_an_older_reading_never_puts_it_back()
    {
        var intent = new SwitchIntent();
        Assert.True(intent.Press(read: false, T0));
        Assert.True(intent.Shown(false));

        // Taken, but Windows still says the old state, twice: the reported jump back.
        Assert.Null(intent.Answered(taken: true, read: false, At(0.1)));
        intent.Read(false, At(0.2));
        Assert.True(intent.Shown(false));

        intent.Read(true, At(0.5));
        Assert.Null(intent.Wanted);
        Assert.False(intent.Refused);
    }

    [Fact]
    public void S23840_a_click_before_the_reading_followed_turns_the_wish_round_not_the_old_reading()
    {
        var intent = new SwitchIntent();
        intent.Press(false, T0);
        intent.Answered(taken: true, read: false, At(0.1));

        // The reading still says off: asked from it, this click would have asked for on again.
        Assert.False(intent.Press(read: false, At(0.2)));
        Assert.False(intent.Shown(false));
    }

    [Fact]
    public void S23840_clicks_while_one_is_under_way_count_and_the_last_wins()
    {
        var intent = new SwitchIntent();
        Assert.True(intent.Press(false, T0));
        Assert.Null(intent.Press(false, At(0.1)));
        Assert.False(intent.Shown(false));

        // The answer to the first sends the second.
        Assert.False(intent.Answered(taken: true, read: true, At(1)));
        Assert.Null(intent.Answered(taken: true, read: false, At(2)));
        Assert.Null(intent.Wanted);

        // Three: back at what is under way, nothing more to send.
        Assert.True(intent.Press(false, At(3)));
        intent.Press(false, At(3.1));
        intent.Press(false, At(3.2));
        Assert.Null(intent.Answered(taken: true, read: true, At(4)));
        Assert.Null(intent.Wanted);
        Assert.False(intent.Refused);
    }

    [Fact]
    public void S23840_two_quick_clicks_do_not_take_the_reading_from_before_both_for_the_second_ones_answer()
    {
        var intent = new SwitchIntent();
        intent.Press(false, T0);
        intent.Answered(taken: true, read: false, At(0.01));
        intent.Press(false, At(0.1));
        intent.Answered(taken: true, read: false, At(0.11));

        // The first click's reading arrives now: it would have shown on, a second after the person left it off.
        intent.Read(true, At(0.2));
        Assert.False(intent.Shown(true));

        intent.Read(false, At(0.3));
        Assert.Null(intent.Wanted);
    }

    [Fact]
    public void S23840_what_never_follows_is_a_refusal_after_the_time_limit()
    {
        var intent = new SwitchIntent();
        intent.Press(false, T0);
        intent.Answered(taken: true, read: false, At(1));
        Assert.Equal(At(1) + SwitchIntent.ConfirmWithin, intent.Due);

        Assert.False(intent.Look(false, At(5.9)));
        Assert.True(intent.Look(false, At(6)));
        Assert.True(intent.Refused);
        Assert.False(intent.Shown(false));

        // The next click asks again.
        Assert.True(intent.Press(false, At(7)));
        Assert.False(intent.Refused);
    }

    [Fact]
    public void S23840_a_refused_switch_shows_the_truth_and_drops_no_later_click()
    {
        var intent = new SwitchIntent();
        intent.Press(true, T0);
        intent.Answered(taken: false, read: true, At(1));
        Assert.True(intent.Refused);
        Assert.True(intent.Shown(true));

        // A newer wish under a refused one is still sent.
        intent.Press(true, At(2));
        intent.Press(true, At(2.1));
        Assert.True(intent.Answered(taken: false, read: true, At(3)));
        Assert.Null(intent.Answered(taken: true, read: true, At(4)));
        Assert.False(intent.Refused);
    }

    [Fact]
    public void S23840_a_switch_that_is_never_answered_does_not_hold_the_control_for_ever()
    {
        var intent = new SwitchIntent();
        intent.Press(false, T0);
        Assert.True(intent.Look(false, T0 + SwitchIntent.AnswerWithin));
        Assert.True(intent.Refused);

        Assert.True(intent.Press(false, At(30)));
        Assert.Equal(2, intent.Sent);
    }

    [Fact]
    public void S23841_a_click_before_the_first_reading_is_done_when_it_comes()
    {
        var intent = new SwitchIntent();
        Assert.Null(intent.Press(read: null, T0));
        Assert.Null(intent.Shown(null));
        Assert.False(intent.Read(true, At(1)));
        Assert.False(intent.Shown(true));

        // Two are none; one Windows never answers is forgotten, so nothing switches long after.
        intent = new SwitchIntent();
        intent.Press(null, T0);
        intent.Press(null, At(0.2));
        Assert.Null(intent.Read(true, At(1)));

        intent = new SwitchIntent();
        intent.Press(null, T0);
        Assert.True(intent.Look(null, T0 + SwitchIntent.ConfirmWithin));
        Assert.Null(intent.Read(true, At(60)));
    }

    [Fact]
    public void S21049_a_refusal_is_said_until_the_next_reading_or_for_ten_seconds()
    {
        static SwitchIntent Refused()
        {
            var intent = new SwitchIntent();
            intent.Press(false, T0);
            intent.Answered(taken: false, read: false, T0);
            return intent;
        }

        var intent = Refused();
        Assert.False(intent.Look(false, At(9)));
        Assert.True(intent.Refused);
        Assert.True(intent.Look(false, At(10)));
        Assert.False(intent.Refused);

        intent = Refused();
        intent.Read(null, At(1));
        Assert.True(intent.Refused);
        intent.Read(false, At(1));
        Assert.False(intent.Refused);
    }

    // ---- the driver, over a stand-in ------------------------------------------------------------

    /// <summary>A thing like Windows' settings: it takes a switch, answers when told to, and says the new state later still.</summary>
    private sealed class StandIn
    {
        public bool? State = false;
        public bool Announces = true;
        public List<bool> Asked { get; } = [];
        public Queue<TaskCompletionSource<bool>> Answers { get; } = new();
        public int ReadAgain;
        public Clock Time { get; } = new();

        public StandIn() => Switch = new SwitchDriver("stand-in", Send, () => State, () => { }, () =>
        {
            ReadAgain++;
            if (!Announces)
            {
                State = Asked[^1];
            }

            return Task.CompletedTask;
        }, Time);

        public SwitchDriver Switch { get; }

        /// <summary>The oldest switch asked for is answered, and what follows from it done when this returns.</summary>
        public void Answer(bool taken) => Answer(Answers.Dequeue(), taken);

        public static void Answer(TaskCompletionSource<bool> asked, bool taken)
        {
            // A context of the runner's own would post what follows instead of running it here.
            var context = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try
            {
                asked.SetResult(taken);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(context);
            }
        }

        public bool? Shown => Switch.Wanted ?? State;

        private Task<bool> Send(bool on)
        {
            Asked.Add(on);

            var answer = new TaskCompletionSource<bool>();
            Answers.Enqueue(answer);
            return answer.Task;
        }
    }

    /// <summary>A clock moved by hand, its one timer fired when it is passed.</summary>
    private sealed class Clock : TimeProvider
    {
        private long _now;
        private Timer? _timer;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _now;

        public void Pass(TimeSpan time)
        {
            _now += time.Ticks;
            _timer?.Look();
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => _timer = new Timer(this, () => callback(state));

        private sealed class Timer(Clock clock, Action fire) : ITimer
        {
            private long? _at;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                _at = dueTime == Timeout.InfiniteTimeSpan ? null : clock._now + dueTime.Ticks;
                return true;
            }

            public void Look()
            {
                if (_at is { } at && clock._now >= at)
                {
                    _at = null;
                    fire();
                }
            }

            public void Dispose() => _at = null;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    [Fact]
    public void S23840_every_one_of_ten_quick_clicks_is_a_change_and_one_is_sent_at_a_time()
    {
        var thing = new StandIn();
        var expected = false;
        for (var click = 0; click < 10; click++)
        {
            thing.Switch.Press();
            expected = !expected;
            Assert.Equal(expected, thing.Shown);
            Assert.Single(thing.Answers);
        }

        // On was sent; the last wish is off, sent once the first is answered.
        thing.State = true;
        thing.Answer(true);
        Assert.Equal([true, false], thing.Asked);
        thing.State = false;
        thing.Answer(true);
        Assert.Null(thing.Switch.Wanted);
        Assert.False(thing.Shown);
    }

    [Fact]
    public async Task S23840_a_change_nobody_announces_is_read_before_it_is_called_refused()
    {
        var thing = new StandIn { Announces = false };
        var done = thing.Switch.SetAsync(true);
        thing.Answer(true);
        Assert.False(done.IsCompleted);

        thing.Time.Pass(SwitchIntent.ConfirmWithin);
        Assert.Equal(1, thing.ReadAgain);
        Assert.False(thing.Switch.Refused);
        Assert.True(await done);
    }

    [Fact]
    public async Task S23840_a_wish_that_did_not_come_true_says_so_and_calms_down()
    {
        var thing = new StandIn();
        var done = thing.Switch.SetAsync(true);
        thing.Answer(true);
        thing.Time.Pass(SwitchIntent.ConfirmWithin);
        Assert.True(thing.Switch.Refused);
        Assert.False(thing.Shown);
        Assert.False(await done);

        thing.Time.Pass(SwitchIntent.RefusalShown);
        Assert.False(thing.Switch.Refused);
    }

    [Fact]
    public void S23840_an_answer_long_given_up_on_is_nobodys()
    {
        var thing = new StandIn();
        thing.Switch.Press();
        var late = thing.Answers.Dequeue();
        thing.Time.Pass(SwitchIntent.AnswerWithin);
        Assert.True(thing.Switch.Refused);

        thing.Switch.Press();
        StandIn.Answer(late, false);
        Assert.True(thing.Switch.Wanted);
        Assert.Equal([true, true], thing.Asked);
    }

    [Fact]
    public void S23847_start_with_windows_shows_the_click_at_once_and_then_what_windows_said()
    {
        var refused = new AutostartStatus(AutostartState.TurnedOffInWindows, AutostartProblem.AccessDenied);
        Assert.True(AutostartRules.Shown(refused, wanted: true)!.WillStart);
        Assert.Equal(AutostartProblem.None, AutostartRules.Shown(refused, wanted: true)!.Problem);
        Assert.False(AutostartRules.Shown(null, wanted: false)!.WillStart);
        Assert.Same(refused, AutostartRules.Shown(refused, wanted: null));
        Assert.Null(AutostartRules.Shown(null, wanted: null));
    }

    [Fact]
    public void S23840_a_throwing_switch_is_a_refused_one()
    {
        var driver = new SwitchDriver("stand-in", _ => throw new InvalidOperationException("no"), () => false, () => { });
        driver.Press();
        Assert.True(driver.Refused);
        driver.Dispose();
    }
}
