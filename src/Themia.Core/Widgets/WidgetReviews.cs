using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Diagnostics;
using Themia.Core.Storage;
using Themia.Core.Settings;

namespace Themia.Core.Widgets;

/// <summary>[S-17240] The owner's verdict on a widget: Unreviewed until he sets one.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReviewVerdict>))]
public enum ReviewVerdict
{
    Unreviewed,
    Good,
    Polish,
    NeedsWork,
    Rethink,
}

/// <summary>[S-17240] How soon a widget's notes should be worked on.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReviewPriority>))]
public enum ReviewPriority
{
    Normal,
    Low,
    High,
}

/// <summary>[S-17242] What becomes of one of a widget's styles or settings: kept as it is, refined, or removed.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReviewItemVerdict>))]
public enum ReviewItemVerdict
{
    Keep,
    Refine,
    Remove,
}

/// <summary>[S-17241] The ready-made comments, ticked in the review panel; each its group and its words (<see cref="WidgetReviews.Words"/>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReviewTag>))]
public enum ReviewTag
{
    ImproveDesign,
    SimplifyDesign,
    ImproveSpacing,
    ImproveAlignment,
    TextTooSmall,
    TextTooBig,
    BetterIcons,
    BetterColours,
    TooDense,
    TooEmpty,
    LightThemeOff,
    DarkThemeOff,
    GlassOff,
    MatchWindows,
    ImproveSizing,
    ImproveInteraction,
    AddAnimation,
    BetterSample,
    BetterEmptyState,
    FixBug,
    TooSlow,
    AddStyle,
    FewerSettings,
    MoreSettings,
    RenameWidget,
    MergeWidget,
    SplitWidget,
    RemoveWidget,
}

/// <summary>[S-17242] One style or setting of a widget and what becomes of it; only those not simply kept are stored.</summary>
public sealed record ReviewItem
{
    /// <summary>The style's wire name, or the setting line's key.</summary>
    public required string Key { get; init; }

    /// <summary>Its words as the panel showed them (English), for reading the file.</summary>
    public string? Text { get; init; }

    public ReviewItemVerdict Verdict { get; init; }

    public string? Note { get; init; }
}

/// <summary>[S-17240] The owner's review of one widget kind.</summary>
public sealed record WidgetReview
{
    /// <summary>The kind's id (<c>clock</c>).</summary>
    public required string Kind { get; init; }

    /// <summary>Its English name, for reading the file.</summary>
    public string? Name { get; init; }

    public ReviewVerdict Verdict { get; init; }

    public ReviewPriority Priority { get; init; }

    public IReadOnlyList<ReviewTag> Tags { get; init; } = [];

    public string? Comment { get; init; }

    public IReadOnlyList<ReviewItem> Styles { get; init; } = [];

    /// <summary>[S-17242] Styles asked for, each in the owner's words.</summary>
    public IReadOnlyList<string> AddStyles { get; init; } = [];

    public IReadOnlyList<ReviewItem> Settings { get; init; } = [];

    /// <summary>[S-17242] Settings asked for, each in the owner's words.</summary>
    public IReadOnlyList<string> AddSettings { get; init; } = [];

    /// <summary>[S-17243] Set by Claude when the notes are worked through; any change of the owner's clears it.</summary>
    public string? Handled { get; init; }

    public DateTimeOffset Updated { get; init; }

    /// <summary>Whether it says nothing: no verdict, tag, word, style or setting (it is then not stored).</summary>
    [JsonIgnore]
    public bool IsEmpty => Verdict == ReviewVerdict.Unreviewed && Priority == ReviewPriority.Normal && Tags.Count == 0
        && string.IsNullOrWhiteSpace(Comment) && Styles.Count == 0 && AddStyles.Count == 0 && Settings.Count == 0 && AddSettings.Count == 0;
}

/// <summary>[S-17240] The review file: every widget reviewed, by kind.</summary>
public sealed record WidgetReviewBook
{
    /// <summary>What the file is, for whoever opens it.</summary>
    public string About { get; init; } = WidgetReviews.About;

    public IReadOnlyDictionary<string, WidgetReview> Widgets { get; init; } = new SortedDictionary<string, WidgetReview>(StringComparer.Ordinal);
}

/// <summary>
/// [S-17240]..[S-17244] The owner's widget review (owner, 2026-12-06: "i want to review every widget we have in themia now ...
/// per widget to add a comment for you, to have a few premade comments ... remove a style or refine it ... which [settings] to
/// remove and also ... add another one ... mark widgets that need work in general"): notes per widget kind in one file in the
/// repo the Debug build was made from (<c>review/widgets.json</c>, git-ignored, with <c>review/widgets.md</c> beside it, the
/// same read as a list), written by the gallery's review panel and read by Claude. Nothing of the app reads it.
/// </summary>
public static class WidgetReviews
{
    private const string Scope = "widget-review";

    /// <summary>The review's folder, from the repo's root.</summary>
    public const string Folder = "review";

    public const string FileName = "widgets.json";

    public const string DigestName = "widgets.md";

    internal const string About = "The owner's widget review, written by the widget gallery's review panel (Debug builds). Claude reads it, works through it and sets \"handled\".";

    /// <summary>[S-17241] The ready-made comments in their groups, in the panel's order.</summary>
    public static IReadOnlyList<(string Group, IReadOnlyList<ReviewTag> Tags)> Groups { get; } =
    [
        ("Look", [ReviewTag.ImproveDesign, ReviewTag.SimplifyDesign, ReviewTag.ImproveSpacing, ReviewTag.ImproveAlignment, ReviewTag.TextTooSmall,
            ReviewTag.TextTooBig, ReviewTag.BetterIcons, ReviewTag.BetterColours, ReviewTag.TooDense, ReviewTag.TooEmpty, ReviewTag.LightThemeOff,
            ReviewTag.DarkThemeOff, ReviewTag.GlassOff, ReviewTag.MatchWindows]),
        ("Behaviour", [ReviewTag.ImproveSizing, ReviewTag.ImproveInteraction, ReviewTag.AddAnimation, ReviewTag.BetterSample,
            ReviewTag.BetterEmptyState, ReviewTag.FixBug, ReviewTag.TooSlow]),
        ("Scope", [ReviewTag.AddStyle, ReviewTag.FewerSettings, ReviewTag.MoreSettings, ReviewTag.RenameWidget, ReviewTag.MergeWidget,
            ReviewTag.SplitWidget, ReviewTag.RemoveWidget]),
    ];

    /// <summary>[S-17241] A ready-made comment's words (English: the panel is the owner's, never translated).</summary>
    public static string Words(ReviewTag tag) => tag switch
    {
        ReviewTag.ImproveDesign => "Improve the design",
        ReviewTag.SimplifyDesign => "Simplify it",
        ReviewTag.ImproveSpacing => "Fix the spacing",
        ReviewTag.ImproveAlignment => "Fix the alignment",
        ReviewTag.TextTooSmall => "Text too small",
        ReviewTag.TextTooBig => "Text too big",
        ReviewTag.BetterIcons => "Better icons",
        ReviewTag.BetterColours => "Better colours",
        ReviewTag.TooDense => "Too crowded",
        ReviewTag.TooEmpty => "Too empty",
        ReviewTag.LightThemeOff => "Light theme looks off",
        ReviewTag.DarkThemeOff => "Dark theme looks off",
        ReviewTag.GlassOff => "Liquid glass looks off",
        ReviewTag.MatchWindows => "Closer to Windows 11",
        ReviewTag.ImproveSizing => "Sizes and resizing",
        ReviewTag.ImproveInteraction => "Hover, click and keys",
        ReviewTag.AddAnimation => "Add animation",
        ReviewTag.BetterSample => "Better sample data",
        ReviewTag.BetterEmptyState => "Better empty or error state",
        ReviewTag.FixBug => "Something is broken",
        ReviewTag.TooSlow => "Slow or heavy",
        ReviewTag.AddStyle => "Add a style",
        ReviewTag.FewerSettings => "Fewer settings",
        ReviewTag.MoreSettings => "More settings",
        ReviewTag.RenameWidget => "Rename the widget",
        ReviewTag.MergeWidget => "Merge with another widget",
        ReviewTag.SplitWidget => "Split into several widgets",
        ReviewTag.RemoveWidget => "Remove the widget",
        _ => tag.ToString(),
    };

    /// <summary>[S-17240] A verdict's words.</summary>
    public static string Words(ReviewVerdict verdict) => verdict switch
    {
        ReviewVerdict.Unreviewed => "Not reviewed",
        ReviewVerdict.Good => "Good",
        ReviewVerdict.Polish => "Polish",
        ReviewVerdict.NeedsWork => "Needs work",
        ReviewVerdict.Rethink => "Rethink",
        _ => verdict.ToString(),
    };

    public static string Words(ReviewPriority priority) => priority switch
    {
        ReviewPriority.Low => "Low",
        ReviewPriority.High => "High",
        _ => "Normal",
    };

    public static string Words(ReviewItemVerdict verdict) => verdict switch
    {
        ReviewItemVerdict.Refine => "Refine",
        ReviewItemVerdict.Remove => "Remove",
        _ => "Keep",
    };

    /// <summary>
    /// [S-17242] A review tidied for storing: items kept with no note dropped, added styles and settings trimmed and without
    /// blanks or repeats, the tags in their order once each, an empty comment none.
    /// </summary>
    public static WidgetReview Tidy(WidgetReview review)
    {
        ArgumentNullException.ThrowIfNull(review);
        static IReadOnlyList<ReviewItem> Items(IEnumerable<ReviewItem> items)
            => [.. items.Select(i => i with { Note = Blank(i.Note) })
                .Where(i => i.Verdict != ReviewItemVerdict.Keep || i.Note is not null)
                .GroupBy(i => i.Key, StringComparer.Ordinal).Select(g => g.Last())];
        static IReadOnlyList<string> Asked(IEnumerable<string> asked)
            => [.. asked.Select(a => a?.Trim() ?? string.Empty).Where(a => a.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];

        return review with
        {
            Tags = [.. review.Tags.Distinct().Order()],
            Comment = Blank(review.Comment),
            Styles = Items(review.Styles),
            Settings = Items(review.Settings),
            AddStyles = Asked(review.AddStyles),
            AddSettings = Asked(review.AddSettings),
        };
    }

    /// <summary>
    /// [S-17243] The book with <paramref name="review"/> set for its kind (tidied, stamped <paramref name="now"/>, no longer
    /// handled: the owner changed it); a review that says nothing is removed.
    /// </summary>
    public static WidgetReviewBook Set(WidgetReviewBook book, WidgetReview review, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(review);
        var tidy = Tidy(review) with { Handled = null, Updated = now };
        var widgets = new SortedDictionary<string, WidgetReview>(book.Widgets.ToDictionary(), StringComparer.Ordinal);
        if (tidy.IsEmpty)
        {
            widgets.Remove(tidy.Kind);
        }
        else
        {
            widgets[tidy.Kind] = tidy;
        }

        return book with { Widgets = widgets };
    }

    /// <summary>[S-17244] How many widgets have each verdict (Unreviewed: reviewed with notes but no verdict).</summary>
    public static IReadOnlyDictionary<ReviewVerdict, int> Counts(WidgetReviewBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return book.Widgets.Values.GroupBy(r => r.Verdict).ToDictionary(g => g.Key, g => g.Count());
    }

    public static string Write(WidgetReviewBook book) => JsonSerializer.Serialize(book, WidgetReviewJson.Default.WidgetReviewBook).ReplaceLineEndings("\n") + "\n";

    /// <summary>[S-17240] A review file read; an empty book where there is none, null where it is not one (logged: the panel then refuses to write over it).</summary>
    public static WidgetReviewBook? Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new WidgetReviewBook();
        }

        try
        {
            var book = JsonSerializer.Deserialize(text, WidgetReviewJson.Default.WidgetReviewBook) ?? new WidgetReviewBook();
            var widgets = new SortedDictionary<string, WidgetReview>(StringComparer.Ordinal);
            foreach (var (kind, review) in book.Widgets)
            {
                if (review is not null)
                {
                    widgets[kind] = review with { Kind = kind };
                }
            }

            return book with { Widgets = widgets };
        }
        catch (JsonException ex)
        {
            Log.Error(Scope, "the widget review file is not a review; it is left as it is", ex);
            return null;
        }
    }

    /// <summary>[S-17240] The file read from <paramref name="folder"/>; an empty book where there is none, null where it cannot be read.</summary>
    public static WidgetReviewBook? Load(string folder)
    {
        var path = Path.Combine(folder, FileName);
        try
        {
            return File.Exists(path) ? Read(File.ReadAllText(path)) : new WidgetReviewBook();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error(Scope, "the widget review file could not be read", ex);
            return null;
        }
    }

    /// <summary>[S-17240] The book written into <paramref name="folder"/>, the file and its list, each atomically; false where it could not be (logged).</summary>
    public static bool Save(string folder, WidgetReviewBook book)
    {
        try
        {
            Directory.CreateDirectory(folder);
            Replace(Path.Combine(folder, FileName), Write(book));
            Replace(Path.Combine(folder, DigestName), Digest(book));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error(Scope, "the widget review could not be saved", ex);
            return false;
        }
    }

    private static void Replace(string path, string text)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, text);
        AtomicFile.Replace(temp, path);
    }

    /// <summary>
    /// [S-17244] The book as a list to read: the widgets not handled first, by priority, then verdict (Rethink first), then
    /// name; each its verdict, tags, comment, the styles and settings to refine or remove, and those to add.
    /// </summary>
    public static string Digest(WidgetReviewBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        var text = new StringBuilder();
        text.Append("# Widget review\n\n").Append(About).Append("\n\n");
        var counts = Counts(book);
        text.Append(string.Join(", ", Enum.GetValues<ReviewVerdict>().Where(counts.ContainsKey).Select(v => $"{Words(v)}: {counts[v]}"))).Append('\n');
        var order = book.Widgets.Values
            .OrderBy(r => r.Handled is null ? 0 : 1)
            .ThenBy(r => r.Priority switch { ReviewPriority.High => 0, ReviewPriority.Normal => 1, _ => 2 })
            .ThenBy(r => r.Verdict switch { ReviewVerdict.Rethink => 0, ReviewVerdict.NeedsWork => 1, ReviewVerdict.Polish => 2, ReviewVerdict.Unreviewed => 3, _ => 4 })
            .ThenBy(r => r.Name ?? r.Kind, StringComparer.OrdinalIgnoreCase);
        foreach (var r in order)
        {
            text.Append("\n## ").Append(r.Name ?? r.Kind).Append(" (`").Append(r.Kind).Append("`)\n\n");
            text.Append("- ").Append(Words(r.Verdict));
            if (r.Priority != ReviewPriority.Normal)
            {
                text.Append(", priority ").Append(Words(r.Priority).ToLowerInvariant());
            }

            text.Append(r.Handled is { } handled ? $", handled: {handled}" : string.Empty).Append('\n');
            if (r.Tags.Count > 0)
            {
                text.Append("- ").Append(string.Join("; ", r.Tags.Select(Words))).Append('\n');
            }

            if (r.Comment is { } comment)
            {
                text.Append("- Comment: ").Append(comment.ReplaceLineEndings(" / ")).Append('\n');
            }

            Items(text, "Style", r.Styles, r.AddStyles);
            Items(text, "Setting", r.Settings, r.AddSettings);
        }

        return text.ToString();
    }

    private static void Items(StringBuilder text, string what, IReadOnlyList<ReviewItem> items, IReadOnlyList<string> added)
    {
        foreach (var item in items)
        {
            text.Append("- ").Append(what).Append(" \"").Append(item.Text ?? item.Key).Append("\": ").Append(Words(item.Verdict));
            text.Append(item.Note is { } note ? ": " + note.ReplaceLineEndings(" / ") : string.Empty).Append('\n');
        }

        foreach (var add in added)
        {
            text.Append("- Add ").Append(what.ToLowerInvariant()).Append(": ").Append(add.ReplaceLineEndings(" / ")).Append('\n');
        }
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>
    /// [S-17242] A widget's settings as the review lists them: every line that sets or does something, by its key and words, a
    /// submenu's lines under its name ("Units › Wind"); separators, headings, notes, readings and a list's own items are none.
    /// </summary>
    public static IReadOnlyList<(string Key, string Text)> SettingRows(IEnumerable<SettingsLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var rows = new List<(string Key, string Text)>();
        void Walk(IEnumerable<SettingsLine> level, string? under)
        {
            foreach (var line in level)
            {
                if (line is SettingsSubmenu submenu)
                {
                    Walk(submenu.Lines, Name(under, submenu.Text));
                    continue;
                }

                var text = line switch
                {
                    SettingsField l => l.Text,
                    SettingsToggle l => l.Text,
                    SettingsChoice l => l.Text,
                    SettingsSlider l => l.Text,
                    SettingsColour l => l.Text,
                    SettingsFill l => l.Text,
                    SettingsFont l => l.Text,
                    SettingsAsk l => l.Text,
                    SettingsIcon l => l.Text,
                    SettingsCommand l => l.Text,
                    SettingsLink l => l.Text,
                    SettingsPrompt l => l.Text,
                    _ => null,
                };
                if (!string.IsNullOrWhiteSpace(text) && rows.TrueForAll(r => !string.Equals(r.Key, line.Key, StringComparison.Ordinal)))
                {
                    rows.Add((line.Key, Name(under, text)));
                }
            }
        }

        Walk(lines, null);
        return rows;
    }

    private static string Name(string? under, string text) => under is null ? text : under + " › " + text;
}

/// <summary>Source-generated JSON for the review file. Native AOT has no reflection serializer.</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(WidgetReviewBook))]
internal sealed partial class WidgetReviewJson : JsonSerializerContext;
