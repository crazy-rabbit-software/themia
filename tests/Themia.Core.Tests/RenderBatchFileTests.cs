using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-14340] The jobs file of <c>--render widget-batch</c>, read whole or refused whole, and how a batch ends.</summary>
public sealed class RenderBatchFileTests
{
    private static readonly IReadOnlyList<string> Options =
        RenderBatchFile.OptionsOf("<Kind> <out.png> [w h] [--theme light|dark] [--state name] [--own-item-text #RRGGBB] [--transparent]");

    private static string? Problem(string json)
    {
        Assert.Null(RenderBatchFile.Parse(json, "jobs.json", Options, out var problem));
        return problem;
    }

    [Fact]
    public void S14340_a_job_is_its_id_and_its_arguments()
    {
        var jobs = RenderBatchFile.Parse(
            """{"jobs": [{"id": "a", "args": ["clock", "a.png", "-5", "--state", "sample", "--transparent"]}, {"id": "b", "args": ["cpu", "b.png"]}]}""",
            "jobs.json", Options, out var problem);
        Assert.Null(problem);
        Assert.NotNull(jobs);
        Assert.Equal(["a", "b"], jobs.Select(j => j.Id));
        Assert.Equal(["clock", "a.png", "-5", "--state", "sample", "--transparent"], jobs[0].Args);
    }

    [Fact]
    public void S14340_the_jobs_of_a_refused_file_are_still_known_so_their_older_pictures_go()
    {
        const string json = """{"jobs": [{"id": "a", "args": ["clock", "a.png", "--theme", "dark"]}, {"id": "b"}, 7, {"args": ["cpu", "b.png"]}]}""";
        Assert.NotNull(Problem(json));
        Assert.Equal(["a.png", "b.png"], RenderBatchFile.Readable(json).Select(a => a[1]));
        Assert.Empty(RenderBatchFile.Readable("no json"));
        Assert.Empty(RenderBatchFile.Readable("[]"));
    }

    [Fact]
    public void S14340_a_jobs_options_are_the_usages_without_the_processs()
        => Assert.Equal(["--state", "--own-item-text", "--transparent"], Options);

    [Theory]
    [InlineData("""{"id": "a", "args": ["clock", "a.png", "--theme", "dark"]}""", "--theme")]
    [InlineData("""{"id": "a", "args": ["clock", "a.png", "--lang=de"]}""", "--lang")]
    [InlineData("""{"id": "a", "args": ["clock", "a.png"], "--theme": "dark"}""", "--theme")]
    [InlineData("""{"id": "a", "args": ["clock", "a.png"], "lang": "de"}""", "--lang")]
    [InlineData("""{"id": "a", "args": ["clock", "a.png"], "timeout": 30}""", "--timeout")]
    public void S14340_a_process_option_in_a_job_is_refused_and_sent_to_the_command_line(string job, string option)
    {
        var problem = Problem($$"""{"jobs": [{"id": "ok", "args": ["cpu", "ok.png"]}, {{job}}]}""");
        Assert.StartsWith("job a of jobs.json: ", problem, StringComparison.Ordinal);
        Assert.Contains($"{option} goes on the command line", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S14340_a_render_option_beside_the_arguments_is_sent_into_them()
        => Assert.Contains("--state goes into the job's args", Problem("""{"jobs": [{"id": "a", "args": ["clock", "a.png"], "state": "sample"}]}"""), StringComparison.Ordinal);

    [Theory]
    [InlineData("""{"id": "a", "args": ["clock", "a.png", "--stat", "sample"]}""", "--stat")]
    [InlineData("""{"id": "a", "args": ["clock", "a.png"], "kind": "clock"}""", "kind")]
    public void S14340_a_key_nobody_reads_is_refused_by_name(string job, string key)
    {
        var problem = Problem($$"""{"jobs": [{{job}}]}""");
        Assert.StartsWith($"job a of jobs.json: {key} ", problem, StringComparison.Ordinal);
        Assert.Contains("no render has it", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S14340_a_key_beside_the_jobs_is_refused()
        => Assert.Contains("--theme goes on the command line", Problem("""{"theme": "dark", "jobs": []}"""), StringComparison.Ordinal);

    [Theory]
    [InlineData("nothing", "is no JSON")]
    [InlineData("[]", "is not {\"jobs\"")]
    [InlineData("""{"jobs": [{"id": "a"}]}""", "job 0 of jobs.json is not")]
    [InlineData("""{"jobs": [{"id": "a", "args": ["clock"]}]}""", "job 0 of jobs.json is not")]
    public void S14340_what_is_no_jobs_file_is_refused(string json, string why)
        => Assert.Contains(why, Problem(json), StringComparison.Ordinal);

    [Fact]
    public void S14340_a_batch_ends_on_its_jobs_results()
    {
        (string, bool)[] drawn = [("a", true), ("b", true)];
        Assert.Equal(RenderCommandLine.Passed, RenderBatchFile.ExitCode(drawn));
        Assert.Equal("batch: finished 2", RenderBatchFile.Summary(drawn));

        (string, bool)[] some = [("a", false), ("b", true), ("c", false)];
        Assert.Equal(RenderCommandLine.BatchFailed, RenderBatchFile.ExitCode(some));
        Assert.Equal("batch: failed 2 of 3: a, c", RenderBatchFile.Summary(some));
    }

    [Fact]
    public void S14340_the_exit_codes_are_told_apart()
    {
        int[] codes = [RenderCommandLine.Passed, RenderCommandLine.Failed, RenderCommandLine.Crashed, RenderCommandLine.BatchTimedOut, RenderCommandLine.BatchFailed, RenderCommandLine.UsageError];
        Assert.Equal(codes.Length, codes.Distinct().Count());
    }
}
