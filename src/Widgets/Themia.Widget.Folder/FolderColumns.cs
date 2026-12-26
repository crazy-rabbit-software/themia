using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Folder;

namespace Themia.Core.Widgets;

/// <summary>[S-1320] A details-view column after Name. A closed set: the original's string keys, typed.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FolderColumn>))]
public enum FolderColumn
{
    Size = 0,
    Modified = 1,
    Type = 2,
    Cloud = 3,
    Git = 4,

    /// <summary>[S-22206] How many items a folder has: no column of its own any more, it stands in Size. A stored one is dropped by the config's repair, and said.</summary>
    ItemCount = 5,

    /// <summary>[S-20250] The folder a file is in, by its name: a list whose files come from several.</summary>
    Folder = 6,
}

/// <summary>
/// The details view's column set: what exists, what is on by default, how wide each is, and which of
/// the chosen ones fit a given width ([S-1322]).
/// </summary>
public static class FolderColumns
{
    /// <summary>Every column of a folder's table, in the order the selection's page offers them.</summary>
    public static IReadOnlyList<FolderColumn> All { get; } =
        [FolderColumn.Git, FolderColumn.Type, FolderColumn.Cloud, FolderColumn.Size, FolderColumn.Modified];

    /// <summary>[S-20250] Every column of a table whose files come from several folders: the folder first, no git (one folder's).</summary>
    public static IReadOnlyList<FolderColumn> Scattered { get; } =
        [FolderColumn.Folder, FolderColumn.Type, FolderColumn.Cloud, FolderColumn.Size, FolderColumn.Modified];

    /// <summary>[S-20250] On for a new one of those: Folder, Size, and the date.</summary>
    public static IReadOnlyList<FolderColumn> ScatteredDefaults { get; } = [FolderColumn.Folder, FolderColumn.Size, FolderColumn.Modified];

    /// <summary>[S-22206] On for a new folder: the cloud (where a file is online only), the size, the date.</summary>
    public static IReadOnlyList<FolderColumn> Defaults { get; } = [FolderColumn.Cloud, FolderColumn.Size, FolderColumn.Modified];

    /// <summary>The Name column never sheds below this; a name cut to three letters is no listing.</summary>
    public const double NameMinWidth = 120;

    /// <summary>[S-20843] What a column matters beside the name, the most first: the least leaves a narrow table first.</summary>
    public static IReadOnlyList<FolderColumn> Matters { get; } =
        [FolderColumn.Modified, FolderColumn.Folder, FolderColumn.Size, FolderColumn.Type, FolderColumn.Git, FolderColumn.Cloud];

    /// <summary>The gap between two columns: the family's column gap ([S-6703]).</summary>
    public const double Gap = Themia.Sdk.Kit.FamilySpace.ColumnGap;

    /// <summary>[S-22206] The width of a table from which a file's folder is said with those over it.</summary>
    public const double PathFrom = 560;

    /// <summary>[S-22206] What a column keeps at least, in Caption; the cloud is one 16 glyph without a title.</summary>
    public static double Width(FolderColumn column, bool path = false) => column switch
    {
        FolderColumn.Modified => 84,
        FolderColumn.Type => path ? 170 : 120,
        FolderColumn.Cloud => FamilyShape.Icon,
        FolderColumn.Git => 24,
        FolderColumn.Folder => path ? 170 : 88,
        _ => 64,
    };

    /// <summary>
    /// [S-24470] What <paramref name="column"/> is as wide as in <paramref name="locale"/>: at least <see cref="Width"/>, and its title and the widest date, size or count
    /// it can ever have; the name of a type or a folder longer than its column is cut. By the words alone, never by the files listed.
    /// </summary>
    /// <param name="path">The table is wide enough for a file's folder with those over it (<see cref="PathFrom"/>).</param>
    /// <param name="counted">Folders say how many items they have, counted up to this; 0: the list has no folders.</param>
    public static double Held(FolderColumn column, Locale locale, ItemMeasure measure, bool path = false, bool opened = false, int counted = 0)
    {
        string[] texts = column switch
        {
            FolderColumn.Cloud => [],

            // With the arrow of the order the list may stand by.
            FolderColumn.Modified => [Title(column, opened, locale) + " ↓", HeldTime.Clock(locale), HeldTime.Date(locale, DateStyle.MonthDayShort), HeldTime.Date(locale, DateStyle.Medium)],
            FolderColumn.Size => [Title(column, opened, locale) + " ↓", .. FileItems.Sizes(locale, counted > 0, counted).Split('\n')],
            _ => [Title(column, opened, locale)],
        };

        // A spare DIP: a text is laid on whole pixels, and at 1.5 a box of its own width can round to less than it needs.
        return Math.Max(Width(column, path), texts.Length == 0 ? 0 : Math.Ceiling(texts.Max(t => measure.Wide(t, FamilyType.Caption))) + 1);
    }

    /// <summary>
    /// [S-22206] The table's columns in a row <paramref name="inner"/> wide (inside its insets), each <paramref name="width"/> wide (0: none, git's where
    /// the folder is in no repository): <see cref="ItemTable.Choose"/> with the files' own order of what matters.
    /// A column's <see cref="ItemColumn.Cell"/> is its place in <paramref name="chosen"/>.
    /// </summary>
    public static IReadOnlyList<ItemColumn> Lay(IReadOnlyList<FolderColumn> chosen, double inner, Func<FolderColumn, double> width)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(width);
        var matters = Matters.ToList();
        return ItemTable.Choose(
            [(new ItemField(ItemPart.Title), 0), .. chosen.Select((c, i) => (new ItemField(ItemPart.Note, i), width(c)))],
            field => field.Cell < 0 ? -1 : matters.IndexOf(chosen[field.Cell]),
            inner,
            lead: true);
    }

    /// <param name="opened">The list's dates are when each file was opened ([S-20252]).</param>
    public static string Title(FolderColumn column, bool opened = false) => Title(column, opened, Strings.Current);

    private static string Title(FolderColumn column, bool opened, Locale locale) => column switch
    {
        FolderColumn.Modified when opened => FolderStr.FileList_ColOpened.Text(locale),
        FolderColumn.Folder => FolderStr.Folder_Label_Label.Text(locale),
        FolderColumn.Size => FolderStr.Folder_ColSize.Text(locale),
        FolderColumn.Modified => FolderStr.Folder_ColModified.Text(locale),
        FolderColumn.Type => FolderStr.Folder_ColType.Text(locale),
        FolderColumn.Cloud => FolderStr.WidgetsB_Folder_ColCloud.Text(locale),
        FolderColumn.Git => FolderStr.WidgetsB_Folder_ColGit.Text(locale),
        _ => column.ToString(),
    };

    /// <summary>
    /// Whether the column's text sits at the right edge (numbers) rather than the left. [S-6411] The
    /// row's <paramref name="last"/> column always does, so the rightmost text ends at the row's right
    /// inset instead of leaving its slot's slack as a blank strip.
    /// </summary>
    public static bool AlignsRight(FolderColumn column, bool last)
        => last || column is FolderColumn.Size or FolderColumn.Modified;

    /// <summary>
    /// A stored column list with unknown values, ones the list does not offer (<paramref name="offered"/>, a folder's when
    /// null) and repeats removed, order kept. Returns how many were dropped so the caller can say so.
    /// </summary>
    public static (List<FolderColumn> Clean, int Dropped) Clean(IEnumerable<FolderColumn>? stored, IReadOnlyList<FolderColumn>? offered = null)
    {
        var clean = new List<FolderColumn>();
        var dropped = 0;

        foreach (var column in stored ?? [])
        {
            if (!(offered ?? All).Contains(column) || clean.Contains(column))
            {
                dropped++;
                continue;
            }

            clean.Add(column);
        }

        return (clean, dropped);
    }

    /// <summary>The list with <paramref name="column"/> added at its canonical place (in <paramref name="offered"/>, a folder's when null), or removed.</summary>
    public static List<FolderColumn> Toggle(IReadOnlyList<FolderColumn> chosen, FolderColumn column, IReadOnlyList<FolderColumn>? offered = null)
    {
        ArgumentNullException.ThrowIfNull(chosen);

        if (chosen.Contains(column))
        {
            return [.. chosen.Where(c => c != column)];
        }

        // Added where it sits in the canonical order relative to the ones already on, so toggling a
        // column off and on again puts it back where it was rather than at the end.
        var result = new List<FolderColumn>(chosen);
        var order = (offered ?? All).ToList();
        var rank = order.IndexOf(column);
        var at = result.FindIndex(c => order.IndexOf(c) > rank);
        result.Insert(at < 0 ? result.Count : at, column);
        return result;
    }
}
