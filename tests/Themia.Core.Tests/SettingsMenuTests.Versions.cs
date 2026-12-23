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
    public void S20314_every_version_is_a_card_newest_first_and_only_the_first_starts_open()
    {
        var lines = SettingsMenu.VersionLines([Next, Third, Second, First, Earlier, Earliest], "1.0.1+4c8da2a2d");

        var cards = lines.Cast<SettingsSubmenu>().ToList();
        Assert.Equal(["Unreleased", "1.1.0", "1.0.1", "1.0.0", "0.15.1", "0.1.0"], cards.Select(c => c.Text));
        Assert.All(cards, c => Assert.Equal(SettingsRowKind.Expander, SettingsRows.KindOf(c)));
        Assert.Equal([true, false, false, false, false, false], cards.Select(c => c.StartsOpen));
        Assert.Equal([null, Third.DateText, "This version · " + Second.DateText, First.DateText, Earlier.DateText, Earliest.DateText], cards.Select(c => c.Value));

        // One list: no version stands under a heading of its own.
        Assert.Null(Assert.Single(SettingsPages.Sectioned(lines, null, SettingsMenu.Keys.Versions)).Heading);
    }

    [Fact]
    public void S20683_a_version_is_its_points_and_nothing_else()
    {
        var lines = SettingsMenu.VersionLines([Next, Second], "1.0.1").Cast<SettingsSubmenu>().ToList();

        Assert.Equal(["A new thing.", "A fix.", "Another."], lines[0].Lines.Select(l => Assert.IsType<SettingsNote>(l)).Select(n => n.Text));
        Assert.All(lines.SelectMany(l => l.Lines), l => Assert.True(Assert.IsType<SettingsNote>(l).Bullet));
        Assert.Equal("One sentence.", Assert.IsType<SettingsNote>(Assert.Single(lines[1].Lines)).Text);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(9, 1)]
    [InlineData(31, 23)]
    public void S20683_past_eight_points_the_rest_folds_under_one_line(int points, int more)
    {
        var entry = Third with { Groups = [new(VersionNoteKind.Added, [.. Enumerable.Range(1, points).Select(i => $"Point {i}.")])] };
        var card = Assert.IsType<SettingsSubmenu>(Assert.Single(SettingsMenu.VersionLines([entry], "dev")));

        Assert.Equal(Enumerable.Range(1, 8).Select(i => $"Point {i}."), card.Lines.OfType<SettingsNote>().Select(n => n.Text));
        var rest = card.Lines.OfType<SettingsSubmenu>().SingleOrDefault();
        Assert.Equal(more == 0 ? null : $"and {more} more", rest?.Text);
        Assert.Equal(Enumerable.Range(9, more).Select(i => $"Point {i}."), rest?.Lines.Cast<SettingsNote>().Select(n => n.Text) ?? []);
    }

    [Fact]
    public void S20314_an_unknown_build_marks_none()
        => Assert.Equal([Third.DateText, Second.DateText], SettingsMenu.VersionLines([Third, Second], "dev").Cast<SettingsSubmenu>().Select(s => s.Value));

    [Fact]
    public void S20314_the_tab_holds_every_version_the_build_ships()
    {
        var shown = SettingsMenu.Versions(new FakeHost()).Lines.OfType<SettingsSubmenu>().Select(s => s.Key);

        Assert.Equal(VersionNotes.All.Select(e => "versions/" + e.Id).Order(), shown.Order());
    }
}
