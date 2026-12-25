using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-23846] The second of two quick taps is no Tapped: WinUI raises DoubleTapped in its place, so an on/off control that hears Tapped alone (Windows' own
/// toggle switch does) misses every other quick click. Each goes through <c>Taps.Each</c>, or hears both.
/// </summary>
public sealed partial class TapGuardTests
{
    /// <summary>Where a tap turns something on or off without being a Button.</summary>
    private static readonly string[] Switches =
    [
        "src/Themia.Sdk.WinUI/Bases/Items/ItemView.Slider.cs",
        "src/Themia.Sdk.WinUI/Kit/Family/ToolLine.cs",
        "src/Themia.Sdk.WinUI/Kit/KitList.Checked.cs",
        "src/Widgets/Themia.Widget.HabitHistory/HabitHistoryView.cs",
        "src/Widgets/Themia.Widget.HabitTracker/HabitChecks.cs",
    ];

    [GeneratedRegex(@"(?<!Right|Double)Tapped \+=")]
    private static partial Regex Tapped();

    [Fact]
    public void S23846_a_tap_that_switches_hears_the_second_of_two_quick_ones()
    {
        foreach (var file in Switches)
        {
            var code = File.ReadAllText(RepoFiles.At(file));
            Assert.True(
                code.Contains("Taps.Each(", StringComparison.Ordinal) ? !Tapped().IsMatch(code) : Regex.IsMatch(code, @"\.Tapped \+=") && Regex.IsMatch(code, @"\.DoubleTapped \+= \w+;"),
                $"{file} hears Tapped alone");
        }
    }

    [Fact]
    public void S23846_windows_toggle_switch_is_made_to_count_every_tap()
    {
        var root = RepoFiles.At("src");
        var made = 0;
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "bin" or "obj" or "Tests")))
        {
            var code = File.ReadAllText(file);
            var switches = Regex.Count(code, @"new ToggleSwitch\b");
            made += switches;
            Assert.True(switches <= Regex.Count(code, @"Taps\.Each\(toggle\)"), $"{file} makes a ToggleSwitch without Taps.Each");
        }

        Assert.True(made >= 3, $"only {made} toggle switches found");
    }
}
