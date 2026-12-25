using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-23731] The collector cannot see through a dispatcher timer: one that a view holds and whose Tick holds the view keeps both for good, stopped
/// or not (every folder and recent files widget of every view ever shown was kept that way). So a held timer is a <c>HeldTimer</c>, or its Tick is
/// taken off again in the same file by the name it was put on.
/// </summary>
public sealed partial class HeldTimerGuardTests
{
    /// <summary>What lives as long as the app, or lets go of the timer itself when it ran out.</summary>
    private static readonly HashSet<string> Allowed =
    [
        "src/Themia.App/Services/AppLayoutLauncher.cs:_limit",
        "src/Themia.App/Services/Focus/FocusSessionService.cs:_end",
        "src/Themia.App/Services/ScreenTimeService.cs:_timer",
    ];

    /// <summary>A field's Tick heard, and by what: a method's name, or nothing of a lambda.</summary>
    [GeneratedRegex(@"\b(_\w+)[?!]?\.Tick\s*\+=\s*(\w+)?")]
    private static partial Regex Hears();

    private static List<string> Offences(IReadOnlyDictionary<string, string> sources)
        => [.. sources.OrderBy(s => s.Key, StringComparer.Ordinal).SelectMany(s => Hears().Matches(s.Value)
            .Where(m => !Regex.IsMatch(s.Value, $@"\b{m.Groups[1].Value}[?!]?\.Tick\s*-=\s*{(m.Groups[2].Success ? m.Groups[2].Value : "$^")}\s*;"))
            .Select(m => $"{s.Key}:{m.Groups[1].Value}"))];

    [Fact]
    public void S23731_a_timer_a_field_holds_is_a_HeldTimer_or_its_tick_is_taken_off_again()
    {
        var root = RepoFiles.At("src");
        var sources = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "bin" or "obj" or "Tests" or "Fixtures"))
            .ToDictionary(f => Path.GetRelativePath(RepoFiles.Root, f).Replace('\\', '/'), File.ReadAllText);
        var offences = Offences(sources);

        Assert.True(offences.TrueForAll(Allowed.Contains), "hold a HeldTimer, not a dispatcher timer whose Tick is never taken off: " + string.Join(", ", offences.Except(Allowed)));
        Assert.True(Allowed.All(offences.Contains), "no longer an exception: " + string.Join(", ", Allowed.Except(offences)));
    }

    [Fact]
    public void S23731_the_guard_sees_a_lambda_and_a_method_never_taken_off()
    {
        var found = Offences(new Dictionary<string, string>
        {
            ["Lambda.cs"] = "_wait = queue.CreateTimer(); _wait.Tick += (_, _) => Render(); _wait?.Stop();",
            ["Method.cs"] = "_wait.Tick += OnWait; _other.Tick -= OnWait; _wait.Tick -= OnOther;",
            ["TakenOff.cs"] = "_wait.Tick += OnWait; void Detach() { _wait.Tick -= OnWait; }",
            ["Local.cs"] = "var once = queue.CreateTimer(); once.Tick += (_, _) => Render(); once.Start();",
        });
        Assert.Equal(["Lambda.cs:_wait", "Method.cs:_wait"], found);
    }
}
