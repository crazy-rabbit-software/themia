#if DEBUG
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-14340] Debug only: many widget renders in one process, so a check pays WinUI's start-up once, not once a picture.
/// <c>Themia.exe --render widget-batch &lt;jobs.json&gt; [--theme light|dark] [--timeout seconds]</c>. The file is
/// <c>{"jobs": [{"id": "…", "args": ["&lt;Kind&gt;", "&lt;out.png&gt;", "--sizes", "range", …]}, …]}</c>: a job's
/// <c>args</c> are what follows <c>--render widget</c> on its own command line, drawn by the same
/// <see cref="WidgetRender.Render"/>, one job after another, so its PNG and layout dump are that render's. What a whole
/// process takes (the theme, chosen before the resources load; <see cref="RenderBatchFile.ProcessOptions"/>) is the batch's own
/// command line, never a job's: a file with a key or an option nobody reads is refused by name before anything is drawn (exit
/// <see cref="RenderCommandLine.UsageError"/>). On stdout, per job: <c>batch: start &lt;id&gt;</c>, the render's own lines,
/// <c>batch: done &lt;id&gt; ok|failed</c>; last <c>batch: finished &lt;n&gt;</c>, or <c>batch: failed &lt;n&gt; of &lt;m&gt;: &lt;ids&gt;</c>
/// and exit <see cref="RenderCommandLine.BatchFailed"/>. A job still drawing at the timeout (default 120 s) prints
/// <c>batch: timeout &lt;id&gt;</c> and ends the process (exit <see cref="RenderCommandLine.BatchTimedOut"/>): its window and services are in no
/// known state, so the caller starts a new batch from the next job (<c>scripts/renders.py</c>), as it does when a job
/// holds the UI thread and the process prints nothing more (the caller's own watchdog kills it).
/// </summary>
internal static class WidgetBatch
{
    private const string Scope = "widget-batch";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "widget-batch",
        "<jobs.json> [--theme light|dark] [--lang xx] [--raster 100] [--icon-census] [--timeout s]",
        """
        many widget renders in one process [S-14340]: {"jobs": [{"id", "args": [<what follows --render widget>]}]}
        the checks' renders go through it (scripts/renders.py); per job "batch: start <id>", its lines, "batch: done <id> ok|failed"
        exit 0 when every job drew; 6 when one failed, after "batch: failed <n> of <m>: <ids>" (the others' pictures are written); 3 when one ran past --timeout
        every job's older files are removed before the first is drawn, and a failed job leaves none: a picture that is there is this batch's
        the options above go on the command line, never into a job: a key or an option a job cannot have is an error (exit 64) and nothing is drawn
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var jobs = Read(run.PathArg(0), out var problem) ?? throw run.Usage($"refused: {problem}");
        var timeout = run.Option("--timeout") is { } seconds
            && int.TryParse(seconds, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var s) && s > 0
                ? TimeSpan.FromSeconds(s)
                : TimeSpan.FromSeconds(120);

        var results = new List<(string Id, bool Drawn)>();
        foreach (var (id, jobArgs) in jobs)
        {
            Console.WriteLine($"batch: start {id}");
            var render = Job(run, jobArgs);
            if (await Task.WhenAny(render, Task.Delay(timeout)).ConfigureAwait(true) != render)
            {
                Log.Warn(Scope, $"job {id} still drawing after {timeout.TotalSeconds:0} s; the batch ends");
                Console.WriteLine($"batch: timeout {id}");
                _ = WidgetRender.Cleared(jobArgs);
                Environment.Exit(RenderCommandLine.BatchTimedOut);
                return RenderCommandLine.BatchTimedOut;
            }

            var drawn = await render.ConfigureAwait(true);
            results.Add((id, drawn));
            Console.WriteLine($"batch: done {id} {(drawn ? "ok" : "failed")}");
        }

        Console.WriteLine(RenderBatchFile.Summary(results));
        return RenderBatchFile.ExitCode(results);
    }

    /// <summary>
    /// One job, as its own <c>--render widget</c> would draw it. A usage error only the build can tell (a kind, state or style there
    /// is none of, a value an option cannot read) fails the job with the same line, never the batch's other pictures.
    /// </summary>
    private static async Task<bool> Job(RenderRun run, IReadOnlyList<string> jobArgs)
    {
        try
        {
            return await WidgetRender.Render(run, jobArgs).ConfigureAwait(true);
        }
        catch (RenderUsageException usage)
        {
            Console.WriteLine($"widget: {usage.Message}");
            return false;
        }
    }

    /// <summary>The jobs of a batch file (<see cref="RenderBatchFile"/>), or null and why.</summary>
    private static IReadOnlyList<RenderBatchJob>? Read(string path, out string? problem)
    {
        try
        {
            // Every job's older picture goes first: after a refused file, or a batch that ended early, one that is there was drawn by it.
            var json = File.ReadAllText(path);
            foreach (var jobArgs in RenderBatchFile.Readable(json))
            {
                _ = WidgetRender.Cleared(jobArgs);
            }

            return RenderBatchFile.Parse(json, path, RenderBatchFile.OptionsOf(WidgetRender.Usage), out problem);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = $"cannot read {path}: {ex.Message}";
            return null;
        }
    }
}
#endif
