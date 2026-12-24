using System.Text.Json;
using System.Text.RegularExpressions;

namespace Themia.Core.Shell;

/// <summary>[S-14340] One job of a render batch: its id and what follows <c>--render widget</c> on its own command line.</summary>
/// <param name="Id">The name its lines on stdout carry.</param>
/// <param name="Args">The kind, the picture's path, then the render's options.</param>
public sealed record RenderBatchJob(string Id, IReadOnlyList<string> Args);

/// <summary>
/// [S-14340] The jobs file of <c>--render widget-batch</c>, <c>{"jobs": [{"id": "…", "args": ["&lt;Kind&gt;", "&lt;out.png&gt;", …]}, …]}</c>,
/// read whole or refused whole. A key or an option nobody reads is refused by name, with where it belongs, before anything
/// is drawn. Also how a batch ends: its exit code and last line from its jobs' results. Pure.
/// </summary>
public static partial class RenderBatchFile
{
    /// <summary>What a whole process takes once: the batch's own command line, never a job's.</summary>
    public static IReadOnlyList<string> ProcessOptions { get; } = ["--theme", "--lang", "--icon-census", "--raster", "--timeout"];

    /// <summary>The options a command's usage names, the process's left out: what a job of it may carry.</summary>
    public static IReadOnlyList<string> OptionsOf(string usage)
        => [.. OptionName().Matches(usage).Select(m => m.Value).Distinct(StringComparer.Ordinal).Except(ProcessOptions, StringComparer.Ordinal)];

    /// <summary>
    /// The jobs of <paramref name="json"/>, or null and the <paramref name="problem"/>. <paramref name="file"/> is the name the
    /// problem says, <paramref name="options"/> what a job's arguments may carry (<see cref="OptionsOf"/>).
    /// </summary>
    public static IReadOnlyList<RenderBatchJob>? Parse(string json, string file, IReadOnlyList<string> options, out string? problem)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(options);
        try
        {
            using var document = JsonDocument.Parse(json);
            return Jobs(document.RootElement, file, options, out problem);
        }
        catch (JsonException ex)
        {
            problem = $"{file} is no JSON: {ex.Message}";
            return null;
        }
    }

    /// <summary>
    /// The arguments of every job of <paramref name="json"/> that can be read as one, however wrong the rest of the file: what an earlier batch
    /// left at their paths is removed before the first is drawn, and where the file is refused too.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<string>> Readable(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("jobs", out var jobs) && jobs.ValueKind == JsonValueKind.Array
                    ? [.. jobs.EnumerateArray().Where(j => j.ValueKind == JsonValueKind.Object && j.TryGetProperty("args", out var a) && a.ValueKind == JsonValueKind.Array)
                        .Select(j => (IReadOnlyList<string>)[.. j.GetProperty("args").EnumerateArray().Select(a => a.ValueKind == JsonValueKind.String ? a.GetString()! : string.Empty)])]
                    : [];
        }
        catch (JsonException)
        {
            // ignore: Parse says that the file is no JSON
            return [];
        }
    }

    /// <summary>The exit code of a batch that came to its end: <see cref="RenderCommandLine.BatchFailed"/> when a job failed.</summary>
    public static int ExitCode(IReadOnlyList<(string Id, bool Drawn)> results)
        => results.All(r => r.Drawn) ? RenderCommandLine.Passed : RenderCommandLine.BatchFailed;

    /// <summary>The last line of a batch that came to its end.</summary>
    public static string Summary(IReadOnlyList<(string Id, bool Drawn)> results)
    {
        string[] failed = [.. results.Where(r => !r.Drawn).Select(r => r.Id)];
        return failed.Length == 0
            ? $"batch: finished {results.Count}"
            : $"batch: failed {failed.Length} of {results.Count}: {string.Join(", ", failed)}";
    }

    private static List<RenderBatchJob>? Jobs(JsonElement root, string file, IReadOnlyList<string> options, out string? problem)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("jobs", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            problem = $"{file} is not {{\"jobs\": [...]}}";
            return null;
        }

        if (root.EnumerateObject().Select(p => p.Name).FirstOrDefault(n => n != "jobs") is { } stray)
        {
            problem = $"{file}: {Misplaced(stray, options, "beside \"jobs\"")}";
            return null;
        }

        var jobs = new List<RenderBatchJob>();
        foreach (var job in list.EnumerateArray())
        {
            if (job.ValueKind != JsonValueKind.Object
                || !job.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(id.GetString())
                || !job.TryGetProperty("args", out var given) || given.ValueKind != JsonValueKind.Array
                || given.GetArrayLength() < 2 || given.EnumerateArray().Any(a => a.ValueKind != JsonValueKind.String))
            {
                problem = $"job {jobs.Count} of {file} is not {{\"id\": \"…\", \"args\": [\"<Kind>\", \"<out.png>\", …]}}";
                return null;
            }

            string[] args = [.. given.EnumerateArray().Select(a => a.GetString()!)];
            var wrong = job.EnumerateObject().Select(p => p.Name).FirstOrDefault(n => n is not ("id" or "args")) is { } key
                ? Misplaced(key, options, "a key of the job")
                : args.Skip(2).FirstOrDefault(a => a.StartsWith("--", StringComparison.Ordinal) && !options.Contains(a, StringComparer.Ordinal)) is { } option
                    ? Misplaced(option, options, "in the job's args")
                    : null;
            if (wrong is not null)
            {
                problem = $"job {id.GetString()} of {file}: {wrong}";
                return null;
            }

            jobs.Add(new RenderBatchJob(id.GetString()!, args));
        }

        problem = null;
        return jobs;
    }

    /// <summary>What is wrong with <paramref name="key"/>, written <paramref name="where"/> nobody reads it, and where it belongs.</summary>
    private static string Misplaced(string key, IReadOnlyList<string> options, string where)
    {
        var option = "--" + key.TrimStart('-').Split('=')[0];
        var said = $"{key} ({where}) is not read there: ";
        return ProcessOptions.Contains(option, StringComparer.Ordinal)
                ? said + $"{option} goes on the command line, once for the whole batch (--render widget-batch <jobs.json> {option})"
            : options.Contains(option, StringComparer.Ordinal)
                ? said + $"{option} goes into the job's args, its value the string after it"
            : said + "no render has it; a job is {\"id\", \"args\"}, its args what follows --render widget";
    }

    [GeneratedRegex("--[a-z][a-z-]*")]
    private static partial Regex OptionName();
}
