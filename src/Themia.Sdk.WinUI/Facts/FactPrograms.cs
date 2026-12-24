using Themia.App.Services.SystemData;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;

namespace Themia.Sdk.WinUI.Facts;

/// <summary>A program that uses the thing: what it is called, shorter too, its file and how much it uses.</summary>
public sealed record FactProgram(string Name, string? Short, string? File, ProcessSample Sample);

/// <summary>
/// [S-21966] The programs that use the processor or the memory most, as a card's causes: the process list is read only while the card's box
/// may show them, a program once with all its processes, by the name and the icon it gives itself.
/// </summary>
public sealed class FactPrograms(ProcessSort by)
{
    /// <summary>The most a card lists.</summary>
    public const int Most = 5;

    private readonly WatchSlot<IReadOnlyList<ProcessSample>?> _list = new();
    private Action? _changed;
    private bool _naming;

    /// <summary>The heaviest programs, the first the busiest; none while they are not read.</summary>
    public IReadOnlyList<FactProgram> Read()
    {
        if (!_list.HasValue || _list.Value is not { } samples)
        {
            return [];
        }

        var programs = ProcessTable.Rank(samples, by, group: true).Take(Most).Select(s =>
        {
            var path = ProcessApps.PathOf(s);
            var (name, brief) = MeterPrograms.Names(Strings.Current, s.Name, ProcessApps.NameOf(path), s.Count);
            return new FactProgram(name, brief, path, s);
        }).ToList();
        if (!_naming && programs.Any(p => p.File is not null))
        {
            _ = NameAsync([.. programs.Select(p => p.File).OfType<string>()]);
        }

        return programs;
    }

    /// <summary>The programs as rows, each with its icon and what it uses; null: none are read, so there is no list.</summary>
    public static FactCauses? Causes(string title, IReadOnlyList<FactProgram> programs, Func<ProcessSample, string> say, bool first = false)
    {
        ArgumentNullException.ThrowIfNull(programs);
        ArgumentNullException.ThrowIfNull(say);
        return programs.Count == 0 ? null : new FactCauses(
            title,
            [.. programs.Select(p => FactLine.Of(p.Name, say(p.Sample), p.Short is { } brief ? [brief] : []) with { Lead = new FactAppLead(p.File), Keeps = true, Cuts = true })],
            first);
    }

    /// <summary>Read the list where <paramref name="wanted"/>, else let go; <paramref name="changed"/>: it came in, or the programs' names did.</summary>
    public void Hold(ISystemFeeds hub, bool wanted, Action changed)
    {
        if (!wanted)
        {
            Release();
            return;
        }

        _changed = changed;
        _list.Hold(hub, Sources.Processes, samples =>
        {
            if (samples is not null)
            {
                ProcessApps.Retain(samples);
            }

            _changed?.Invoke();
        });
    }

    /// <summary>Let go; safe when nothing is held.</summary>
    public void Release()
    {
        _list.Release();
        _changed = null;
    }

    /// <summary>Learn what the programs call themselves, then show the rows with it.</summary>
    private async Task NameAsync(IReadOnlyList<string> files)
    {
        _naming = true;
        try
        {
            if (await ProcessApps.LearnAsync(files).ConfigureAwait(true))
            {
                _changed?.Invoke();
            }
        }
        catch (Exception ex)
        {
            // Nobody awaits it: said here, the rows keep the programs' image names.
            Log.Error("metrics", "showing the programs' names failed", ex);
        }
        finally
        {
            _naming = false;
        }
    }
}
