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
/// [S-4123] How a folder is drawn: rows, a table, labelled tiles, or bare icons. The folder's style
/// ([S-6000]); the first is the default, an unknown stored name is repaired to it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<FolderStyle>))]
public enum FolderStyle
{
    List = 0,
    Details = 1,
    Grid = 2,
    Icons = 3,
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

    /// <summary>[S-11203] The details table's column titles.</summary>
    ColumnTitles,
}

/// <summary>
/// [S-1320] [S-4123] The contents of one folder on this machine, as a small file browser, in one of
/// four styles. What every style uses: the folder, how opening works, the order, and hidden items;
/// then the union of what the styles use ([S-4121]): whether names keep their extension (list, details,
/// grid) and the columns (details). The rows and cells are the family's ([S-6711], [S-6713]): no size of their own.
/// A style ignores the fields it does not use, and its page shows only its own ([S-4122]).
/// </summary>
public sealed class FolderConfig : WidgetConfig, IStyled, IShownSettings<FolderSetting>, IListDensity, IHasParts<FolderPart>
{
    /// <summary>[S-4123] The layout; what were four widget kinds.</summary>
    public FolderStyle Style { get; set; } = FolderStyle.List;

    private static readonly StyleOption[] FolderStyles =
    [
        StyleOption.Of(FolderStyle.List, FolderStr.Styles_Folder_List.Local(), 0xE8B7),
        StyleOption.Of(FolderStyle.Details, FolderStr.Styles_Folder_Details.Local(), 0xF12B),
        StyleOption.Of(FolderStyle.Grid, FolderStr.Styles_Folder_Grid.Local(), 0xECA5),
        StyleOption.Of(FolderStyle.Icons, FolderStr.Styles_Folder_Icons.Local(), 0xF0E2),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => FolderStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (FolderStyle)value;
    }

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

    /// <summary>[S-19000] [S-19017] The parts left out; a new card leaves out Search and Path.</summary>
    [JsonConverter(typeof(PartsJsonConverter<FolderPart>))]
    public List<FolderPart> HiddenParts { get; set; } = PartRules.Initial<FolderPart, FolderParts>();

    /// <summary>[S-11203] The details table's column titles over it.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>
    /// [S-17330] The list's row (the item base's one row): Compact, one line with the file's icon at 16 (a file browser's
    /// list), or Regular, the name over the file's type with its icon at 28. The list style's alone.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    /// <summary>[S-17330] Only the list is drawn in the item base's row; the table, the grid and the icons have their own.</summary>
    [JsonIgnore]
    bool IListDensity.OffersDensity => Style == FolderStyle.List;

    /// <summary>
    /// [S-4121] [S-4122] [S-6070] The lines the selection's page shows for the current style, in
    /// menu order: only what that style draws.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<FolderSetting> ShownSettings => Style switch
    {
        FolderStyle.Details => [FolderSetting.Columns, FolderSetting.ColumnTitles, FolderSetting.Extensions],
        FolderStyle.Grid => [FolderSetting.Extensions, FolderSetting.Sort],
        FolderStyle.Icons => [FolderSetting.Sort],
        _ => [FolderSetting.Extensions, FolderSetting.Sort],
    };

    /// <summary>[S-1321] Whether names keep their extension; the icons draw no names.</summary>
    [JsonIgnore]
    public bool Extensions => Style != FolderStyle.Icons && ShowExtensions;

    /// <summary>The details columns after Name; only the details table has any.</summary>
    [JsonIgnore]
    public IReadOnlyList<FolderColumn> DetailColumns => Style == FolderStyle.Details ? Columns : [];

    /// <summary>
    /// The watcher ([S-1333]) is the refresh; this is its backstop for a share whose change
    /// notifications never arrive. Slow on purpose: enumerating a directory is disk work.
    /// </summary>
    /// <summary>[S-11203] The search box stands over the items (its part shown).</summary>
    [JsonIgnore]
    public bool StandsSearch => PartRules.Shows(this, FolderPart.Search);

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

        if (!Enum.IsDefined(Density))
        {
            notes.Add($"{Kind}: density {(int)Density} is unknown; using Compact");
            Density = ItemDensity.Compact;
        }

        return notes;
    }

    public override WidgetConfig Clone() => new FolderConfig
    {
        Style = Style,
        Density = Density,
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
    /// <summary>[S-11203] The search box always standing over the items; left out (a new card's), the tool line's Search opens it.</summary>
    Search = 0,

    /// <summary>[S-11203] [S-19017] The path as a row over the items (left out on a new card).</summary>
    Path = 1,

    /// <summary>[S-11203] [S-19017] The list's date modified, each row's value.</summary>
    Date = 2,
}

/// <summary>[S-19001] [S-19017] The folder's part table: the standing search box is a control, the path and the date details.</summary>
public sealed class FolderParts : IPartTable<FolderPart>
{
    private FolderParts()
    {
    }

    public static PartGroup Group(FolderPart part) => part switch
    {
        FolderPart.Search => PartGroup.Controls,
        FolderPart.Path => PartGroup.Details,
        FolderPart.Date => PartGroup.Details,
    };

    public static string Name(FolderPart part) => part switch
    {
        FolderPart.Search => FolderStr.Folder_Settings_SearchBox.Text(),
        FolderPart.Path => FolderStr.Folder_Settings_Path.Text(),
        FolderPart.Date => FolderStr.WidgetsB_Settings_Folder_DateModified.Text(),
    };

    public static bool StartsHidden(FolderPart part) => part is FolderPart.Search or FolderPart.Path;
}
