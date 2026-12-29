using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24710] When a downloaded update may close Themia, and how the new version comes up.</summary>
public sealed class StoreUpdateRulesTests
{
    private static readonly UpdateMoment Quiet = new(TimeSpan.FromHours(3), Editing: false, FullScreen: false, Away: false, TimeSpan.FromMinutes(10));

    [Fact]
    public void S24710_it_goes_in_when_nobody_is_at_the_desktop()
    {
        Assert.True(StoreUpdateRules.MayInstall(Quiet));
        Assert.True(StoreUpdateRules.MayInstall(Quiet with { Away = true, Idle = TimeSpan.Zero }));
        Assert.True(StoreUpdateRules.MayInstall(Quiet with { Away = true, FullScreen = true }));
    }

    [Fact]
    public void S24710_never_over_somebody_s_work()
    {
        Assert.False(StoreUpdateRules.MayInstall(Quiet with { Idle = TimeSpan.FromMinutes(4) }));
        Assert.False(StoreUpdateRules.MayInstall(Quiet with { FullScreen = true }));
        Assert.False(StoreUpdateRules.MayInstall(Quiet with { Editing = true }));
        Assert.False(StoreUpdateRules.MayInstall(Quiet with { Editing = true, Away = true }));
    }

    [Fact]
    public void S24710_not_before_windows_would_start_it_again()
    {
        Assert.False(StoreUpdateRules.MayInstall(Quiet with { Running = TimeSpan.FromSeconds(60), Away = true }));
        Assert.True(StoreUpdateRules.FirstLook > StoreUpdateRules.RanEnough);
    }

    [Fact]
    public void S24710_the_new_version_starts_as_the_app_and_quietly()
    {
        string[] line = [@"C:\Themia\Themia.exe", "--updated"];
        Assert.Equal(new StartDecision(StartRequest.App, "--updated"), StartArguments.Classify(line, []));
        Assert.Equal(LaunchSource.Autostart, AutostartRules.SourceOf(line, startupTaskActivation: false));
    }
}
