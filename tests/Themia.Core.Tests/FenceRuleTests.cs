using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25000]..[S-25004] A fence's further rules: by name, a shortcut's target, size and date, and how they count together.</summary>
public sealed class FenceRuleTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private const long Megabyte = 1024 * 1024;

    private static DesktopItem File(string name, long? size = null, int? created = null, int? changed = null)
        => new(Desk + name, name, DesktopItemKind.File) { Facts = new FenceFacts(size, created, changed, string.Empty) };

    private static DesktopItem Link(string name, string? target)
        => new(Desk + name + ".lnk", name, DesktopItemKind.Shortcut) { Facts = new FenceFacts(FenceFacts.None, 3, 3, target) };

    private static FenceRule Name(FenceRuleTest test, string text, bool not = false) => new() { Kind = FenceRuleKind.Name, Test = test, Text = text, Not = not };

    private static FenceRule Target(FenceRuleTest test, string text, bool not = false) => new() { Kind = FenceRuleKind.Target, Test = test, Text = text, Not = not };

    private static FenceRule Amount(FenceRuleKind kind, FenceRuleTest test, long amount, bool not = false) => new() { Kind = kind, Test = test, Amount = amount, Not = not };

    private static FenceRuleSet Set(params FenceRule[] more) => new() { More = [.. more] };

    private static bool Takes(FenceRule rule, DesktopItem item) => FenceRules.Matches(Set(rule), item);

    // ---- names ----------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(FenceRuleTest.Contains, "VOICE", "Invoice 12.pdf", true)]
    [InlineData(FenceRuleTest.Contains, "voices", "Invoice 12.pdf", false)]
    [InlineData(FenceRuleTest.StartsWith, "inv", "Invoice 12.pdf", true)]
    [InlineData(FenceRuleTest.StartsWith, "voice", "Invoice 12.pdf", false)]
    [InlineData(FenceRuleTest.EndsWith, ".PDF", "Invoice 12.pdf", true)]
    [InlineData(FenceRuleTest.EndsWith, "12", "Invoice 12.pdf", false)]
    [InlineData(FenceRuleTest.EndsWith, ".gz", "backup.2026.tar.gz", true)]
    [InlineData(FenceRuleTest.Contains, ".tar.", "backup.2026.tar.gz", true)]
    [InlineData(FenceRuleTest.Exactly, "makefile", "Makefile", true)]
    [InlineData(FenceRuleTest.Exactly, "Make", "Makefile", false)]
    [InlineData(FenceRuleTest.EndsWith, "STRA\u00DFE", "Lange Stra\u00DFe", true)]
    [InlineData(FenceRuleTest.StartsWith, "\u0420\u0410\u0411", "\u0440\u0430\u0431\u043E\u0442\u0430", true)]
    [InlineData(FenceRuleTest.StartsWith, "caf\u00E9", "Cafe\u0301 menu.txt", true)]
    [InlineData(FenceRuleTest.Contains, "U\u0308B", "\u00DCbung", true)]
    [InlineData(FenceRuleTest.Contains, "x", "half \uD83D x", true)]
    public void S25000_a_name_is_compared_as_the_desktop_shows_it_case_aside(FenceRuleTest test, string text, string name, bool matches)
    {
        Assert.Equal(matches, Takes(Name(test, text), File(name)));
        Assert.Equal(!matches, Takes(Name(test, text, not: true), File(name)));
    }

    [Fact]
    public void S25000_with_extensions_hidden_the_shown_name_counts_and_folders_and_shortcuts_have_names_too()
    {
        var hidden = new DesktopItem(Desk + "Plan.docx", "Plan", DesktopItemKind.File);
        Assert.True(Takes(Name(FenceRuleTest.Exactly, "plan"), hidden));
        Assert.False(Takes(Name(FenceRuleTest.EndsWith, ".docx"), hidden));

        // The type is the file's all the same.
        Assert.True(FenceRules.Matches(new FenceRuleSet { Extensions = [".docx"] }, hidden));

        Assert.True(Takes(Name(FenceRuleTest.StartsWith, "pl"), new DesktopItem(Desk + "Plans", "Plans", DesktopItemKind.Folder)));
        Assert.True(Takes(Name(FenceRuleTest.Exactly, "game"), Link("Game", null)));
    }

    [Fact]
    public void S25000_windows_own_icons_match_no_rule_turned_round_or_not()
    {
        var bin = new DesktopItem("::{645FF040-5081-101B-9F08-00AA002F954E}", "Recycle Bin", DesktopItemKind.ShellItem);
        Assert.False(Takes(Name(FenceRuleTest.Contains, "bin"), bin));
        Assert.False(Takes(Name(FenceRuleTest.Contains, "invoice", not: true), bin));
    }

    [Fact]
    public void S25000_a_rule_that_says_nothing_yet_does_not_count()
    {
        var empty = Set(FenceRules.New(FenceRuleKind.Name), FenceRules.New(FenceRuleKind.Target));
        Assert.False(empty.Any);
        Assert.False(FenceRules.Matches(empty, File("a.txt")));

        empty.Combine = FenceCombine.All;
        empty.Types = [FenceFileType.Documents];
        Assert.True(FenceRules.Matches(empty, File("a.txt")));
        Assert.Equal(1, FenceRules.Count(empty));
        Assert.All(Enum.GetValues<FenceRuleKind>(), kind => Assert.Contains(FenceRules.New(kind).Test, FenceRules.TestsOf(kind)));
    }

    // ---- targets --------------------------------------------------------------------------------------------------

    [Fact]
    public void S25002_a_shortcut_is_compared_by_what_it_points_to_and_nothing_else_has_a_target()
    {
        Assert.True(Takes(Target(FenceRuleTest.StartsWith, "STEAM://"), Link("Game", "steam://rungameid/440")));
        Assert.True(Takes(Target(FenceRuleTest.Contains, @"\office"), Link("Word", @"C:\Program Files\Microsoft Office\winword.exe")) is false);
        Assert.True(Takes(Target(FenceRuleTest.Contains, "winword"), Link("Word", @"C:\Program Files\Microsoft Office\WINWORD.EXE")));
        Assert.False(Takes(Target(FenceRuleTest.Contains, "a"), File("a.txt")));
        Assert.True(Takes(Target(FenceRuleTest.Contains, "a", not: true), File("a.txt")));

        // A shortcut that says nothing of its target has none; one that was not read is not known.
        Assert.False(Takes(Target(FenceRuleTest.Contains, "a"), Link("App", string.Empty)));
        Assert.Null(FenceRules.Judge(Set(Target(FenceRuleTest.Contains, "a")), Link("App", null)));
    }

    // ---- sizes ----------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(10 * Megabyte, false, false)]
    [InlineData((10 * Megabyte) + 1, true, false)]
    [InlineData((10 * Megabyte) - 1, false, true)]
    [InlineData(0, false, true)]
    public void S25000_a_size_is_larger_or_smaller_and_at_the_line_neither(long size, bool larger, bool smaller)
    {
        Assert.Equal(larger, Takes(Amount(FenceRuleKind.Size, FenceRuleTest.Larger, 10 * Megabyte), File("a.zip", size)));
        Assert.Equal(smaller, Takes(Amount(FenceRuleKind.Size, FenceRuleTest.Smaller, 10 * Megabyte), File("a.zip", size)));
    }

    [Fact]
    public void S25000_a_folder_and_a_shortcut_have_no_size()
    {
        var folder = new DesktopItem(Desk + "Photos", "Photos", DesktopItemKind.Folder) { Facts = new FenceFacts(FenceFacts.None, 1, 1, string.Empty) };
        foreach (var item in new[] { folder, Link("Game", "steam://x") })
        {
            Assert.False(Takes(Amount(FenceRuleKind.Size, FenceRuleTest.Larger, 1), item));
            Assert.False(Takes(Amount(FenceRuleKind.Size, FenceRuleTest.Smaller, 1), item));
        }
    }

    // ---- days -----------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(400, false)]
    public void S25003_newer_counts_today_as_its_first_day_and_older_is_every_other_day(int days, bool newer)
    {
        foreach (var kind in new[] { FenceRuleKind.Created, FenceRuleKind.Changed })
        {
            var item = kind == FenceRuleKind.Created ? File("a", created: days, changed: 1000) : File("a", created: 1000, changed: days);
            Assert.Equal(newer, Takes(Amount(kind, FenceRuleTest.Newer, 7), item));
            Assert.Equal(!newer, Takes(Amount(kind, FenceRuleTest.Older, 7), item));
        }
    }

    [Fact]
    public void S25003_days_are_the_calendars_whatever_the_clock_does()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("t", TimeSpan.FromHours(2), "t", "t");
        DateTime At(int day, int hour, int minute = 0) => new(2027, 1, day, hour, minute, 0, DateTimeKind.Utc);

        // 23:59 and 00:01 there are two days, two minutes apart.
        Assert.Equal(1, FenceRules.DaysAgo(At(1, 21, 59), At(1, 22, 1), zone));
        Assert.Equal(0, FenceRules.DaysAgo(At(1, 22, 1), At(2, 21, 59), zone));
        Assert.Equal(0, FenceRules.DaysAgo(At(1, 21, 59), At(1, 22, 1), TimeZoneInfo.Utc));

        // The clock was set back: made in the future is made today.
        Assert.Equal(0, FenceRules.DaysAgo(At(20, 0), At(1, 0), zone));
        Assert.Equal(30, FenceRules.DaysAgo(At(1, 12), At(31, 12), zone));
    }

    // ---- together -------------------------------------------------------------------------------------------------

    [Fact]
    public void S25004_one_rule_is_enough_or_all_have_to_match_with_the_file_types_as_one()
    {
        var rules = new FenceRuleSet
        {
            Types = [FenceFileType.Images, FenceFileType.Documents],
            Extensions = [".psd2"],
            NameContains = "north",
            More = [Amount(FenceRuleKind.Size, FenceRuleTest.Larger, Megabyte)],
        };
        Assert.Equal(3, FenceRules.Count(rules));

        Assert.True(FenceRules.Matches(rules, File("north.zip", 1)));
        Assert.True(FenceRules.Matches(rules, File("south.zip", 2 * Megabyte)));
        Assert.False(FenceRules.Matches(rules, File("south.zip", 1)));

        rules.Combine = FenceCombine.All;
        Assert.True(FenceRules.Matches(rules, File("north.png", 2 * Megabyte)));
        Assert.True(FenceRules.Matches(rules, File("north.psd2", 2 * Megabyte)));
        Assert.False(FenceRules.Matches(rules, File("north.zip", 2 * Megabyte)));
        Assert.False(FenceRules.Matches(rules, File("south.png", 2 * Megabyte)));
        Assert.False(FenceRules.Matches(rules, File("north.png", 1)));

        // Every rule of none is no rule; all items is all of them, whatever stands beside it.
        Assert.False(FenceRules.Matches(new FenceRuleSet { Combine = FenceCombine.All }, File("a.txt")));
        rules.Everything = true;
        Assert.True(FenceRules.Matches(rules, File("south.zip", 1)));
    }

    [Fact]
    public void S25001_what_is_not_known_is_neither_taken_nor_let_go_unless_another_rule_settles_it()
    {
        var unread = new DesktopItem(Desk + "a.zip", "a.zip", DesktopItemKind.File);
        var size = Amount(FenceRuleKind.Size, FenceRuleTest.Larger, 1);
        var rules = Set(size);

        Assert.Null(FenceRules.Judge(rules, unread));
        Assert.False(FenceRules.Matches(rules, unread));
        Assert.True(FenceRules.Takes(FenceSource.Desktop, rules, unread));
        Assert.Null(FenceRules.Judge(Set(Amount(FenceRuleKind.Size, FenceRuleTest.Larger, 1, not: true)), unread));

        rules.Types = [FenceFileType.Archives];
        Assert.True(FenceRules.Judge(rules, unread));
        rules.Types = [FenceFileType.Images];
        Assert.Null(FenceRules.Judge(rules, unread));
        rules.Combine = FenceCombine.All;
        Assert.False(FenceRules.Judge(rules, unread));
        Assert.False(FenceRules.Takes(FenceSource.Desktop, rules, unread));
    }

    [Fact]
    public void S25001_the_desktop_is_read_closer_only_where_a_rule_asks_for_it()
    {
        Assert.False(FenceRules.AskFacts(new FenceRuleSet { Types = [FenceFileType.Images], NameContains = "x" }));
        Assert.False(FenceRules.AskFacts(Set(Name(FenceRuleTest.EndsWith, "x"), FenceRules.New(FenceRuleKind.Target))));
        Assert.True(FenceRules.AskFacts(Set(FenceRules.New(FenceRuleKind.Size))));
        Assert.False(FenceRules.AskDays(Set(FenceRules.New(FenceRuleKind.Size))));
        Assert.True(FenceRules.AskDays(Set(FenceRules.New(FenceRuleKind.Created))));
    }

    [Fact]
    public void S25000_a_search_looks_by_types_and_names_alone()
    {
        var now = new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var rules = new FenceRuleSet { Types = [FenceFileType.Documents], Combine = FenceCombine.All, More = [Name(FenceRuleTest.StartsWith, "z")] };
        Assert.True(FenceSearch.Matches(rules, new FenceQuery(), new FoundFile(Desk + "a.txt", "a.txt", IsFolder: false, now), now));
    }

    // ---- stored ---------------------------------------------------------------------------------------------------

    [Fact]
    public void S25000_rules_stored_before_load_unchanged_and_the_new_ones_come_back_whole()
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var old = JsonSerializer.Deserialize<FenceRuleSet>("""{"types":["Images"],"extensions":[".psd"],"nameContains":"invoice","everything":false}""", web)!;
        Assert.Empty(FenceRules.Repair(old));
        Assert.Equal((FenceCombine.Any, 0, 0), (old.Combine, old.Place, old.More.Count));
        Assert.True(FenceRules.Matches(old, File("invoice.txt")));

        var full = Set(Name(FenceRuleTest.Exactly, "a", not: true), Amount(FenceRuleKind.Size, FenceRuleTest.Smaller, 12));
        (full.Combine, full.Place) = (FenceCombine.All, 3);
        var back = JsonSerializer.Deserialize<FenceRuleSet>(JsonSerializer.Serialize(full, web), web)!;
        Assert.Empty(FenceRules.Repair(back));
        Assert.Equal(FenceRules.Stamp(full), FenceRules.Stamp(back));
        Assert.Equal(FenceRules.Stamp(full), FenceRules.Stamp(full.Clone()));
        Assert.NotSame(full.More[0], full.Clone().More[0]);
        back.More[1].Amount = 13;
        Assert.NotEqual(FenceRules.Stamp(full), FenceRules.Stamp(back));
    }

    [Fact]
    public void S25000_hand_edited_rules_are_made_whole_and_said()
    {
        var rules = new FenceRuleSet
        {
            Combine = (FenceCombine)7,
            Place = -2,
            More =
            [
                null!,
                new FenceRule { Kind = (FenceRuleKind)40 },
                new FenceRule { Kind = FenceRuleKind.Size, Test = FenceRuleTest.Contains, Amount = -5 },
                new FenceRule { Kind = FenceRuleKind.Created, Test = FenceRuleTest.Older, Amount = long.MaxValue },
                new FenceRule { Kind = FenceRuleKind.Name, Text = "  a\nb " + new string('x', 300) },
                .. Enumerable.Range(0, 30).Select(_ => FenceRules.New(FenceRuleKind.Changed)),
            ],
        };

        Assert.NotEmpty(FenceRules.Repair(rules));
        Assert.Equal((FenceCombine.Any, 0, FenceRules.MaxMore), (rules.Combine, rules.Place, rules.More.Count));
        Assert.Equal((FenceRuleTest.Larger, 1L), (rules.More[0].Test, rules.More[0].Amount));
        Assert.Equal(FenceRules.MaxDays, rules.More[1].Amount);
        Assert.StartsWith("ab", rules.More[2].Text, StringComparison.Ordinal);
        Assert.Equal(FenceRules.MaxText, rules.More[2].Text.Length);
        Assert.Empty(FenceRules.Repair(rules));

        var none = new FenceRuleSet { More = null! };
        FenceRules.Repair(none);
        Assert.Empty(none.More);
    }
}
