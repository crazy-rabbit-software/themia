using Themia.Sdk.Bases.Head;
using System.Text.Json.Serialization;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>
/// [S-4602] A stopwatch widget: what it holds is the stopwatch itself, kept here so a running
/// stopwatch is still running after a restart (<see cref="StopwatchRecord"/>), and so each widget is a
/// stopwatch of its own. How many laps it lists is the card's size, never stored.
/// </summary>
public sealed class StopwatchConfig : WidgetConfig, IHeaded
{
    /// <summary>[S-20160] [S-20290] What its title bar remembers: where it stands, whether and how it rolls up, its name as the user typed it.</summary>
    public HeadConfig Head { get; set; } = new();

    public StopwatchPhase Phase { get; set; }

    /// <summary>What it counted before its current run, in milliseconds.</summary>
    public long BankedMs { get; set; }

    /// <summary>While running, when its current run started (UTC). Null otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>Where each lap ended, from the start, in milliseconds, oldest first.</summary>
    public List<long> LapsMs { get; set; } = [];

    /// <summary>What it holds, as the rules read it.</summary>
    [JsonIgnore]
    public StopwatchRecord Record => new(Phase, BankedMs, StartedAt, LapsMs ?? []);

    /// <summary>Write <paramref name="record"/> back.</summary>
    public void Store(StopwatchRecord record)
    {
        Phase = record.Phase;
        BankedMs = record.BankedMs;
        StartedAt = record.StartedAt;
        LapsMs = [.. record.LapsMs];
    }

    /// <summary>
    /// A phase this build does not know, negative figures, too many laps or laps out of order (a hand
    /// edit) are put right, loudly; a running stopwatch with no start is paused where it was.
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>(RollUps.Repair(this, "stopwatch"));

        if (!Enum.IsDefined(Phase))
        {
            repairs.Add("Stopwatch had an unknown phase; reset");
            Store(StopwatchRecord.Of(StopwatchState.None, DateTimeOffset.UtcNow, TimeSpan.Zero));
            return repairs;
        }

        // The rules already read a damaged record safely; writing back what they read keeps the file honest.
        var now = DateTimeOffset.UtcNow;
        var read = StopwatchRecord.Of(Record.ToState(now, TimeSpan.Zero), now, TimeSpan.Zero);
        var lapsChanged = !read.LapsMs.SequenceEqual(LapsMs ?? []);

        if (read.Phase != Phase || lapsChanged || (Phase != StopwatchPhase.Running && read.BankedMs != BankedMs) || (Phase == StopwatchPhase.Running && StartedAt is null))
        {
            repairs.Add("Stopwatch state was damaged and has been repaired");
            Phase = read.Phase;
            LapsMs = [.. read.LapsMs];
            if (read.Phase != StopwatchPhase.Running)
            {
                BankedMs = read.BankedMs;
                StartedAt = null;
            }
        }

        return repairs;
    }

    public override WidgetConfig Clone() => new StopwatchConfig
    {
        Head = Head.Clone(),
        Phase = Phase,
        BankedMs = BankedMs,
        StartedAt = StartedAt,
        LapsMs = [.. LapsMs ?? []],
    };
}
