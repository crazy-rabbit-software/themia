using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24269] The Data section promises that Themia sends nothing to Lometics. This keeps the promise true: an address of ours
/// in the source is a page the user opens, each named here, and never one Themia asks by itself.
/// </summary>
public sealed partial class DataNoteTests
{
    /// <summary>Where an address of ours may stand, and why it is no request.</summary>
    private static readonly string[] Allowed =
    [
        "Themia.App/Services/Net/GuardedHttp.cs", // the name Themia gives itself to other services (its User-Agent)
        "Themia.Core/Settings/AboutLinks.cs", // the privacy policy, opened by its button
        "Themia.Core/Settings/SettingsMenu.About.cs", // lometics.com, opened by its button
        "Themia.Core/Settings/UninstallPlan.cs", // the goodbye survey, opened in the browser after an uninstall
    ];

    [GeneratedRegex(@"https?://[^\s""]*(themia\.app|lometics\.com|nathaniel-walser\.com)|(?i:telemetrydeck|google-analytics|applicationinsights|sentry\.io)")]
    private static partial Regex Ours();

    [Fact]
    public void S24269_no_request_goes_to_an_address_of_ours()
    {
        var src = Path.Combine(RepoFiles.Root, "src");
        var found = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(src, file).Replace('\\', '/'))
            .Where(file => !file.Contains("/Tests/", StringComparison.Ordinal) && !file.Contains("/obj/", StringComparison.Ordinal))
            .Where(file => Ours().IsMatch(File.ReadAllText(Path.Combine(src, file))))
            .Order(StringComparer.Ordinal);

        Assert.Equal(Allowed, found);
    }

    [Fact]
    public void S24269_the_note_says_both_halves()
    {
        var note = Str.SettingsMenu_DataLocal.Text();
        Assert.Contains("never sends any data to us", note, StringComparison.Ordinal);
        Assert.Contains("ask those services directly", note, StringComparison.Ordinal);
    }
}
