namespace Themia.Core.Widgets;

/// <summary>
/// [S-23840] What the person wants of one on/off control whose state is someone else's (Windows, a player): one click, one
/// change, always. The control shows the wanted state at once; readings that still say the old one are ignored until the
/// owner confirms or <see cref="ConfirmWithin"/> passes; then the reading stands, and a switch that did not happen is a
/// refusal. A click meanwhile turns the newest wanted state round, and the last one wins: one is sent at a time, the newest
/// after the answer to the one before. Pure and clocked by the caller; <see cref="SwitchDriver"/> runs it.
/// </summary>
public sealed class SwitchIntent
{
    /// <summary>How long a switch that was taken may stay unconfirmed before the reading stands again.</summary>
    public static readonly TimeSpan ConfirmWithin = TimeSpan.FromSeconds(5);

    /// <summary>How long a switch may go unanswered before it counts as refused, so a call that hangs never leaves the control dead.</summary>
    public static readonly TimeSpan AnswerWithin = TimeSpan.FromSeconds(20);

    /// <summary>[S-21049] How long a refusal is said, unless a press or a new reading ends it sooner.</summary>
    public static readonly TimeSpan RefusalShown = TimeSpan.FromSeconds(10);

    private bool? _sending;
    private bool _unconfirmed;
    private bool _stale;
    private bool _owed;
    private DateTimeOffset? _due;

    /// <summary>What the person wants while it is not confirmed; null when the reading stands.</summary>
    public bool? Wanted { get; private set; }

    /// <summary>The last switch did not happen; until the next click, the next reading or its time is up.</summary>
    public bool Refused { get; private set; }

    /// <summary>When <see cref="Look"/> has something to decide; null when nothing waits on time.</summary>
    public DateTimeOffset? Due => _due;

    /// <summary>Counts what is sent, so the answer to one given up on is told from the newest's.</summary>
    public int Sent { get; private set; }

    /// <summary>What the control shows over <paramref name="read"/>.</summary>
    public bool? Shown(bool? read) => Wanted ?? read;

    /// <summary>
    /// A click over the reading <paramref name="read"/>: the opposite of what is shown. Returns what to send now; null while
    /// another is under way (<see cref="Answered"/> sends it then) or nothing was read yet (the first <see cref="Read"/> does).
    /// </summary>
    public bool? Press(bool? read, DateTimeOffset now)
    {
        if (Shown(read) is { } shown)
        {
            return Want(!shown, now);
        }

        Refused = false;
        _owed = !_owed;
        _due = _owed ? now + ConfirmWithin : null;
        return null;
    }

    /// <summary>It is wanted <paramref name="on"/>; returns what to send now, as <see cref="Press"/>.</summary>
    public bool? Want(bool on, DateTimeOffset now)
    {
        // The switch before was taken but never seen: a reading equal to the new wish is still the one from before both.
        _stale = _unconfirmed && Wanted != on;
        (_owed, Refused, Wanted) = (false, false, on);
        return _sending is null ? Send(on, now) : null;
    }

    /// <summary>The switch under way was answered: taken or not, the reading then <paramref name="read"/>. Returns what to send next.</summary>
    public bool? Answered(bool taken, bool? read, DateTimeOffset now)
    {
        if (_sending is not { } sent || Wanted is not { } wanted)
        {
            return null;
        }

        _sending = null;
        _unconfirmed = taken && read != sent;
        if (wanted != sent)
        {
            _stale = _unconfirmed;
            return Send(wanted, now);
        }

        if (read == wanted && !_stale)
        {
            Settle(refused: false, now);
        }
        else if (!taken)
        {
            Settle(refused: read != wanted, now);
        }
        else
        {
            _due = now + ConfirmWithin;
        }

        return null;
    }

    /// <summary>
    /// The owner was read again and says <paramref name="read"/>: it confirms what is wanted, is an older state and is ignored,
    /// or ends a refusal. Returns what to send now (a click that waited for the first reading).
    /// </summary>
    public bool? Read(bool? read, DateTimeOffset now)
    {
        if (read is not { } on)
        {
            return null;
        }

        if (_owed)
        {
            return Want(!on, now);
        }

        if (Wanted is null)
        {
            if (Refused)
            {
                (Refused, _due) = (false, null);
            }
        }
        else if (_sending is null && on == Wanted)
        {
            Settle(refused: false, now);
        }

        return null;
    }

    /// <summary>What <see cref="Due"/> decides: the time to confirm, to answer or to say a refusal is up. True when something changed.</summary>
    public bool Look(bool? read, DateTimeOffset now)
    {
        if (_due is not { } due || now < due)
        {
            return false;
        }

        if (Wanted is { } wanted)
        {
            // Nothing read at all is no refusal: the control says itself that it does not know.
            Settle(refused: read is { } on && on != wanted, now);
        }
        else
        {
            (_owed, Refused, _due) = (false, false, null);
        }

        return true;
    }

    private bool? Send(bool on, DateTimeOffset now)
    {
        _sending = on;
        _due = now + AnswerWithin;
        Sent++;
        return on;
    }

    private void Settle(bool refused, DateTimeOffset now)
    {
        (_sending, _unconfirmed, _stale, Wanted) = (null, false, false, null);
        Refused = refused;
        _due = refused ? now + RefusalShown : null;
    }
}
