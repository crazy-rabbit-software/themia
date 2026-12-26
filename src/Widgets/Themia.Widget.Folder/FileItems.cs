using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Folder;

/// <summary>[S-22200] What a list says of one file, each already in words; an empty one is not said.</summary>
/// <param name="Time">At the name's line: a file's age where the files come from several folders, else when it was changed.</param>
/// <param name="Size">Its size, or how many items a folder has. Null: not known yet, its line held for it.</param>
/// <param name="Folder">The folder it is in, by its name.</param>
/// <param name="Path">That folder with those over it ("Documents › Onboarding").</param>
/// <param name="Clock">The clock or the date the age stands for.</param>
/// <param name="Online">"Online only" for a file whose content is not on this PC.</param>
public sealed record FileFacts(string Time, string? Size, string Folder = "", string Path = "", string Clock = "", string Online = "")
{
    /// <summary>The widest <see cref="Time"/> can become: the item's parts stand by it, not by this file's.</summary>
    public string Hold { get; init; } = string.Empty;

    /// <summary>The widest forms of <see cref="Size"/>, one a line.</summary>
    public string SizeHold { get; init; } = string.Empty;
}

/// <summary>
/// [S-22200] A file as the one list item's lines (<see cref="ItemLines"/>): where the files are one folder's, the name, when it was changed and its
/// size; where they come from several, the name, its age, the folder it is in and its size. Pure.
/// </summary>
public static class FileItems
{
    /// <summary>The width of an item from which its folder is said with those over it.</summary>
    public const double PathFrom = ItemRows.Roomy;

    /// <summary>
    /// [S-22200] The columns of a list <paramref name="width"/> wide: where an item says more from <see cref="PathFrom"/> on, each is that wide, so
    /// no item says less beside another than it did alone.
    /// </summary>
    public static int Columns(double width, bool scattered, ItemDensity density)
        => ItemLayout.Columns(width, least: density == ItemDensity.Compact || (scattered && density == ItemDensity.Dense) ? PathFrom : ItemLayout.ColumnLeast);

    /// <summary>What stands at the end of the name's line; none where the list says no dates.</summary>
    /// <param name="scattered">The files come from several folders.</param>
    public static ItemEnd? End(FileFacts facts, bool scattered, ItemDensity density)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts.Time.Length == 0 ? null : ItemEnd.Text(facts.Time) with { Hold = facts.Hold, Large = !scattered && density == ItemDensity.Compact };
    }

    /// <param name="width">How wide the item is: a column of the list.</param>
    public static ItemLines Lines(FileFacts facts, bool scattered, ItemDensity density, double width)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var lines = new ItemLines { Lead = ItemLeadKind.Picture, KeepsLead = true };

        // A count that is still on its way holds its line, so nothing moves when it comes.
        var size = (facts.Size is { } said ? ItemFact.Of(said) : new ItemFact(" ")) is { } known ? known with { Hold = facts.SizeHold } : null;
        var online = ItemFact.Of(facts.Online);
        if (!scattered)
        {
            // Too narrow for an end the item says the date in the size's place: a wider one says it still, where a size may have no room beside it.
            if (width < ItemRows.Slim && facts.Time.Length > 0)
            {
                (size, online) = (ItemFact.Of(facts.Time)! with { Hold = facts.Hold }, null);
            }

            return density switch
            {
                ItemDensity.Compact => lines with { Also = size, AlsoFrom = PathFrom },
                ItemDensity.Dense => lines with { Second = Line(new ItemLine(size, online)) },

                // The name on one line: a file's is short, and a second line kept for a long one stands empty in every other row.
                _ => lines with { Second = Line(new ItemLine(Joined(size, online))), EndLast = true },
            };
        }

        var folder = ItemFact.Of(facts.Folder);
        var where = Wordings(density == ItemDensity.Regular || width >= PathFrom ? ItemFact.Of(facts.Path) : null, folder);
        return density switch
        {
            ItemDensity.Compact => lines with { Also = folder, AlsoFrom = PathFrom },
            ItemDensity.Dense => lines with { Second = Line(new ItemLine(where, size)) },
            _ => lines with
            {
                Second = Line(new ItemLine(where)),
                Third = Line(new ItemLine(Joined(size, online), facts.Clock == facts.Time ? null : ItemFact.Of(facts.Clock))),
            },
        };

        static ItemLine? Line(ItemLine line) => line.IsEmpty ? null : line;

        static ItemFact? Joined(ItemFact? size, ItemFact? online) => online is null || size is null ? size ?? online
            : ItemFact.Join(size.Text, online.Text)! with { Hold = string.Join('\n', size.Hold.Split('\n').Select(form => $"{form} · {online.Text}")) };

        static IReadOnlyList<ItemFact> Wordings(ItemFact? full, ItemFact? brief)
            => full is null || full.Equals(brief) ? brief is null ? [] : [brief] : brief is null ? [full] : [full, brief];
    }

    /// <summary>The widest forms a size takes, one a line: a file's, and where a list has <paramref name="folders"/> their count's.</summary>
    public static string Sizes(Locale locale, bool folders, int cap)
        => Formatting.Bytes(locale, 1023.0 * 1024 * 1024) + (folders ? "\n" + Items(locale, cap, cap) : string.Empty);

    /// <summary>How many items a folder has: "14 items", "999+ items" where counting stops, "Empty"; null while it is not known.</summary>
    public static string? Items(int? count, int cap) => Items(Strings.Current, count, cap);

    public static string? Items(Locale locale, int? count, int cap) => count switch
    {
        null => null,
        0 => FolderStr.Folder_Items_None.Text(locale),
        { } many when many >= cap => FolderStr.Folder_Items_Many.Format(locale, ("count", LocaleFormat.Integer(locale, cap - 1))),
        { } some => FolderStr.Folder_Items.Plural(locale, some, ("items", LocaleFormat.Integer(locale, some))),
    };
}

/// <summary>[S-22201] The folder a file is in, with those over it, as it is said: the folders' own names, joined by a chevron, at most the last three. Pure.</summary>
public static class FilePaths
{
    private const int Most = 3;

    private const string Joint = " › ";

    /// <summary>The folder of <paramref name="file"/> below the nearest of <paramref name="tops"/>, which is not said itself; the whole path where it is under none.</summary>
    public static string Below(string file, IEnumerable<string> tops)
    {
        ArgumentNullException.ThrowIfNull(tops);
        var folder = System.IO.Path.GetDirectoryName(file) ?? string.Empty;
        var top = tops.Where(t => t.Length > 0 && FileDrops.IsWithin(folder, t) && !FileDrops.SamePath(folder, t)).MaxBy(t => t.TrimEnd('\\').Length);
        var below = top is null ? folder : folder[top.TrimEnd('\\', '/').Length..];
        return Join(below.Split('\\', '/'));
    }

    public static string Join(params string[] folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return string.Join(Joint, folders.Where(f => f.Length > 0).TakeLast(Most));
    }

    /// <summary>What a query's paths stand below: the folder over each it looks in, so that one is named.</summary>
    public static string Over(string root) => System.IO.Path.GetDirectoryName((root ?? string.Empty).TrimEnd('\\', '/')) ?? string.Empty;
}

/// <summary>[S-22202] How long ago a file was opened or changed, as the lists say an age ("18m", "3h", "Dec 14"); nothing for a time no file has. Pure.</summary>
public static class FileTimes
{
    public static string Brief(DateTimeOffset at, DateTimeOffset now) => Brief(Strings.Current, at, now);

    public static string Brief(Locale locale, DateTimeOffset at, DateTimeOffset now)
        => at.Year <= 1601 ? string.Empty : KitText.Compact(locale, at, now);

    /// <summary>The widest an age gets.</summary>
    public static string Ages() => KitText.CompactWidest(Strings.Current);

    public static string Dates() => Dates(Strings.Current);

    /// <summary>The widest a file's date gets (<see cref="FolderFormatting.Modified(Locale, DateTimeOffset, DateTimeOffset)"/>): a clock of today, a day of this year, one with its year.</summary>
    public static string Dates(Locale locale)
        => HeldTime.Widest([HeldTime.Clock(locale), HeldTime.Date(locale, DateStyle.MonthDayShort), HeldTime.Date(locale, DateStyle.Medium)]);
}

/// <summary>[S-22203] What a query is titled with: the kind of file it looks for in words, where its pattern is one extension; else the pattern as typed. Pure.</summary>
public static class QueryTitle
{
    public static string Of(string patterns) => Of(Strings.Current, patterns);

    public static string Of(Locale locale, string patterns)
    {
        if (Extension(patterns) is not { } extension)
        {
            return (patterns ?? string.Empty).Trim();
        }

        FolderStr? word = extension.ToLowerInvariant() switch
        {
            "ppt" or "pptx" or "pptm" => FolderStr.FileQuery_Kind_PowerPoint,
            "xls" or "xlsx" or "xlsm" => FolderStr.FileQuery_Kind_Excel,
            "doc" or "docx" => FolderStr.FileQuery_Kind_Word,
            "pdf" => FolderStr.FileQuery_Kind_Pdf,
            "txt" => FolderStr.FileQuery_Kind_Text,
            "jpg" => FolderStr.FileQuery_Kind_Jpg,
            "png" => FolderStr.FileQuery_Kind_Png,
            _ => null,
        };
        return word is { } known ? known.Text(locale) : FolderStr.FileQuery_Kind_Other.Format(locale, ("extension", $".{extension}"));
    }

    /// <summary>The one extension the patterns ask for ("*.pptx" → "pptx"); null for several, or for a pattern that asks more of a name.</summary>
    public static string? Extension(string patterns)
    {
        var parts = (patterns ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts is not [var only])
        {
            return null;
        }

        var bare = only.StartsWith("*.", StringComparison.Ordinal) ? only[2..] : only.StartsWith('.') ? only[1..] : string.Empty;
        return bare.Length > 0 && bare.All(char.IsLetterOrDigit) ? bare : null;
    }
}

/// <summary>[S-22208] The way out a list's message offers.</summary>
public enum FileWay
{
    None,

    /// <summary>Read again.</summary>
    Retry,

    /// <summary>Choose another folder.</summary>
    Choose,
}

/// <summary>[S-22208] What a list without files says in a card too small for its sentence, the longest first. Pure.</summary>
public static class FileMessages
{
    /// <param name="status">The state the list is in.</param>
    /// <param name="edits">The list is of folders its settings name.</param>
    public static FileWay Way(FolderListingStatus status, bool edits) => status switch
    {
        FolderListingStatus.Failed => FileWay.Retry,
        FolderListingStatus.NotFound when edits => FileWay.Choose,
        _ => FileWay.None,
    };

    public static IReadOnlyList<string> Shorter(FolderListingStatus status, bool folder) => Shorter(Strings.Current, status, folder);

    /// <param name="folder">The list is one folder's: an empty one is "Empty", any other has found nothing.</param>
    public static IReadOnlyList<string> Shorter(Locale locale, FolderListingStatus status, bool folder) => status switch
    {
        FolderListingStatus.Ok or FolderListingStatus.Empty => [folder ? FolderStr.Folder_Items_None.Text(locale) : Strings.Get(locale, Str.Message_Nothing)],
        FolderListingStatus.NotFound => [Strings.Get(locale, Str.Message_Missing)],
        FolderListingStatus.AccessDenied => [Strings.Get(locale, Str.Message_NotAllowed), Strings.Get(locale, Str.Message_Denied)],
        FolderListingStatus.InvalidPath => [Strings.Get(locale, Str.Message_NotSetUp)],
        FolderListingStatus.Loading => [],
        _ => [Strings.Get(locale, Str.Message_Failed)],
    };
}

/// <summary>[S-22204] The one phrase of a list's title bar. Pure.</summary>
public static class FilePhrases
{
    /// <summary>How many of a folder's items were changed today.</summary>
    public static int Today(IEnumerable<FolderEntry> entries, DateTimeOffset now)
        => entries.Count(e => DateOnly.FromDateTime(e.Modified.DateTime) == DateOnly.FromDateTime(now.DateTime));

    /// <summary>"7 changed today"; nothing on a day without a change.</summary>
    public static string Changed(int today) => today > 0 ? FolderStr.Folder_ChangedToday.Plural(today, ("files", LocaleFormat.Integer(today))) : string.Empty;

    /// <summary>"8 in 3 folders", "8 in Documents": <paramref name="count"/> as the list says it, with its plus where the search stopped.</summary>
    public static string Found(string count, IReadOnlyCollection<string> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return folders.Count == 0 ? string.Empty
            : folders.Count == 1 ? FolderStr.FileQuery_InFolder.Format(("files", count), ("folder", folders.First()))
            : FolderStr.FileQuery_InFolders.Plural(folders.Count, ("files", count));
    }

    /// <summary>[S-24243] "1,204 folders searched": how far a search is, never a share of a whole nobody knows.</summary>
    public static string Searched(int folders) => FolderStr.FileQuery_Searched.Plural(folders, ("folders", LocaleFormat.Integer(folders)));

    /// <summary>[S-24243] "42 found, 1,204 folders searched".</summary>
    public static string SoFar(int files, int folders) => FolderStr.FileQuery_SoFar.Format(("files", LocaleFormat.Integer(files)), ("searched", Searched(folders)));
}
