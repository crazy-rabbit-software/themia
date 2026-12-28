using System.Xml.Linq;
using Themia.Core.Localization;
using Themia.Core.Versions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20200]..[S-20207] The version notes: the shipped CHANGELOG.md, its reader and the build's own entry.</summary>
public sealed class VersionNotesTests
{
    private const string Two = """
        # Changelog

        Words before the first version are for whoever edits the file.

        ## [Unreleased]

        ### Fixed

        - A fix that is told
          on two lines.

        ### Added

        - A new thing.

        ## [1.0.1] - 2026-12-07

        One sentence.

        ## [1.0.0] - 2026-12-06

        ### Removed

        - An old thing.
        - Another.
        """;

    [Fact]
    public void S20200_the_build_holds_the_repos_changelog_and_it_reads()
    {
        // Read throws with the line where the file is wrong; what the build holds is that same file.
        var file = VersionNotes.Read(File.ReadAllText(RepoFiles.At("CHANGELOG.md")));

        Assert.NotEmpty(VersionNotes.All);
        Assert.Equal(Told(file), Told(VersionNotes.All));
    }

    [Fact]
    public void S20201_versions_come_newest_first_with_their_notes_by_kind()
    {
        var entries = VersionNotes.Read(Two);

        Assert.Equal(["unreleased", "1.0.1", "1.0.0"], entries.Select(e => e.Id));
        Assert.True(entries[0].IsUnreleased);
        Assert.Null(entries[0].Date);
        Assert.Equal([VersionNoteKind.Added, VersionNoteKind.Fixed], entries[0].Groups.Select(g => g.Kind));
        Assert.Equal(["A fix that is told on two lines."], entries[0].Groups[1].Notes);
        Assert.Equal("One sentence.", entries[1].Title);
        Assert.Empty(entries[1].Groups);
        Assert.Equal(new DateOnly(2026, 12, 6), entries[2].Date);
        Assert.Equal(["An old thing.", "Another."], Assert.Single(entries[2].Groups).Notes);
        Assert.Equal(Told(entries), Told(VersionNotes.Read(Two.ReplaceLineEndings("\r\n"))));
    }

    [Theory]
    [InlineData("## [1.0.0] - 2026-12-06\n\nA.", 1)] // no title
    [InlineData("# C\n", 2)] // no version
    [InlineData("# C\n## [Unreleased]\n### Added\n- A.", 4)] // nothing released
    [InlineData("# C\n## 1.0.0 - 2026-12-06\nA.", 2)]
    [InlineData("# C\n## [1.0] - 2026-12-06\nA.", 2)]
    [InlineData("# C\n## [1.0.01] - 2026-12-06\nA.", 2)]
    [InlineData("# C\n## [1.0.99999999999] - 2026-12-06\nA.", 2)]
    [InlineData("# C\n## [1.0.0] - 2026-13-06\nA.", 2)]
    [InlineData("# C\n## [1.0.0]\nA.", 2)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\nA.\n## [Unreleased]", 4)]
    [InlineData("# C\n## [Unreleased]\n## [Unreleased]", 3)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\nA.\n## [1.0.1] - 2026-12-05\nB.", 4)] // the newer one under the older
    [InlineData("# C\n## [1.0.0] - 2026-12-06\nA.\n## [1.0.0] - 2026-12-06\nB.", 4)]
    [InlineData("# C\n## [1.0.1] - 2026-12-06\nA.\n## [1.0.0] - 2026-12-07\nB.", 4)] // the older one dated later
    [InlineData("# C\n## [1.0.0] - 2026-12-06", 2)] // says nothing
    [InlineData("# C\n## [1.0.0] - 2026-12-06\nA.\nB.", 4)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n- A.", 3)] // a note under no heading
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Security\n- A.", 3)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### 0\n- A.", 3)] // a kind's number is not its name
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n### Fixed\n- A.", 3)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n- A.\n### Added\n- B.", 5)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\nA.", 4)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n- A.\n  - B.", 5)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n-", 4)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n- **A.**", 4)]
    [InlineData("# C\n## [1.0.0] - 2026-12-06\n### Added\n- [A](https://themia.app).", 4)]
    public void S20202_a_file_of_another_shape_is_refused_with_its_line(string text, int line)
    {
        var error = Assert.Throws<FormatException>(() => VersionNotes.Read(text));

        Assert.StartsWith($"CHANGELOG.md, line {line}: ", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void S20202_an_unreleased_heading_with_nothing_under_it_is_no_entry()
        => Assert.Equal("1.0.0", Assert.Single(VersionNotes.Read("# C\n## [Unreleased]\n\n## [1.0.0] - 2026-12-06\nA.")).Id);

    [Theory]
    [InlineData("1.0.1", "1.0.1")]
    [InlineData("1.0.0+4c8da2a2d", "1.0.0")]
    [InlineData("1.0.2", null)]
    [InlineData("dev", null)]
    public void S20203_a_release_is_the_version_of_its_number(string build, string? own)
        => Assert.Equal(own, VersionNotes.CurrentOf([.. VersionNotes.Read(Two).Where(e => !e.IsUnreleased)], build)?.Id);

    [Theory]
    [InlineData("1.0.1")]
    [InlineData("1.0.0+4c8da2a2d")]
    [InlineData("1.0.2+4c8da2a2d")]
    public void S20203_a_build_with_unreleased_notes_is_those_notes(string build)
        => Assert.True(VersionNotes.CurrentOf(VersionNotes.Read(Two), build)!.IsUnreleased);

    [Fact]
    public void S20204_names_and_dates_are_the_interfaces_words()
    {
        var entries = VersionNotes.Read(Two);

        Assert.Equal(Str.Versions_Unreleased.Text(), entries[0].Name);
        Assert.Null(entries[0].DateText);
        Assert.Equal("1.0.1", entries[1].Name);
        Assert.Equal(LocaleFormat.Date(new DateOnly(2026, 12, 7), DateStyle.Long), entries[1].DateText);
    }

    [Fact]
    public void S20206_the_packages_version_has_its_notes()
    {
        // The version lives in the manifest alone ([S-1060]).
        XNamespace foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
        var packed = Version.Parse(XDocument.Load(RepoFiles.At("src", "Themia.App", "Package.appxmanifest")).Root!
            .Element(foundation + "Identity")!.Attribute("Version")!.Value).ToString(3);

        Assert.True(VersionNotes.All.Any(e => e.Id == packed), $"CHANGELOG.md has no '## [{packed}] - <date>', the version Package.appxmanifest names");
    }

    [Fact]
    public void S24697_the_package_is_named_after_its_major_version()
    {
        XNamespace foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
        XNamespace uap = "http://schemas.microsoft.com/appx/manifest/uap/windows10";
        var manifest = XDocument.Load(RepoFiles.At("src", "Themia.App", "Package.appxmanifest")).Root!;
        var name = $"Themia {Version.Parse(manifest.Element(foundation + "Identity")!.Attribute("Version")!.Value).Major}";

        Assert.Equal(name, manifest.Element(foundation + "Properties")!.Element(foundation + "DisplayName")!.Value);
        Assert.Equal(name, manifest.Descendants(uap + "VisualElements").Single().Attribute("DisplayName")!.Value);
    }

    [Fact]
    public void S20207_a_release_leaves_nothing_under_unreleased()
    {
        // Set by the release pipeline's test job ([S-1081]); anywhere else there is no tag to hold.
        var tag = Environment.GetEnvironmentVariable("GITHUB_REF_TYPE") == "tag" ? Environment.GetEnvironmentVariable("GITHUB_REF_NAME") : null;

        Assert.False(IsRelease(tag) && VersionNotes.All.Any(e => e.IsUnreleased), $"{tag} is a release: move CHANGELOG.md's Unreleased notes under its version");
    }

    [Theory]
    [InlineData("v1.0.2", true)]
    [InlineData("v1.0.2-rc.1", false)]
    [InlineData(null, false)]
    public void S20207_a_trial_tag_is_no_release(string? tag, bool release) => Assert.Equal(release, IsRelease(tag));

    private static bool IsRelease(string? tag) => tag is not null && tag.StartsWith('v') && Version.TryParse(tag[1..], out _);

    private static IEnumerable<string> Told(IEnumerable<VersionEntry> entries)
        => entries.SelectMany(e => new[] { $"{e.Id} {e.Date:O} {e.Title}" }.Concat(e.Groups.SelectMany(g => g.Notes.Select(n => $"{g.Kind}: {n}"))));
}
