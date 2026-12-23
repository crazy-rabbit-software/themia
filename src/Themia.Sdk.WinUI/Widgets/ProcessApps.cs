using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-2433] [S-20943] The program behind a listed process: its executable (whose icon leads its row) and what that calls itself, asked
/// once each and kept for every widget that lists processes. UI thread only.
/// </summary>
public static class ProcessApps
{
    private const int Limit = 512;

    private static readonly ProcessPathCache Paths = new(pid => ProcessPaths.ExePath((uint)pid));

    /// <summary>[S-2433] The Windows programs a process may not be asked about, by image name.</summary>
    private static readonly Dictionary<string, string?> SystemImages = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string?> Names = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The executable of <paramref name="process"/>; null for none known.</summary>
    public static string? PathOf(ProcessSample process) => process.Image ?? Paths.PathOf(process.Process) ?? SystemImage(process.Name);

    /// <summary>Forget the processes that have exited: their ids are given out again.</summary>
    public static void Retain(IEnumerable<ProcessSample> living) => Paths.Retain(living.Select(s => s.Process));

    /// <summary>What the program at <paramref name="path"/> calls itself; null where it says nothing, or is not asked yet (<see cref="LearnAsync"/>).</summary>
    public static string? NameOf(string? path) => path is not null && Names.TryGetValue(path, out var name) ? name : null;

    /// <summary>Read the names of the programs at <paramref name="paths"/> not known yet, off this thread (a name is in the file). Whether there was one to read.</summary>
    public static async Task<bool> LearnAsync(IEnumerable<string> paths)
    {
        string[] unknown = [.. paths.Where(p => !Names.ContainsKey(p)).Distinct(StringComparer.OrdinalIgnoreCase)];
        if (unknown.Length == 0)
        {
            return false;
        }

        string?[] read;
        try
        {
            read = await Task.Run(() => unknown.Select(ProcessPaths.DisplayName).ToArray()).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // Asked once: the image name stands.
            Log.Warn("processes", "could not read what the listed programs call themselves", ex);
            read = new string?[unknown.Length];
        }

        if (Names.Count > Limit)
        {
            Names.Clear();
        }

        for (var i = 0; i < unknown.Length; i++)
        {
            Names[unknown[i]] = read[i];
        }

        return true;
    }

    private static string? SystemImage(string name)
    {
        if (SystemImages.TryGetValue(name, out var known))
        {
            return known;
        }

        string? path = null;

        // An image name is untrusted text from the kernel's list: only a bare file name is looked up.
        if (name.Length is > 0 and < 64 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !name.Contains('.', StringComparison.Ordinal))
        {
            var candidate = Path.Combine(Environment.SystemDirectory, name + ".exe");
            path = File.Exists(candidate) ? candidate : null;
        }

        if (SystemImages.Count > Limit)
        {
            SystemImages.Clear();
        }

        SystemImages[name] = path;
        return path;
    }
}
