using System.Text;
using System.Text.RegularExpressions;
using Themia.Core.Links;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-11905]..[S-11907] View links are declared in data: a kind's descriptor says what it publishes and
/// follows, its code names exactly those topics, and SPEC's topic table is the one these declarations make.
/// </summary>
public sealed partial class ViewLinksConformanceTests
{
    private const string TableStart = "<!-- view-links:table (made from the descriptors; ViewLinksConformanceTests) -->";
    private const string TableEnd = "<!-- /view-links:table -->";

    public static TheoryData<string> Widgets() => [.. ModuleRegistry.WidgetIds];

    [Theory]
    [MemberData(nameof(Widgets))]
    public void S11906_a_kinds_code_names_exactly_the_topics_its_descriptor_declares(string id)
    {
        var module = ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id);
        var descriptor = module.Descriptor;
        var folder = Path.Combine(RepoFiles.Src, "Widgets", module.GetType().Assembly.GetName().Name!); // a family's kinds share a project ([S-6901])
        Assert.True(Directory.Exists(folder), folder);

        var named = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsOutside(folder, file))
            .SelectMany(file => TopicUse().Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value))
            .Where(name => name != nameof(LinkTopics.All))
            .Select(name => Enum.Parse<LinkTopicId>(name))
            .Distinct()
            .Order()
            .ToList();

        // A family's project is its kinds' code together ([S-6901]): it names the topics they declare between them, and each
        // kind declares none its family's code does not name.
        var family = ModuleRegistry.Widgets.Where(m => m.GetType().Assembly == module.GetType().Assembly)
            .SelectMany(m => m.Descriptor.Links.Topics).Distinct().Order().ToList();
        Assert.Equal(family, named);
        Assert.Subset(named.ToHashSet(), descriptor.Links.Topics.ToHashSet());
    }

    [Fact]
    public void S11905_every_declared_topic_is_published_by_someone_or_followed_by_someone()
    {
        var all = ModuleRegistry.Widgets.Select(m => m.Descriptor).ToList();

        // A topic followed by a kind is published by some kind: nothing waits on a value no one sets
        // (the scene's links are a picture's stand-in, not a member).
        foreach (var topic in all.SelectMany(d => d.Links.Follows).Distinct())
        {
            Assert.True(all.Any(d => d.Links.Publishes.Contains(topic)), $"{topic} is followed but no kind publishes it");
        }
    }

    /// <summary>[S-24530] The widgets that name a day and take no part in the pointed day, and why.</summary>
    private static readonly Dictionary<string, string> NoDay = new(StringComparer.Ordinal)
    {
        ["Themia.Widget.AirFacts"] = "the air of now; a day is only a word in its sentence",
        ["Themia.Widget.Alarm"] = "an alarm is a time of the day; its next day is only a word",
        ["Themia.Widget.Folder"] = "a file's day is when it was changed, a word of its row",
        ["Themia.Widget.Notes"] = "a note's day is when it was written, a word of its row",
        ["Themia.Widget.Moon"] = "[S-24695] the moon of now",
        ["Themia.Widget.Sun"] = "[S-24695] the sun of now",
        ["Themia.Widget.WeatherNow"] = "[S-24695] the weather of now",
    };

    /// <summary>[S-24530] (owner, 2026-12-26) The widgets with days in them, whatever their code calls one.</summary>
    private static readonly string[] Days =
    [
        "calendar", "calendarStrip", "calendarDay", "calendarWeek", "meeting", "weatherForecast", "tasks", "habitTracker", "habitHistory", "screenTime", "date", "countdown",
    ];

    [Fact]
    public void S24530_every_widget_with_days_follows_the_day_pointed_at_or_says_why_not()
    {
        var missing = new List<string>();
        foreach (var project in ModuleRegistry.Widgets.GroupBy(m => m.GetType().Assembly.GetName().Name!, StringComparer.Ordinal))
        {
            var folder = Path.Combine(RepoFiles.Src, "Widgets", project.Key);
            var names = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => !IsOutside(folder, file) && !Path.GetRelativePath(folder, file).StartsWith("Preview", StringComparison.Ordinal))
                .Any(file => DayUse().IsMatch(File.ReadAllText(file)));
            var follows = project.Any(m => m.Descriptor.Links.Topics.Contains(LinkTopicId.HoveredDate));
            if (names && !follows && !NoDay.ContainsKey(project.Key))
            {
                missing.Add($"{project.Key} names a day and takes no part: follow HoveredDate, or say why not in NoDay");
            }

            if (NoDay.ContainsKey(project.Key) && (follows || !names))
            {
                missing.Add($"{project.Key} needs no reason in NoDay any more");
            }
        }

        missing.AddRange(Days.Where(id => !ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links.Topics.Contains(LinkTopicId.HoveredDate))
            .Select(id => $"{id} takes no part in the day pointed at"));
        Assert.Empty(missing);
    }

    [Fact]
    public void S24695_a_card_of_now_does_not_light_up_for_today()
    {
        string[] now = ["weatherNow", "rainNextHour", "sun", "sunrise", "sunset", "daylight", "moon", "moonrise", "nextFullMoon"];
        Assert.All(now, id => Assert.DoesNotContain(LinkTopicId.HoveredDate, ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links.Topics));
    }

    [Fact]
    public void S11907_specs_topic_table_is_the_one_the_descriptors_make()
    {
        var spec = File.ReadAllText(RepoFiles.At("docs", "spec", "surface.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        var start = spec.IndexOf(TableStart, StringComparison.Ordinal);
        var end = spec.IndexOf(TableEnd, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "docs/spec/surface.md has no view-links table markers");

        var shown = spec[(start + TableStart.Length)..end].Trim('\n');
        var made = Table();
        Assert.True(made == shown, "docs/spec/surface.md's view-links table is not the descriptors'; it should read:\n" + made);
    }

    /// <summary>The topic table: each topic, its value, its lifetime, who publishes it and who follows it.</summary>
    private static string Table()
    {
        var all = ModuleRegistry.Widgets.Select(m => m.Descriptor).OrderBy(d => d.Id.Value, StringComparer.Ordinal).ToList();
        var text = new StringBuilder();
        text.Append("| Topic | Lifetime | Published by | Followed by |\n");
        text.Append("|---|---|---|---|\n");
        foreach (var topic in LinkTopics.All)
        {
            var publishes = string.Join(", ", all.Where(d => d.Links.Publishes.Contains(topic.Id)).Select(d => $"`{d.Id.Value}`"));
            var follows = string.Join(", ", all.Where(d => d.Links.Follows.Contains(topic.Id)).Select(d => $"`{d.Id.Value}`"));
            text.Append($"| `{topic.Id}` | {topic.Lifetime} | {Or(publishes)} | {Or(follows)} |\n");
        }

        return text.ToString().TrimEnd('\n');
    }

    private static string Or(string kinds) => kinds.Length == 0 ? "none" : kinds;

    private static bool IsOutside(string folder, string file)
    {
        var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
        return relative.StartsWith("Tests/", StringComparison.Ordinal)
            || relative.StartsWith("obj/", StringComparison.Ordinal)
            || relative.StartsWith("bin/", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"\bDateOnly\b")]
    private static partial Regex DayUse();

    [GeneratedRegex(@"\bLinkTopics\.(\w+)")]
    private static partial Regex TopicUse();
}
