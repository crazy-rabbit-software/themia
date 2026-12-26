using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24560] [S-24561] The title bar's picker: when its menu has a search box, and what stands while its words are typed.</summary>
public sealed class HeadChoicesTests
{
    private static HeadChoice Pick(string name, string? group = null) => new(HeadChoiceKind.Choice, name, Group: group);

    private static readonly HeadChoice[] Lines =
    [
        Pick("Everything"),
        HeadChoice.Divider,
        new(HeadChoiceKind.Heading, "Work", Group: "Work"),
        Pick("Tasks", "Work"),
        Pick("Travel", "Work"),
        HeadChoice.Divider,
        new(HeadChoiceKind.Heading, "Home", Group: "Home"),
        new(HeadChoiceKind.Note, "Loading", Group: "Home"),
        HeadChoice.Divider,
        new(HeadChoiceKind.Make, "New list"),
    ];

    private static string[] Kept(string? query) => [.. HeadChoices.Kept(Lines, query).Select((kept, i) => (kept, i)).Where(p => p.kept).Select(p => Lines[p.i].Kind == HeadChoiceKind.Divider ? "-" : Lines[p.i].Text)];

    [Fact]
    public void S24561_only_a_long_list_of_choices_has_a_search_box()
    {
        Assert.False(HeadChoices.Searches(Lines));
        Assert.False(HeadChoices.Searches([.. Enumerable.Repeat(Pick("a"), HeadChoices.SearchFrom - 1), HeadChoice.Divider, Lines[^1]]));
        Assert.True(HeadChoices.Searches([.. Enumerable.Repeat(Pick("a"), HeadChoices.SearchFrom)]));
    }

    [Fact]
    public void S24561_the_words_keep_what_they_find_its_heading_and_the_way_to_make_a_new_one()
    {
        Assert.Equal(Lines.Length, Kept(" ").Length);
        Assert.Equal(["Work", "Travel", "-", "New list"], Kept("TRAV"));

        // An account's name finds its lists.
        Assert.Equal(["Work", "Tasks", "Travel", "-", "New list"], Kept("work"));
        Assert.Equal(["Everything", "-", "New list"], Kept("every"));
        Assert.Equal(["New list"], Kept("zzz"));
    }

    [Fact]
    public void S24561_enter_picks_the_first_choice_found_and_never_the_new_one()
    {
        Assert.Equal(4, HeadChoices.First(Lines, "trav"));
        Assert.Equal(0, HeadChoices.First(Lines, ""));
        Assert.Equal(-1, HeadChoices.First(Lines, "zzz"));
    }

    [Fact]
    public void S21723_a_document_s_age_is_said_as_everywhere()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000).ToLocalTime();
        var at = now.AddHours(-2);
        var lines = HeadChoices.Documents([new("a", "Plan", at.ToUnixTimeSeconds()), new("b", "Garden", 0)], "a", "Untitled", "New", static _ => { }, static () => { }, now);

        Assert.Equal([Themia.Sdk.Kit.KitText.Compact(Themia.Core.Localization.Strings.Current, at, now), null], lines.Take(2).Select(l => l.Detail));
    }
}
