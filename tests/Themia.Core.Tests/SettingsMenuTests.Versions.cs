using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Versions;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20314] The General page's Versions tab.</summary>
public sealed partial class SettingsMenuTests
{
    private static readonly VersionEntry Next = new(null, null, null, [new(VersionNoteKind.Added, ["A new thing."]), new(VersionNoteKind.Fixed, ["A fix.", "Another."])]);
    private static readonly VersionEntry Third = new(new Version(1, 1, 0), new DateOnly(2026, 12, 9), null, [new(VersionNoteKind.Changed, ["A change."])]);
    private static readonly VersionEntry Second = new(new Version(1, 0, 1), new DateOnly(2026, 12, 7), "One sentence.", []);
    private static readonly VersionEntry First = new(new Version(1, 0, 0), new DateOnly(2026, 12, 6), "The first.", []);
    private static readonly VersionEntry Earlier = new(new Version(0, 15, 1), new DateOnly(2026, 8, 11), "An old one.", []);
    private static readonly VersionEntry Earliest = new(new Version(0, 1, 0), new DateOnly(2026, 4, 5), "The oldest.", []);

    [Fact]
    public void S20314_what_is_unreleased_and_this_version_stand_open_every_other_is_a_closed_card()
    {
        var lines = SettingsMenu.VersionLines([Next, Third, Second, First, Earlier, Earliest], "1.0.1+4c8da2a2d");

        Assert.Equal(
            ["versions/unreleased", "versions/1.0.1", "versions/1.1.0", "versions/1.0.0", "versions/earlier", "versions/0.15.1", "versions/0.1.0"],
            lines.Select(l => l.Key));
        var sections = SettingsPages.Sectioned(lines, null, SettingsMenu.Keys.Versions);
        Assert.Equal(
            ["Unreleased", "1.0.1 · This version · " + Second.DateText, null, "The earlier Themia app"],
            sections.Select(s => s.Heading));
        Assert.All(sections[2].Lines.Concat(sections[3].Lines), l => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(l)));
        Assert.Equal(("1.0.0", First.DateText), sections[2].Lines.OfType<SettingsSubmenu>().Where(s => s.Text == "1.0.0").Select(s => (s.Text, s.Value)).Single());
    }

    [Fact]
    public void S20314_an_entry_is_its_sentence_then_its_notes_under_their_kinds()
    {
        var lines = SettingsMenu.VersionLines([Next, Second], "1.0.1");

        var next = Assert.IsType<SettingsSubmenu>(lines[0]);
        Assert.Equal(
            ["versions/unreleased/added", "versions/unreleased/added/0", "versions/unreleased/fixed", "versions/unreleased/fixed/0", "versions/unreleased/fixed/1"],
            next.Lines.Select(l => l.Key));
        Assert.Equal([Str.Versions_Added.Text(), Str.Versions_Fixed.Text()], next.Lines.OfType<SettingsHeading>().Select(h => h.Text));
        Assert.Equal(["A new thing.", "A fix.", "Another."], next.Lines.OfType<SettingsNote>().Select(n => n.Text));
        Assert.Equal(["One sentence."], Assert.IsType<SettingsSubmenu>(lines[1]).Lines.OfType<SettingsNote>().Select(n => n.Text));
    }

    [Fact]
    public void S20314_a_release_has_no_unreleased_section_and_an_unknown_build_marks_none()
    {
        Assert.Equal("1.1.0 · This version · " + Third.DateText, Assert.IsType<SettingsSubmenu>(SettingsMenu.VersionLines([Third, Second], "1.1.0")[0]).Text);
        Assert.All(SettingsMenu.VersionLines([Third, Second], "dev").OfType<SettingsSubmenu>(), s => Assert.True(s.Card));
    }

    [Fact]
    public void S20314_the_tab_holds_every_version_the_build_ships()
    {
        var shown = SettingsMenu.Versions(new FakeHost()).Lines.OfType<SettingsSubmenu>().Select(s => s.Key);

        Assert.Equal(VersionNotes.All.Select(e => "versions/" + e.Id).Order(), shown.Order());
    }
}
