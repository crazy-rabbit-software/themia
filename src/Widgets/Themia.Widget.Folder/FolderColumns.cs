using System.Text.Json.Serialization;
using Themia.Core.Localization;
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
        [FolderColumn.Size, FolderColumn.Modified, FolderColumn.Type, FolderColumn.Cloud, FolderColumn.Git, FolderColumn.ItemCount];

    /// <summary>[S-20250] Every column of a table whose files come from several folders: the folder first, no git and no counts (one folder's).</summary>
    public static IReadOnlyList<FolderColumn> Scattered { get; } =
        [FolderColumn.Folder, FolderColumn.Size, FolderColumn.Modified, FolderColumn.Type, FolderColumn.Cloud];

    /// <summary>[S-20250] On for a new one of those: Folder, Size, and the date.</summary>
    public static IReadOnlyList<FolderColumn> ScatteredDefaults { get; } = [FolderColumn.Folder, FolderColumn.Size, FolderColumn.Modified];

    /// <summary>On for a new widget, as in the original: Size, Modified, Type.</summary>
    public static IReadOnlyList<FolderColumn> Defaults { get; } = [FolderColumn.Size, FolderColumn.Modified, FolderColumn.Type];

    /// <summary>The Name column never sheds below this; a name cut to three letters is no listing.</summary>
    public const double NameMinWidth = 120;

    /// <summary>
    /// [S-20843] The order columns leave a narrow table in: what few files have (a count, git, the cloud), then the type,
    /// which the file's icon says already, the size, the date; the folder a file is in last, and the name never.
    /// </summary>
    public static IReadOnlyList<FolderColumn> Leaves { get; } =
        [FolderColumn.ItemCount, FolderColumn.Git, FolderColumn.Cloud, FolderColumn.Type, FolderColumn.Size, FolderColumn.Modified, FolderColumn.Folder];

    /// <summary>The gap between two columns: the family's column gap ([S-6703]).</summary>
    public const double Gap = Themia.Sdk.Kit.FamilySpace.ColumnGap;

    /// <summary>
    /// A column's width in DIPs, wide enough for its worst-case text in Body, the Row block's value
    /// step ("Sep 30, 2024", "Text Document", "1,023 KB", "999+ items"); the cloud column is one 16 glyph.
    /// </summary>
    public static double Width(FolderColumn column) => column switch
    {
        FolderColumn.Size => 72,
        FolderColumn.Modified => 96,
        FolderColumn.Type => 120,
        FolderColumn.Cloud => Themia.Sdk.Kit.FamilyShape.Icon,
        FolderColumn.Git => 24,
        FolderColumn.ItemCount => 80,
        FolderColumn.Folder => 120,
        _ => 72,
    };

    /// <summary>The widest a type is written out in ("Microsoft Excel Worksheet"), and the name it leaves before it grows to that.</summary>
    private const double TypeWhole = 180, NameWhole = 2 * NameMinWidth;

    /// <summary>
    /// [S-20843] The widths of <paramref name="columns"/> in a table whose name has <paramref name="name"/> beside them at their own
    /// widths: a table with room to spare writes its types out.
    /// </summary>
    public static double[] Widths(IReadOnlyList<FolderColumn> columns, double name)
        => [.. columns.Select(c => Width(c) + (c == FolderColumn.Type ? Math.Clamp(name - NameWhole, 0, TypeWhole - Width(c)) : 0))];

    /// <param name="opened">The list's dates are when each file was opened ([S-20252]).</param>
    public static string Title(FolderColumn column, bool opened = false) => column switch
    {
        FolderColumn.Modified when opened => FolderStr.FileList_ColOpened.Text(),
        FolderColumn.Folder => FolderStr.Folder_Label_Label.Text(),
        FolderColumn.Size => FolderStr.Folder_ColSize.Text(),
        FolderColumn.Modified => FolderStr.Folder_ColModified.Text(),
        FolderColumn.Type => FolderStr.Folder_ColType.Text(),
        FolderColumn.Cloud => FolderStr.WidgetsB_Folder_ColCloud.Text(),
        FolderColumn.Git => FolderStr.WidgetsB_Folder_ColGit.Text(),
        FolderColumn.ItemCount => FolderStr.WidgetsB_Folder_ColItems.Text(),
        _ => column.ToString(),
    };

    /// <summary>
    /// Whether the column's text sits at the right edge (numbers) rather than the left. [S-6411] The
    /// row's <paramref name="last"/> column always does, so the rightmost text ends at the row's right
    /// inset instead of leaving its slot's slack as a blank strip.
    /// </summary>
    public static bool AlignsRight(FolderColumn column, bool last)
        => last || column is FolderColumn.Size or FolderColumn.ItemCount or FolderColumn.Modified;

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
