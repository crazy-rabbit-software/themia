using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23823] When a widget is told that its last attempt failed.</summary>
public sealed class ShownAnswerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan HalfHour = TimeSpan.FromMinutes(30);

    private static Fetched<string> Held(double minutes) => new(FetchStatus.Ok, "12 °C", null, Now.AddMinutes(-minutes));

    private static FetchStatus? Told(double? heldMinutes, FetchStatus failed, int failures)
    {
        var schedule = new SyncSchedule(HalfHour);
        for (var i = 0; i < failures; i++)
        {
            schedule.Failed(failed, null, Now);
        }

        return ShownAnswer.Of(Fetched<string>.Failed(failed, null, Now), heldMinutes is { } m ? Held(m) : null, schedule, Now)?.Status;
    }

    [Theory]
    [InlineData(31, FetchStatus.Offline, 1)] // just due, and the network not up yet
    [InlineData(31, FetchStatus.Offline, 5)] // still younger than three of its intervals
    [InlineData(8 * 60, FetchStatus.Unreachable, 1)] // this morning's first try: another follows in half a minute
    [InlineData(60, FetchStatus.RateLimited, 1)]
    public void S23823_a_failure_over_a_copy_young_enough_or_a_first_one_is_not_told(double minutes, FetchStatus failed, int failures)
        => Assert.Equal(FetchStatus.Ok, Told(minutes, failed, failures));

    [Theory]
    [InlineData(8 * 60, FetchStatus.Unreachable, 2)]
    [InlineData(91, FetchStatus.BadResponse, 1)]
    [InlineData(1, FetchStatus.SignInRequired, 1)] // only the user can mend it
    public void S23823_a_real_failure_over_an_old_copy_is_told_with_the_copy(double minutes, FetchStatus failed, int failures)
        => Assert.Equal(failed, Told(minutes, failed, failures));

    [Fact]
    public void S23823_nothing_held_is_loading_until_the_failure_lasts()
    {
        Assert.Equal(FetchStatus.Loading, Told(null, FetchStatus.Unreachable, 1));
        Assert.Equal(FetchStatus.Unreachable, Told(null, FetchStatus.Unreachable, 2));
        Assert.Equal(FetchStatus.Offline, Told(null, FetchStatus.Offline, 1));
        Assert.Equal(FetchStatus.BadResponse, Told(null, FetchStatus.BadResponse, 1));
    }

    [Fact]
    public void S23823_a_copy_not_asked_for_yet_is_shown_as_it_is()
    {
        var schedule = new SyncSchedule(HalfHour);
        Assert.Equal(FetchStatus.Ok, ShownAnswer.Of(null, Held(600), schedule, Now)?.Status);
        Assert.Null(ShownAnswer.Of<string>(null, null, schedule, Now));
    }

    [Fact]
    public void S23823_a_list_says_a_failure_once_its_copy_is_old_or_only_the_user_can_mend_it()
    {
        Assert.Empty(KitFreshness.Lines(Locale.En, [new("Work", FetchStatus.Offline, HeldAt: Now.AddMinutes(-10))], Now));
        Assert.Single(KitFreshness.Lines(Locale.En, [new("Work", FetchStatus.Offline, HeldAt: Now.AddMinutes(-16))], Now));
        Assert.Single(KitFreshness.Lines(Locale.En, [new("Work", FetchStatus.SignInRequired, HeldAt: Now.AddMinutes(-1))], Now));
        Assert.Single(KitFreshness.Lines(Locale.En, [new("Work", FetchStatus.Offline)], Now));
    }
}
