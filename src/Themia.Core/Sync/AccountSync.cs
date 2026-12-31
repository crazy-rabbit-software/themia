using Themia.Core.Widgets;

namespace Themia.Core.Sync;

/// <summary>[S-24880] How an account's sync stands, over everything of it a widget reads.</summary>
/// <param name="Every">How often it is asked: its fastest part's cadence; null while no widget reads anything of it, which is then not synced.</param>
/// <param name="Busy">A run of it is out.</param>
/// <param name="Trouble">Why its last run brought nothing; <see cref="FetchStatus.Ok"/> while all is well.</param>
public readonly record struct AccountSync(TimeSpan? Every, bool Busy, FetchStatus Trouble)
{
    /// <summary>Nothing of it is synced.</summary>
    public static AccountSync None { get; } = new(null, false, FetchStatus.Ok);

    /// <summary>Two services' parts of one account (its mail, its calendars) as one.</summary>
    public AccountSync With(AccountSync other) => new(
        Every is { } mine && other.Every is { } theirs ? (mine < theirs ? mine : theirs) : Every ?? other.Every,
        Busy || other.Busy,
        Trouble == FetchStatus.Ok ? other.Trouble : Trouble);

    /// <summary>One entry's part; a first attempt without an answer is not yet trouble ([S-23823]).</summary>
    internal static AccountSync Of(SyncEntry entry) => new(
        entry.Schedule.Interval,
        entry.Schedule.Busy,
        entry.Schedule.Failures > 0 && !entry.Schedule.Passing ? entry.Schedule.Status : FetchStatus.Ok);
}

/// <summary>[S-24880] A service that syncs accounts: how one stands, and Sync now.</summary>
public interface IAccountSyncs
{
    AccountSync SyncOf(string accountId);

    /// <summary>Everything of the account a widget reads is asked now.</summary>
    void SyncNow(string accountId);
}
