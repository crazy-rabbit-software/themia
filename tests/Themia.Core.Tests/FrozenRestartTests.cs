using Xunit;
using Themia.Core.Shell;

namespace Themia.Core.Tests;

public sealed class FrozenRestartTests
{
    [Fact]
    public void S23863_a_copy_that_froze_starts_again_then_paused_then_ends()
    {
        var soon = TimeSpan.FromSeconds(20);
        Assert.Equal((FrozenStep.Again, 1), FrozenRestart.Next(null, soon));
        Assert.Equal((FrozenStep.AgainPaused, 2), FrozenRestart.Next(new FrozenRestart(7, 1), soon));
        Assert.Equal((FrozenStep.End, 3), FrozenRestart.Next(new FrozenRestart(7, 2), soon));
    }

    [Fact]
    public void S23863_one_that_ran_well_in_between_counts_from_the_start()
        => Assert.Equal((FrozenStep.Again, 1), FrozenRestart.Next(new FrozenRestart(7, 2), FrozenRestart.RanWell));

    [Fact]
    public void S23863_the_next_start_reads_what_the_last_one_wrote_and_is_the_app()
    {
        string[] line = ["Themia.exe", .. FrozenRestart.Arguments(4242, 2)];
        Assert.Equal(new FrozenRestart(4242, 2), FrozenRestart.Parse(line));
        Assert.True(FrozenRestart.Parse(line)!.Value.Paused);
        Assert.Equal(StartRequest.App, StartArguments.Classify(line, []).Request);
    }

    [Theory]
    [InlineData("--restarted")]
    [InlineData("--restarted", "x", "1")]
    [InlineData("--restarted", "-4", "1")]
    [InlineData("--restarted", "4", "0")]
    [InlineData("--autostart", "4", "1")]
    public void S23863_a_line_that_says_no_such_start_is_an_ordinary_one(params string[] args)
        => Assert.Null(FrozenRestart.Parse(["Themia.exe", .. args]));
}
