using System.Globalization;

namespace Themia.Core.Shell;

/// <summary>[S-23863] What a copy that draws no more does next.</summary>
public enum FrozenStep
{
    /// <summary>Start again as it was.</summary>
    Again,

    /// <summary>Start again with every widget paused ([S-890]): it froze again right after a start.</summary>
    AgainPaused,

    /// <summary>End: even the paused copy froze, and a third start would do no better.</summary>
    End,
}

/// <summary>
/// [S-23863] A layout without end that reaches the UI framework's own frame ends its drawing for good: the process lives, no frame is ever
/// drawn again and nothing in it brings one back. The only way out is a new process. These are its rules: which start it is, told on the
/// command line (<c>--restarted &lt;the old copy's process id&gt; &lt;times in a row&gt;</c>), and when to stop trying. Pure.
/// </summary>
/// <param name="OldProcess">The copy to wait for: it still holds the state and the desktop until it has gone.</param>
/// <param name="Times">How many starts in a row came this way, this one included.</param>
public readonly record struct FrozenRestart(int OldProcess, int Times)
{
    public const string Flag = "--restarted";

    /// <summary>A copy that ran this long before it froze did not freeze because of its start: the count begins anew.</summary>
    public static readonly TimeSpan RanWell = TimeSpan.FromMinutes(10);

    /// <summary>This start is a paused one.</summary>
    public bool Paused => Times >= 2;

    /// <summary>What the command line says (the executable first), or null: no such start, or one that cannot be read.</summary>
    public static FrozenRestart? Parse(IReadOnlyList<string> commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        return commandLine.Count == 4 && commandLine[1] == Flag
            && int.TryParse(commandLine[2], NumberStyles.None, CultureInfo.InvariantCulture, out var old) && old > 0
            && int.TryParse(commandLine[3], NumberStyles.None, CultureInfo.InvariantCulture, out var times) && times is > 0 and < 10
            ? new FrozenRestart(old, times)
            : null;
    }

    /// <summary>What to do about a copy that came up as <paramref name="start"/> (null: any other start) and froze after <paramref name="ran"/>, and the count for the next start.</summary>
    public static (FrozenStep Step, int Times) Next(FrozenRestart? start, TimeSpan ran)
    {
        var times = 1 + (ran < RanWell ? start?.Times ?? 0 : 0);
        return (times switch { 1 => FrozenStep.Again, 2 => FrozenStep.AgainPaused, _ => FrozenStep.End }, times);
    }

    /// <summary>The next start's arguments.</summary>
    public static IReadOnlyList<string> Arguments(int oldProcess, int times)
        => [Flag, oldProcess.ToString(CultureInfo.InvariantCulture), times.ToString(CultureInfo.InvariantCulture)];
}
