using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Folder;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>How a folder listing is ordered.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FolderSort>))]
public enum FolderSort
{
    Name = 0,
    Modified = 1,
    Size = 2,

    /// <summary>[S-24870] Issue 211: when the file was made here, Explorer's Date created.</summary>
    Created = 3,
}

/// <summary>
/// [S-4123] [S-19961] The kind of list a folder is drawn as: rows, a table, or a grid of desktop icon cells. The folder's
/// style ([S-6000]); the first is the default, an unknown stored name is repaired to it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<FolderStyle>))]
public enum FolderStyle
{
    List = 0,

    /// <summary>The Table, its columns the file's details: stored as <c>"details"</c>, as Explorer calls it.</summary>
    Details = 1,

    Grid = 2,
}

/// <summary>[S-4121] A style's own line on the folder's page, beside the rows every style shows.</summary>
public enum FolderSetting
{
    Columns,
    Extensions,

    /// <summary>Sort by and Reverse; the details table sorts from its column headers instead.</summary>
    Sort,
}

/// <summary>
/// [S-20250] What a list's source lets its user do beyond opening, copying and dragging a copy out: which commands, keys and
/// drops the one view offers. What a source cannot do is never offered (WR-136), not greyed.
/// </summary>
[Flags]
public enum FileListUse
{
    None = 0,

    /// <summary>It is one folder: paste and drop into it, new items, a ZIP beside its files, its own properties and Explorer window.</summary>
    Place = 1,

    /// <summary>Its files may be cut, renamed and sent to the Recycle Bin from here.</summary>
    Edit = 2,

    /// <summary>[S-20253] Its files may be taken off the list; the files themselves stay.</summary>
    Remove = 4,

    /// <summary>[S-24891] Its items are apps to open: a name and an icon, no size, date or extension, and none of a file's commands.</summary>
    Launch = 8,
}

/// <summary>
/// [S-20250] The settings every file list has, whatever it lists (a folder, the recent files, a query): the kind of list
/// ([S-19961]), its density, a Grid's item size and style ([S-19962]), a table's columns and titles, the order, the
/// extensions, the click that opens. One view draws them all (<c>FolderView</c>); a kind adds only what says which files.
/// A style ignores the fields it does not use, and its page shows only its own ([S-4122]).
/// </summary>
public abstract class FileListConfig : WidgetConfig, IStyled, IShownSettings<FolderSetting>, IListLayout, IListDensity, IListIcons, IListTitles, IHasParts<FolderPart>, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] When a file of today was changed or opened, where the list has its date.</summary>
    WidgetFormats IShowsFormats.Formats => DrawsDate || DetailColumns.Contains(FolderColumn.Modified) ? WidgetFormats.Clock : WidgetFormats.None;

    /// <summary>A new one's density and columns, which are its kind's own.</summary>
    protected FileListConfig()
    {
        Density = NewDensity;
        Columns = [.. NewColumns];
    }

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20250] What its source lets the user do.</summary>
    [JsonIgnore]
    public abstract FileListUse Use { get; }

    /// <summary>The density of a new one.</summary>
    [JsonIgnore]
    protected abstract ItemDensity NewDensity { get; }

    /// <summary>The table's columns of a new one.</summary>
    [JsonIgnore]
    protected abstract IReadOnlyList<FolderColumn> NewColumns { get; }

    /// <summary>[S-20250] The table's columns it offers after Name.</summary>
    [JsonIgnore]
    public abstract IReadOnlyList<FolderColumn> OfferedColumns { get; }

    /// <summary>[S-20250] Its files' date is when each was opened, not when it was changed.</summary>
    [JsonIgnore]
    public virtual bool DatesOpening => false;

    /// <summary>Whether hidden files are among those shown.</summary>
    [JsonIgnore]
    public virtual bool ListsHidden => true;

    /// <summary>[S-4123] The layout; what were four widget kinds.</summary>
    public FolderStyle Style { get; set; } = FolderStyle.List;

    protected static IReadOnlyList<StyleOption> FolderStyles { get; } =
    [
        // [S-19961] In every list's words and glyphs.
        ItemStyles.Option(ItemStyle.List) with { Value = (int)FolderStyle.List, Name = "list" },
        ItemStyles.Option(ItemStyle.Table) with { Value = (int)FolderStyle.Details, Name = "details" },
        ItemStyles.Option(ItemStyle.Grid) with { Value = (int)FolderStyle.Grid, Name = "grid" },
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => Styles;

    /// <summary>The styles as the kind offers them, a new one's first ([S-6001]).</summary>
    [JsonIgnore]
    protected virtual IReadOnlyList<StyleOption> Styles => FolderStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (FolderStyle)value;
    }

    /// <summary>[S-19961] The kind of list held, in the item base's words.</summary>
    ItemStyle? IListLayout.ListKind => Style switch
    {
        FolderStyle.Details => ItemStyle.Table,
        FolderStyle.Grid => ItemStyle.Grid,
        _ => ItemStyle.List,
    };

    /// <summary>[S-19962] A Grid's item style: the name under the icon on a new one, beside it, or the icon alone (the Icons style until 2026-12-22).</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19962] A Grid's item size: Small, the 32 its icons always had.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Small;

    /// <summary>[S-19962] Whether the Grid draws icons alone, without names.</summary>
    [JsonIgnore]
    internal bool IconsAlone => Style == FolderStyle.Grid && IconLayout == DesktopIconLayout.IconOnly;

    public ItemClickMode ClickMode { get; set; } = ItemClickMode.Default;

    /// <summary>The order. Details sorts from its column headers; the others from the settings and the header's reverse button.</summary>
    public FolderSort Sort { get; set; } = FolderSort.Name;

    /// <summary>List the newest or largest first, depending on the sort.</summary>
    public bool Descending { get; set; }

    /// <summary>[S-1321] Off by default, as in the original: "report" rather than "report.docx".</summary>
    public bool ShowExtensions { get; set; }

    /// <summary>[S-4121] The details table's columns after Name, in the order they are drawn: every one, whatever the width ([S-11203]).</summary>
    public List<FolderColumn> Columns { get; set; }

    /// <summary>[S-19000] [S-19017] The parts left out; a new card leaves out Path.</summary>
    [JsonConverter(typeof(PartsJsonConverter<FolderPart>))]
    public List<FolderPart> HiddenParts { get; set; } = PartRules.Initial<FolderPart, FolderParts>();

    /// <summary>[S-11203] The details table's column titles over it.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>
    /// [S-17330] The list's row (the item base's one row): Compact, one line with the file's icon at 16 (a file browser's
    /// list), or Regular, the name over the file's type with its icon at 28. The list style's alone.
    /// </summary>
    public ItemDensity Density { get; set; }

    /// <summary>[S-17330] Only the list is drawn in the item base's row; the table and the grid have their own.</summary>
    [JsonIgnore]
    bool IListDensity.OffersDensity => Style == FolderStyle.List;

    /// <summary>
    /// [S-4121] [S-4122] [S-6070] The lines the selection's page shows for the current style, in
    /// menu order: only what that style draws.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<FolderSetting> ShownSettings => Style switch
    {
        // [S-24891] An app is listed by its name, which has no extension.
        FolderStyle.Details when Launches => [FolderSetting.Columns],
        _ when Launches => [],
        FolderStyle.Details => [FolderSetting.Columns, FolderSetting.Extensions],
        FolderStyle.Grid when IconsAlone => [FolderSetting.Sort],
        _ => [FolderSetting.Extensions, FolderSetting.Sort],
    };

    /// <summary>[S-1321] Whether names keep their extension; icons alone draw no names.</summary>
    [JsonIgnore]
    public bool Extensions => Launches || (!IconsAlone && ShowExtensions);

    /// <summary>[S-24891] Whether what it lists are apps.</summary>
    [JsonIgnore]
    public bool Launches => Use.HasFlag(FileListUse.Launch);

    /// <summary>The details columns after Name; only the details table has any.</summary>
    [JsonIgnore]
    public IReadOnlyList<FolderColumn> DetailColumns => Style == FolderStyle.Details ? Columns : [];

    /// <summary>[S-11203] [S-19017] The path stands as a row over the items (its part shown).</summary>
    [JsonIgnore]
    public bool StandsPath => PartRules.Shows(this, FolderPart.Path);

    /// <summary>[S-11203] [S-19017] The list's rows end in their date modified (its part shown; the list's alone).</summary>
    [JsonIgnore]
    public bool DrawsDate => PartRules.Shows(this, DatesOpening ? FolderPart.Opened : FolderPart.Date);

    /// <summary>
    /// [S-19017] Only the list's rows end in a date (the table's Modified is a column, the cells have none), of the kind the
    /// list's is; [S-20250] only a folder has a path to stand.
    /// </summary>
    bool IHasParts<FolderPart>.Offers(FolderPart part) => part switch
    {
        FolderPart.Path => Use.HasFlag(FileListUse.Place),
        FolderPart.Date => Style == FolderStyle.List && !DatesOpening && !Launches,
        FolderPart.Opened => Style == FolderStyle.List && DatesOpening,
        _ => false,
    };

    /// <summary>[S-1320] Columns this kind offers, each once, order kept; parts, item size and density known ones; said for each repaired.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        notes.AddRange(PartRules.Repair<FolderPart, FolderParts>(this, $"{Kind}"));

        var (clean, dropped) = FolderColumns.Clean(Columns, OfferedColumns);

        if (dropped > 0)
        {
            notes.Add($"{Kind}: {dropped} unknown or repeated column(s) dropped");
        }

        Columns = clean;

        // [S-19962] A new folder's item size is Small, not the lists' Medium: put back here, before the shared repair ([S-19928]).
        if (!Enum.IsDefined(IconSize))
        {
            notes.Add($"{Kind}: item size {(int)IconSize} is unknown; using Small");
            IconSize = DesktopIconSize.Small;
        }

        notes.AddRange(ListLayouts.Repair(this, $"{Kind}", NewDensity));

        return notes;
    }

    /// <summary>What every file list holds, written into <paramref name="copy"/>.</summary>
    protected T CopyTo<T>(T copy)
        where T : FileListConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        copy.Style = Style;
        copy.Density = Density;
        copy.IconLayout = IconLayout;
        copy.IconSize = IconSize;
        copy.ClickMode = ClickMode;
        copy.Sort = Sort;
        copy.Descending = Descending;
        copy.ShowExtensions = ShowExtensions;
        copy.Columns = [.. Columns ?? []];
        copy.HiddenParts = [.. HiddenParts ?? []];
        copy.ColumnTitles = ColumnTitles;
        copy.Head = Head.Clone();
        return copy;
    }
}

/// <summary>[S-19000] A part of a file list's face that can be left out.</summary>
public enum FolderPart
{
    /// <summary>[S-11203] [S-19017] The path as a row over the items (left out on a new card).</summary>
    Path = 1,

    /// <summary>[S-11203] [S-19017] The list's date modified, each row's value.</summary>
    Date = 2,

    /// <summary>[S-20252] The recent files' own date, when each was opened, in its place.</summary>
    Opened = 3,
}

/// <summary>[S-19001] [S-19017] The folder's part table: the path and the date, details.</summary>
public sealed class FolderParts : IPartTable<FolderPart>
{
    private FolderParts()
    {
    }

    public static PartGroup Group(FolderPart part) => part switch
    {
        FolderPart.Path => PartGroup.Details,
        FolderPart.Date => PartGroup.Details,
        FolderPart.Opened => PartGroup.Details,
    };

    public static string Name(FolderPart part) => part switch
    {
        FolderPart.Path => FolderStr.Folder_Settings_Path.Text(),
        FolderPart.Date => FolderStr.WidgetsB_Settings_Folder_DateModified.Text(),
        FolderPart.Opened => FolderStr.FileList_DateOpened.Text(),
    };

    public static bool StartsHidden(FolderPart part) => part is FolderPart.Path;
}
