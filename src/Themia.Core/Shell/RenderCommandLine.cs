using Themia.Core.Model;

namespace Themia.Core.Shell;

/// <summary>[S-69] Which of the two verbs a render command is run with.</summary>
public enum RenderVerb
{
    /// <summary><c>--render &lt;name&gt;</c>: draws to files (PNGs, JSON) and exits.</summary>
    Render,

    /// <summary><c>--check &lt;name&gt;</c>: runs a check, prints and writes its lines, and exits with its verdict.</summary>
    Check,
}

/// <summary>[S-69] A render command as asked for: its verb, its name and the arguments after the name.</summary>
/// <param name="Verb">Render or check.</param>
/// <param name="Name">The command's name (empty when none was given).</param>
/// <param name="Args">Every argument after the name, in order.</param>
public sealed record RenderInvocation(RenderVerb Verb, string Name, IReadOnlyList<string> Args);

/// <summary>
/// [S-69] The one command surface of the renders and checks: <c>Themia.exe --render &lt;name&gt; …</c> and
/// <c>Themia.exe --check &lt;name&gt; …</c>, as the first argument only ([S-68]). Parses a start's command line into a
/// <see cref="RenderInvocation"/>, reads its options, and holds the exit codes every command ends with. Pure.
/// </summary>
public static class RenderCommandLine
{
    /// <summary>The verb of the renders.</summary>
    public const string RenderFlag = "--render";

    /// <summary>The verb of the checks.</summary>
    public const string CheckFlag = "--check";

    /// <summary>A render drawn, a check passed.</summary>
    public const int Passed = 0;

    /// <summary>A check found failures, or a render could not draw what it was asked for.</summary>
    public const int Failed = 1;

    /// <summary>The command threw: no verdict.</summary>
    public const int Crashed = 2;

    /// <summary>[S-14340] A batch that a job ran past its timeout: it ended there, the jobs after it not begun.</summary>
    public const int BatchTimedOut = 3;

    /// <summary>[S-14340] A batch that came to its end with at least one job failed; the others' pictures are written (4 and 5 are the showcase's own).</summary>
    public const int BatchFailed = 6;

    /// <summary>The command line was wrong (an unknown name, a missing argument): nothing ran (BSD's EX_USAGE).</summary>
    public const int UsageError = 64;

    /// <summary>The two verbs, the flags <see cref="StartArguments"/> knows as renders.</summary>
    public static IReadOnlyList<string> Flags { get; } = [RenderFlag, CheckFlag];

    /// <summary>
    /// The render command <paramref name="commandLine"/> (the executable first) asks for, or null when its first argument
    /// is no verb. A verb with no name parses with an empty <see cref="RenderInvocation.Name"/>.
    /// </summary>
    public static RenderInvocation? Parse(IReadOnlyList<string> commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        if (commandLine.Count < 2)
        {
            return null;
        }

        RenderVerb? verb = commandLine[1] switch
        {
            RenderFlag => RenderVerb.Render,
            CheckFlag => RenderVerb.Check,
            _ => null,
        };

        if (verb is not { } known)
        {
            return null;
        }

        var name = commandLine.Count > 2 ? commandLine[2] : string.Empty;
        return new RenderInvocation(known, name, [.. commandLine.Skip(3)]);
    }

    /// <summary>The value after the option <paramref name="name"/> in <paramref name="args"/>, or null when it is absent or last.</summary>
    public static string? Option(IReadOnlyList<string> args, string name)
    {
        ArgumentNullException.ThrowIfNull(args);
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.Ordinal))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    /// <summary>Whether the switch <paramref name="name"/> is among <paramref name="args"/>.</summary>
    public static bool Has(IReadOnlyList<string> args, string name)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args.Contains(name, StringComparer.Ordinal);
    }

    /// <summary>
    /// [S-1917] Why <paramref name="args"/> are refused for the option <paramref name="name"/>, or null when it is absent or its
    /// value is one it <paramref name="reads"/>: a picture never claims a look it does not have. <paramref name="takes"/> says what it takes.
    /// </summary>
    public static string? Refusal(IReadOnlyList<string> args, string name, Func<string, bool> reads, string takes)
    {
        ArgumentNullException.ThrowIfNull(reads);
        return !Has(args, name) ? null
            : Option(args, name) is not { } value ? $"{name} has no value (takes {takes})"
            : reads(value) ? null
            : $"{name} cannot be '{value}' (takes {takes})";
    }

    /// <summary>
    /// [S-1917] Why <paramref name="asked"/> is refused as a <paramref name="what"/> (a state, a style) of <paramref name="kind"/>,
    /// naming those it <paramref name="has"/>; null when it is one of them.
    /// </summary>
    public static string? Unlisted(string kind, string what, string asked, IReadOnlyList<string> has, StringComparer comparer)
    {
        ArgumentNullException.ThrowIfNull(has);
        return has.Contains(asked, comparer) ? null
            : $"{kind} has no {what} '{asked}' (has: {(has.Count == 0 ? "none" : string.Join(", ", has))})";
    }

    /// <summary>
    /// The application theme a render command asks for with <c>--theme light|dark</c> (it can only be chosen before the
    /// resources load), or null: no render command, no option, or another word.
    /// </summary>
    public static AppTheme? Theme(IReadOnlyList<string> commandLine) => ThemeIn(commandLine, "--theme");

    /// <summary>
    /// [S-24779] Windows' app mode a render stands on with <c>--windows-theme light|dark</c>, where it is another than Themia's own
    /// theme (<c>--theme</c>): the user's may differ, and what is drawn must not mix the two. Null: Windows' is Themia's.
    /// </summary>
    public static AppTheme? WindowsTheme(IReadOnlyList<string> commandLine) => ThemeIn(commandLine, "--windows-theme");

    private static AppTheme? ThemeIn(IReadOnlyList<string> commandLine, string option)
        => Parse(commandLine) is { } invocation
            ? Option(invocation.Args, option)?.ToLowerInvariant() switch
            {
                "light" => AppTheme.Light,
                "dark" => AppTheme.Dark,
                _ => null,
            }
            : null;

    /// <summary>The command line a command is run with, as its usage and the list say it.</summary>
    public static string Line(RenderVerb verb, string name, string usage)
        => $"Themia.exe {(verb == RenderVerb.Render ? RenderFlag : CheckFlag)} {name} {usage}".TrimEnd();

    /// <summary>A check's exit code: <see cref="Crashed"/> when it threw, <see cref="Failed"/> on any failure, else <see cref="Passed"/>.</summary>
    public static int Verdict(int failures, bool crashed) => crashed ? Crashed : failures > 0 ? Failed : Passed;

    /// <summary>
    /// [S-69] The exit code of a command that ran: <see cref="Crashed"/> when the UI thread threw something nobody caught
    /// while it ran (a layout cycle is one), whatever the command made of its own run; else the command's own. The app
    /// keeps its desktop alive over such a throw, so a render would otherwise draw a half-laid card and call it drawn.
    /// </summary>
    public static int Outcome(int code, int unhandled) => unhandled > 0 && code is Passed or Failed or BatchFailed ? Crashed : code;
}
