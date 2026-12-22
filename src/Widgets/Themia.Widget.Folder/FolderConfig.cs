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

/// <summary>[S-1320] What opening a folder does: hand it to Explorer, or show it inside the widget.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FolderNavigation>))]
public enum FolderNavigation
{
    Explorer = 0,
    Navigate = 1,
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
/// [S-1320] [S-4123] The contents of one folder on this machine, as a small file browser, in one of
/// three kinds of list ([S-19961]). What every style uses: the folder, how opening works, the order, and hidden items;
/// then the union of what the styles use ([S-4121]): whether names keep their extension (list, details,
/// grid) and the columns (details). The rows are the item base's, the cells desktop icon cells at the folder's own item size and style ([S-19962]).
/// A style ignores the fields it does not use, and its page shows only its own ([S-4122]).
/// </summary>
public sealed class FolderConfig : WidgetConfig, IStyled, IShownSettings<FolderSetting>, IListLayout, IListDensity, IListIcons, IListTitles, IHasParts<FolderPart>
{
    /// <summary>[S-4123] The layout; what were four widget kinds.</summary>
    public FolderStyle Style { get; set; } = FolderStyle.List;

    private static readonly StyleOption[] FolderStyles =
    [
        // [S-19961] In every list's words and glyphs.
        ItemStyles.Option(ItemStyle.List) with { Value = (int)FolderStyle.List, Name = "list" },
        ItemStyles.Option(ItemStyle.Table) with { Value = (int)FolderStyle.Details, Name = "details" },
        ItemStyles.Option(ItemStyle.Grid) with { Value = (int)FolderStyle.Grid, Name = "grid" },
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => FolderStyles;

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

    /// <summary>
    /// The folder to list. Empty means the user's profile folder, so a newly placed widget shows
    /// something real rather than an error.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    public FolderNavigation Navigation { get; set; } = FolderNavigation.Explorer;

    public ItemClickMode ClickMode { get; set; } = ItemClickMode.Double;

    /// <summary>The order. Details sorts from its column headers; the others from the settings and the header's reverse button.</summary>
    public FolderSort Sort { get; set; } = FolderSort.Name;

    /// <summary>List the newest or largest first, depending on the sort.</summary>
    public bool Descending { get; set; }

    /// <summary>Include items Windows marks hidden or system.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>[S-1321] Off by default, as in the original: "report" rather than "report.docx".</summary>
    public bool ShowExtensions { get; set; }

    /// <summary>[S-4121] The details table's columns after Name, in the order they are drawn: every one, whatever the width ([S-11203]).</summary>
    public List<FolderColumn> Columns { get; set; } = [.. FolderColumns.Defaults];

    /// <summary>[S-19000] [S-19017] The parts left out; a new card leaves out Path.</summary>
    [JsonConverter(typeof(PartsJsonConverter<FolderPart>))]
    public List<FolderPart> HiddenParts { get; set; } = PartRules.Initial<FolderPart, FolderParts>();

    /// <summary>[S-11203] The details table's column titles over it.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>
    /// [S-17330] The list's row (the item base's one row): Compact, one line with the file's icon at 16 (a file browser's
    /// list), or Regular, the name over the file's type with its icon at 28. The list style's alone.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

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
        FolderStyle.Details => [FolderSetting.Columns, FolderSetting.Extensions],
        FolderStyle.Grid when IconsAlone => [FolderSetting.Sort],
        _ => [FolderSetting.Extensions, FolderSetting.Sort],
    };

    /// <summary>[S-1321] Whether names keep their extension; icons alone draw no names.</summary>
    [JsonIgnore]
    public bool Extensions => !IconsAlone && ShowExtensions;

    /// <summary>The details columns after Name; only the details table has any.</summary>
    [JsonIgnore]
    public IReadOnlyList<FolderColumn> DetailColumns => Style == FolderStyle.Details ? Columns : [];

    /// <summary>
    /// The watcher ([S-1333]) is the refresh; this is its backstop for a share whose change
    /// notifications never arrive. Slow on purpose: enumerating a directory is disk work.
    /// </summary>
    /// <summary>[S-11203] [S-19017] The path stands as a row over the items (its part shown).</summary>
    [JsonIgnore]
    public bool StandsPath => PartRules.Shows(this, FolderPart.Path);

    /// <summary>[S-11203] [S-19017] The list's rows end in their date modified (its part shown; the list's alone).</summary>
    [JsonIgnore]
    public bool DrawsDate => PartRules.Shows(this, FolderPart.Date);

    /// <summary>[S-19017] Only the list's rows end in a date (the table's Modified is a column, the cells have none).</summary>
    bool IHasParts<FolderPart>.Offers(FolderPart part) => part != FolderPart.Date || Style == FolderStyle.List;

    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromSeconds(30);

    /// <summary>[S-1320] The path present; columns known ones, each once, order kept; a hand-edited file is repaired loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        notes.AddRange(PartRules.Repair<FolderPart, FolderParts>(this, "folder"));
        Path ??= string.Empty;

        var (clean, dropped) = FolderColumns.Clean(Columns);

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

        notes.AddRange(ListLayouts.Repair(this, $"{Kind}", ItemDensity.Compact));

        return notes;
    }

    public override WidgetConfig Clone() => new FolderConfig
    {
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
        Path = Path,
        Navigation = Navigation,
        ClickMode = ClickMode,
        Sort = Sort,
        Descending = Descending,
        ShowHidden = ShowHidden,
        ShowExtensions = ShowExtensions,
        Columns = [.. Columns ?? []],
        HiddenParts = [.. HiddenParts ?? []],
        ColumnTitles = ColumnTitles,
    };
}

/// <summary>[S-19000] A part of the folder's face that can be left out.</summary>
public enum FolderPart
{
    /// <summary>[S-11203] [S-19017] The path as a row over the items (left out on a new card).</summary>
    Path = 1,

    /// <summary>[S-11203] [S-19017] The list's date modified, each row's value.</summary>
    Date = 2,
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
    };

    public static string Name(FolderPart part) => part switch
    {
        FolderPart.Path => FolderStr.Folder_Settings_Path.Text(),
        FolderPart.Date => FolderStr.WidgetsB_Settings_Folder_DateModified.Text(),
    };

    public static bool StartsHidden(FolderPart part) => part is FolderPart.Path;
}
